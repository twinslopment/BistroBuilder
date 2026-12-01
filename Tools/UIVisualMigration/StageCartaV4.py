"""Port the previously implemented V4 presentation; preserve the approved game authorities."""
from pathlib import Path
import hashlib,re,shutil,json,sys

ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Integration/ApprovedEditorV2/UnityProject'
SOURCE=Path('C:/Users/mruperez/.codex/worktrees/editor-v2-galeria-fiel/BistroBuilder')
PREFIX='Assets/Scripts/'
CARTA_ROUTE='''                // V4: the main Carta entry opens the dish view designed in this chat.
                var v4Portfolio = FindScene<BistroBuilderMenuPortfolioRuntimeView>();
                if (v4Portfolio != null && v4Portfolio.IsOpen) v4Portfolio.Close();
                var v4DishView = FindScene<BistroBuilderMenuEditorRuntimeView>();
                if (v4DishView != null && v4DishView.TryOpenFromInterface(out error)) { opened = true; break; }
'''
CARTA_CASE='''            case "Carta":
                var approvedCarta = FindScene<BistroBuilderMenuPortfolioRuntimeView>();
                opened = approvedCarta != null && approvedCarta.TryOpen(out error);
                break;
'''
CARTA_CLOSE_GATE='''        var carta = FindScene<BistroBuilderMenuPortfolioRuntimeView>();
        if (carta != null && carta.IsOpen && nextLabel != "Carta")
        {
            carta.Close();
            if (carta.IsOpen) return false;
        }
'''

OPTIONS_CLOSE_GATE='        var approvedOptions = GetComponent<BistroBuilderOptionsScreen>();\n        if (approvedOptions != null && approvedOptions.IsOpen && !approvedOptions.TryCloseForNavigation()) return false;\n'

MANAGEMENT_CLOSE_GATE='''        // Approved management forms and confirmations retain their input gate.
        var inventory03 = FindScene<BistroBuilderInventarioView>();
        if (nextLabel != "Inventario" && inventory03 != null && !inventory03.TryCloseForNavigation()) return false;
        var suppliers04 = FindScene<BistroBuilderProveedoresView>();
        if (nextLabel != "Proveedores" && suppliers04 != null && !suppliers04.TryCloseForNavigation()) return false;
        var reservations05 = FindScene<BistroBuilderReservasView>();
        if (nextLabel != "Reservas" && reservations05 != null && !reservations05.TryCloseForNavigation()) return false;
'''

ACTIVITY_PATCHES = [
    ('                    if (!TryCloseManagementScreensBeforeOpening("Actividad")) return;',
     '                    if (GetComponent<BistroBuilderActividadView>() != null) { NavigateApprovedActivity(); return; }\n                    if (!TryCloseManagementScreensBeforeOpening("Actividad")) return;'),
    ('    private bool HasMeaningfulActivity()\n    {',
     '    private bool HasMeaningfulActivity()\n    {\n        if (GetComponent<BistroBuilderActividadView>() != null) return true;'),
    ('                    ActivityPanelController.ActiveInstance.HasEntries\n',
     '                    HasMeaningfulActivity()\n'),
]


def read(p): return p.read_text(encoding='utf-8-sig')
def write(p,s):
    p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
    meta=Path(str(p)+'.meta')
    if p.suffix=='.cs' and not meta.exists():
        meta.write_text('fileFormatVersion: 2\nguid: '+hashlib.md5(str(p.relative_to(BASE)).encode()).hexdigest()+'\n')
def method(text,name):
    match=re.search(r'    public static string '+name+r'\(',text);assert match,name
    begin=text.index('{',match.start());level=1;end=begin+1
    while level:
        level+=(text[end]=='{')-(text[end]=='}');end+=1
    return text[match.start():end]+'\n'

def carta_case(text):
    anchor=text.index('private void OpenDirectNavigation(')
    start=text.index('            case "Carta":',anchor)
    stop=text.index('            case "Inventario":',start)
    return start,stop

def verify_shell():
    relative=PREFIX+'Presentation/UI/BistroBuilderUiShell.cs'
    baseline=read(SOURCE/relative);current=read(BASE/relative).replace(CARTA_CLOSE_GATE,'').replace(OPTIONS_CLOSE_GATE,'').replace(MANAGEMENT_CLOSE_GATE,'')
    for before,after in ACTIVITY_PATCHES: current=current.replace(after,before)
    start,stop=carta_case(current);a,b=carta_case(baseline)
    assert current[:start]+baseline[a:b]+current[stop:]==baseline,'Unreviewed changes outside Carta navigation'

