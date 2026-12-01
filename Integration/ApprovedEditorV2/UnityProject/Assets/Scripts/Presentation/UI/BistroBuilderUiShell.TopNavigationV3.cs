using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Presentation replacement for the approved complete project. The shell's
// original navigation, opening flow and Editor V2 chrome remain its owners.
public sealed partial class BistroBuilderUiShell
{
    private readonly Dictionary<string,BistroBuilderApprovedTopBarHotspot> approvedTopBarHotspots = new();
    private BistroBuilderApprovedTopBarHotspot approvedOptionsHotspot;
    private BistroBuilderTopBarArtCatalog approvedArt;
    private Vector2 approvedLayoutSize;
    private float approvedLayoutScale;
    private readonly List<RectTransform> approvedCells = new();
    private readonly List<RectTransform> approvedIconHolders = new();
    private readonly List<TMP_Text> approvedLabels = new();
    private BistroBuilderTopBarArtwork approvedLogo;
    private readonly List<TMP_Text> v21Labels = new();
    private readonly List<BistroBuilderV21NavigationVisual> v21Visuals = new();
    private readonly Dictionary<string,Sprite> v21Sprites = new();
    private Image v21Logo;
    private int v21ScreenWidth;
    private float v21TextScale;

    private Sprite V21Sprite(string name)
    {
        if(!v21Sprites.TryGetValue(name,out var sprite))
            v21Sprites[name]=sprite=Resources.Load<Sprite>("BistroBuilder/UI/TopbarV21/"+name);
        if(sprite==null)throw new InvalidOperationException("Missing approved V21 artwork: "+name);
        return sprite;
    }
    private void EnsureApprovedTopBarV3Content()
    {
        if(topNavigation==null)return;
        var owner=topNavigation.GetComponent<BistroBuilderTopBarSurface>()??topNavigation.gameObject.AddComponent<BistroBuilderTopBarSurface>();
        owner.enabled=false; // Retain the existing theme ownership marker.
        var image=topNavigation.GetComponent<Image>();image.sprite=null;image.color=Color.clear;image.raycastTarget=false;
        BistroBuilderHudSurface.Attach(topNavigation,false);
        var fitter=topNavigation.GetComponent<AspectRatioFitter>();if(fitter!=null)fitter.enabled=false;
        foreach(string name in new[]{"ApprovedTopBarV3Background","ApprovedFrame","NavigationContent","Wordmark","BrandDivider","IdentityDivider","RestaurantIdentity","ClockDivider","Calendar","Clock"})
        {var previous=topNavigation.Find(name);if(previous!=null)previous.gameObject.SetActive(false);}
        var headerCanvas=topNavigation.GetComponent<Canvas>()??topNavigation.gameObject.AddComponent<Canvas>();
        headerCanvas.overrideSorting=true;headerCanvas.sortingOrder=60;
        if(topNavigation.GetComponent<GraphicRaycaster>()==null)topNavigation.gameObject.AddComponent<GraphicRaycaster>();
        navContent=topNavigation;
        var driver=topNavigation.GetComponent<BistroBuilderV21NativeLayout>()??topNavigation.gameObject.AddComponent<BistroBuilderV21NativeLayout>();
        driver.Refresh=()=>{LayoutApprovedTopBar();};
        driver.Rebuild=()=>{LayoutApprovedTopBar(true);};
    }
    private void EnsureApprovedTopBarV3Buttons()
    {
        EnsureApprovedTopBarV3Content();
        if(approvedCells.Count>0){LayoutApprovedTopBar(true);return;}
        proxyButtons.Clear();topPresenters.Clear();
        identityButton=CreateApprovedButton("ApprovedIdentity");identityButton.enabled=false;identityButton.interactable=false;
        v21Logo=HeaderImage(identityButton.transform,"OriginalLogo");v21Logo.sprite=V21Sprite("Logo");v21Logo.preserveAspect=true;v21Logo.raycastTarget=false;
        Stretch(v21Logo.rectTransform);
        restaurantHeading=EnsureApprovedHiddenText(identityButton.transform,"RestaurantNameState","Mi restaurante");
        serviceHeading=EnsureApprovedHiddenText(identityButton.transform,"ServiceState","");
        for(int i=0;i<10;i++)
        {
            string title=i<Navigation.Length?Navigation[i].Label:"Opciones";
            string key=Sanitize(title);
            var button=CreateApprovedButton("BBNav_"+key);approvedCells.Add((RectTransform)button.transform);
            button.image.sprite=null;button.image.color=Color.clear;
            // Layout owns the slot; press feedback only moves the nested glyph.
            // Disabling the header must never restore a pre-layout icon position.
            var slot=(RectTransform)NewUi("V21IconSlot",button.transform).transform;
            var icon=HeaderImage(slot,"NavIcon");icon.sprite=V21Sprite("Native/"+key+(Screen.width<=1450?"_33":"_38"));icon.preserveAspect=true;icon.raycastTarget=false;icon.color=BistroBuilderHudAppearance.Ivory;
            Stretch(icon.rectTransform);icon.rectTransform.pivot=new(.5f,.5f);
            approvedIconHolders.Add(slot);
            var label=NewUi("V21Label",button.transform).AddComponent<TextMeshProUGUI>();
            label.font=BistroBuilderTypography.Emphasis;label.text=title;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
            label.textWrappingMode=TextWrappingModes.NoWrap;label.enableAutoSizing=true;v21Labels.Add(label);
            var line=HeaderImage(button.transform,"V21SelectionUnderline");line.color=BistroBuilderHudAppearance.Brass;line.raycastTarget=false;
            var divider=HeaderImage(button.transform,"V21Separator");divider.color=new Color(.70f,.61f,.43f,.22f);divider.raycastTarget=false;
            var visual=button.gameObject.AddComponent<BistroBuilderV21NavigationVisual>();visual.Configure(button,label,line,divider,i>0);v21Visuals.Add(visual);
            button.gameObject.AddComponent<BistroBuilderV30ButtonMotion>();
            if(i<Navigation.Length)proxyButtons[title]=button;
            else{optionsButton=button;button.onClick.AddListener(()=>{
                if(topPopup!=null)topPopup.gameObject.SetActive(false);
                (GetComponent<BistroBuilderOptionsScreen>()??gameObject.AddComponent<BistroBuilderOptionsScreen>()).Toggle();RefreshIconNavigation();});}
        }
        for(int i=0;i<10;i++)approvedCells[i].GetComponent<Button>().navigation=new UnityEngine.UI.Navigation{
            mode=UnityEngine.UI.Navigation.Mode.Explicit,selectOnLeft=approvedCells[(i+9)%10].GetComponent<Button>(),selectOnRight=approvedCells[(i+1)%10].GetComponent<Button>()};
        calendarHeading=EnsureApprovedHiddenText(topNavigation,"ApprovedCalendarState","");
        timeHeading=EnsureApprovedHiddenText(topNavigation,"ApprovedClockState","");
        SuppressLegacyTopBarArtifacts();EnsureTopPopup();
        if(GetComponent<BistroBuilderOptionsScreen>()==null)gameObject.AddComponent<BistroBuilderOptionsScreen>();
        LayoutApprovedTopBar(true);RefreshIconNavigation();
    }
    private Button CreateApprovedButton(string name)
    {
        var go=NewUi(name,topNavigation);var image=go.AddComponent<Image>();image.color=Color.clear;
        var button=go.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;return button;
    }
    private void LayoutApprovedTopBar(bool force=false)
    {
        if(topNavigation==null||approvedCells.Count!=10||shellRoot==null)return;
        Vector2 viewport=shellRoot.rect.size;float scale=canvas!=null?Mathf.Max(.01f,canvas.scaleFactor):1;
        float textScale=BistroBuilderHudAppearance.TextScale;
        if(!force&&viewport==approvedLayoutSize&&Mathf.Abs(scale-approvedLayoutScale)<.001f&&v21ScreenWidth==Screen.width&&Mathf.Approximately(textScale,v21TextScale))return;
        approvedLayoutSize=viewport;approvedLayoutScale=scale;v21ScreenWidth=Screen.width;v21TextScale=textScale;
        float unit=viewport.x/Mathf.Max(1,Screen.width),h=BistroBuilderHudAppearance.HeaderHeight*unit;
        topNavigation.anchorMin=new(0,1);topNavigation.anchorMax=new(1,1);topNavigation.pivot=new(.5f,1);
        topNavigation.anchoredPosition=Vector2.zero;topNavigation.sizeDelta=new(0,h);
        float brand=(Screen.width<=1280?184:Screen.width<=1450?195:Mathf.Clamp(Screen.width*.14f,188,250))*unit;
        PlaceHeader((RectTransform)identityButton.transform,8*unit,5*unit,brand-12*unit,h-10*unit);
        v21Logo.rectTransform.pivot=new(.5f,.5f);
        float start=brand+(Screen.width<=1450?8:12)*unit,cell=(viewport.x-start-9*unit)/10,bh=h-8*unit;
        for(int i=0;i<10;i++)
        {
            PlaceHeader(approvedCells[i],start+i*cell,4*unit,cell,bh);
            float stage=(Screen.width<=1450?37:42)*unit,gap=(Screen.width<=1450?4:5)*unit;
            float font=(Screen.width<=1450?13:14)*textScale*unit;
            float labelHeight=font*1.35f;
            float y=(bh-stage-gap-labelHeight)*.5f,icon=(Screen.width<=1450?37:42)*unit;
            string key=Sanitize(i<Navigation.Length?Navigation[i].Label:"Opciones");
            approvedIconHolders[i].GetComponentInChildren<Image>().sprite=V21Sprite("Native/"+key+(Screen.width<=1450?"_33":"_38"));
            float ix=Mathf.Round((start+i*cell+(cell-icon)*.5f)/unit)*unit-start-i*cell;
            float iy=Mathf.Round((4*unit+y+(stage-icon)*.5f)/unit)*unit-4*unit;
            PlaceHeader(approvedIconHolders[i],ix,iy,icon,icon);
            v21Labels[i].fontSizeMin=(Screen.width<=1450?12:13)*unit;
            v21Labels[i].fontSizeMax=font;v21Labels[i].fontSize=font;
            PlaceHeader(v21Labels[i].rectTransform,4*unit,y+stage+gap,cell-8*unit,labelHeight);
            PlaceHeader((RectTransform)approvedCells[i].Find("V21SelectionUnderline"),cell*.25f,bh-2*unit,cell*.5f,2*unit);
            PlaceHeader((RectTransform)approvedCells[i].Find("V21Separator"),0,bh*.18f,unit,bh*.64f);
        }
    }
    private static TMP_Text EnsureApprovedHiddenText(Transform parent,string name,string initial)
    {var text=NewUi(name,parent).AddComponent<TextMeshProUGUI>();text.text=initial;text.raycastTarget=false;text.gameObject.SetActive(false);return text;}
    private void RefreshApprovedTopBarV3State()
    {
        LayoutApprovedTopBar();
        bool options=GetComponent<BistroBuilderOptionsScreen>()?.IsOpen==true;
        for(int i=0;i<v21Visuals.Count;i++)v21Visuals[i].Refresh(i==9?options:!options&&Navigation[i].Label==selectedNavigation);
    }
}

