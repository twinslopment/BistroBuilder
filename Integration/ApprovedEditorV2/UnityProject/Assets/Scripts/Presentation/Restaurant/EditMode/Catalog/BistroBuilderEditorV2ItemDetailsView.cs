using System;
using System.Collections.Generic;
using BistroBuilder.FurnitureFinishes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Approved B editorial inspector shared by catalog and world
/// selection. Published data and supplied canonical actions own all edits.</summary>
public sealed partial class BistroBuilderEditorV2ItemDetailsView
{
    readonly BistroBuilderGalleryViva gallery;
    readonly RectTransform root, materials, variants;
    readonly TMP_Text title, description, eyebrow, dragHint;
    readonly TMP_InputField width, depth, rx, ry, rz;
    readonly Image preview;
    readonly BistroBuilderGalleryVivaSymbol star;
    RestaurantPlaceableItemDefinition definition;
    bool hasBound;
    Action<string> chooseVariant;
    Action close;
    string variantId;
    RectTransform zoom;
    public RectTransform Root => root;

    public BistroBuilderEditorV2ItemDetailsView(RectTransform parent, BistroBuilderGalleryViva source, Action onClose)
    {
        gallery = source; close = onClose;
        BistroBuilderEditorialInspectorGraphic.DecorateInspector(parent);
        root = BistroBuilderGalleryViva.Node("ReferenceDetails", parent, 0, 0, 318, 730);
        BistroBuilderEditorialInspectorGraphic.Create("PreviewBorder", root, 12, 10, 294, 244,
            BistroBuilderEditorialInspectorGraphic.Element.ArchBorder);
        var arch = BistroBuilderEditorialInspectorGraphic.Create("Preview", root, 14.3f, 12.3f, 289.4f, 239.4f,
            BistroBuilderEditorialInspectorGraphic.Element.ArchMask);
        var mask = arch.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
        var studioRect = BistroBuilderGalleryViva.Node("WarmStudio", arch.transform, 0, 0, 289.4f, 239.4f);
        var studio = studioRect.gameObject.AddComponent<BistroBuilderCatalogPreviewStage>();
        studio.SetEditorial(true); studio.raycastTarget = false;
        preview = BistroBuilderGalleryViva.Picture("Image", arch.transform, 0, 0, 289.4f, 239.4f, null);
        CenterPicture(preview);
        gallery.SymbolButton("Zoom", arch.transform, 261, 209, 24, 24,
            BistroBuilderGalleryVivaSymbol.Shape.Zoom, ToggleZoom);
        var favorite = gallery.SymbolButton("Favorite", root, 253, 13, 22, 24,
            BistroBuilderGalleryVivaSymbol.Shape.Star, () => { gallery.ToggleFavorite(definition); RefreshFavorite(); }, false);
        star = favorite.GetComponentInChildren<BistroBuilderGalleryVivaSymbol>();
        var collapse = gallery.SymbolButton("Collapse", root, 282, 12, 24, 25,
            BistroBuilderGalleryVivaSymbol.Shape.Down, () => { CloseNumericMenu(); CloseFinishMenu(); close?.Invoke(); });
        var collapseIcon = collapse.GetComponentInChildren<BistroBuilderGalleryVivaSymbol>().rectTransform;
        collapseIcon.pivot = new Vector2(.5f,.5f);
        collapseIcon.anchoredPosition += new Vector2(collapseIcon.rect.width*.5f,-collapseIcon.rect.height*.5f);
        collapseIcon.localEulerAngles = new Vector3(0, 0, 180);
        eyebrow = Label("Eyebrow", "MOBILIARIO", 23, 259, 272, 15, 7.8f);
        eyebrow.alignment = TextAlignmentOptions.Center; eyebrow.characterSpacing = 3;
        eyebrow.color = new Color32(143, 112, 75, 255);
        Rule("EyebrowLeft", 20, 266, 77); Rule("EyebrowRight", 221, 266, 77);
        title = Label("Title", "Artículo", 18, 278, 282, 34, 25, true);
        title.alignment = TextAlignmentOptions.Center;
        title.enableAutoSizing = true; title.fontSizeMin = 13; title.fontSizeMax = 25;
        title.textWrappingMode = TextWrappingModes.Normal;
        description = Label("Description", "", 21, 317, 276, 27, 12);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.alignment = TextAlignmentOptions.Top;
        description.enableAutoSizing = true; description.fontSizeMin = 10; description.fontSizeMax = 12;
        Rule("ProductRule", 20, 350, 278);
        BuildResizePrice();
        Section("Dimensiones", 374);
        width = DimensionField("Width", "Ancho", 419, 0);
        depth = DimensionField("Depth", "Profundidad", 419, 2);
        Rule("DimensionDivider", 156, 399, .55f, 48);
        ratio = gallery.TextButton("DimensionRatio", root, "", 278, 419, 24, 28,
            () => { ratioLocked = !ratioLocked; RefreshTransformValues(); }, 12);
        BistroBuilderGalleryViva.Symbol("Link", ratio.transform, 4, 5, 17, 18,
            BistroBuilderGalleryVivaSymbol.Shape.Link, new Color32(76, 51, 32, 255));
        transformStatus = gallery.Label("TransformStatus", root, "", 21, 449, 276, 14, 9,
            false, BistroBuilderGalleryVivaArt.Muted);
        Section("Rotación", 466);
        rx = RotationField("X", 22, 0);
        ry = RotationField("Y", 118, 1);
        rz = RotationField("Z", 214, 2);
        Section("Materiales", 522);
        materials = BistroBuilderGalleryViva.Node("Materials", root, 21, 548, 276, 46);
        Section("Variantes", 600);
        variants = BistroBuilderGalleryViva.Node("Variants", root, 21, 626, 276, 46);
        dragHint = Label("DragHint", "", 21, 674, 276, 12, 9);
        dragHint.color = new Color32(133, 119, 99, 255);
        RegisterEditorial();
    }

