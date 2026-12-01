using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using A=BistroBuilderEditorEditorialArt;
using S=BistroBuilderEditChromeSymbol;

/// <summary>Reference composition over existing editor commands; no alternate editor state.</summary>
[DefaultExecutionOrder(30000)]
public sealed partial class BistroBuilderEditorEditorialView:MonoBehaviour
{
    public static bool Enabled=>true;
    private sealed class Proxy{public Button button,source;public BistroBuilderPersonalSurface surface;public TMP_Text text;public BistroBuilderEditChromeIcon icon;public Graphic utility;public bool toolbar,dark;public float x,y;}
    private readonly List<(RectTransform rect,Vector2 position)> rules=new();private float extraWidth,extraHeight;
    private readonly List<Proxy> proxies=new();private readonly Dictionary<string,Button> sources=new();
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
            bool selected=p.source.name=="EditSnap"?CommandSelected("EditSnap"):p.source.GetComponent<BistroBuilderEditChromeControl>()?.IsSelected==true;
            if(p.source.name=="EditGrid")selected=FindFirstObjectByType<BistroBuilderEditGridOverlay>()?.IsGridVisible==true;
            if(p.dark||p.source.name=="EditSnap")selected=false;
            Color normal=Color.clear,light=selected?(Color)new Color32(234,202,162,255):normal,shade=selected?(Color)new Color32(219,180,128,255):normal;
            var feedback=p.button.GetComponent<BistroBuilderEditorialControlFeedback>();bool hover=feedback!=null&&feedback.Hovered&&p.button.IsInteractable();
            bool historyButton=IsHistoryCommand(p.source.name);
            if(historyButton&&p.button.interactable){light=new Color32(249,240,225,255);shade=new Color32(228,211,186,255);}
            if(hover&&!selected){light=p.dark?new Color32(70,54,34,255):new Color32(249,235,212,255);shade=p.dark?A.Dark:new Color32(232,210,179,255);}
            p.surface.SetColors(light,shade,p.dark?20:7,hover?(Color?)new Color32(190,153,102,255):null,.7f);Color ink=p.dark?(Color)new Color32(230,204,162,255):A.Ink;if(!p.button.interactable)ink=new Color32(151,136,117,255);
            if(p.toolbar)p.surface.GetComponent<BistroBuilderEditorialRelief>()?.Configure(7,selected||hover);
            if(p.text!=null){p.text.color=ink;p.text.font=A.Strong;}if(p.icon!=null)p.icon.color=ink;if(p.utility!=null)p.utility.color=selected&&(p.source.name=="EditSelect"||p.source.name=="EditGrid")?(Color)new Color32(78,55,30,255):ink;
        }
        if(selection==null)selection=FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>();
        if(registry==null)registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();
        floating.gameObject.SetActive(selection!=null&&selection.SelectionCount>0);
        MirrorPopup();
        foreach(var gallery in FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None))gallery.ApplyEditorialReference(!catalogFolded);
        foreach(var workshop in FindObjectsByType<RestaurantArchitectureCatalogPanel>(FindObjectsSortMode.None))workshop.ApplyEditorialReference(!catalogFolded);
        BistroBuilderEditorV2ItemDetailsView.ApplyEditorialAll(!inspectorFolded);
        UpdatePanelControls();UpdateViewport(true);UpdateFloating(scale);
    }
    private static void HideOld(RectTransform value)
    {if(value==null)return;var g=value.GetComponent<CanvasGroup>()??value.gameObject.AddComponent<CanvasGroup>();g.alpha=0;g.blocksRaycasts=false;g.interactable=false;}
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
        A.Artwork(root,"BrandRail",0,0,174,829,true);
        A.PaperPanel(root,"Papel inspector extendido",1345,67,327,761);
        A.PaperPanel(root,"Cabecera",174,0,1498,67);var heading=A.Text(root,"Modo Edición","MODO EDICIÓN",800,12,330,42,18,true);heading.characterSpacing=40;heading.alignment=TextAlignmentOptions.Center;
        A.Line(root,746,34,69);A.Line(root,1105,34,70);
        var historyRail=A.Node(root,"EditorialHistoryRail",1271,12,112,43);
        var historySkin=A.Skin(historyRail,false,false,11,true);
        historySkin.SetColors(new Color32(237,222,200,255),new Color32(247,236,220,255),11,null,0);
        historySkin.raycastTarget=false;
        A.Line(historyRail,55,11,1,21);
        ProxyButton(root,"EditUndo","",S.Undo,1276,17,48,33);
        ProxyButton(root,"EditRedo","",S.Redo,1330,17,48,33);
        A.Line(root,1394,22,1,23);
        ProxyButton(root,"EditOptions","Acciones",null,1402,13,80,42);
        BuildPanelControls();
        ProxyButton(root,"EditDay","Iluminación",null,558,14,139,39);
        foreach(float x in new[]{815f,1102f}){var slash=A.Node(root,"HeaderTerminal",x,28,1,10);slash.localEulerAngles=new Vector3(0,0,-24);var image=slash.gameObject.AddComponent<Image>();image.color=new Color32(123,102,73,175);image.raycastTarget=false;}
        A.PaperPanel(root,"Barra de herramientas",0,828,1672,113);A.Artwork(root,"ToolsBrand",0,812,256,129,true);
        A.Artwork(root,"PaperFoldFooter",256,828,1416,19);
        string[] keys={"EditSelect","EditBuild","EditWalls","EditSurfaces","EditMove","EditRotate","EditDuplicate","EditDelete","EditGrid","EditSnap","EditViews"};
        string[] labels={"Seleccionar","Colocar","Construir","Superficies","Mover","Girar","Duplicar","Eliminar","Cuadrícula","Snapping","Vistas"};
        S[] symbols={S.Cursor,S.Chair,S.Hammer,S.Layers,S.Move,S.Rotate,S.Duplicate,S.Delete,S.Grid,S.Magnet,S.Plot};
        float[] xs={275,414,525,635,788,895,995,1096,1259,1386,1518},ws={128,91,95,104,91,86,93,95,113,103,137};
        for(int n=0;n<keys.Length;n++)ProxyButton(root,keys[n],labels[n],symbols[n],xs[n],847,ws[n],72,true);
        A.Line(root,768,860,1,53);A.Line(root,1220,860,1,53);
        A.DockShade(root,"HeaderDepth",634,67,1038,4);
        A.DockShade(root,"CatalogDepth",634,67,5,761,true);
        A.DockShade(root,"FooterDepth",256,823,1416,5,false,true);
        var joint=A.Node(root,"EditorialDockJoint",256,820,1416,13);joint.gameObject.AddComponent<BistroBuilderEditorialDockJoint>().raycastTarget=false;Layer(joint,215);
        var floor=selectionClip=A.Node(root,"Encuadre de selección",634,67,711,761);floor.gameObject.AddComponent<RectMask2D>();var footprint=A.Node(floor,"Contorno de suelo",0,0,711,761).gameObject.AddComponent<BistroBuilderEditorialSelectionFootprint>();footprint.raycastTarget=false;
        floating=A.Node(root,"Herramientas de selección",896,395,239,48);A.Skin(floating,true,true,24,true);
        floating.GetComponent<BistroBuilderEditorialRelief>()?.Profile(BistroBuilderEditorialRelief.Finish.Capsule);
        string[] actions={"EditMove","EditRotate","EditDuplicate","EditDelete"};S[] icons={S.Move,S.Rotate,S.Duplicate,S.Delete};
        for(int n=0;n<4;n++)ProxyButton(floating,actions[n],"",icons[n],8+n*56,4,52,40,false,true);
        viewportTools=A.Node(root,"Ayudas del viewport",1103,738,180,48);A.Skin(viewportTools,true,true,24,true);
        viewportTools.GetComponent<BistroBuilderEditorialRelief>()?.Profile(BistroBuilderEditorialRelief.Finish.Capsule);
        ProxyButton(viewportTools,"EditViews","",S.Plot,8,4,51,40,false,true);ProxyButton(viewportTools,"EditGrid","",S.Grid,64,4,51,40,false,true);ProxyButton(viewportTools,"EditFullscreen","",S.Camera,120,4,51,40,false,true);
        foreach(Transform child in root)if(child.name=="Rule"||child.name=="HeaderTerminal")rules.Add(((RectTransform)child,((RectTransform)child).anchoredPosition));
        return true;
    }
    private Button ProxyButton(Transform parent,string key,string label,S? glyph,float x,float y,float w,float h,bool toolbar=false,bool dark=false)
    {
        if(!sources.TryGetValue(key,out var source))return null;
        var r=A.Node(parent,key,x,y,w,h);var surface=A.Skin(r,false,dark,dark?20:7);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=surface;b.onClick.AddListener(()=>InvokeCommand(key));
        surface.GetComponent<BistroBuilderEditorialRelief>().Profile(toolbar?BistroBuilderEditorialRelief.Finish.Toolbar:BistroBuilderEditorialRelief.Finish.Control);
        TMP_Text text=null;BistroBuilderEditChromeIcon icon=null;Graphic utility=null;
        if(key=="EditViews"||key=="EditFullscreen")
        {var graphic=A.Node(r,"UtilityIcon",toolbar?10:(w-26)/2,toolbar?22:(h-26)/2,toolbar?34:26,toolbar?30:26).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();graphic.Fullscreen=key=="EditFullscreen";graphic.raycastTarget=false;utility=graphic;}
        else if(glyph.HasValue)
        {
            bool line=glyph==S.Chair||glyph==S.Move||glyph==S.Rotate||glyph==S.Duplicate||glyph==S.Delete||glyph==S.Grid||glyph==S.Magnet||glyph==S.Undo||glyph==S.Redo;
            if(toolbar){var graphic=A.Node(r,"ReferenceCommandIcon",key=="EditViews"?16:(w-40)/2,key=="EditViews"?12:2,40,40).gameObject.AddComponent<BistroBuilderEditorialReferenceIcon>();graphic.Configure(key);utility=graphic;}
            else if(line){float size=IsHistoryCommand(key)?26:25;var graphic=A.Node(r,"CommandIcon",(w-size)/2,(h-size)/2,size,size).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();graphic.HasCommand=true;graphic.Command=glyph.Value;graphic.raycastTarget=false;utility=graphic;}
            else icon=A.Icon(r,glyph.Value,toolbar?(w-32)/2:(w-25)/2,toolbar?5:(h-25)/2,toolbar?32:25,dark?new Color32(230,204,162,255):A.Ink);
        }
        if(label.Length>0){text=A.Text(r,"Caption",label,3,toolbar?46:0,w-6,toolbar?23:h,15);text.alignment=TextAlignmentOptions.Center;}
        if(key=="EditViews"&&toolbar&&text!=null){A.Place(text.rectTransform,45,0,w-55,h);text.alignment=TextAlignmentOptions.MidlineLeft;A.Text(r,"Chevron","⌄",w-18,0,17,h,15);}
        var feedback=r.gameObject.AddComponent<BistroBuilderEditorialControlFeedback>();feedback.Configure(utility!=null?utility.rectTransform:icon!=null?icon.rectTransform:null);
        proxies.Add(new Proxy{button=b,source=source,surface=surface,text=text,icon=icon,utility=utility,toolbar=toolbar,dark=dark,x=x,y=y});return b;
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
        var menu=top.GetComponentsInChildren<RectTransform>(true).Concat(bottom.GetComponentsInChildren<RectTransform>(true)).FirstOrDefault(r=>r.gameObject.activeSelf&&(r.name=="RenovationMenu"||r.name=="LightingPreviewMenu"||r.name=="ViewMenu"));
        string key=menu==null?"":menu.name+":"+string.Join(",",menu.GetComponentsInChildren<Button>().Select(b=>b.name));
        float popupX=menu?.name=="LightingPreviewMenu"?558:1395+extraWidth;
        if(key==popupKey){if(popup!=null)A.Place(popup,popupX,73,266,popup.rect.height);return;}
        popupKey=key;if(popup!=null){popup.gameObject.SetActive(false);Destroy(popup.gameObject);popup=null;}if(menu==null)return;
        var rows=menu.GetComponentsInChildren<Button>().Where(b=>b.gameObject.activeInHierarchy).ToArray();popup=A.PaperPanel(root,menu.name,popupX,73,266,rows.Length*43+20);
        Layer(popup,215);
        for(int n=0;n<rows.Length;n++){var source=rows[n];var label=source.transform.Find("Label")?.GetComponent<TMP_Text>()?.text??source.name;var b=A.Button(popup,source.name,label,9,10+n*43,248,37,()=>source.onClick.Invoke());b.interactable=source.interactable;}
    }
    public static void Layer(RectTransform r,int order)
    {var layer=r.GetComponent<Canvas>()??r.gameObject.AddComponent<Canvas>();layer.overrideSorting=true;layer.sortingOrder=order;if(r.GetComponent<GraphicRaycaster>()==null)r.gameObject.AddComponent<GraphicRaycaster>();}
    private void UpdateViewport(bool visible)
    {
        if(worldCamera==null){worldCamera=Camera.main;if(worldCamera==null)return;originalViewport=worldCamera.rect;originalClearFlags=worldCamera.clearFlags;originalBackgroundColor=worldCamera.backgroundColor;viewportChanged=false;}
        if(!visible){if(clearCamera!=null)clearCamera.enabled=false;if(viewportChanged){worldCamera.rect=originalViewport;worldCamera.clearFlags=originalClearFlags;worldCamera.backgroundColor=originalBackgroundColor;}viewportChanged=false;return;}
        float left=ViewportLeft;
        var canvas=root.GetComponentInParent<Canvas>().rootCanvas;var uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        Vector2 min=RectTransformUtility.WorldToScreenPoint(uiCamera,root.TransformPoint(new Vector3(left,-828-extraHeight))),max=RectTransformUtility.WorldToScreenPoint(uiCamera,root.TransformPoint(new Vector3(1672+extraWidth,-67)));
        if(VisibleInspector&&BistroBuilderEditorV2ItemDetailsView.TryGetEditorialScreenLeft(out float edge))max.x=edge;else max.x=Screen.width;
        var target=Rect.MinMaxRect(min.x/Screen.width,min.y/Screen.height,max.x/Screen.width,max.y/Screen.height);
        if(clearCamera==null){clearCamera=new GameObject("Editor full-frame clear").AddComponent<Camera>();clearCamera.transform.SetParent(transform,false);clearCamera.cullingMask=0;clearCamera.clearFlags=CameraClearFlags.SolidColor;clearCamera.rect=new Rect(0,0,1,1);clearCamera.allowHDR=false;clearCamera.allowMSAA=false;}
        worldCamera.backgroundColor=new Color32(91,85,78,255);clearCamera.depth=worldCamera.depth-100;clearCamera.backgroundColor=worldCamera.backgroundColor;clearCamera.targetDisplay=worldCamera.targetDisplay;clearCamera.enabled=true;worldCamera.clearFlags=CameraClearFlags.SolidColor;
        if(worldCamera.rect!=target)worldCamera.rect=target;viewportChanged=true;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,max,uiCamera,out var right);
        if(viewportTools!=null)A.Place(viewportTools,right.x-242,738+extraHeight,180,48);
        if(selectionClip!=null){A.Place(selectionClip,left,67,right.x-left,761+extraHeight);A.Place(selectionClip.GetChild(0) as RectTransform,0,0,right.x-left,761+extraHeight);}
    }
    private void LayoutAdaptiveFrame()
    {
        A.Place(root.Find("Cabecera") as RectTransform,174,0,1498+extraWidth,67);A.Place(root.Find("Barra de herramientas") as RectTransform,0,828+extraHeight,1672+extraWidth,113);
        A.Place(root.Find("Papel catálogo") as RectTransform,98,0,536,829+extraHeight);A.Place(root.Find("Papel inspector extendido") as RectTransform,1345+extraWidth,67,327,761+extraHeight);
        A.Place(root.Find("BrandRail") as RectTransform,0,0,174,829+extraHeight);A.Place(root.Find("ToolsBrand") as RectTransform,0,812+extraHeight,256,129);
        var foldedBrand=root.Find("Fondo de marca plegado") as RectTransform;
        A.Place(foldedBrand,0,0,BrandEdge,829+extraHeight);foldedBrand.gameObject.SetActive(catalogFolded);
        root.Find("Papel catálogo").gameObject.SetActive(!catalogFolded);
        root.Find("PaperFoldTop").gameObject.SetActive(!catalogFolded);
        root.Find("PaperFoldBottom").gameObject.SetActive(!catalogFolded);
        A.Place(root.Find("PaperFoldBottom") as RectTransform,100,756+extraHeight,203,72);A.Place(root.Find("PaperFoldFooter") as RectTransform,256,828+extraHeight,1416+extraWidth,19);
        A.Place(root.Find("HeaderDepth") as RectTransform,ViewportLeft,67,1672+extraWidth-ViewportLeft,4);A.Place(root.Find("CatalogDepth") as RectTransform,ViewportLeft,67,5,761+extraHeight);A.Place(root.Find("FooterDepth") as RectTransform,256,823+extraHeight,1416+extraWidth,5);
        A.Place(root.Find("EditorialDockJoint") as RectTransform,256,820+extraHeight,1416+extraWidth,13);
        A.Place(root.Find("Modo Edición") as RectTransform,800+extraWidth*.5f,12,330,42);
        A.Place(root.Find("EditorialHistoryRail") as RectTransform,1271+extraWidth,12,112,43);
        foreach(var p in proxies)if(p.button.transform.parent==root){var r=(RectTransform)p.button.transform;float shift=p.source.name=="EditDay"?0:p.toolbar?(p.x>=1259?extraWidth:p.x>=788?extraWidth*.5f:0):extraWidth;A.Place(r,p.x+shift,p.y+(p.toolbar?extraHeight:0),r.rect.width,r.rect.height);}
        foreach(var rule in rules){var point=rule.position;if(point.x==1394)point.x+=extraWidth;else if(point.y==-860){point.x+=point.x<1000?extraWidth*.25f:extraWidth*.75f;point.y-=extraHeight;}else if(point.y==-34||point.y==-28)point.x+=extraWidth*.5f;rule.rect.anchoredPosition=point;}
        root.Find("Papel inspector extendido").gameObject.SetActive(VisibleInspector);
    }
    private void OnDestroy(){if(worldCamera!=null&&viewportChanged){worldCamera.rect=originalViewport;worldCamera.clearFlags=originalClearFlags;worldCamera.backgroundColor=originalBackgroundColor;}}
}