def apply():
    source_theme=read(SOURCE/(PREFIX+'Presentation/UI/BistroBuilderUiTheme.cs'))
    original=read(ROOT/(PREFIX+'Presentation/UI/BistroBuilderUiTheme.cs'))
    fields=set(re.findall(r'private\s+\w+\s+(\w+)',source_theme))
    properties=set(re.findall(r'public\s+\w+\s+(\w+)\s*=>',source_theme))
    additions=[]
    for m in re.finditer(r'\[SerializeField\]\s*private\s+\w+\s+(\w+)[^;]*;',original):
        if m[1] not in fields:additions.append('    '+m[0])
    for m in re.finditer(r'public\s+\w+\s+(\w+)\s*=>[^;]*;',original):
        if m[1] not in properties:additions.append('    '+m[0])
    theme=source_theme.replace('public sealed class BistroBuilderUiTheme :','public sealed partial class BistroBuilderUiTheme :')
    enum_end=theme.index('\n}',theme.index('public enum'))
    roles=set(re.findall(r'\b(\w+)\s*=\s*\d+',theme[:enum_end]))
    extra=[f'    {name} = {number}' for name,number in re.findall(r'\b(\w+)\s*=\s*(\d+)',original[:original.index('\n}')]) if name not in roles]
    theme=theme[:enum_end].rstrip()+',\n'+',\n'.join(extra)+theme[enum_end:]
    write(BASE/(PREFIX+'Presentation/UI/BistroBuilderUiTheme.cs'),theme)
    write(BASE/(PREFIX+'Presentation/UI/BistroBuilderUiTheme.VisualIdentityV4.cs'),
          'using TMPro;\nusing UnityEngine;\npublic sealed partial class BistroBuilderUiTheme\n{\n'+'\n'.join(additions)+'\n}\n')
    files=['Presentation/Menu/BistroBuilderMenuEditorRuntimeView.cs',
      'Presentation/Menu/BistroBuilderMenuEditorRuntimeView.VisualIdentity.cs',
      'Presentation/Menu/BistroBuilderMenuEditorDishRowView.cs','Presentation/Menu/BistroBuilderMenuVisualStyle.cs',
      
      'Presentation/UI/BistroBuilderUiArt.cs','Presentation/UI/BistroBuilderUiThemeScope.cs',
      'Presentation/UI/BistroBuilderUiThemeStyles.cs','Presentation/UI/BistroBuilderUiTypography.cs',
      'Presentation/UI/BistroBuilderUiGameplayOverlay.cs','Presentation/UI/BistroBuilderV21ViewportInset.cs']
    for file in files:
        text=read(ROOT/(PREFIX+file))
        if file.endswith('BistroBuilderMenuEditorRuntimeView.cs'):
            text=text.replace('Tiempo base de preparación','Preparación (min:s)')
        if file.endswith('BistroBuilderV21ViewportInset.cs'):
            text=text.replace('float header=Screen.width<=1450?98:108;', 'float header=BistroBuilderHudAppearance.HeaderHeight;')
            text=text.replace('76*pixelsPerUnit-originalBottom', 'BistroBuilderHudAppearance.FooterHeight-originalBottom')
        if file.endswith('.VisualIdentity.cs'):
            text=text.replace('BistroBuilderV21Topbar.HeightInCanvas(menuPanel) + 12f','BistroBuilderV4Layout.HeaderInset(menuPanel)')
            text=text.replace('    private float lastMenuPixelWidth;','    private float lastMenuPixelWidth;\n    private float lastMenuHeaderInset;')
            text=text.replace('        if (width <= 0f || height <= 0f ||','        float headerInset = BistroBuilderV4Layout.HeaderInset(menuPanel);\n        if (width <= 0f || height <= 0f ||')
            text=text.replace('Mathf.Approximately(pixelWidth, lastMenuPixelWidth)) return;','Mathf.Approximately(pixelWidth, lastMenuPixelWidth) && Mathf.Approximately(headerInset, lastMenuHeaderInset)) return;')
            text=text.replace('        lastMenuPixelWidth = pixelWidth;','        lastMenuPixelWidth = pixelWidth;\n        lastMenuHeaderInset = headerInset;')
            text=text.replace('-Mathf.Max(102f, BistroBuilderV4Layout.HeaderInset(menuPanel))','-headerInset')
        write(BASE/(PREFIX+file),text)
    menu_style=BASE/(PREFIX+'Presentation/Menu/BistroBuilderMenuVisualStyle.cs')
    text=read(menu_style).replace('        scope.Configure(Theme);','''        scope.Configure(Theme);
        foreach (var inherited in root.GetComponentsInChildren<BistroBuilder.UI.Iconography.BBIconButton>(true))
        {
            inherited.enabled = false;
            inherited.transform.Find("BB_Icon21B")?.gameObject.SetActive(false);
        }''')
    write(menu_style,text)
    write(BASE/(PREFIX+'Presentation/UI/BistroBuilderV4Layout.cs'),'''using UnityEngine;
public static class BistroBuilderV4Layout {
 public static float HeaderInset(RectTransform panel) {
  var canvas=panel.GetComponentInParent<Canvas>()?.rootCanvas;
  var shell=Object.FindFirstObjectByType<BistroBuilderUiShell>();
  return shell!=null?shell.ContentTopInset(canvas):120f;
 }
}
''')
    utility=BASE/(PREFIX+'Application/Menu/BistroBuilderMenuEditorUtility.cs')
    text=read(utility);ref=read(ROOT/(PREFIX+'Application/Menu/BistroBuilderMenuEditorUtility.cs'))
    for name in ['GetCourseLabel','GetStationLabel']:
        if 'public static string '+name+'(' not in text:text=text.rstrip()[:-1]+'\n'+method(ref,name)+'}\n'
    write(utility,text)
    design=BASE/(PREFIX+'Presentation/UI/BistroBuilderUiDesignSystem.cs');text=read(design)
    marker='        if (component.GetComponentInParent<BistroBuilderTopBarSurface>(true) != null) return false;'
    if 'component.GetComponentInParent<BistroBuilderUiThemeScope>' not in text:
        assert marker in text;text=text.replace(marker,marker+'\n        if (component.GetComponentInParent<BistroBuilderUiThemeScope>(true) != null) return false;')
    write(design,text)
    icons=BASE/(PREFIX+'UI/Iconography/BBIconographyRuntime.cs');text=read(icons)
    # All entry points must respect ownership, not only the periodic scanner.
    if 'button.GetComponentInParent<BistroBuilderTopBarSurface>' not in text:
        text=text.replace('if (button == null ||','if (button == null ||\n                button.GetComponentInParent<BistroBuilderTopBarSurface>(true) != null ||\n                button.GetComponentInParent<BistroBuilderUiThemeScope>(true) != null ||')
    marker='        private static void CollectButtons(Transform root)\n        {'
    if 'root.GetComponent<BistroBuilderUiThemeScope>()' not in text:
        assert marker in text;text=text.replace(marker,marker+'\n            if(root.GetComponent<BistroBuilderTopBarSurface>()!=null||root.GetComponent<BistroBuilderUiThemeScope>()!=null)return;')
    write(icons,text)
    verify_shell()
    main=BASE/(PREFIX+'Presentation/UI/BistroBuilderUiShell.cs');text=read(main)
    start,stop=carta_case(text);text=text[:start]+CARTA_CASE+text[stop:]
    method_anchor='    private bool TryCloseManagementScreensBeforeOpening(string nextLabel)\n    {\n'
    assert method_anchor in text
    if OPTIONS_CLOSE_GATE not in text: text=text.replace(method_anchor,method_anchor+OPTIONS_CLOSE_GATE)
    for before,after in ACTIVITY_PATCHES:
        if after not in text:
            assert before in text
            text=text.replace(before,after,1)
    write(main,text)
    target=BASE/'Assets/Resources/BistroBuilder/UI'
    for name in ['BistroBuilderGastronomicTheme.asset','BistroBuilderGastronomicTheme.asset.meta']:
        shutil.copy2(ROOT/'Assets/Resources/BistroBuilder/UI'/name,target/name)
    for name in ['Fraunces9ptSoft-SemiBold.ttf','Fraunces9ptSoft-SemiBold.ttf.meta',
                 'Fraunces9ptSoft-SemiBoldItalic.ttf','Fraunces9ptSoft-SemiBoldItalic.ttf.meta','Fraunces-LICENSE.txt','Fraunces-LICENSE.txt.meta']:
        shutil.copy2(ROOT/'Assets/Resources/BistroBuilder/UI/Typography'/name,target/'Typography'/name)
    asset=target/'BistroBuilderGastronomicTheme.asset';text=read(asset)
    guid=lambda p:re.search(r'^guid: (\w+)',read(p),re.M)[1]
    text=text.replace(guid(ROOT/(PREFIX+'Presentation/UI/BistroBuilderUiTheme.cs.meta')),guid(BASE/(PREFIX+'Presentation/UI/BistroBuilderUiTheme.cs.meta')))
    for meta in (ROOT/'Assets/Resources/BistroBuilder/UI/Typography').glob('*.ttf.meta'):
        existing=target/'Typography'/meta.name
        if existing.exists():text=text.replace(guid(meta),guid(existing))
    write(asset,text)
    print('Staged shared presentation resources and the approved native Carta entry. Scene preserved.')

if __name__=='__main__':
    if '--verify-shell' in sys.argv:verify_shell()
    else:apply()
