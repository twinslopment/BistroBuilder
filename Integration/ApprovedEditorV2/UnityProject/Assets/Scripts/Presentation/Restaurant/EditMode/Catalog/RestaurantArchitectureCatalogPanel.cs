using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BistroBuilder.ConstructionAuthoring;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BistroBuilderWorkshopUI;

/// <summary>The approved D workshop: one native panel for each architecture mode.
/// It only submits commands; Construction, global history, Finance and Save remain authoritative.</summary>
public sealed partial class RestaurantArchitectureCatalogPanel : MonoBehaviour
{
    public sealed class Entry
    {
        public string Id,Name,Description,Tariff,Role;
        public BistroBuilderConstructionRuntimeMode Mode;
        public float Height=2.5f,Thickness=.12f,Length;
        public bool Available=true;
        public string PreviewResource=>"BistroBuilder/UI/Architecture/"+Id;
    }
    public static readonly Entry[] WallEntries={
        new Entry{Id="room",Name="Habitación",Mode=BistroBuilderConstructionRuntimeMode.Room,Tariff="wall.default"},
        new Entry{Id="wall-interior",Name="Pared",Mode=BistroBuilderConstructionRuntimeMode.Wall,Tariff="wall.default"},
        new Entry{Id="wall-module",Name="Módulo",Mode=BistroBuilderConstructionRuntimeMode.WallModule,Tariff="wall.default",Length=1},
        new Entry{Id="door",Name="Puerta",Mode=BistroBuilderConstructionRuntimeMode.Door,Tariff="door"},
        new Entry{Id="window",Name="Ventana",Mode=BistroBuilderConstructionRuntimeMode.Window,Tariff="window"},
        new Entry{Id="divider",Name="Separador",Mode=BistroBuilderConstructionRuntimeMode.Wall,Tariff="wall.default",Height=1.2f,Thickness=.1f}
    };
    // Compatibility for the historical architecture thumbnail author. Runtime content is SurfaceLibrary.
    public static readonly Entry[] SurfaceEntries={
        new Entry{Id="floor-limestone",Name="Caliza cálida",Tariff="finish.floor.default",Role="floor"},
        new Entry{Id="wall-plaster",Name="Enlucido cálido",Tariff="finish.wall.default",Role="wall"}
    };
    static readonly string[] Roles={"floor","wall","ceiling","skirting","exterior"};
    static readonly string[] RoleLabels={"Suelos","Paredes","Techos","Zócalos","Exterior"};
    RestaurantPlaceableCatalogPanel catalog;
    BistroBuilderConstructionAuthoringRuntimeTool tool;
    BistroBuilderUiShell shell;
    RestaurantEditModeService mode;
    BistroBuilderSurfaceLibrary library;
    RectTransform left,content,toolsRow,traceBody,spaceBody,settingsBody,finishBody,destinationBody,detailBody;
    ScrollRect scroll;
    TMP_Text title,stageCaption,statusText,costText,traceHeader,destinationHeader,finishName,finishPrice,detailsText,helper;
    Image stageImage,stateBackground;
    TMP_InputField heightField,thicknessField,lengthField;
    Button apply,discard,selectButton,gridButton,rotateButton,prepareButton;
    readonly List<Button> toolButtons=new List<Button>();
    readonly List<Button> finishButtons=new List<Button>();
    readonly List<BistroBuilderSurfaceLibrary.Finish> visibleFinishes=new List<BistroBuilderSurfaceLibrary.Finish>();
    readonly List<Button> zoneButtons=new List<Button>();
    readonly List<Button> stepButtons=new List<Button>();
    Entry selected;
    BistroBuilderSurfaceLibrary.Finish selectedFinish;
    RestaurantEditCatalogSection section;
    int roleIndex;
    bool closed,surfaceValid,refreshing,surfacePreviewAllowed=true;
    bool traceOpen=true,spaceOpen,settingsOpen,finishOpen=true,destinationOpen,detailsOpen;
    float nextRefresh;
    float nextCostRefresh;
    long quotedRevision=long.MinValue;
    string stageKey,roomKey,previewKey,notice,observedSession,lastSelectedRoom;
    string lastSurfaceRefreshKey;
    long observedRevision=-2;
    public bool IsVisible=>left!=null && left.gameObject.activeInHierarchy;
    public string InspectorTitle=>IsSurfaces?(selectedFinish!=null?selectedFinish.label:""):selected!=null?selected.Name:"Construir";
    public bool IsSurfaces=>section==RestaurantEditCatalogSection.Surfaces;
    public string SelectedSurfaceRole=>Roles[roleIndex];
    public string SelectedFinishId=>selectedFinish!=null?selectedFinish.id:"";
    public RectTransform PanelRoot=>left;