public sealed class BistroBuilderV21NativeLayout:MonoBehaviour
{
    public Action Refresh;
    public Action Rebuild;
    private void OnEnable()=>Rebuild?.Invoke();
    private void LateUpdate()=>Refresh?.Invoke();
}

public sealed class BistroBuilderV21NavigationVisual:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
{
    private Button button;private TMP_Text label;private Image underline,separator;
    private bool selected,hover,focus,hasSeparator;
    public void Configure(Button owner,TMP_Text text,Image line,Image divider,bool showDivider)
    {button=owner;label=text;underline=line;separator=divider;hasSeparator=showDivider;}
    public void Refresh(bool value)
    {
        selected=value;if(button==null)return;float alpha=button.IsInteractable()?1:.45f;
        Color brass=BistroBuilderHudAppearance.Brass;brass.a=(selected?.08f:hover?.06f:focus?.05f:0)*alpha;button.image.color=brass;
        Color ivory=BistroBuilderHudAppearance.Ivory;ivory.a=alpha;label.color=ivory;
        underline.gameObject.SetActive(selected);separator.gameObject.SetActive(hasSeparator&&!selected);
    }
    public void OnPointerEnter(PointerEventData e){hover=true;Refresh(selected);}
    public void OnPointerExit(PointerEventData e){hover=false;Refresh(selected);}
    public void OnSelect(BaseEventData e){focus=!(Mouse.current?.leftButton.isPressed??false);Refresh(selected);}
    public void OnDeselect(BaseEventData e){focus=false;Refresh(selected);}
}
