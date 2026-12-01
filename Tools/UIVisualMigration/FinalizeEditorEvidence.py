"""Seal evidence only after a successful real-Player run and clean visual audit."""
from pathlib import Path
from datetime import datetime, timezone
import argparse, hashlib, json, re, shutil
parser=argparse.ArgumentParser()
scope=parser.add_mutually_exclusive_group()
scope.add_argument('--editor-only',action='store_true')
scope.add_argument('--personal-only',action='store_true')
scope.add_argument('--interface-only',action='store_true')
scope.add_argument('--dish-photo-only',action='store_true')
args=parser.parse_args()
repo=Path(__file__).resolve().parents[2]
project=repo/'Integration/ApprovedEditorV2/UnityProject'
build=repo/'Builds/BistroBuilder_CartaFotoR12_20261118'
output=repo/'output/UIVisualMigration/2026-11-18/CartaFotoR12'
startup=json.loads((output/'startup-report.json').read_text(encoding='utf-8-sig'))
started=datetime.fromisoformat((output/'process-started-utc.txt').read_text(encoding='utf-8-sig').strip().replace('Z','+00:00')).timestamp()
assert (output/'startup-report.json').stat().st_mtime>=started,'Player report predates the current run'
report=json.loads((build/'build-report.json').read_text(encoding='utf-8-sig'))
contracts=json.loads((build/'systems-contracts.json').read_text(encoding='utf-8-sig'))
audit=(output/'readability-audit.txt').read_text(encoding='utf-8-sig')
assert startup['success'] and not startup['errors'],startup.get('error') or startup.get('errors')
if not (args.editor_only or args.personal_only or args.interface_only or args.dish_photo_only):
    assert 'READABILITY caption and viewport audit saved across all captured screens' in startup['checks'],'Full Player regression is required'
    assert len(startup['frames'])>=170,'Full startup and all-menu captures are required'
required=['inicio-1280.png','inicio-1920.png']
if not (args.editor_only or args.interface_only or args.dish_photo_only):
    assert any(check.startswith('Personal: expansion atlas in actual candidates') for check in startup['checks']),'Expanded Personal assets must be exercised from the normal header'
    assert 'Personal: all candidates in each active batch have distinct portraits' in startup['checks']
    required += ['personal-candidatos-1280.png','personal-candidatos-1920.png','personal-ficha-candidato-1280.png']
if not (args.personal_only or args.interface_only or args.dish_photo_only):
    required+=[f'editor-referencia-{state}-{width}.png' for state in ['propiedades','estilo','EditWalls','EditSurfaces'] for width in [1280,1920]]
    required += ['editor-cuadricula-oculta-colocar.png','editor-cuadricula-construccion-1920.png',
             'editor-sombras-antes.png','editor-sombras-despues.png',
             'editor-acabado-inspector-hover.png','editor-acabado-pestana-hover.png',
             'editor-acabado-herramienta-presionada.png',
             'editor-estilo-galeria-1280.png','editor-estilo-galeria-1920.png',
             'editor-estilo-variante-seleccionada.png','editor-estilo-materiales.png',
             'editor-cabecera-deshacer.png','editor-cabecera-rehacer.png']
if args.interface_only:
    required += ['interfaz-edicion-abierta-1280.png','interfaz-edicion-plegada-1920.png',
                 'interfaz-edicion-salida-pendiente.png'] + [
        f'interfaz-{page}-{width}.png' for page in ('opciones','carta') for width in (1280,1920)]
    assert 'Interface: returning with changes opens the real renovation confirmation' in startup['checks']
if args.dish_photo_only:
    for width in (1280,1920):
        required.append(f'interfaz-carta-{width}.png')
        assert f'Carta: the full dish photograph fills its fitted frame · {width}' in startup['checks']
assert all(name in startup['frames'] for name in required),'Normal startup and the selected scope must be captured'
assert report['success'] and report['errors']==0,report
assert contracts['success'] and contracts['failed']==0,contracts
assert int(re.search(r'^Findings: (\d+)',audit,re.M)[1])==0,audit
def sha(path):
    digest=hashlib.sha256()
    with path.open('rb') as stream:
        for block in iter(lambda:stream.read(1024*1024),b''):digest.update(block)
    return digest.hexdigest()