    void Start()
    {
        catalog=GetComponent<RestaurantPlaceableCatalogPanel>();tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        mode=FindFirstObjectByType<RestaurantEditModeService>();shell=FindFirstObjectByType<BistroBuilderUiShell>();library=BistroBuilderSurfaceLibrary.Load();
        catalog.SectionChanged+=OpenSection;Build();
    }
    void OnDestroy()
    {if(catalog!=null)catalog.SectionChanged-=OpenSection;tool?.ClearWorkshopSurfacePreview();if(purposeDialog!=null)Destroy(purposeDialog.gameObject);if(roomContext!=null)Destroy(roomContext.gameObject);if(left!=null)Destroy(left.gameObject);}
    void Build()
    {
        var canvas=GetComponentInParent<Canvas>(true);if(canvas==null)return;
        left=Node("BB_ArchitectureCatalog",canvas.transform);left.gameObject.AddComponent<BistroBuilderEditChromeSurface>();left.gameObject.AddComponent<Image>();BistroBuilderEditorialInspectorGraphic.DecorateInspector(left);
        title=Text("Title",left,"Construir",30,true);At(title.rectTransform,20,12,310,39);
        var brand=Text("Brand",left,"BISTRO BUILDER\nEDITOR V2",8);At(brand.rectTransform,350,17,109,28);brand.characterSpacing=2;brand.alignment=TextAlignmentOptions.Center;
        var close=Button("Close",left,"×",()=>{closed=true;tool.ClearWorkshopSurfacePreview();tool.ClearSurfacePreview();});At((RectTransform)close.transform,473,16,25,27);
        var scrollHost=Node("WorkshopScroll",left);Fill(scrollHost,18,89,18,61);scrollHost.gameObject.AddComponent<Image>().color=Color.clear;
        scroll=scrollHost.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.scrollSensitivity=23;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.inertia=true;scroll.decelerationRate=.1f;
        scrollHost.gameObject.AddComponent<BistroBuilderCustomScrollLayout>();
        var viewport=Node("Viewport",scrollHost);Fill(viewport,0,0,14,0);viewport.gameObject.AddComponent<RectMask2D>();
        content=Column("Content",viewport,7);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;
        scroll.content=content;scroll.viewport=viewport;InstallScrollbar(scrollHost);
        toolsRow=Node("Tools",content);Height(toolsRow,60);
        var preview=Node("Stage",content);Height(preview,192);var stage=preview.gameObject.AddComponent<Image>();stage.color=new Color32(225,216,197,255);stage.raycastTarget=false;
        var art=Node("Preview",preview);Fill(art,1,1,1,1);stageImage=art.gameObject.AddComponent<Image>();stageImage.raycastTarget=false;stageImage.preserveAspect=false;
        var caption=Node("CaptionShade",preview);caption.anchorMin=new Vector2(0,0);caption.anchorMax=new Vector2(1,0);caption.pivot=new Vector2(.5f,0);caption.sizeDelta=new Vector2(0,35);caption.gameObject.AddComponent<Image>().color=new Color(.07f,.095f,.045f,.88f);
        stageCaption=Text("Caption",caption,"Pared continua",17,true);Fill(stageCaption.rectTransform,12,5,10,4);stageCaption.color=new Color32(255,249,229,255);
        BuildConstruction();BuildSurfaces();
        var state=Node("State",content);Height(state,33);stateBackground=state.gameObject.AddComponent<Image>();stateBackground.color=new Color32(224,231,199,255);
        statusText=Text("Status",state,"Lista para trazar",11);Fill(statusText.rectTransform,10,3,8,3);statusText.alignment=TextAlignmentOptions.MidlineLeft;
        var footer=Node("Footer",left);footer.anchorMin=new Vector2(0,0);footer.anchorMax=new Vector2(1,0);footer.pivot=new Vector2(.5f,0);footer.offsetMin=new Vector2(18,15);footer.offsetMax=new Vector2(-18,77);
        var rule=Node("Rule",footer);At(rule,0,0,474,1);rule.gameObject.AddComponent<Image>().color=Line;
        var captionCost=Text("CostLabel",footer,"Coste previsto",10);At(captionCost.rectTransform,2,10,136,15);
        costText=Text("Cost",footer,"0 €",21,true);At(costText.rectTransform,2,26,138,29);
        discard=Button("Discard",footer,"Descartar",Discard);At((RectTransform)discard.transform,146,14,121,42);
        apply=Button("ApplyDraft",footer,"Aplicar cambios",Apply,true);At((RectTransform)apply.transform,275,14,199,42);
        left.gameObject.SetActive(false);
    }
    void InstallScrollbar(RectTransform host)
    {
        var track=Node("BrassScrollbar",host);track.anchorMin=new Vector2(1,0);track.anchorMax=new Vector2(1,1);track.pivot=new Vector2(1,.5f);track.offsetMin=new Vector2(-9,3);track.offsetMax=new Vector2(0,-3);Surface(track);
        var area=Node("SlidingArea",track);Fill(area,2,2,2,2);var handle=Node("Handle",area);Fill(handle);var image=Surface(handle,true);
        var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=handle.Find("VectorRelief").GetComponent<Graphic>();bar.direction=Scrollbar.Direction.BottomToTop;bar.navigation=new Navigation{mode=Navigation.Mode.None};
        scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
    }
    RectTransform Accordion(string name,string label,ref TMP_Text heading,Func<bool> open,Action toggle)
    {
        var group=Column(name,content,0);var button=Button("Toggle",group,"",()=>{toggle();nextRefresh=0;});Height((RectTransform)button.transform,32);
        heading=Text("Heading",button.transform,label,17,true);Fill(heading.rectTransform,12,2,28,2);heading.alignment=TextAlignmentOptions.MidlineLeft;
        var arrow=Node("Arrow",button.transform);arrow.anchorMin=arrow.anchorMax=new Vector2(1,.5f);arrow.pivot=Vector2.one*.5f;arrow.anchoredPosition=new Vector2(-17,0);arrow.sizeDelta=new Vector2(14,14);var chevron=arrow.gameObject.AddComponent<BistroBuilderEditChromeIcon>();chevron.Configure(BistroBuilderEditChromeSymbol.Down,Ink);chevron.raycastTarget=false;
        var body=Column("Body",group,5);body.GetComponent<VerticalLayoutGroup>().padding=new RectOffset(10,10,7,7);body.gameObject.SetActive(open());return body;
    }
    void BuildConstruction()
    {
        traceBody=Accordion("Tracing","Trazado",ref traceHeader,()=>traceOpen,()=>{traceOpen=!traceOpen;traceBody.gameObject.SetActive(traceOpen);});
        heightField=Measure(traceBody,"Height","Altura de la pared","cm",250);
        thicknessField=Measure(traceBody,"Thickness","Grosor de la pared","cm",12);
        lengthField=Measure(traceBody,"Length","Longitud","m",1);
        helper=Text("Help",traceBody,"Marca el inicio y arrastra.",11);Height(helper.rectTransform,22);helper.color=Muted;
        BuildDoorVariants();
        var actions=Node("SelectionActions",traceBody);Height(actions,30);
        selectButton=Button("SelectArchitecture",actions,"Editar en escena",()=>{tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);notice=null;nextRefresh=0;});At((RectTransform)selectButton.transform,0,0,171,28);
        var copy=Button("Copy",actions,"Copiar",()=>{tool.TryCopySelection(out var error);notice=error;nextRefresh=0;});At((RectTransform)copy.transform,178,0,92,28);
        var remove=Button("Remove",actions,"Eliminar",()=>{tool.TryDeleteSelection(out var error);notice=error;nextRefresh=0;});At((RectTransform)remove.transform,277,0,151,28);
        var openings=Node("OpeningActions",traceBody);Height(openings,30);
        var minus=Button("OpeningLeft",openings,"← 10 cm",()=>{tool.TryAdjustOpening(-.1f,false,out var error);notice=error;});At((RectTransform)minus.transform,0,0,120,28);
        var plus=Button("OpeningRight",openings,"10 cm →",()=>{tool.TryAdjustOpening(.1f,false,out var error);notice=error;});At((RectTransform)plus.transform,127,0,120,28);
        var flip=Button("OpeningFlip",openings,"Invertir apertura",()=>{tool.TryAdjustOpening(0,true,out var error);notice=error;});At((RectTransform)flip.transform,254,0,174,28);
        TMP_Text unused=null;
        spaceBody=Accordion("RoomType","Tipo de espacio",ref unused,()=>spaceOpen,()=>{spaceOpen=!spaceOpen;spaceBody.gameObject.SetActive(spaceOpen);});
        string[] labels={"Salón","Cocina","Baño","Barra","Terraza"};string[] ids={"zone.dining","zone.kitchen","zone.bathroom","zone.bar","zone.terrace"};
        var spaces=Node("Zones",spaceBody);Height(spaces,66);
        for(int i=0;i<labels.Length;i++){int index=i;var b=Button("Zone_"+i,spaces,labels[i],()=>{tool.SetRoomZone(ids[index]);selected=WallEntries[0];notice=null;nextRefresh=0;});At((RectTransform)b.transform,(i%3)*144,(i/3)*34,137,29);zoneButtons.Add(b);}
        settingsBody=Accordion("Settings","Ajustes",ref unused,()=>settingsOpen,()=>{settingsOpen=!settingsOpen;settingsBody.gameObject.SetActive(settingsOpen);});
        var grid=Node("Grid",settingsBody);Height(grid,30);var gridLabel=Text("Label",grid,"Ajuste a cuadrícula",12);At(gridLabel.rectTransform,0,0,220,30);
        gridButton=Button("GridEnabled",grid,"Activado",()=>{tool.ConfigureWorkshopGrid(!tool.WorkshopGridEnabled,tool.WorkshopGridSize);nextRefresh=0;});At((RectTransform)gridButton.transform,278,0,150,28);
        var steps=Node("Steps",settingsBody);Height(steps,30);for(int i=0;i<4;i++){float step=new[]{.05f,.1f,.25f,.5f}[i];var b=Button("Step_"+i,steps,(step*100).ToString("0")+" cm",()=>{tool.ConfigureWorkshopGrid(tool.WorkshopGridEnabled,step);nextRefresh=0;});At((RectTransform)b.transform,i*108,0,102,28);stepButtons.Add(b);}
        rotateButton=Button("RotateModule",settingsBody,"Girar 90°",()=>{tool.TryRotateArchitecture(out var error);notice=error;nextRefresh=0;});Height((RectTransform)rotateButton.transform,29);
    }
    TMP_InputField Measure(Transform parent,string name,string label,string unit,float initial)
    {
        var row=Node(name+"Row",parent);Height(row,31);var t=Text("Label",row,label,12);At(t.rectTransform,0,0,245,31);t.alignment=TextAlignmentOptions.MidlineLeft;
        var field=Field(name,row,unit,_=>ChangeMeasures());At(field.GetComponent<RectTransform>(),278,0,150,30);field.SetTextWithoutNotify(initial.ToString(CultureInfo.CurrentCulture));return field;
    }
    void BuildSurfaces()
    {
        TMP_Text heading=null;
        finishBody=Accordion("Finishes","Acabado",ref heading,()=>finishOpen,()=>{finishOpen=!finishOpen;finishBody.gameObject.SetActive(finishOpen);});
        destinationBody=Accordion("Destination","Destino · selecciona una habitación",ref destinationHeader,()=>destinationOpen,()=>{destinationOpen=!destinationOpen;destinationBody.gameObject.SetActive(destinationOpen);RebuildRooms();});
        detailBody=Accordion("Details","Detalles",ref heading,()=>detailsOpen,()=>{detailsOpen=!detailsOpen;detailBody.gameObject.SetActive(detailsOpen);});
        finishName=Text("MaterialName",detailBody,"",17,true);Height(finishName.rectTransform,25);
        finishPrice=Text("MaterialPrice",detailBody,"",13);Height(finishPrice.rectTransform,23);
        detailsText=Text("Description",detailBody,"",12);Height(detailsText.rectTransform,58);detailsText.color=Muted;
    }
}
