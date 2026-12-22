using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using A=BistroBuilderEditorEditorialArt;

public sealed partial class BistroBuilderEditorV2ItemDetailsView
{
    private static readonly List<WeakReference<BistroBuilderEditorV2ItemDetailsView>> editorialViews=new();
    private bool editorialBuilt,styleTab;private RestaurantPlaceableObject editorialInstance;
    private Button propertiesTab,finishesTab,editorialAdd;private RectTransform capacityBacking;private TMP_Text placementHint;
    private BistroBuilderCatalogPreviewStage editorialProductShadow;
    private TMP_Text fixedDimensions;
    private readonly List<GameObject> propertyWidgets=new();private readonly List<Button> rotationPresets=new();
    private TMP_InputField[] positionFields;private TMP_Text[] optionMarks;private BistroBuilderPersonalSurface[] optionSurfaces;
    private BistroBuilderEditorialUtilityIcon[] optionChecks;
    private void RegisterEditorial(){editorialViews.Add(new(this));}
    public static bool HasEditorialInspector
    {get{foreach(var reference in editorialViews)if(reference.TryGetTarget(out var view)&&view.root!=null&&view.root.gameObject.activeInHierarchy)return true;return false;}}
    public void SetEditorialInstance(RestaurantPlaceableObject value){editorialInstance=value;}
    public static bool TryGetEditorialScreenLeft(out float left)
    {foreach(var reference in editorialViews)if(reference.TryGetTarget(out var view)&&view.root!=null&&view.root.gameObject.activeInHierarchy){var corners=new Vector3[4];view.root.GetWorldCorners(corners);var canvas=view.root.GetComponentInParent<Canvas>().rootCanvas;left=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,corners[0]).x;return true;}left=0;return false;}
    public static void ApplyEditorialAll(bool visible)
    {
        for(int n=editorialViews.Count-1;n>=0;n--)
        {if(!editorialViews[n].TryGetTarget(out var view)||view.root==null){editorialViews.RemoveAt(n);continue;}if(view.root.gameObject.activeInHierarchy)view.ApplyEditorialReference(visible);}
    }
    private void ApplyEditorialReference(bool visible)
    {
        var panel=root.parent as RectTransform;var parent=panel.parent as RectTransform;if(parent==null)return;
        float scale=BistroBuilderEditorV2ReferenceLayout.Scale(parent);panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one;panel.anchoredPosition=new(0,-67*scale);panel.sizeDelta=new(327,761);panel.localScale=Vector3.one*scale;
        BistroBuilderEditorEditorialView.Layer(panel,214);
        BistroBuilderEditorEditorialView.SetDockContentVisibility(panel,visible);
        if(panel.GetComponent<BistroBuilderUiThemeScope>()==null)panel.gameObject.AddComponent<BistroBuilderUiThemeScope>();
        var background=panel.GetComponent<Image>();if(background!=null)background.enabled=false;
        foreach(var shadow in panel.GetComponents<Shadow>())shadow.enabled=false;
        foreach(var graphic in panel.GetComponentsInChildren<BistroBuilderEditorialInspectorGraphic>(true))if(graphic.name=="EditorialPaper"||graphic.name=="PreviewBorder")graphic.enabled=false;
        A.Place(root,0,0,327,761);
        if(!editorialBuilt)BuildEditorialReference();
        foreach(var label in root.GetComponentsInChildren<TMP_Text>(true))if(label!=title)label.font=label.name.StartsWith("EditorialHeading")||label.name.StartsWith("EditorialOptionLabel")||label.name.StartsWith("StyleStrong")||label.name=="EditorialMaterialsTitle"||label.name=="EditorialVariantsTitle"?A.Strong:A.Body;
        bool isBarStool = definition?.Prefab != null && definition.Prefab.GetComponent<BistroBuilderBarSeatBinding>() != null;
        var display = definition?.Prefab != null ? definition.Prefab.GetComponent<BistroBuilderDisplayMount>() : null;
        bool wallSupport = definition?.RequiresWallSupport == true;
        bool showPlacementHint = isBarStool || display != null || wallSupport;
        placementHint.text = wallSupport ? "Junto a una pared" : display == null ? "Solo para plazas de barra" :
            display.Tabletop ? "Sobre una mesa o barra" : "Montaje elevado";
        placementHint.gameObject.SetActive(showPlacementHint);
        A.Place(title.rectTransform,18,141,245,showPlacementHint ? 34 : 50);title.alignment=TextAlignmentOptions.MidlineLeft;title.fontSizeMax=30;title.fontSizeMin=15;title.maxVisibleLines=3;title.overflowMode=TextOverflowModes.Ellipsis;title.color=A.Ink;
        if(preview.enabled&&preview.sprite==null)RefreshPreviewImage();
        A.Place(root.Find("Favorite") as RectTransform,279,150,32,32);star.color=A.Ink;star.Kind=BistroBuilderGalleryVivaSymbol.Shape.Heart;star.SetVerticesDirty();
        A.Place(star.rectTransform,1,1,30,30);
        var propertySkin=propertiesTab.GetComponent<BistroBuilderPersonalSurface>();propertySkin.SetColors(styleTab?A.Paper:A.Dark,styleTab?A.Paper:A.Dark,7,null,0);propertiesTab.GetComponentInChildren<TMP_Text>().color=styleTab?A.Ink:A.Paper;
        var finishSkin=finishesTab.GetComponent<BistroBuilderPersonalSurface>();finishSkin.SetColors(styleTab?A.Dark:A.Paper,styleTab?A.Dark:A.Paper,7,null,0);finishesTab.GetComponentInChildren<TMP_Text>().color=styleTab?A.Paper:A.Ink;
        propertiesTab.GetComponentInChildren<TMP_Text>().fontSize=16;finishesTab.GetComponentInChildren<TMP_Text>().fontSize=16;
        foreach(var item in propertyWidgets)item.SetActive(!styleTab);
        bool showDimensionControls = !styleTab && resize != null;
        width.gameObject.SetActive(showDimensionControls);
        depth.gameObject.SetActive(showDimensionControls);
        fixedDimensions.gameObject.SetActive(!styleTab && resize == null);
        bool fixedAppearance = definition?.HasFixedOriginalAppearance == true;
        materials.gameObject.SetActive(styleTab);variants.gameObject.SetActive(styleTab && !fixedAppearance);
        A.Place(materials,17,274,293,editorialMaterialHeight);A.Place(variants,17,editorialVariantY+29,293,274);
        A.Place(root.Find("EditorialVariantsTitle") as RectTransform,17,editorialVariantY,293,24);
        root.Find("EditorialMaterialsTitle").gameObject.SetActive(styleTab);root.Find("EditorialVariantsTitle").gameObject.SetActive(styleTab && !fixedAppearance);
        A.Place(width.GetComponent<RectTransform>(),17,270,136,41);A.Place(depth.GetComponent<RectTransform>(),169,270,141,41);
        SkinNumeric(width,136);SkinNumeric(depth,141);
        A.Place(tableCapacity.rectTransform,55,350,238,41);tableCapacity.fontSize=16;tableCapacity.color=A.Ink;tableCapacity.text=tableCapacity.text.Replace("plazas","comensales");
        capacityIcon.SetActive(false);
        var angles=readRotation!=null?readRotation():displayedRotation;
        for(int n=0;n<rotationPresets.Count;n++){bool chosen=Mathf.Abs(Mathf.DeltaAngle(angles.y,n*90))<.5f;var r=rotationPresets[n];r.interactable=orient!=null;A.Skin(r.transform as RectTransform,chosen,true);if(!chosen)r.GetComponent<BistroBuilderPersonalSurface>().SetColors(A.Paper,A.Paper,7,null,0);var label=r.GetComponentInChildren<TMP_Text>();label.color=chosen?A.Paper:A.Ink;label.fontSize=16;}
        var position=editorialInstance!=null?editorialInstance.transform.position:Vector3.zero;
        for (int i = 0; i < positionFields.Length; i++)
        {
            int axis = i * 2;
            var field = positionFields[i];
            field.interactable = editorialInstance != null && readDimensions != null && definition?.EditableDefinition?.CanMove == true;
            if (!field.isFocused) field.SetTextWithoutNotify(position[axis].ToString("0.00", CultureInfo.GetCultureInfo("es-ES")));
        }
        bool seating=editorialInstance?.GetComponent<RestaurantTable>()!=null||definition?.Prefab?.GetComponent<RestaurantTableSeatingConfiguration>()!=null;
        bool[] values={seating,BistroBuilderEditorEditorialView.CommandSelected("EditSnap"),definition?.EditableDefinition?.CanMove==false};
        for(int n=0;n<3;n++){optionSurfaces[n].SetColors(values[n]?A.Dark:A.Paper,values[n]?A.Dark:A.Paper,5,new Color32(131,110,81,255),.7f);optionMarks[n].text="";optionChecks[n].gameObject.SetActive(values[n]);}
        bool priced=resizePriceValue!=null&&resizePriceValue.text!="0 €"&&resizePriceValue.text!="—";resizePriceRow.gameObject.SetActive(priced);A.Place(resizePriceRow,17,715,293,35);
        string status=readMessage!=null?readMessage():"";bool hasError=!string.IsNullOrWhiteSpace(status)&&(status.Contains("rechazado")||status.Contains("válid"));transformStatus.gameObject.SetActive(hasError);transformStatus.text=status;A.Place(transformStatus.rectTransform,17,708,293,42);transformStatus.fontSize=11;transformStatus.textWrappingMode=TextWrappingModes.Normal;transformStatus.overflowMode=TextOverflowModes.Overflow;transformStatus.color=A.Muted;if(hasError)resizePriceRow.gameObject.SetActive(false);
        editorialAdd.gameObject.SetActive(editorialInstance==null&&definition!=null);editorialAdd.interactable=definition!=null;
        if(editorialInstance==null)editorialAdd.GetComponentInChildren<TMP_Text>().text="Añadir  ·  "+BistroBuilderGalleryViva.Price(definition);
    }
    private void BuildEditorialReference()
    {
        editorialBuilt=true;
        foreach(Transform child in root)child.gameObject.SetActive(false);
        var paper=A.PaperPanel(root,"EditorialInspectorPaper",0,0,327,761);paper.SetAsFirstSibling();
        A.Artwork(root,"PaperFoldRight",0,713,327,48);
        foreach(string name in new[]{"Favorite","Title"})root.Find(name).gameObject.SetActive(true);
        BuildEditorialProductStage();
        placementHint = A.Text(root, "BarStoolPlacementHint", "Solo para plazas de barra", 18, 174, 245, 17, 12);
        placementHint.color = A.Muted;
        var tabTrack=A.Node(root,"EditorialTabTrack",17,195,293,40);A.Skin(tabTrack,false,false,8,true);
        propertiesTab=A.Button(root,"EditorialProperties","Propiedades",17,195,156,40,()=>styleTab=false,true,true);
        finishesTab=A.Button(root,"EditorialStyle","Estilo",173,195,137,40,()=>styleTab=true);
        propertiesTab.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Segment);finishesTab.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Segment);
        Heading("Dimensiones",245);Heading("Capacidad",325);Heading("Rotación",406);Heading("Posición (m)",489);Heading("Opciones",581);
        fixedDimensions = A.Text(root, "EditorialFixedDimensions", "", 17, 270, 293, 41, 15);
        fixedDimensions.color = A.Muted;
        fixedDimensions.raycastTarget = false;
        RefreshFixedDimensions(displayedDimensions);
        propertyWidgets.Add(tableCapacity.gameObject);propertyWidgets.Add(capacityIcon);
        capacityBacking=A.Node(root,"EditorialCapacity",17,350,293,41);A.Skin(capacityBacking,false,false,7,true);capacityBacking.SetSiblingIndex(2);propertyWidgets.Add(capacityBacking.gameObject);
        var person=A.Node(capacityBacking,"Person",12,9,23,24).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();person.Utility=3;person.color=A.Ink;person.raycastTarget=false;
        var arrow=A.Node(capacityBacking,"Arrow",266,12,17,17).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();arrow.Utility=6;arrow.color=A.Ink;arrow.raycastTarget=false;
        var reset=A.Button(root,"EditorialRotationReset","",17,433,41,38,()=>SetNumericValue(false,1,"0"));var resetIcon=A.Node(reset.transform,"ResetIcon",7,5,27,27).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();resetIcon.HasCommand=true;resetIcon.Command=BistroBuilderEditChromeSymbol.Rotate;resetIcon.color=A.Ink;resetIcon.raycastTarget=false;propertyWidgets.Add(reset.gameObject);
        for(int n=0;n<4;n++){int angle=n*90;var b=A.Button(root,"EditorialRotation"+angle,angle+"°",65+n*62,433,56,38,()=>SetNumericValue(false,1,angle.ToString()));rotationPresets.Add(b);propertyWidgets.Add(b.gameObject);}
        positionFields = new TMP_InputField[2];
        for (int i = 0; i < positionFields.Length; i++)
        {
            int axis = i * 2;
            var field = A.Node(root, "EditorialPosition" + axis, 17 + i * 151, 515, 142, 41);
            var skin = A.Skin(field, false, false, 7, true);
            var input = field.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = skin;
            A.Text(field, "Axis", axis == 0 ? "X" : "Z", 9, 0, 18, 41, 16);
            var area = A.Node(field, "TextArea", 29, 0, 107, 41);
            area.gameObject.AddComponent<RectMask2D>();
            var value = A.Text(area, "Value", "0,00", 0, 0, 107, 41, 16);
            value.alignment = TextAlignmentOptions.Center;
            input.textViewport = area;
            input.textComponent = value;
            input.fontAsset = value.font;
            input.pointSize = 16;
            input.characterLimit = 12;
            input.onEndEdit.AddListener(text => EditPosition(axis, text));
            positionFields[i] = input;
            propertyWidgets.Add(field.gameObject);
            var colors = input.colors;
            colors.disabledColor = Color.white;
            input.colors = colors;
        }
        optionMarks=new TMP_Text[3];optionChecks=new BistroBuilderEditorialUtilityIcon[3];optionSurfaces=new BistroBuilderPersonalSurface[3];string[] labels={"Reservable","Alineación a cuadrícula","Bloquear posición"};
        for(int n=0;n<3;n++)
        {
            int option=n;var r=A.Node(root,"EditorialOption"+n,17,610+n*35,26,26);optionSurfaces[n]=A.Skin(r,false,false,5,true);optionMarks[n]=A.Text(r,"Mark","",1,0,24,26,20);optionMarks[n].alignment=TextAlignmentOptions.Center;
            var check=A.Node(r,"Check",3,3,20,20).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();check.Utility=4;check.color=A.Paper;check.raycastTarget=false;optionChecks[n]=check;
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=optionSurfaces[n];var colors=b.colors;colors.disabledColor=Color.white;b.colors=colors;b.interactable=n==1;b.onClick.AddListener(()=>{if(option==1)BistroBuilderEditorEditorialView.InvokeCommand("EditSnap");});
            propertyWidgets.Add(r.gameObject);var label=A.Text(root,"EditorialOptionLabel"+n,labels[n],60,609+n*35,249,28,16);propertyWidgets.Add(label.gameObject);
        }
        var line=A.Node(root,"EditorialOptionsRule",17,568,293,1);var image=line.gameObject.AddComponent<Image>();image.color=new Color32(183,159,125,100);image.raycastTarget=false;propertyWidgets.Add(line.gameObject);
        A.Text(root,"EditorialMaterialsTitle","Materiales",18,246,291,25,17);A.Text(root,"EditorialVariantsTitle","Variantes",18,346,291,25,17);
        editorialAdd=A.Button(root,"EditorialAdd","Añadir",17,716,293,36,()=>{var interaction=UnityEngine.Object.FindFirstObjectByType<RestaurantEditInteractionController>();if(interaction!=null&&definition!=null)interaction.TryBeginPlaceableCreation(definition);},true);
    }
    private void RefreshFixedDimensions(Vector3 dimensions)
    {
        if (fixedDimensions == null) return;
        fixedDimensions.text = dimensions.x > 0 && dimensions.z > 0
            ? $"{dimensions.x:0.#} cm de ancho · {dimensions.z:0.#} cm de fondo"
            : "Medidas no disponibles";
    }

    private void BuildEditorialProductStage()
    {
        var frame = A.Node(root,"EditorialProductFrame",17,9,293,128);
        A.Skin(frame,false,false,10,true).raycastTarget=false;

        var matte = A.Node(frame,"StudioMatte",2,2,289,124);
        var mask = A.Skin(matte,false,false,8);
        mask.raycastTarget=false;
        mask.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Flat);
        matte.gameObject.AddComponent<Mask>().showMaskGraphic=false;
        BistroBuilderCatalogRestaurantBackdrop.Create(matte,showForeground:true);

        var opening = A.Node(matte,"ProductOpening",7,4,275,116);
        editorialProductShadow=A.Node(opening,"ProductContactShadow",0,0,275,116).gameObject.AddComponent<BistroBuilderCatalogPreviewStage>();
        editorialProductShadow.raycastTarget=false;
        preview.rectTransform.SetParent(opening,false);
        preview.raycastTarget=false;
        RefreshPreviewImage();
    }
    private void Heading(string label,float y){var t=A.Text(root,"EditorialHeading"+label,label,17,y,293,24,16);t.font=A.Strong;propertyWidgets.Add(t.gameObject);}
    private void SkinNumeric(TMP_InputField field,float w)
    {
        field.targetGraphic=A.Skin(field.GetComponent<RectTransform>(),false,false,7,true);
        field.fontAsset=A.Body;
        field.pointSize=16;var oldUnit=field.transform.Find("Unit");if(oldUnit!=null)oldUnit.gameObject.SetActive(false);
        A.Place(field.textViewport,36,0,w-63,41);A.Place(field.textComponent.rectTransform,0,0,w-63,41);field.textComponent.fontSize=16;field.textComponent.color=A.Ink;field.textComponent.alignment=TextAlignmentOptions.Center;
        A.Place(field.transform.Find("Presets") as RectTransform,w-25,0,24,41);
        field.transform.Find("Presets").gameObject.SetActive(false);
        var unit=field.transform.Find("EditorialUnit") as RectTransform;if(unit==null)unit=A.Text(field.transform,"EditorialUnit","cm",w-30,0,25,41,15).rectTransform;
        if(field.transform.Find("EditorialAxis")==null){var axis=A.Node(field.transform,"EditorialAxis",8,9,24,24).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();axis.Utility=field==width?1:2;axis.color=A.Ink;axis.raycastTarget=false;}
    }
    private void EditPosition(int axis,string text)
    {
        if(editorialInstance==null||axis==1)return;
        if(!float.TryParse(text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out float value))value=float.NaN;
        var next=editorialInstance.transform.position;next[axis]=value;var interaction=UnityEngine.Object.FindFirstObjectByType<RestaurantEditInteractionController>();interaction?.TrySetInspectorPosition(definition,editorialInstance,next);
    }
}