scene=project/report.get('scenePath','Assets/Scenes/Prototype_Restaurant.unity')
assert sha(scene)=='6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4'
frames={name:sha(output/name) for name in startup['frames']}
assert all((output/name).stat().st_mtime>=started for name in startup['frames']),'Stale captures cannot validate the current build'
assert (build/'BistroBuilder_Data/Managed/Assembly-CSharp.dll').stat().st_mtime<=started,'Build changed after the validated Player started'
sources=[scene,build/'BistroBuilder.exe',build/'BistroBuilder_Data/Managed/Assembly-CSharp.dll']
sources+=list((project/'Assets/Scripts/Presentation/UI').glob('*Editorial*.cs'))
sources+=list((project/'Assets/Resources/BistroBuilder/UI/EditorEditorial').rglob('*.png'))
sources+=list((project/'Assets/Resources/BistroBuilder/UI/EditorEditorial').glob('*.shader'))
sources+=list((project/'Assets/Scripts/Presentation/Restaurant/EditMode/Catalog').glob('*.Editorial.cs'))
sources+=[project/'Assets/Scripts/Presentation/Restaurant/EditMode/EditorV2/BistroBuilderPublishedVisualBindings.cs',project/'Assets/Resources/BistroBuilder/Rendering/PublishedVisualBindings.json']
sources+=[project/'Assets/Scripts/Presentation/Restaurant/EditMode/Catalog/BistroBuilderGalleryViva.cs',project/'Assets/Scripts/Presentation/UI/BistroBuilderPagedViewport.cs']
sources += [project/'Assets/Scripts/Presentation/Restaurant/EditMode'/name for name in [
    'Preview/BistroBuilderFurniturePreviewProxyRenderer.cs',
    'EditorV2/BistroBuilderFurnitureRenderLOD.cs',
    'Block18/BistroBuilderSurfaceFinishVisuals.cs',
    'BistroBuilderEditDisplayQuality.cs','BistroBuilderEditGridOverlay.cs']]
sources += [project/'Assets/Resources/BistroBuilder/Construction/ConstructionGrid.shader']
sources += [project/'Assets/Scripts/Presentation/Waiters/BistroBuilderWaiterPreviewDebugOpener.cs']
sources += [project/'Assets/Scripts/Presentation/Staff/BistroBuilderPersonalSurface.cs',
            project/'Assets/ApprovedPreviewQa/BistroBuilderApprovedStartupProbe.EditorFinish.cs']
sources += [project/'Assets/Scripts/Presentation/Restaurant/EditMode/Catalog'/name for name in [
    'BistroBuilderEditorV2ItemDetailsView.cs','BistroBuilderEditorV2ItemDetailsView.Style.cs',
    'BistroBuilderEditorV2ItemDetailsView.Finishes.cs','BistroBuilderCatalogPreviewStage.cs',
    'BistroBuilderCatalogRestaurantBackdrop.cs']]
sources += [project/'Assets/Resources/BistroBuilder/UI/GalleryViva/RestaurantEditorialBackdropR1.png']
sources += [project/'Assets/ApprovedPreviewQa'/name for name in [
    'BistroBuilderApprovedStartupProbe.EditorStyle.cs','BistroBuilderApprovedStartupProbe.EditorEditorial.cs',
    'BistroBuilderApprovedStartupProbe.Personal.cs']]
sources += [project/'Assets/Scripts/Presentation/Staff'/name for name in [
    'BistroBuilderPersonalView.cs','BistroBuilderPersonalView.Roster.cs']]
sources += [project/'Assets/Resources/BistroBuilder/Staff/StaffRecruitmentProfile.asset']
sources += list((project/'Assets/Resources/BistroBuilder/UI/Personal').glob('retratos-personal-*.png'))
sources += [project/'Assets/Resources/BistroBuilder/UI/Personal/retratos-personal-nombres-femeninos.txt']
sources += [project/'Assets'/name for name in (
    'ApprovedPreviewQa/BistroBuilderApprovedStartupProbe.Interface.cs',
    'Scripts/Presentation/UI/BistroBuilderOpcionesView.cs',
    'Scripts/Presentation/Menu/BistroBuilderCartaView.Dishes.cs',
    'Scripts/Presentation/Restaurant/EditMode/Context/RestaurantPlaceableContextPanel.cs',
    'Scripts/Presentation/Restaurant/EditMode/Catalog/RestaurantArchitectureCatalogPanel.Editorial.cs')]
sources=list(dict.fromkeys(sources))
validated_scope=('Normal startup and framed photo in Carta / Platos' if args.dish_photo_only
    else 'Normal startup, Options, Dishes and Editor panel/exit controls' if args.interface_only
    else 'Normal startup and Candidatos' if args.personal_only
    else 'Normal startup and Modo Edición' if args.editor_only
    else 'Full Player regression')
sealed={'utc':datetime.now(timezone.utc).isoformat(),'scope':validated_scope,'build':str(build),'checks':len(startup['checks']),
        'frames':len(startup['frames']),'runtimeErrors':len(startup['errors']),'buildErrors':report['errors'],
        'buildWarnings':report['warnings'],'contractsPassed':contracts['passed'],'contractSuites':len(contracts['entries']),
        'captionAudit':int(re.search(r'^Captions checked: (\d+)',audit,re.M)[1]),
        'viewportAudit':int(re.search(r'^Viewports checked: (\d+)',audit,re.M)[1]),
        'captionFindings':0,'artifacts':{str(path.relative_to(repo)):sha(path) for path in sources},'captureSha256':frames}
(output/'validated-artifacts.json').write_text(json.dumps(sealed,indent=2),encoding='utf-8')
for name in ['build-report.json','systems-contracts.json']:
    shutil.copy2(build/name,output/name)
print(json.dumps({k:v for k,v in sealed.items() if k not in ['artifacts','captureSha256']},indent=2))
