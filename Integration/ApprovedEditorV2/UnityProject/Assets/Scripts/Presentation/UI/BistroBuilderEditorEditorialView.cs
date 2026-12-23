using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using A=BistroBuilderEditorEditorialArt;
using S=BistroBuilderEditChromeSymbol;

/// <summary>Reference composition over existing editor commands; no alternate editor state.</summary>
[DefaultExecutionOrder(30000)]
public sealed partial class BistroBuilderEditorEditorialView:MonoBehaviour
{
    // The second renderer in PC_RPAsset has no screen-space features.
    private const int BackdropRendererIndex = 1;
    public static bool Enabled=>true;
    private sealed class Proxy{public Button button,source;public BistroBuilderPersonalSurface surface;public TMP_Text text;public BistroBuilderEditChromeIcon icon;public Graphic utility,chevron;public BistroBuilderEditorialControlFeedback feedback;public bool toolbar,dark;}
    private float extraWidth,extraHeight;
    private RectTransform localizedMotto;
    private readonly List<Proxy> proxies=new();private readonly Dictionary<string,Button> sources=new();
    private readonly List<(Button button, Button source)> popupRows = new();
    private BistroBuilderUiShell shell;private RestaurantEditModeService edit;private RectTransform root,top,bottom,floating,viewportTools,popup;
    private BistroBuilderEditorV2SelectionCoordinator selection;private RestaurantPlaceableRegistry registry;private string popupKey;
    private Camera worldCamera,clearCamera;private Rect originalViewport;private CameraClearFlags originalClearFlags;private Color originalBackgroundColor;private bool viewportChanged;private RectTransform selectionClip;
    public Rect ViewportPixels=>worldCamera!=null?worldCamera.pixelRect:default;
    public bool HasFullFrameClear=>clearCamera!=null&&clearCamera.enabled&&clearCamera.cullingMask==0&&clearCamera.rect==new Rect(0,0,1,1);
    private BistroBuilderEditorV2GlobalHistory history;
    public static bool ShowDimensionGizmos
    {get{var selected=UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;var input=selected!=null?selected.GetComponentInParent<TMP_InputField>():null;return input!=null&&(input.name=="Width"||input.name=="Depth");}}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot(){new GameObject("Editor · referencia editorial").AddComponent<BistroBuilderEditorEditorialView>();}
    private void LateUpdate()
    {
        if(shell==null)shell=FindFirstObjectByType<BistroBuilderUiShell>();if(shell==null)return;
        if(root==null&&!Build())return;
        if(edit==null)edit=FindFirstObjectByType<RestaurantEditModeService>();
        bool visible=edit!=null&&edit.IsEditModeActive&&!BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking;
        root.gameObject.SetActive(visible);if(!visible){UpdateViewport(false);return;}
        root.SetAsLastSibling();
        var parent=(RectTransform)root.parent;float scale=Mathf.Min(parent.rect.width/1672f,parent.rect.height/941f);
        extraWidth=parent.rect.width/scale-1672;extraHeight=parent.rect.height/scale-941;
        root.anchorMin=root.anchorMax=root.pivot=Vector2.up;root.anchoredPosition=Vector2.zero;root.sizeDelta=new(1672+extraWidth,941+extraHeight);root.localScale=Vector3.one*scale;LayoutAdaptiveFrame();
        HideOld(top);HideOld(bottom);
        if(history==null)history=FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();
        foreach(var p in proxies)
        {
            if(p.button==null||p.source==null)continue;p.button.interactable=p.source.name=="EditSnap"||p.source.interactable;
            if(history!=null&&p.source.name=="EditUndo")p.button.interactable=history.CanUndo;
            if(history!=null&&p.source.name=="EditRedo")p.button.interactable=history.CanRedo;
            if (p.button.transform.IsChildOf(headerControls)) continue;
            bool selected=p.source.name=="EditSnap"?CommandSelected("EditSnap"):p.source.GetComponent<BistroBuilderEditChromeControl>()?.IsSelected==true;
            if(p.source.name=="EditGrid")selected=FindFirstObjectByType<BistroBuilderEditGridOverlay>()?.IsGridVisible==true;
            if (p.toolbar) { UpdateIvoryFooterControl(p, selected); continue; }
            if(p.dark||p.source.name=="EditSnap")selected=false;
            Color normal=Color.clear,light=selected?(Color)new Color32(234,202,162,255):normal,shade=selected?(Color)new Color32(219,180,128,255):normal;
            var feedback=p.button.GetComponent<BistroBuilderEditorialControlFeedback>();bool hover=feedback!=null&&feedback.Hovered&&p.button.IsInteractable();
            bool historyButton=IsHistoryCommand(p.source.name);
            if(historyButton&&p.button.interactable){light=new Color32(249,240,225,255);shade=new Color32(228,211,186,255);}
            if(hover&&!selected){light=p.dark?new Color32(70,54,34,255):new Color32(249,235,212,255);shade=p.dark?A.Dark:new Color32(232,210,179,255);}
            p.surface.SetColors(light,shade,p.dark?20:7,hover?(Color?)new Color32(190,153,102,255):null,.7f);Color ink=p.dark?(Color)new Color32(230,204,162,255):A.Ink;if(!p.button.interactable)ink=new Color32(151,136,117,255);
            if(p.text!=null){p.text.color=ink;p.text.font=A.Strong;}if(p.icon!=null)p.icon.color=ink;if(p.utility!=null)p.utility.color=selected&&(p.source.name=="EditSelect"||p.source.name=="EditGrid")?(Color)new Color32(78,55,30,255):ink;
        }
        if(selection==null)selection=FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>();
        if(registry==null)registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();
        floating.gameObject.SetActive(selection!=null&&selection.SelectionCount>0);
        MirrorPopup();
        foreach(var gallery in FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None))gallery.ApplyEditorialReference(!catalogFolded);
        foreach(var workshop in FindObjectsByType<RestaurantArchitectureCatalogPanel>(FindObjectsSortMode.None))workshop.ApplyEditorialReference(!catalogFolded);
        BistroBuilderEditorV2ItemDetailsView.ApplyEditorialAll(!inspectorFolded);
        UpdatePanelControls();UpdateViewport(true);UpdateFloating(scale);UpdatePlacementNotice();
    }
    private static void HideOld(RectTransform value)
    {if(value==null)return;var g=value.TryGetComponent<CanvasGroup>(out var existingCanvasGroup) ? existingCanvasGroup : value.gameObject.AddComponent<CanvasGroup>();g.alpha=0;g.blocksRaycasts=false;g.interactable=false;}
    public static bool InvokeCommand(string key)
    {if(key=="EditSnap"){var controller=FindFirstObjectByType<RestaurantEditInteractionController>();return controller!=null&&controller.TrySetInspectorGridSnapping(!controller.UsesInspectorGridSnapping);}var view=FindFirstObjectByType<BistroBuilderEditorEditorialView>();if(view==null||!view.sources.TryGetValue(key,out var b))return false;bool historyReady=view.history!=null&&(key=="EditUndo"?view.history.CanUndo:key=="EditRedo"&&view.history.CanRedo);if(!historyReady&&!b.interactable)return false;b.onClick.Invoke();return true;}
    public static bool CommandSelected(string key)
    {if(key=="EditSnap")return FindFirstObjectByType<RestaurantEditInteractionController>()?.UsesInspectorGridSnapping==true;var view=FindFirstObjectByType<BistroBuilderEditorEditorialView>();return view!=null&&view.sources.TryGetValue(key,out var b)&&b.GetComponent<BistroBuilderEditChromeControl>()?.IsSelected==true;}
    private bool Build()
    {
        var host=shell.transform.Find(BistroBuilderUiShell.RootName) as RectTransform;if(host==null)return false;
        top=host.Find(BistroBuilderUiShell.EditModeTopBarName) as RectTransform;bottom=host.Find(BistroBuilderUiShell.EditModeBottomBarName) as RectTransform;
        if(top==null||bottom==null)return false;
        foreach(var b in top.GetComponentsInChildren<Button>(true).Concat(bottom.GetComponentsInChildren<Button>(true)))sources[b.name]=b;
        root=A.Node(host.GetComponentInParent<Canvas>().rootCanvas.transform,"EditorEditorialReference",0,0,1672,941);root.gameObject.AddComponent<BistroBuilderUiThemeScope>();root.gameObject.AddComponent<BistroBuilderEditChromeSurface>();
        Layer(root,212);
        A.PaperPanel(root,"Papel catálogo",98,0,536,829);A.Artwork(root,"PaperFoldTop",178,68,454,32);A.Artwork(root,"PaperFoldBottom",100,756,203,72);
        var foldedBrand=A.Node(root,"Fondo de marca plegado",0,0,BrandEdge,829).gameObject.AddComponent<Image>();
        foldedBrand.color=A.Dark;foldedBrand.gameObject.SetActive(false);
        var rail = A.Artwork(root, "BrandRail", 0, 0, 174, 829, true);
        var backdrop = A.Node(rail.transform, "BrandRailBackdrop", 0, 0, 0, 0);
        backdrop.anchorMin = new Vector2(18f / 174f, 1f - 186f / 829f);
        backdrop.anchorMax = new Vector2(154f / 174f, 1f - 16f / 829f);
        backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        var patch = backdrop.gameObject.AddComponent<BistroBuilderEditorialBrandBackdrop>();
        patch.texture = rail.texture;
        patch.uvRect = Rect.MinMaxRect(14f / 174f, 1f - 340f / 829f, 128f / 174f, 1f - 307f / 829f);
        patch.raycastTarget = false;
        var brand = BistroBuilderBrandLockup.Add(rail.transform, "EditorOfficialBrand", true);
        A.Place(brand, 22, 32, 111, 130);
        localizedMotto = A.Node(rail.transform, "LocalizedMotto", 0, 0, 0, 0);
        localizedMotto.anchorMin = new Vector2(17f / 174f, 1f - 302f / 829f);
        localizedMotto.anchorMax = new Vector2(147f / 174f, 1f - 225f / 829f);
        localizedMotto.offsetMin = localizedMotto.offsetMax = Vector2.zero;
        var mottoBackdrop = localizedMotto.gameObject.AddComponent<BistroBuilderEditorialBrandBackdrop>();
        mottoBackdrop.texture = rail.texture;
        mottoBackdrop.uvRect = patch.uvRect;
        mottoBackdrop.raycastTarget = false;
        var motto = A.Text(localizedMotto, "Motto", "GESTIÓN\nDISEÑO\nCREACIÓN", 15, 5, 107, 69, 10.5f);
        motto.font = A.Body;
        motto.fontStyle = FontStyles.UpperCase;
        motto.color = A.Paper;
        motto.characterSpacing = 22;
        motto.lineSpacing = 95;
        localizedMotto.gameObject.SetActive(BistroBuilderInterfaceLanguage.Selected != 0);
        A.PaperPanel(root,"Papel inspector extendido",1345,67,327,761);
        BuildGraphiteHeader();
        BuildIvoryFooter();
        A.DockShade(root,"CatalogDepth",634,67,5,761,true);
        var floor=selectionClip=A.Node(root,"Encuadre de selección",634,67,711,761);floor.gameObject.AddComponent<RectMask2D>();var contour=A.Node(floor,"Contorno de suelo",0,0,711,761).gameObject;if(!contour.TryGetComponent<CanvasRenderer>(out _))contour.AddComponent<CanvasRenderer>();var footprint=contour.AddComponent<BistroBuilderEditorialSelectionFootprint>();footprint.raycastTarget=false;
        floating=A.Node(root,"Herramientas de selección",896,395,239,48);A.Skin(floating,true,true,24,true);
        floating.GetComponent<BistroBuilderEditorialRelief>()?.Profile(BistroBuilderEditorialRelief.Finish.Capsule);
        string[] actions={"EditMove","EditRotate","EditDuplicate","EditDelete"};S[] icons={S.Move,S.Rotate,S.Duplicate,S.Delete};
        for(int n=0;n<4;n++)ProxyButton(floating,actions[n],"",icons[n],8+n*56,4,52,40,false,true);
        viewportTools=A.Node(root,"Ayudas del viewport",1103,738,180,48);A.Skin(viewportTools,true,true,24,true);
        viewportTools.GetComponent<BistroBuilderEditorialRelief>()?.Profile(BistroBuilderEditorialRelief.Finish.Capsule);
        ProxyButton(viewportTools,"EditViews","",S.Plot,8,4,51,40,false,true);ProxyButton(viewportTools,"EditGrid","",S.Grid,64,4,51,40,false,true);ProxyButton(viewportTools,"EditFullscreen","",S.Camera,120,4,51,40,false,true);
        return true;
    }
    private Button ProxyButton(Transform parent,string key,string label,S? glyph,float x,float y,float w,float h,bool toolbar=false,bool dark=false)
    {
        if(!sources.TryGetValue(key,out var source))return null;
        var r=A.Node(parent,key,x,y,w,h);var surface=A.Skin(r,false,dark,dark?20:7);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=surface;b.onClick.AddListener(()=>InvokeCommand(key));
        surface.GetComponent<BistroBuilderEditorialRelief>().Profile(toolbar?BistroBuilderEditorialRelief.Finish.Toolbar:BistroBuilderEditorialRelief.Finish.Control);
        TMP_Text text = null;
        BistroBuilderEditChromeIcon icon = null;
        Graphic utility = null, chevron = null;
        if (key == "EditViews" || key == "EditFullscreen")
        {
            var graphic = A.Node(r, "UtilityIcon", (w-26)/2, (h-26)/2, 26, 26)
                .gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();
            graphic.Fullscreen = key == "EditFullscreen";
            graphic.raycastTarget = false;
            utility = graphic;
        }
        else if (toolbar)
        {
            var graphic = A.Node(r, "ReferenceCommandIcon", 0, 0, 32, 32)
                .gameObject.AddComponent<BistroBuilderEditorialReferenceIcon>();
            graphic.Configure(key);
            utility = graphic;
        }
        else if(glyph.HasValue)
        {
            bool line=glyph==S.Chair||glyph==S.Move||glyph==S.Rotate||glyph==S.Duplicate||glyph==S.Delete||glyph==S.Grid||glyph==S.Magnet||glyph==S.Undo||glyph==S.Redo;
            if(line){float size=IsHistoryCommand(key)?26:25;var graphic=A.Node(r,"CommandIcon",(w-size)/2,(h-size)/2,size,size).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();graphic.HasCommand=true;graphic.Command=glyph.Value;graphic.raycastTarget=false;utility=graphic;}
            else icon=A.Icon(r,glyph.Value,(w-25)/2,(h-25)/2,25,dark?new Color32(230,204,162,255):A.Ink);
        }
        if(label.Length>0){text=A.Text(r,"Caption",label,3,0,w-6,h,toolbar?17.5f:15);text.alignment=TextAlignmentOptions.Center;}
        if (toolbar)
        {
            if (key == "EditViews")
            {
                chevron = A.Icon(r, S.Down, 0, 0, 13);
                chevron.name = "Chevron";
            }
            text.font = A.Strong;
            FitIvoryFooterContents(utility.rectTransform, text, chevron?.rectTransform);
        }
        var feedback=r.gameObject.AddComponent<BistroBuilderEditorialControlFeedback>();feedback.Configure(utility!=null?utility.rectTransform:icon!=null?icon.rectTransform:null);
        proxies.Add(new Proxy{button=b,source=source,surface=surface,text=text,icon=icon,utility=utility,chevron=chevron,feedback=feedback,toolbar=toolbar,dark=dark});return b;
    }
    private static bool IsHistoryCommand(string key)=>key=="EditUndo"||key=="EditRedo";
    private void UpdateFloating(float scale)
    {
        if(!floating.gameObject.activeSelf||registry==null||selection==null)return;
        if(!registry.TryGetByInstanceId(selection.PrimarySelection.stableId,out var item)||item==null)return;
        var camera=Camera.main;if(camera==null)return;var b=BistroBuilderResizeGeometry.LocalBounds(item);var topPoint=b.center;topPoint.y=b.max.y;var point=camera.WorldToScreenPoint(item.transform.TransformPoint(topPoint));if(point.z<=0)return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,point,null,out var local);
        float left=ViewportLeft;
        float x=Mathf.Clamp(local.x-119,left+16,Mathf.Max(left+16,selectionClip.rect.width+left-255)),y=Mathf.Clamp(-local.y-78,91,650+extraHeight);A.Place(floating,x,y,239,48);
    }
    private void MirrorPopup()
    {
        var menu = top.GetComponentsInChildren<RectTransform>().Concat(bottom.GetComponentsInChildren<RectTransform>())
            .FirstOrDefault(r => r.name == "RenovationMenu" || r.name == "LightingPreviewMenu" || r.name == "ViewMenu");
        var rows = menu == null ? Array.Empty<Button>() : menu.GetComponentsInChildren<Button>();
        if (menu != null && menu.name == "RenovationMenu" && sources.TryGetValue("EditPhoto", out var photo))
            rows = rows.Append(photo).ToArray();
        string key = menu == null ? string.Empty : menu.name + ":" + string.Join(",", rows.Select(b => b.name));
        float popupX = menu?.name == "LightingPreviewMenu" ? HeaderLightingX : 1395 + extraWidth;
        if (key != popupKey)
        {
            popupKey = key;
            popupRows.Clear();
            if (popup != null)
            {
                popup.gameObject.SetActive(false);
                Destroy(popup.gameObject);
                popup = null;
            }
            if (menu != null)
            {
                popup = A.PaperPanel(root, menu.name, popupX, 73, 266, rows.Length * 43 + 20);
                Layer(popup, 215);
                for (int n = 0; n < rows.Length; n++)
                {
                    var source = rows[n];
                    bool photoAction = source.name == "EditPhoto";
                    string label = photoAction ? "Guardar captura HD" :
                        source.transform.Find("Label")?.GetComponent<TMP_Text>()?.text ?? source.name;
                    var button = A.Button(popup, source.name, label, 9, 10 + n * 43, 248, 37, () =>
                    {
                        if (photoAction) menu.gameObject.SetActive(false);
                        source.onClick.Invoke();
                    });
                    popupRows.Add((button, source));
                }
            }
        }
        if (popup == null) return;
        A.Place(popup, popupX, 73, 266, popup.rect.height);
        foreach (var row in popupRows)
            row.button.interactable = row.source.name == "EditDiscard"
                ? shell.CanDiscardRenovation() : row.source.interactable;
    }
    public static void Layer(RectTransform r,int order)
    {var layer=r.TryGetComponent<Canvas>(out var existingCanvas) ? existingCanvas : r.gameObject.AddComponent<Canvas>();layer.overrideSorting=true;layer.sortingOrder=order;if(r.GetComponent<GraphicRaycaster>()==null)r.gameObject.AddComponent<GraphicRaycaster>();}
    private void UpdateViewport(bool visible)
    {
        if(worldCamera==null){worldCamera=Camera.main;if(worldCamera==null)return;originalViewport=worldCamera.rect;originalClearFlags=worldCamera.clearFlags;originalBackgroundColor=worldCamera.backgroundColor;viewportChanged=false;}
        if(!visible){if(clearCamera!=null)clearCamera.enabled=false;if(viewportChanged){worldCamera.rect=originalViewport;worldCamera.clearFlags=originalClearFlags;worldCamera.backgroundColor=originalBackgroundColor;}viewportChanged=false;return;}
        float left=ViewportLeft;
        var canvas=root.GetComponentInParent<Canvas>().rootCanvas;var uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        Vector2 min=RectTransformUtility.WorldToScreenPoint(uiCamera,root.TransformPoint(new Vector3(left,-828-extraHeight))),max=RectTransformUtility.WorldToScreenPoint(uiCamera,root.TransformPoint(new Vector3(1672+extraWidth,-67)));
        if(VisibleInspector&&BistroBuilderEditorV2ItemDetailsView.TryGetEditorialScreenLeft(out float edge))max.x=edge;else max.x=Screen.width;
        var target=Rect.MinMaxRect(min.x/Screen.width,min.y/Screen.height,max.x/Screen.width,max.y/Screen.height);
        if (clearCamera == null)
        {
            clearCamera = new GameObject("Editor full-frame clear").AddComponent<Camera>();
            clearCamera.transform.SetParent(transform, false);
            clearCamera.cullingMask = 0;
            clearCamera.clearFlags = CameraClearFlags.SolidColor;
            clearCamera.allowHDR = false;
            clearCamera.allowMSAA = false;
            var backdrop = clearCamera.GetUniversalAdditionalCameraData();
            backdrop.requiresDepthOption = CameraOverrideOption.Off;
            backdrop.requiresColorOption = CameraOverrideOption.Off;
            backdrop.renderShadows = false;
            if (UniversalRenderPipeline.asset is { } pipeline && pipeline.rendererDataList.Length > BackdropRendererIndex)
                backdrop.SetRenderer(BackdropRendererIndex);
        }
        worldCamera.backgroundColor=new Color32(91,85,78,255);clearCamera.depth=worldCamera.depth-100;clearCamera.backgroundColor=worldCamera.backgroundColor;clearCamera.targetDisplay=worldCamera.targetDisplay;clearCamera.enabled=true;worldCamera.clearFlags=CameraClearFlags.SolidColor;
        if(worldCamera.rect!=target)worldCamera.rect=target;viewportChanged=true;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,max,uiCamera,out var right);
        if(viewportTools!=null)A.Place(viewportTools,right.x-242,738+extraHeight,180,48);
        if(selectionClip!=null){A.Place(selectionClip,left,67,right.x-left,761+extraHeight);A.Place(selectionClip.GetChild(0) as RectTransform,0,0,right.x-left,761+extraHeight);}
    }
    private void LayoutAdaptiveFrame()
    {
        LayoutGraphiteHeader();
        LayoutIvoryFooter();
        A.Place(root.Find("Papel catálogo") as RectTransform,98,0,536,829+extraHeight);A.Place(root.Find("Papel inspector extendido") as RectTransform,1345+extraWidth,67,327,761+extraHeight);
        A.Place(root.Find("BrandRail") as RectTransform,0,0,174,829+extraHeight);
        localizedMotto.gameObject.SetActive(BistroBuilderInterfaceLanguage.Selected != 0);
        var foldedBrand=root.Find("Fondo de marca plegado") as RectTransform;
        A.Place(foldedBrand,0,0,BrandEdge,829+extraHeight);foldedBrand.gameObject.SetActive(catalogFolded);
        root.Find("Papel catálogo").gameObject.SetActive(!catalogFolded);
        root.Find("PaperFoldTop").gameObject.SetActive(!catalogFolded);
        root.Find("PaperFoldBottom").gameObject.SetActive(!catalogFolded);
        A.Place(root.Find("PaperFoldBottom") as RectTransform,100,756+extraHeight,203,72);
        A.Place(root.Find("CatalogDepth") as RectTransform,ViewportLeft,67,5,761+extraHeight);
        root.Find("Papel inspector extendido").gameObject.SetActive(VisibleInspector);
    }
    private void OnDestroy(){if(worldCamera!=null&&viewportChanged){worldCamera.rect=originalViewport;worldCamera.clearFlags=originalClearFlags;worldCamera.backgroundColor=originalBackgroundColor;}}
}
