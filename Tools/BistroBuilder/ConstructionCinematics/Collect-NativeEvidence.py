"""Collect completed native runs, with explicit assembly provenance for reused unchanged effects."""
from pathlib import Path
import hashlib, json, shutil, sys
from PIL import Image

repo = Path(sys.argv[1])
build = repo/'Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019'
out = build/'ReviewDelivery'
out.mkdir(exist_ok=True)
manifest = {'revision': 6, 'artistic_status': 'PENDIENTE DE REVISION VISUAL', 'cases': []}
prior_path=build/'Revision5Provenance/sources.json'
if prior_path.exists():
    for entry in json.loads(prior_path.read_text(encoding='utf-8-sig')):
        data=(repo/entry['path']).read_bytes()
        if entry['path'].endswith('BistroBuilderConstructionEffects.Fold.cs'):continue
        if entry['path'].endswith('BistroBuilderConstructionEffects.cs'):data=data.replace(b'VisualRevision=6',b'VisualRevision=5')
        if entry['path'].endswith('BistroBuilderConstructionEffectsReferenceQA.cs'):data=data.replace(b'VisualRevision==6',b'VisualRevision==5')
        assert hashlib.sha256(data).hexdigest().upper()==entry['sha'], ('Unchanged-effect reuse invalidated',entry['path'])
for code in 'ACEIKT':
    run = Path((build/'CinematicReview'/f'LATEST_{code}.txt').read_text(encoding='utf-8-sig').strip())
    result = (run/'result.txt').read_text(encoding='utf-8-sig')
    conditions = (run/'conditions.txt').read_text(encoding='utf-8-sig')
    revision=int(dict(line.split('=',1) for line in conditions.splitlines() if '=' in line)['REVISION'])
    assert result.startswith('PASS\n') and revision in (5,6) and (code!='E' or revision==6) and 'RESOLUTION=1920x1080' in conditions, (code, run)
    stamp=json.loads((run/'BUILD_STAMP.json').read_text(encoding='utf-8-sig'))
    expected_assembly=build/('Revision5Provenance/Assembly-CSharp.dll' if revision==5 else 'BistroBuilder_EditorV2_Data/Managed/Assembly-CSharp.dll')
    assert stamp['assembly_sha256'].upper()==hashlib.sha256(expected_assembly.read_bytes()).hexdigest().upper()
    for name in ('result.txt', 'conditions.txt', 'progress.txt'):
        shutil.copy2(run/name, out/f'{code}_{name}')
    for kind in ('muro', 'habitacion'):
        label = f'{code}_{kind}'
        frames = run/'frames'/label
        images = sorted(frames.glob('*.jpg'))
        expected = int(dict(line.split('=',1) for line in (frames/'sequence.txt').read_text().splitlines())['FRAMES'])
        assert len(images) == expected and expected >= 60, label
        assert [f.name for f in images] == [f'{i:04}.jpg' for i in range(expected)], label
        for f in images:
            with Image.open(f) as image:
                assert image.size == (1920,1080), f
        copies = []
        for f in sorted(run.glob(label+'*.png')) + [run/f'timing_{label}.csv', run/f'geometry_{label}.json']:
            if f.suffix == '.png':
                with Image.open(f) as image:
                    assert image.size == ((3840,2160) if f.stem.endswith('_4K') else (1920,1080)), f
            shutil.copy2(f, out/f.name)
            copies.append({'name': f.name, 'sha256': hashlib.sha256(f.read_bytes()).hexdigest()})
        assert len([f for f in copies if f['name'].endswith('.png')]) == 4, label
        manifest['cases'].append({'case':label,'revision':revision,'assembly_sha256':stamp['assembly_sha256'],'implemented':True,'technical':'PASS','artistic':'PENDIENTE DE REVISION VISUAL','run':str(run),'frames':str(frames),'frame_count':expected,'artifacts':copies})
shutil.copy2(build/'BUILD_REPORT.txt', out/'BUILD_REPORT.txt')
manifest['player_sha256']=hashlib.sha256((build/'BistroBuilder_EditorV2.exe').read_bytes()).hexdigest()
assembly=build/'BistroBuilder_EditorV2_Data/Managed/Assembly-CSharp.dll'
manifest['managed_assembly_sha256']=hashlib.sha256(assembly.read_bytes()).hexdigest()
(out/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf-8')
print(f'COLLECTED={len(manifest["cases"])} cases; 48 verified native PNGs; 12 contiguous frame sequences')
print(out)
