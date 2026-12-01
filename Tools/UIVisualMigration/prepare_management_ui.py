"""One-time source preparation for the approved 03–05 native presentation."""
from pathlib import Path
import re, hashlib, shutil, json

ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Integration/ApprovedEditorV2/UnityProject'
BACK=ROOT/'output/UIVisualMigration/2026-11-13/Management/baseline'
BACK.mkdir(parents=True,exist_ok=True)
paths=[p for p in (BASE/'Assets/Scripts/Presentation').rglob('*.cs') if p.name in {
 'BistroBuilderInventoryWarehouseRuntimeView.cs','BistroBuilderSupplierPlayerRuntimeView.cs',
 'BistroBuilderReservationPlayerScreen.cs','BistroBuilderReservationPlayerModels.cs','BistroBuilderUiShell.cs'}]
for p in paths:
 target=BACK/p.name
 if not target.exists(): shutil.copy2(p,target)
manifest={str(p.relative_to(BASE)):hashlib.sha256(p.read_bytes()).hexdigest() for p in paths}
manifest['Assets/Scenes/Prototype_Restaurant.unity']=hashlib.sha256((BASE/'Assets/Scenes/Prototype_Restaurant.unity').read_bytes()).hexdigest()
if not (BACK/'hashes.json').exists():(BACK/'hashes.json').write_text(json.dumps(manifest,indent=2))

# Reuse the approved controls, materials and typography; no domain is copied.
p=BASE/'Assets/Scripts/Presentation/Marketing/BistroBuilderMarketingView.Ui.cs'
s=p.read_text(encoding='utf-8-sig')
s=s.replace('public sealed partial class BistroBuilderMarketingView','public abstract partial class BistroBuilderManagementView : MonoBehaviour')
s=s.replace('private ', 'protected ')
s=s.replace('Diálogo Marketing','Diálogo de gestión').replace('        token=string.Empty;','        confirmationGeneration++;')
s=s.replace('"Buscar campaña, objetivo o efecto…"','name+"…"')
s=s.replace('field.characterLimit = 120','field.characterLimit = 280')
s=s.replace('31, 1, width-39','10, 1, width-20').replace('width-39','width-20')
s=s.replace('field.placeholder=placeholder;Icon(rect,"search",8,8,18,GoldInk);','field.placeholder=placeholder;')
s=s.replace('    protected enum ButtonStyle','    public enum ButtonStyle')
s=s.replace('    protected void DismissModal()','    public void DismissModal()')
s=s.replace('        return card;\n    }\n\n    public void DismissModal()', '        return card;\n    }\n\n    public void DismissModal()')
(BASE/'Assets/Scripts/Presentation/UI/BistroBuilderManagementView.Ui.cs').write_text(s,encoding='utf-8')
print('Preserved baseline and prepared the common approved presentation primitives.')
