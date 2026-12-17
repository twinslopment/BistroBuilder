using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed partial class BistroBuilderCartaView : MonoBehaviour
{
    private BistroBuilderMenuPortfolioService portfolio;
    private BistroBuilderMenuEditorService editor;
    private BistroBuilderDishImageCatalog photos;
    private BistroBuilderRestaurantMenuPortfolioRuntimeState snapshot;
    private readonly List<BistroBuilderMenuEditorDishSnapshot> dishes = new();
    private Canvas canvas;
    private RectTransform surface, body, modal;
    private CanvasGroup bodyGroup;
    private TMP_FontAsset font;
    private Texture2D decoration, titleArt;
    private float sx, sy, unit;
    private Vector2 size;
    private bool dirty, dishTab, editable;
    private string menuId = "", dishId = "", query = "", category = "", feedback = "";
    private int statusFilter, sorting;
    private bool recipe, invalidPrice;
    private string invalidPriceText = "";
    private TMP_Text modalError;
    private TMP_Text priceMetric, marginMetric;
    public bool IsOpen => surface != null && surface.gameObject.activeSelf;
    public bool HasPendingChanges => invalidPrice || (editor != null && editor.IsOpen && editor.HasPendingChanges);
    public string SelectedMenuId => menuId;
    public bool IsDishTab => dishTab;

    public void Configure(BistroBuilderMenuPortfolioService service, BistroBuilderMenuEditorService dishEditor)
    {
        portfolio = service; editor = dishEditor;
        canvas = GetComponentInParent<Canvas>(true).rootCanvas;
        photos = BistroBuilderDishImageCatalog.LoadDefault();
        var source = Resources.Load<Font>("BistroBuilder/UI/Personal/RobotoCondensed-Variable");
        font = TMP_FontAsset.CreateFontAsset(source);
        font.name = "Carta Roboto Condensed"; font.boldSpacing = 0; font.boldStyle = .4f;
        font.fallbackFontAssetTable = new List<TMP_FontAsset> { BistroBuilderTypography.Body };
        decoration = Resources.Load<Texture2D>("BistroBuilder/UI/Personal/decoracion-referencia-hd");
        titleArt = Resources.Load<Texture2D>("BistroBuilder/UI/Carta/carta-title");
        surface = new GameObject("Carta aprobada",typeof(RectTransform),typeof(BistroBuilderUiThemeScope)).GetComponent<RectTransform>();
        surface.SetParent(transform,false); Stretch(surface);
        surface.gameObject.SetActive(false);
        portfolio.PortfolioChanged += Invalidate;
        portfolio.ContextService.ContextChanged += Invalidate;
        editor.EditorChanged += OnEditorChanged;
    }
    private void OnDestroy()
    {
        if (portfolio != null) { portfolio.PortfolioChanged -= Invalidate; portfolio.ContextService.ContextChanged -= Invalidate; }
        if (editor != null) editor.EditorChanged -= OnEditorChanged;
        if (font != null) Destroy(font);
    }
    private void OnEditorChanged(BistroBuilderMenuEditorChangedEvent change) => Invalidate();
    public void Invalidate() => dirty = true;
    public bool Open(out string error)
    {
        if (IsOpen) { error = ""; return true; }
        if (!portfolio.TryGetActivePortfolioSnapshot(out snapshot,out error)) return false;
        menuId = snapshot.ActiveMenuId; dishTab = false;
        surface.gameObject.SetActive(true); Invalidate();
        return true;
    }
    public void RequestClose() => Guard(() => { CloseEditor(); DismissModal(); surface.gameObject.SetActive(false); });
    private void Guard(Action next)
    {
        if (!HasPendingChanges) { next(); return; }
        Confirm("Cambios pendientes","La carta tiene cambios sin guardar. Puedes descartarlos para continuar.",
            "Descartar y continuar",()=>{ CloseEditor(); DismissModal(); next(); Invalidate(); });
    }
    private void CloseEditor()
    {
        if (editor.IsOpen && !editor.TryClose(true,out var error)) feedback = error;
        invalidPrice=false;
    }
    private void Switch(bool toDishes)
    {
        if (toDishes == dishTab) return;
        Guard(() =>
        {
            CloseEditor();
            if (toDishes && !editor.TryOpenMenu(menuId,out var error)) { feedback=error; Invalidate(); return; }
            dishTab=toDishes; recipe=false; feedback=""; Invalidate();
        });
    }
    private void ChangeMenu(string id)
    {
        Guard(() =>
        {
            CloseEditor(); menuId=id; feedback="";
            if (dishTab && !editor.TryOpenMenu(menuId,out var error)) { feedback=error; dishTab=false; }
            Invalidate();
        });
    }
    private void LateUpdate()
    {
        if (!IsOpen) return;
        if (BistroBuilderManagementDropdown.HasOpenList && Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            if (BistroBuilderManagementDropdown.TryConsumeEscape()) return;
            if (modal != null) DismissModal();
            else RequestClose();
            return;
        }
        var root=(RectTransform)transform;
        float scale=Mathf.Max(.01f,canvas.scaleFactor);
        root.anchorMin=Vector2.zero; root.anchorMax=Vector2.one;
        root.offsetMin=new Vector2(0,BistroBuilderHudAppearance.FooterHeight/scale);
        root.offsetMax=new Vector2(0,-BistroBuilderHudAppearance.HeaderHeight/scale);
        var next=root.rect.size;
        bool canEdit=portfolio.CanEdit;
        if ((next-size).sqrMagnitude>.25f || canEdit!=editable) { size=next; editable=canEdit; dirty=true; }
        if (!dirty || size.x<1 || size.y<1 || modal!=null) return;
        var selectedObject=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
        var selected=selectedObject!=null?selectedObject.GetComponent<TMP_InputField>():null;
        bool searching=selected != null && selected.isFocused && selected.name=="Buscar plato";
        if (selected != null && selected.isFocused && canEdit && !searching) return;
        int caret=searching?selected.caretPosition:0;
        sx=size.x/1280; sy=size.y/564; unit=Mathf.Min(sx,sy);
        dirty=false; Draw();
        if(searching)
        {
            var search=body.GetComponentsInChildren<TMP_InputField>().FirstOrDefault(f=>f.name=="Buscar plato");
            if(search!=null){search.ActivateInputField();search.caretPosition=caret;}
        }
    }
    private void Draw()
    {
        Clear(surface);
        body=Box(surface,"Contenido Carta",0,0,1280,564,0,new Color32(49,44,37,255),new Color32(39,37,33,255));
        body.GetComponent<BistroBuilderPersonalSurface>().raycastTarget=true;
        bodyGroup=body.gameObject.AddComponent<CanvasGroup>();
        Sidebar();
        if (!portfolio.TryGetActivePortfolioSnapshot(out snapshot,out var error))
        { Label(body,"Error",error,266,15,980,60,20,Ivory); return; }
        if (!snapshot.TryGetMenu(menuId,out _)) menuId=snapshot.ActiveMenuId;
        if (dishTab) DrawDishes(); else DrawPortfolio();
        if (!dishTab && !string.IsNullOrEmpty(feedback))
            Label(body,"Aviso",feedback,268,535,980,24,15,Ivory);
    }
    private void Sidebar()
    {
        var rail=Box(body,"Lateral",0,0,240,564,0,new Color32(48,43,35,255),new Color32(57,48,36,255));
        Box(rail,"Separador",239,0,1,564,0,Edge,Edge);
        if (titleArt != null && BistroBuilderInterfaceLanguage.Selected == 0) Art(rail,"Carta",titleArt,new Rect(0,0,1,1),25,-2,238,88);
        else Label(rail,"Carta","Carta",35,12,180,60,44,Ivory,overrideFont:BistroBuilderTypography.Title);
        if (decoration != null)
        {
            Art(rail,"Planta y luz",decoration,new Rect(0,0,92f/489,101f/241),0,327,239,237).color=new Color(.94f,.93f,.92f,1);
            var blend=new Color32(53,46,36,255);
            Box(rail,"Degradado",0,327,239,57,0,blend,new Color(blend.r/255f,blend.g/255f,blend.b/255f,0));
        }
        var cartas=Button(rail,"Cartas y reglas","",12,108,216,56,()=>Switch(false),dishTab?ButtonStyle.Rail:ButtonStyle.Selected);
        Icon(cartas,"rules",23,16,26,Ivory);
        var caption=Label(cartas,"Texto","Cartas y reglas\nde activación",70,0,139,56,19,Ivory);
        caption.textWrappingMode=TextWrappingModes.Normal;
        var platos=Button(rail,"Platos","",12,175,216,56,()=>Switch(true),dishTab?ButtonStyle.Selected:ButtonStyle.Rail);
        Icon(platos,"dish",23,14,28,Ivory); Label(platos,"Texto","Platos",70,0,137,56,23,Ivory);
    }
    private string MenuName(string id) => snapshot.TryGetMenu(id,out var menu)?menu.DisplayName:"—";
    private void Result(bool success,string error,string message)
    {
        if (success) DismissModal();
        feedback=success?message:error; Invalidate();
        if (!success && modal!=null)
        {
            if(modalError==null) modalError=Label(modal,"Error de operación",error,290,525,700,32,17,Ivory,TextAlignmentOptions.Center);
            else modalError.text=error;
        }
    }
}