    public void Bind(RestaurantPlaceableItemDefinition item, Vector3 rotation,
        Action<Vector3> dimensionAction = null, Action<Vector3> rotationAction = null, Action<string> variantAction = null,
        Func<Vector3> dimensionsReader = null, Func<Vector3> rotationReader = null, Func<string> messageReader = null,
        Func<BistroBuilderResizeFeedback> resizeFeedbackReader = null,
        Func<FurnitureFinishConfiguration> finishReader = null, Func<FurnitureFinishConfiguration, bool> finishAction = null)
    {
        bool itemChanged=!hasBound||definition!=item;hasBound=true;
        if(itemChanged){editorialMaterialPage=0;editorialVariantPage=0;}
        string previousFinish=finishState?.Key;
        bool previousFinishEditable=applyFinish!=null,previousVariantEditable=chooseVariant!=null;
        CloseNumericMenu();
        if (zoom != null) { zoom.gameObject.SetActive(false); UnityEngine.Object.Destroy(zoom.gameObject); zoom = null; }
        definition = item; resize = dimensionAction; orient = rotationAction; chooseVariant = variantAction;
        readDimensions = dimensionsReader; readRotation = rotationReader; readMessage = messageReader;
        readResizeFeedback = resizeFeedbackReader;
        readFinish = finishReader; applyFinish = finishAction; displayedFinishKey = null;
        CloseFinishMenu();
        displayedDimensions = new Vector3(float.MinValue, 0, 0); displayedRotation = rotation;
        if(itemChanged)
        {
        title.text = item != null ? item.DisplayName : "Artículo seleccionado";
        // Real published names can be much longer than the sample's title.
        // Reserve a second line when needed without displacing the controls.
        title.rectTransform.sizeDelta = new Vector2(282, 42);
        title.ForceMeshUpdate(true);
        bool twoLineTitle = title.textInfo.lineCount > 1;
        title.rectTransform.sizeDelta = new Vector2(282, twoLineTitle ? 42 : 34);
        BistroBuilderGalleryViva.Place(description.rectTransform, 21, twoLineTitle ? 323 : 317, 276, twoLineTitle ? 24 : 27);
        description.text = item != null ? item.Description : "";
        eyebrow.text = "MOBILIARIO · " + Family(item).ToUpperInvariant();
        float half = Mathf.Min(eyebrow.preferredWidth * .5f + 8, 128);
        BistroBuilderGalleryViva.Place(root.Find("EyebrowLeft") as RectTransform, 21, 266, 138 - half, .55f);
        BistroBuilderGalleryViva.Place(root.Find("EyebrowRight") as RectTransform, 159 + half, 266, 138 - half, .55f);
        }
        dragHint.text = resize != null ? "También puedes arrastrar los aros del mueble." : "Medidas de referencia de este artículo.";
        variantId = item?.FinishProfile?.DefaultVariantId;
        finishState = readFinish != null ? readFinish() : FurnitureFinishConfiguration.Default(item?.FinishProfile);
        variantId = finishState.variantId;
        displayedFinishKey = finishState.Key;
        bool finishChanged=itemChanged||previousFinish!=displayedFinishKey;
        if(finishChanged)RefreshPreviewImage();
        if(finishChanged || previousFinishEditable!=(applyFinish!=null) || previousVariantEditable!=(chooseVariant!=null))RebuildFinishes();
        RefreshFavorite(); RefreshTransformValues();
    }

