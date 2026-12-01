"""Verify the captured approved project without consulting the old checkout."""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import hashlib, json, os, sys

repo = Path(__file__).resolve().parents[2]
manifest = json.loads((repo / 'Tools/EditorV2/SourceSnapshot.json').read_text(encoding='utf-8'))
project = repo / 'Integration/ApprovedEditorV2/UnityProject'
if os.name == 'nt': project = Path('\\\\?\\' + str(project))

def verify(record):
    file = project / record['path']
    if not file.is_file(): return record['path'] + ': missing'
    if file.stat().st_size != record['bytes']: return record['path'] + ': size changed'
    if hashlib.sha256(file.read_bytes()).hexdigest() != record['sha256']:
        return record['path'] + ': SHA-256 changed'
    return None

with ThreadPoolExecutor(max_workers=6) as pool:
    failures = [v for v in pool.map(verify, manifest['files']) if v]
result = {'success': not failures, 'checked': len(manifest['files']), 'failures': failures}
output = repo / 'Temp/EditorV2Publication/snapshot-verification.json'
output.parent.mkdir(parents=True, exist_ok=True)
output.write_text(json.dumps(result, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
print(json.dumps(result, ensure_ascii=False))
sys.exit(1 if failures else 0)
