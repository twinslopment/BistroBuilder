"""Index existing glTF mesh publications without loading large FBX meshes in Unity."""
from pathlib import Path
import json, os, re
repo = Path(__file__).resolve().parents[2]
if os.name == 'nt': repo = Path('\\\\?\\' + str(repo))
project = repo / 'Integration/ApprovedEditorV2/UnityProject'
assets = project / 'Assets'
published = assets / 'Generated/BistroBuilder/SAVIC/Published'
native = assets / 'Resources/BistroBuilder/Rendering/Meshes'
def guid(path): return re.search(r'^guid: (\w+)', path.read_text(encoding='utf-8-sig'), re.M).group(1)
gltf = {guid(p) for p in (assets/'Generated/BistroBuilder/SAVIC/SourceMirror').rglob('*.glb.meta')}
by_source, by_native = {}, {}
for mesh in native.glob('*.asset'):
    match = re.fullmatch(r'([a-f0-9]{32})_(-?\d+|gltf\d+)', mesh.stem)
    if match and match[1] in gltf:
        record = {'resource': mesh.relative_to(assets/'Resources').with_suffix('').as_posix(),
                  'sourceGuid': match[1], 'sourceFileId': match[2]}
        by_source.setdefault(match[1], []).append(record)
        by_native[guid(Path(str(mesh)+'.meta'))] = record
prefabs = {guid(p): Path(str(p)[:-5]) for p in published.rglob('*.prefab.meta')}
entries = []
for definition in published.rglob('*.asset'):
    text = definition.read_text(encoding='utf-8-sig')
    item = re.search(r'^  itemId: (.+)', text, re.M)
    prefab = re.search(r'^  prefab: \{fileID: -?\d+, guid: (\w+)', text, re.M)
    if not item or not prefab or prefab[1] not in prefabs: continue
    visual = prefabs[prefab[1]].read_text(encoding='utf-8-sig')
    candidates = {}
    for source in re.findall(r'm_SourcePrefab: \{fileID: -?\d+, guid: (\w+)', visual):
        for record in by_source.get(source, []): candidates[record['resource']] = record
    for source in re.findall(r'm_Mesh: \{fileID: -?\d+, guid: (\w+)', visual):
        if source in by_native: candidates[by_native[source]['resource']] = by_native[source]
        for record in by_source.get(source, []): candidates[record['resource']] = record
    if not candidates: continue
    if len(candidates) != 1: raise RuntimeError('Ambiguous native visual: '+item[1])
    record=next(iter(candidates.values()));source=record['sourceGuid']
    pose={'modelPosition':dict(x=0.,y=0.,z=0.),'modelRotation':dict(x=0.,y=0.,z=0.,w=1.),'modelScale':dict(x=1.,y=1.,z=1.)}
    transforms=re.findall(r'Transform:\n  m_CorrespondingSourceObject: \{fileID: (-?\d+), guid: '+source,visual)
    for target,prop,value in re.findall(r'- target: \{fileID: (-?\d+), guid: '+source+r', type: 3\}\n      propertyPath: (m_Local(?:Position|Rotation|Scale)\.[xyzw])\n      value: ([^\n]+)',visual):
        if target not in transforms:continue
        component,axis=prop.split('.');pose[{'m_LocalPosition':'modelPosition','m_LocalRotation':'modelRotation','m_LocalScale':'modelScale'}[component]][axis]=float(value)
    entries.append({'itemId': item[1].strip(), **record, **pose})
data = json.dumps({'entries': sorted(entries, key=lambda e:e['itemId'])}, indent=2)+'\n'
target = assets/'Resources/BistroBuilder/Rendering/PublishedVisualBindings.json'
if not target.exists() or target.read_text(encoding='utf-8') != data: target.write_text(data, encoding='utf-8')
proof = repo/'output/UIVisualMigration/2026-11-16/EditorReference/mesh-recovery/runtime-bindings.json'
proof.parent.mkdir(parents=True, exist_ok=True)
proof.write_text(data, encoding='utf-8')
print('Published glTF visual bindings: '+str(len(entries)))
