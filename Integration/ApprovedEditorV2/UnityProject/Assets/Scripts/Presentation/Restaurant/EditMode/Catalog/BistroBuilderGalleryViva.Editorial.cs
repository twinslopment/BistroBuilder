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
    private RectTransform bathroomDoors;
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
            var prev=expanded.Find("FeaturedPrevious").GetComponent<Button>();prev.onClick.RemoveAllListeners();prev.onClick.AddListener(()=>CycleFeatured(-1));
            var next=expanded.Find("FeaturedNext").GetComponent<Button>();next.onClick.RemoveAllListeners();next.onClick.AddListener(()=>CycleFeatured(1));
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
        int auxiliaryOffset = LayoutEditorialCategories(categoryIndex);
        var hero=expanded.Find("Featured") as RectTransform;A.Place(hero,147,188+auxiliaryOffset,300,228);A.Skin(hero,false,false,8,true).GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Card);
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
        if (featured?.Prefab != null && featured.Prefab.GetComponent<BistroBuilderBarSeatBinding>() != null)
            featuredDescription.text = "Para una plaza libre de barra, orientado al mostrador.";
        A.Place(featuredPrice.rectTransform,18,148,140,32);featuredPrice.font=BistroBuilderEditorV2ReferenceLayout.HeadingRegular;featuredPrice.fontWeight=FontWeight.Regular;featuredPrice.fontStyle=FontStyles.Normal;featuredPrice.fontSizeMax=27;featuredPrice.color=new Color32(250,239,219,255);
        featuredPrice.fontSharedMaterial=featuredPrice.font.material;
        A.Place(detailsButton.transform as RectTransform,17,186,100,29);A.Skin(detailsButton.transform as RectTransform,true);var caption=detailsButton.transform.Find("Caption").GetComponent<TMP_Text>();caption.text="Añadir  +";A.Place(caption.rectTransform,5,0,90,29);caption.fontSize=13;caption.color=A.Ink;
        caption.font=A.Body;
        detailsButton.interactable=featured!=null&&(interaction==null||!interaction.HasActivePlacement);
        // The canonical catalog inspector owns purchase/placement confirmation.
        if(detailsButton.transform.Find("Arrow") is Transform arrow)arrow.gameObject.SetActive(false);
        A.Place(hero.Find("FeaturedFavorite") as RectTransform,267,8,26,26);
        for(int i=0;i<5;i++){var dot=hero.Find("FeaturedDot_"+i) as RectTransform;A.Place(dot,114+i*15,243,8,8);}
        A.Place(expanded.Find("FeaturedPrevious") as RectTransform,143,421+auxiliaryOffset,25,28);A.Place(expanded.Find("FeaturedNext") as RectTransform,429,421+auxiliaryOffset,25,28);
        foreach(string name in new[]{"FeaturedPrevious","FeaturedNext"}){var b=expanded.Find(name);var bg=b.GetComponent<Image>();if(bg!=null){bg.enabled=true;bg.sprite=null;bg.color=Color.clear;bg.raycastTarget=true;bg.canvasRenderer.cullTransparentMesh=false;}Tint(b,A.Ink);}
        foreach(var button in new[]{editorialSearch,hero.Find("FeaturedFavorite").GetComponent<Button>(),expanded.Find("FeaturedPrevious").GetComponent<Button>(),expanded.Find("FeaturedNext").GetComponent<Button>()})A.Quiet(button,button.GetComponentInChildren<BistroBuilderGalleryVivaSymbol>());
        bool showDoors=RefreshBathroomDoors();
        int listTop = showDoors ? 452 + Mathf.CeilToInt(bathroomDoors.rect.height) + 10 : 466 + auxiliaryOffset;
        const int gridBottom = 709;
        var items = (RectTransform)expanded.Find("ItemsScroll");
        float gridHeight = gridBottom - listTop;
        A.Place(items, 137, listTop, 323, gridHeight);
        var grid = ItemContainer.GetComponent<GridLayoutGroup>();
        if (firstEditorial && grid != null)
        {
            grid.cellSize = new Vector2(grid.cellSize.x, 142);
            grid.spacing = new Vector2(6, 6);
            grid.padding = new RectOffset();
            panel.VirtualList?.InvalidateGeometry();
        }
        items.GetComponent<BistroBuilderGalleryVivaScrollChrome>().LayoutEditorial(panel.VirtualList, gridHeight);
        A.Place(resultNote.rectTransform,147,listTop+12,300,126);resultNote.fontSize=14;resultNote.color=A.Ink;
        if(firstEditorial)panel.VirtualList?.RefreshStyledCards();
        if(filterPopup!=null)A.Place(filterPopup,18,158,424,234);if(orderPopup!=null)A.Place(orderPopup,200,158,246,139);
        // The first native binding can leave TMP's old mesh/material cached
        // until a resolution change. Finish the reference typography now.
        featuredName.ForceMeshUpdate();featuredPrice.ForceMeshUpdate();featuredDescription.ForceMeshUpdate();
    }

    private bool RefreshBathroomDoors()
    {
        bool visible = panel.SelectedCategoryCode == BistroBuilderEditorV2CatalogIndex.BathroomGalleryCategory;
        if (visible && bathroomDoors == null)
        {
            var kit = BistroBuilderConstructionAssetKit.Load();
            var doors = kit?.OpeningAssets.Where(x => x != null && x.prefab && !string.IsNullOrEmpty(x.bathroomCatalogName)).ToArray();
            if (doors == null || doors.Length == 0) return false;
            const int row = 33;
            bathroomDoors = A.Node(expanded, "BathroomDoors", 147, 452, 300, 22 + ((doors.Length + 1) / 2) * row);
            var heading = A.Text(bathroomDoors, "Title", "Puertas de baño", 2, 0, 294, 20, 13);
            heading.font = A.Strong;
            var brass = new Color32(132, 93, 52, 255);
            for (int i = 0; i < doors.Length; i++)
            {
                var door = doors[i];
                string label = door.bathroomCatalogName;
                if (label.StartsWith("Puerta ", System.StringComparison.OrdinalIgnoreCase))
                {
                    label = label.Substring(7);
                    label = char.ToUpper(label[0]) + label.Substring(1);
                }
                var button = A.Button(bathroomDoors, "BathroomDoor_" + door.definitionId, label,
                    (i % 2) * 152, 22 + (i / 2) * row, 147, 30, () =>
                    {
                        panel.SelectSection(RestaurantEditCatalogSection.Walls);
                        panel.GetComponent<RestaurantArchitectureCatalogPanel>()?.SelectPublishedDoor(door.definitionId);
                    });
                var rect = (RectTransform)button.transform;
                var skin = A.Skin(rect, false, false, 6, true);
                skin.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Card);
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.highlightedColor = colors.selectedColor = new Color(1.09f, 1.03f, .91f);
                colors.pressedColor = new Color(.90f, .81f, .68f);
                button.colors = colors;
                var plate = A.Node(rect, "DoorPlaque", 6, 4, 23, 22);
                var plaque = A.Skin(plate, false, false, 4);
                plaque.SetColors(new Color32(237, 222, 197, 255), new Color32(222, 199, 162, 255), 4, null, 0);
                plaque.raycastTarget = false;
                var symbol = Symbol("Door", plate, 4, 3, 15, 16, BistroBuilderGalleryVivaSymbol.Shape.Door, brass);
                symbol.raycastTarget = false;
                Symbol("Enter", rect, 130, 9, 11, 12, BistroBuilderGalleryVivaSymbol.Shape.Right, brass).raycastTarget = false;
                var caption = rect.Find("Caption").GetComponent<TMP_Text>();
                A.Place(caption.rectTransform, 36, 0, 91, 30);
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                caption.font = A.Strong;
                caption.enableAutoSizing = true;
                caption.fontSizeMin = 10;
                caption.fontSizeMax = 13;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
                button.gameObject.AddComponent<BistroBuilderEditorialControlFeedback>().Configure(symbol.rectTransform);
            }
        }
        if (bathroomDoors != null) bathroomDoors.gameObject.SetActive(visible);
        return visible && bathroomDoors != null;
    }
    private void Hide(string name){var t=expanded.Find(name);if(t!=null)t.gameObject.SetActive(false);}
    private static void Tint(Transform parent,Color color)
    {foreach(var shadow in parent.GetComponentsInChildren<Shadow>(true))shadow.enabled=false;foreach(var text in parent.GetComponentsInChildren<TMP_Text>(true)){if(text.name=="CastShadow"||text.name=="EdgeLight"||text.name=="RimLight"||text.name=="RimShade")text.gameObject.SetActive(false);else{text.enableVertexGradient=false;text.color=color;}}foreach(var symbol in parent.GetComponentsInChildren<BistroBuilderGalleryVivaSymbol>(true))symbol.color=color;}
}

public sealed class BistroBuilderEditorialHeroShade:MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {mesh.Clear();var r=rectTransform.rect;var left=new Color32(31,24,17,210);var right=new Color32(31,24,17,0);mesh.AddVert(new Vector3(r.xMin,r.yMin),left,Vector2.zero);mesh.AddVert(new Vector3(r.xMin,r.yMax),left,Vector2.zero);mesh.AddVert(new Vector3(r.xMax,r.yMax),right,Vector2.zero);mesh.AddVert(new Vector3(r.xMax,r.yMin),right,Vector2.zero);mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);}
}