    public void RefreshFavorite()
    { star.Filled = gallery.IsFavorite(definition); star.SetVerticesDirty(); }

    void Section(string name, float y)
    {
        var heading = Label("Section_" + name, name, 34, y, 200, 25, 17, true);
        float textWidth = heading.preferredWidth;
        heading.rectTransform.sizeDelta = new Vector2(textWidth + 4, 25);
        BistroBuilderGalleryViva.Symbol("Ornament_" + name, root, 20, y + 8, 9, 12,
            BistroBuilderGalleryVivaSymbol.Shape.Spark, new Color32(187, 129, 44, 255));
        Rule("Rule_" + name, 42 + textWidth, y + 14, 255 - textWidth);
    }
    void Rule(string name, float x, float y, float w, float h = .55f)
    {
        var line = BistroBuilderGalleryViva.Node(name, root, x, y, w, h).gameObject.AddComponent<Image>();
        line.color = new Color32(179, 139, 86, 160); line.raycastTarget = false;
    }
    void FitPreview()
    {
        var frame = (RectTransform)preview.transform.parent; var sprite = preview.sprite;
        float aspect = sprite != null ? sprite.rect.width / sprite.rect.height : 1;
        float w = frame.rect.width, h = frame.rect.height;
        if (w / h > aspect) w = h * aspect; else h = w / aspect;
        var r = preview.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
        r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(w, h);
        if (editorialProductShadow != null)
        {
            var shadow = editorialProductShadow.rectTransform;
            shadow.anchorMin = shadow.anchorMax = shadow.pivot = new Vector2(.5f, .5f);
            shadow.anchoredPosition = Vector2.zero;
            shadow.sizeDelta = r.sizeDelta;
        }
    }
    void RefreshPreviewImage()
    {
        if (editorialBuilt)
        {
            preview.sprite = BistroBuilderInspectorFinishPhotography.EditorialInspectorProduct(definition, finishState, out var footprint);
            editorialProductShadow.SetProductFootprint(footprint);
        }
        else if (definition?.FinishProfile != null && displayedFinishKey != FurnitureFinishConfiguration.Default(definition.FinishProfile).Key)
            preview.sprite = BistroBuilderInspectorFinishPhotography.Get(definition, finishState);
        else
            preview.sprite = definition?.InspectorPreview;
        preview.enabled = preview.sprite != null;
        FitPreview();
    }
    RectTransform Strip(RectTransform host, float contentWidth)
    {
        var image = host.GetComponent<Image>() ?? host.gameObject.AddComponent<Image>();
        image.color = new Color(1, 1, 1, .001f);
        var scroll = host.GetComponent<ScrollRect>() ?? host.gameObject.AddComponent<ScrollRect>();
        if (host.GetComponent<BistroBuilderCustomScrollLayout>() == null) host.gameObject.AddComponent<BistroBuilderCustomScrollLayout>();
        scroll.horizontal = true; scroll.vertical = false; scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 18; scroll.inertia = false;
        var viewport = BistroBuilderGalleryViva.Node("Viewport", host, 0, 0, host.rect.width, host.rect.height);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = BistroBuilderGalleryViva.Node("Content", viewport, 0, 0, Mathf.Max(host.rect.width, contentWidth), host.rect.height);
        scroll.viewport = viewport; scroll.content = content; scroll.horizontalNormalizedPosition = 0;
        if (contentWidth > host.rect.width + .1f)
        {
            var navigation = BistroBuilderGalleryViva.Node("Navigation", host, 0, 0, host.rect.width, 1);
            gallery.SymbolButton("Previous", navigation, 243, -23, 15, 17, BistroBuilderGalleryVivaSymbol.Shape.Left,
                () => scroll.horizontalNormalizedPosition = Mathf.Max(0, scroll.horizontalNormalizedPosition - .5f));
            gallery.SymbolButton("Next", navigation, 261, -23, 15, 17, BistroBuilderGalleryVivaSymbol.Shape.Right,
                () => scroll.horizontalNormalizedPosition = Mathf.Min(1, scroll.horizontalNormalizedPosition + .5f));
        }
        return content;
    }
    void RebuildFinishes()
    {
        if(BistroBuilderEditorEditorialView.Enabled){RebuildEditorialStyle();return;}
        ResetStrip(materials); ResetStrip(variants);
        var profile = definition?.FinishProfile; var selected = profile?.FindVariant(variantId);
        int count = profile?.Zones?.Count ?? 0;
        var originals = new List<Material>();
        if (count == 0 && definition?.Prefab != null)
            foreach (var renderer in definition.Prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.GetComponent<TMP_Text>() != null) continue;
                foreach (var mat in renderer.sharedMaterials) if (mat != null && !originals.Contains(mat)) originals.Add(mat);
            }
        int materialCount = Mathf.Max(1, count > 0 ? count : originals.Count);
        var materialContent = Strip(materials, materialCount * 142 - 8);
        for (int i = 0; i < materialCount; i++)
        {
            var zone = count > 0 ? profile.Zones[i] : null;
            var finish = zone != null ? finishState.Resolve(profile, zone.Id) : null;
            Material mat = count > 0 ? finish?.Material : i < originals.Count ? originals[i] : null;
            string caption = count > 0 ? finish != null ? finish.DisplayName : zone.DisplayName
                : materialCount == 1 ? "Acabado original" : "Material " + (i + 1);
            var capturedZone = zone;
            var button = gallery.TextButton("Material_" + i, materialContent, "", i * 142, 0, 134, 46, () => ToggleFinishMenu(capturedZone), 11, false);
            button.interactable = applyFinish != null && zone != null;
            var label = button.transform.Find("Caption").GetComponent<TMP_Text>();
            label.text = caption; label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.enableAutoSizing = true; label.fontSizeMin = 8; label.fontSizeMax = 11;
            BistroBuilderGalleryViva.Place(label.rectTransform, 49, 1, 67, 43);
            var plate = BistroBuilderGalleryViva.Surface("SampleFrame", button.transform, 0, 0, 43, 46); plate.raycastTarget = false;
            var swatch = BistroBuilderGalleryViva.Node("Swatch", plate.transform, 2, 2, 39, 42).gameObject.AddComponent<RawImage>();
            swatch.texture = FurnitureFinishMaterialProperties.ReadTexture(mat);
            swatch.color = MaterialColor(mat); swatch.raycastTarget = false;
            var arrow = BistroBuilderGalleryViva.Surface("ArrowPlate", button.transform, 117, 13, 17, 21); arrow.raycastTarget = false;
            BistroBuilderGalleryViva.Symbol("Arrow", arrow.transform, 5, 8, 7, 5, BistroBuilderGalleryVivaSymbol.Shape.Down);
        }
        int variantCount = profile?.Variants?.Count ?? 0;
        var variantContent = Strip(variants, Mathf.Max(1, variantCount) * 56 - 4);
        for (int i = 0; i < Mathf.Max(1, variantCount); i++)
        {
            var variant = variantCount > 0 ? profile.Variants[i] : null;
            string id = variant?.Id; bool active = variant == null || id == variantId && finishState.overrides.Count == 0;
            var button = gallery.TextButton(variant != null ? "Variant_" + id : "CurrentVariant", variantContent,
                "", i * 56, 0, 52, 45, () => SelectVariant(id), 10, true, active);
            button.GetComponent<Image>().sprite = BistroBuilderGalleryVivaArt.CardSurface(active);
            button.interactable = variant != null && (applyFinish != null || chooseVariant != null);
            if (variant?.Thumbnail != null)
            {
                var image = BistroBuilderGalleryViva.Node("Thumbnail", button.transform, 3, 3, 46, 39).gameObject.AddComponent<RawImage>();
                image.texture = variant.Thumbnail; image.raycastTarget = false;
                var fit = image.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectRatio = (float)variant.Thumbnail.width / variant.Thumbnail.height;
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            }
            else BistroBuilderGalleryViva.Picture("Thumbnail", button.transform, 3, 3, 46, 39, definition?.CatalogIcon);
        }
    }
    static void ResetStrip(RectTransform host)
    {
        var scroll = host.GetComponent<ScrollRect>();
        if (scroll != null) { scroll.StopMovement(); scroll.content = null; scroll.viewport = null; }
        foreach (var name in new[] { "Viewport", "Navigation" })
        {
            var old = host.Find(name);
            if (old != null) { old.gameObject.SetActive(false); old.SetParent(null); UnityEngine.Object.Destroy(old.gameObject); }
        }
    }
    void SelectVariant(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (applyFinish != null) { ApplyFinish(new FurnitureFinishConfiguration { variantId = id }); return; }
        if (chooseVariant == null) return;
        chooseVariant(id); variantId = id; RebuildFinishes();
    }
    void CycleVariant()
    {
        var profile = definition?.FinishProfile; if (profile == null || profile.Variants.Count == 0) return;
        int index = 0; for (int i = 0; i < profile.Variants.Count; i++) if (profile.Variants[i].Id == variantId) index = i;
        SelectVariant(profile.Variants[(index + 1) % profile.Variants.Count].Id);
    }
    void ToggleZoom()
    {
        CloseFinishMenu(); CloseNumericMenu();
        if (zoom != null) { zoom.gameObject.SetActive(!zoom.gameObject.activeSelf); return; }
        zoom = BistroBuilderGalleryViva.Surface("PreviewZoom", root, -310, 70, 600, 440).rectTransform;
        // The photo popover must draw and receive input above every inspector
        // sibling, including the separate native edit canvases in the player.
        var popupCanvas = zoom.gameObject.AddComponent<Canvas>();
        popupCanvas.overrideSorting = true;
        popupCanvas.sortingOrder = Mathf.Max(220, root.GetComponentInParent<Canvas>().sortingOrder + 1);
        zoom.gameObject.AddComponent<GraphicRaycaster>();
        BistroBuilderCatalogPreviewStage.Decorate(zoom.GetComponent<Image>());
        CenterPicture(BistroBuilderGalleryViva.Picture("LargeImage", zoom, 20, 20, 560, 400, preview.sprite));
        gallery.SymbolButton("CloseZoom", zoom, 556, 12, 30, 30, BistroBuilderGalleryVivaSymbol.Shape.Close, () => zoom.gameObject.SetActive(false));
    }
    static string Family(RestaurantPlaceableItemDefinition item)
    {
        if (item == null) return "Artículo";
        if (item.Prefab != null && item.Prefab.GetComponent<RestaurantTable>() != null) return "Mesas";
        string sub = item.CatalogSubcategory.Trim().ToLowerInvariant();
        if (sub == "bar" || sub == "counter") return "Barra";
        if (sub == "storage" || sub == "shelving") return "Almacenamiento";
        switch (item.Category)
        {
            case RestaurantPlaceableItemCategory.Seating: return "Asientos";
            case RestaurantPlaceableItemCategory.Lighting: return "Iluminación";
            case RestaurantPlaceableItemCategory.Decoration: return "Decoración";
            case RestaurantPlaceableItemCategory.KitchenEquipment: return "Cocina";
            case RestaurantPlaceableItemCategory.ServiceEquipment: return "Equipamiento";
            default: return "Muebles";
        }
    }
    TMP_Text Label(string id, string value, float x, float y, float w, float h, float size, bool heading = false) =>
        gallery.Label(id, root, value, x, y, w, h, size, heading, new Color32(49, 31, 18, 255));
    static Color MaterialColor(Material mat) => mat == null ? new Color32(181, 159, 127, 255) : FurnitureFinishMaterialProperties.ReadColor(mat);
}
