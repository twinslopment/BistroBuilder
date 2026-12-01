"""Bind approved prefab visuals to their already-published, readable native LOD0.

Some glTF subasset file IDs no longer resolve after the approved checkout is
imported. Published meshes preserve the source GUID/local-ID in their filenames.
Only MeshFilter references are replaced; colliders, transforms and definitions
remain unchanged. The external source and the old root Assets are never opened.
"""
from pathlib import Path
import argparse, hashlib, json, os, re, shutil

parser = argparse.ArgumentParser()
parser.add_argument('--apply', action='store_true')
args = parser.parse_args()
repo = Path(__file__).resolve().parents[2]
if os.name == 'nt': repo = Path('\\\\?\\' + str(repo))
project = repo / 'Integration/ApprovedEditorV2/UnityProject'
meshes = project / 'Assets/Resources/BistroBuilder/Rendering/Meshes'
evidence = repo / 'output/UIVisualMigration/2026-11-16/EditorReference/mesh-recovery'
published = {}
for path in meshes.glob('*.asset'):
    match = re.fullmatch(r'([0-9a-f]{32})_(-?\d+)', path.stem)
    if match:
        native_guid = re.search(r'^guid: (\w+)$', Path(str(path)+'.meta').read_text(), re.M).group(1)
        published[match.groups()] = (native_guid, path)
block = re.compile(r'(?ms)^--- !u!33 &\d+\r?\nMeshFilter:\r?\n.*?(?=^---|\Z)')
reference = re.compile(r'm_Mesh: \{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: \d+\}')
report = []
for path in (project / 'Assets').rglob('*.prefab'):
    raw = path.read_bytes()
    text = raw.decode('utf-8-sig')
    bindings = []
    def replace_block(match):
        def replace_ref(ref):
            native = published.get((ref[2], ref[1]))
            if not native:
                return ref[0]
            bindings.append({'sourceGuid': ref[2], 'sourceFileId': ref[1],
                             'publishedMesh': native[1].relative_to(project).as_posix()})
            return f'm_Mesh: {{fileID: 4300000, guid: {native[0]}, type: 2}}'
        return reference.sub(replace_ref, match[0])
    updated = block.sub(replace_block, text)
    if bindings:
        relative = path.relative_to(project)
        report.append({'prefab': relative.as_posix(), 'beforeSha256': hashlib.sha256(raw).hexdigest(),
                       'afterSha256': hashlib.sha256(updated.encode('utf-8')).hexdigest(), 'bindings': bindings})
        if args.apply:
            backup = evidence / 'before' / relative
            backup.parent.mkdir(parents=True, exist_ok=True)
            if not backup.exists(): shutil.copy2(path, backup)
            path.write_bytes(updated.encode('utf-8'))
if args.apply:
    evidence.mkdir(parents=True, exist_ok=True)
    if report: (evidence/'restored-prefabs.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print(json.dumps({'applied': args.apply, 'prefabs': len(report), 'bindings': sum(len(r['bindings']) for r in report)}))
