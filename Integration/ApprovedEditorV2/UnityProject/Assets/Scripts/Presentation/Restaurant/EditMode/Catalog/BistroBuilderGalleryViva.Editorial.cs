using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using A=BistroBuilderEditorEditorialArt;

public sealed partial class BistroBuilderGalleryViva
{
    public bool EditorialReferenceEnabled{get;private set;}
    private Button editorialSearch;private bool showEditorialSearch;
    private Material editorialBackdrop;
    public void ApplyEditorialReference(bool visible)
    {
        if(!IsReady||!OwnsPresentation||!host.gameObject.activeInHierarchy)return;
        bool firstEditorial=!EditorialReferenceEnabled;EditorialReferenceEnabled=true;
        inter=A.Body;semi=A.Strong;
        if(root.GetComponent<BistroBuilderUiThemeScope>()==null)root.gameObject.AddComponent<BistroBuilderUiThemeScope>();
        BistroBuilderEditorEditorialView.Layer(host,213);
        BistroBuilderEditorEditorialView.SetDockContentVisibility(host,visible);
        int categoryIndex=System.Array.IndexOf(CategoryCodes,panel.SelectedCategoryCode);
        var parent=host.parent as RectTransform;if(parent==null)return;
        float scale=BistroBuilderEditorV2ReferenceLayout.Scale(parent);
        host.anchorMin=host.anchorMax=host.pivot=Vector2.up;host.anchoredPosition=new(174*scale,-68*scale);host.sizeDelta=new(460*scale,760*scale);
        root.localScale=Vector3.one*scale;root.anchoredPosition=Vector2.zero;root.sizeDelta=new(460,760);expanded.sizeDelta=new(460,760);host.SetAsLastSibling();host.parent.SetAsLastSibling();
        foreach(string name in new[]{"IvoryFrame","FleurDeLis","Collapse","RelatedHeading","RelatedSpark","RelatedPrevious","RelatedNext","SeeAll","Separator","AllSpark","AllHeading","Order"})Hide(name);
        for(int i=0;i<4;i++)Hide("Related_"+i);
        var heading=expanded.Find("Title").GetComponent<TMP_Text>();A.Place(heading.rectTransform,22,21,370,65);heading.fontSize=50;heading.color=A.Ink;heading.font=recoleta;
        var sub=expanded.Find("Subtitle").GetComponent<TMP_Text>();A.Place(sub.rectTransform,23,91,405,24);sub.font=A.Body;sub.text="MOBILIARIO Y EQUIPAMIENTO";sub.fontSize=9.5f;sub.characterSpacing=25;sub.color=A.Ink;
        if(editorialSearch==null)
        {
            editorialSearch=SymbolButton("EditorialSearch",expanded,397,42,42,42,BistroBuilderGalleryVivaSymbol.Shape.Search,()=>showEditorialSearch=!showEditorialSearch,false);
            var searchGraphic=editorialSearch.GetComponentInChildren<BistroBuilderGalleryVivaSymbol>();A.Place(searchGraphic.rectTransform,6,6,30,30);searchGraphic.color=A.Ink;
            detailsButton.onClick.RemoveAllListeners();detailsButton.onClick.AddListener(()=>{if(featured!=null&&interaction!=null)interaction.TryBeginPlaceableCreation(featured);});
            var prev=expanded.Find("FeaturedPrevious").GetComponent<Button>();prev.onClick.RemoveAllListeners();prev.onClick.AddListener(()=>ChangeEditorialPage(-1));
            var next=expanded.Find("FeaturedNext").GetComponent<Button>();next.onClick.RemoveAllListeners();next.onClick.AddListener(()=>ChangeEditorialPage(1));
        }
        search.gameObject.SetActive(showEditorialSearch);A.Place(search.GetComponent<RectTransform>(),19,119,383,34);A.Skin(search.GetComponent<RectTransform>(),false,false,6,true);A.Place(search.textViewport,35,0,342,34);A.Place(search.textComponent.rectTransform,0,0,342,34);
        var filter=expanded.Find("Filters");filter.gameObject.SetActive(showEditorialSearch);A.Place(filter as RectTransform,407,119,39,34);
        for(int i=0;i<tabImages.Length;i++)
        {
            var image=tabImages[i];var r=image.rectTransform;A.Place(r,147+i*100,136,99,36);var skin=A.Skin(r,false,false,5);r.GetComponent<Button>().targetGraphic=skin;
            skin.SetColors(i==tab?new Color32(247,239,226,255):new Color32(237,224,205,255),new Color32(239,227,211,255),5,null,0);
            var label=r.Find("Caption").GetComponent<TMP_Text>();label.font=i==tab?A.Strong:A.Body;label.fontWeight=FontWeight.Regular;label.fontStyle=FontStyles.Normal;A.Place(label.rectTransform,i==0?6:24,0,i==0?87:72,36);label.fontSize=12;label.color=A.Ink;label.alignment=TextAlignmentOptions.Center;
            var icon=r.Find("Icon");if(icon!=null){icon.gameObject.SetActive(i>0);A.Place(icon as RectTransform,7,10,16,17);Tint(icon,A.Ink);}
            if(i==1){if(icon!=null)icon.gameObject.SetActive(false);if(r.Find("EditorialHeart")==null)Symbol("EditorialHeart",r,7,10,16,17,BistroBuilderGalleryVivaSymbol.Shape.Heart,A.Ink);}
            var underline=r.Find("EditorialUnderline") as RectTransform;if(underline==null){underline=A.Node(r,"EditorialUnderline",5,33,83,2);var line=underline.gameObject.AddComponent<Image>();line.color=A.Dark;line.raycastTarget=false;}underline.gameObject.SetActive(i==tab);
        }
        string[] labels={"Todos","Mesas","Sillas","Barras","Cocina","Almacenamiento","Iluminación","Decoración","Exterior"};
        for(int i=0;i<categoryImages.Length;i++)
        {
            var r=categoryImages[i].rectTransform;A.Place(r,-5-i*3.6f,167+i*51,144,49);var skin=A.Skin(r,i==categoryIndex,true,6);r.GetComponent<Button>().targetGraphic=skin;
            if(i!=categoryIndex)skin.SetColors(Color.clear,Color.clear,6,null,0);
            var label=r.Find("Caption").GetComponent<TMP_Text>();label.font=A.Strong;label.fontWeight=FontWeight.Regular;label.fontStyle=FontStyles.Normal;label.text=labels[i];A.Place(label.rectTransform,49,0,94,49);label.enableAutoSizing=true;label.fontSize=label.fontSizeMax=13;label.fontSizeMin=11.5f;label.textWrappingMode=TextWrappingModes.NoWrap;label.overflowMode=TextOverflowModes.Overflow;label.color=i==categoryIndex?A.Paper:A.Ink;
            var icon=r.Find("Icon");if(icon!=null){A.Place(icon as RectTransform,11,12,27,27);Tint(icon,i==categoryIndex?A.Paper:A.Ink);}
            if(i==0){if(icon!=null)icon.gameObject.SetActive(false);var categoryGridIcon=r.Find("EditorialGridIcon")?.GetComponent<BistroBuilderEditorialUtilityIcon>();if(categoryGridIcon==null){categoryGridIcon=A.Node(r,"EditorialGridIcon",11,12,27,27).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();categoryGridIcon.HasCommand=true;categoryGridIcon.Command=BistroBuilderEditChromeSymbol.Grid;categoryGridIcon.raycastTarget=false;}categoryGridIcon.color=i==categoryIndex?A.Paper:A.Ink;}
            if(icon!=null)icon.gameObject.SetActive(false);var oldGrid=r.Find("EditorialGridIcon");if(oldGrid!=null)oldGrid.gameObject.SetActive(false);
            var referenceIcon=r.Find("ReferenceSilhouette")?.GetComponent<BistroBuilderEditorialReferenceIcon>();if(referenceIcon==null){referenceIcon=A.Node(r,"ReferenceSilhouette",5.5f,7,35,35).gameObject.AddComponent<BistroBuilderEditorialReferenceIcon>();referenceIcon.Configure(i);}referenceIcon.color=i==categoryIndex?A.Paper:A.Ink;
            var feedback=r.GetComponent<BistroBuilderEditorialControlFeedback>()??r.gameObject.AddComponent<BistroBuilderEditorialControlFeedback>();feedback.Configure(referenceIcon.rectTransform);
            if(feedback.Hovered&&i!=categoryIndex){skin.SetColors(new Color32(250,241,226,255),new Color32(233,216,191,255),6,new Color32(205,182,148,255),.7f);skin.GetComponent<BistroBuilderEditorialRelief>()?.Configure(6,true);}
        }
        var hero=expanded.Find("Featured") as RectTransform;A.Place(hero,147,188,300,228);A.Skin(hero,false,false,8,true).GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Card);
        var backdrop=hero.Find("BistroBackdrop").GetComponent<RawImage>();A.Place(backdrop.rectTransform,1,1,298,226);backdrop.color=featured!=null?Color.white:A.Dark;
        if(editorialBackdrop==null){var shader=Resources.Load<Shader>("BistroBuilder/UI/EditorEditorial/EditorialBlur");if(shader!=null)editorialBackdrop=new Material(shader);}
        backdrop.material=editorialBackdrop;backdrop.texture=Resources.Load<Texture2D>("BistroBuilder/UI/GalleryViva/RestaurantEditorialBackdropR1");
        if(hero.Find("EditorialShade")==null){var shade=A.Node(hero,"EditorialShade",1,1,298,226).gameObject.AddComponent<BistroBuilderEditorialHeroShade>();shade.raycastTarget=false;shade.transform.SetSiblingIndex(backdrop.transform.GetSiblingIndex()+1);}
        if(featured!=null){featuredImage.sprite=BistroBuilderInspectorFinishPhotography.EditorialProduct(featured,null,true);featuredImage.enabled=featuredImage.sprite!=null;}
        foreach(Transform child in hero)if(child.name.Contains("Spark")||child.name.Contains("Badge")||child.name.StartsWith("Engraving"))child.gameObject.SetActive(false);
        A.Place(featuredImage.rectTransform,130,0,169,227);
        A.Place(featuredName.rectTransform,18,15,120,90);featuredName.font=BistroBuilderEditorV2ReferenceLayout.HeadingRegular;featuredName.fontWeight=FontWeight.Regular;featuredName.fontStyle=FontStyles.Normal;featuredName.enableAutoSizing=true;featuredName.fontSizeMax=30;featuredName.fontSizeMin=14;featuredName.maxVisibleLines=5;featuredName.textWrappingMode=TextWrappingModes.Normal;featuredName.overflowMode=TextOverflowModes.Ellipsis;featuredName.color=new Color32(251,244,232,255);
        featuredName.fontSharedMaterial=featuredName.font.material;
        A.Place(featuredDescription.rectTransform,18,105,115,38);featuredDescription.fontSize=11;featuredDescription.color=new Color32(245,233,214,255);
        featuredDescription.font=A.Body;
        A.Place(featuredPrice.rectTransform,18,148,140,32);featuredPrice.font=BistroBuilderEditorV2ReferenceLayout.HeadingRegular;featuredPrice.fontWeight=FontWeight.Regular;featuredPrice.fontStyle=FontStyles.Normal;featuredPrice.fontSizeMax=27;featuredPrice.color=new Color32(250,239,219,255);
        featuredPrice.fontSharedMaterial=featuredPrice.font.material;
        A.Place(detailsButton.transform as RectTransform,17,186,100,29);A.Skin(detailsButton.transform as RectTransform,true);var caption=detailsButton.transform.Find("Caption").GetComponent<TMP_Text>();caption.text="Añadir  +";A.Place(caption.rectTransform,5,0,90,29);caption.fontSize=13;caption.color=A.Ink;
        caption.font=A.Body;
        detailsButton.interactable=featured!=null&&(interaction==null||!interaction.HasActivePlacement);
        // The canonical catalog inspector owns purchase/placement confirmation.
        if(detailsButton.transform.Find("Arrow") is Transform arrow)arrow.gameObject.SetActive(false);
        A.Place(hero.Find("FeaturedFavorite") as RectTransform,267,8,26,26);
        for(int i=0;i<5;i++){var dot=hero.Find("FeaturedDot_"+i) as RectTransform;A.Place(dot,114+i*15,243,8,8);}
        A.Place(expanded.Find("FeaturedPrevious") as RectTransform,143,421,25,28);A.Place(expanded.Find("FeaturedNext") as RectTransform,429,421,25,28);
        foreach(string name in new[]{"FeaturedPrevious","FeaturedNext"}){var b=expanded.Find(name);var bg=b.GetComponent<Image>();if(bg!=null){bg.enabled=true;bg.sprite=null;bg.color=Color.clear;bg.raycastTarget=true;bg.canvasRenderer.cullTransparentMesh=false;}Tint(b,A.Ink);}
        foreach(var button in new[]{editorialSearch,hero.Find("FeaturedFavorite").GetComponent<Button>(),expanded.Find("FeaturedPrevious").GetComponent<Button>(),expanded.Find("FeaturedNext").GetComponent<Button>()})A.Quiet(button,button.GetComponentInChildren<BistroBuilderGalleryVivaSymbol>());
        var items=expanded.Find("ItemsScroll") as RectTransform;A.Place(items,137,466,313,294);
        var scroll=items.GetComponent<ScrollRect>();A.Place(scroll.viewport,0,0,313,294);
        var grid=ItemContainer.GetComponent<GridLayoutGroup>();if(grid!=null){grid.cellSize=new(99,142);grid.spacing=new(6,6);grid.padding=new RectOffset(0,0,0,0);}
        scroll.GetComponent<BistroBuilderPagedViewport>()?.UseExternalNavigation(true);
        A.Place(resultNote.rectTransform,147,478,300,126);resultNote.fontSize=14;resultNote.color=A.Ink;
        if(firstEditorial)panel.VirtualList?.RefreshStyledCards();
        if(filterPopup!=null)A.Place(filterPopup,18,158,424,234);if(orderPopup!=null)A.Place(orderPopup,200,158,246,139);
        // The first native binding can leave TMP's old mesh/material cached
        // until a resolution change. Finish the reference typography now.
        featuredName.ForceMeshUpdate();featuredPrice.ForceMeshUpdate();featuredDescription.ForceMeshUpdate();
    }
    private void ChangeEditorialPage(int delta)
    {var pager=expanded.Find("ItemsScroll").GetComponent<BistroBuilderPagedViewport>();if(pager==null)return;if(pager.PageCount<=1){CycleFeatured(delta);return;}int target=Mathf.Clamp(pager.CurrentPage+delta,0,pager.PageCount-1);pager.GoToPage(target);if(panel.GalleryResults.Count>0){featuredIndex=Mathf.Min(panel.GalleryResults.Count-1,target*(panel.VirtualList?.ReadablePageCapacity??6));BindEditorial();}}
    private void Hide(string name){var t=expanded.Find(name);if(t!=null)t.gameObject.SetActive(false);}
    private static void Tint(Transform parent,Color color)
    {foreach(var shadow in parent.GetComponentsInChildren<Shadow>(true))shadow.enabled=false;foreach(var text in parent.GetComponentsInChildren<TMP_Text>(true)){if(text.name=="CastShadow"||text.name=="EdgeLight"||text.name=="RimLight"||text.name=="RimShade")text.gameObject.SetActive(false);else{text.enableVertexGradient=false;text.color=color;}}foreach(var symbol in parent.GetComponentsInChildren<BistroBuilderGalleryVivaSymbol>(true))symbol.color=color;}
}

public sealed class BistroBuilderEditorialHeroShade:MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {mesh.Clear();var r=rectTransform.rect;var left=new Color32(31,24,17,210);var right=new Color32(31,24,17,0);mesh.AddVert(new Vector3(r.xMin,r.yMin),left,Vector2.zero);mesh.AddVert(new Vector3(r.xMin,r.yMax),left,Vector2.zero);mesh.AddVert(new Vector3(r.xMax,r.yMax),right,Vector2.zero);mesh.AddVert(new Vector3(r.xMax,r.yMin),right,Vector2.zero);mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);}
}
