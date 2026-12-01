using UnityEngine;
using UnityEngine.UI;
using Style = BistroBuilderMenuVisualStyle;

public sealed partial class BistroBuilderMenuEditorRuntimeView
{
    private static Sprite searchGlyph;
    private RectTransform menuPanel;
    private RectTransform menuSidebar;
    private RectTransform menuList;
    private RectTransform menuDetail;
    private Text closeMessage;
    private Text detailEmpty;
    private Image detailPhoto;
    private AspectRatioFitter detailPhotoRatio;
    private Text detailPhotoEmpty;
    private Text detailCostValue;
    private Text detailMarginValue;
    private BistroBuilderDishImageCatalog detailPhotoCatalog;
    private Button rulesTab;
    private bool returnToPortfolio;
    private float lastMenuWidth;
    private float lastMenuHeight;
    private float lastMenuPixelWidth;
    private float lastMenuHeaderInset;
    private Canvas menuCanvas;
    private RectTransform categoryHeading;
    private RectTransform categoryScroll;
    private RectTransform filterHeading;
    private RectTransform filters;
    private VerticalLayoutGroup filterLayout;
    private RectTransform currentTab;
    private readonly BistroBuilderUiGameplayOverlay.Coverage gameplayOverlays = new();

    private void ApplyMenuVisualIdentity(RectTransform panel)
    {
        menuPanel = panel;
        menuCanvas = modalRoot.GetComponentInParent<Canvas>()?.rootCanvas;
        menuSidebar = (RectTransform)panel.Find("Body/Sidebar");
        menuList = (RectTransform)panel.Find("Body/List");
        menuDetail = (RectTransform)panel.Find("Body/Detail");
        RectTransform header = (RectTransform)panel.Find("Header");
        RectTransform footer = (RectTransform)panel.Find("Footer");
        RectTransform card = (RectTransform)confirmationRoot.Find("Card");
        closeMessage = card.Find("Message").GetComponent<Text>();

        var scope = Style.Own(modalRoot);
        modalRoot.GetComponent<Image>().color = new Color32(34, 28, 24, 255);
        Image background = panel.GetComponent<Image>();
        background.sprite = BistroBuilderUiArt.Background;
        background.color = new Color32(255, 238, 220, 255);
        ApplyMenuStone(menuSidebar.GetComponent<Image>());
        ApplyMenuIvory(menuDetail.GetComponent<Image>());
        ApplyMenuStone(footer.GetComponent<Image>());
        BistroBuilderUiArt.ApplyPanel(card.GetComponent<Image>(), true);
        header.GetComponent<Image>().color = Color.clear;

        ComposeMenuRail();
        ComposeMenuHeader(header);
        ComposeMenuList();
        ComposeMenuInspector();

        editDishRecipeButton.transform.SetParent(footer, false);
        contextText.transform.SetParent(footer, false);
        Style.Place((RectTransform)editDishRecipeButton.transform, 0.08f, 0f, 0.25f, 1f, 0f, 26f, -8f, -26f);
        Style.Place(statusText.rectTransform, 0.25f, 0.48f, 0.53f, 1f, 12f, 0f, -10f, -20f);
        Style.Place(contextText.rectTransform, 0.25f, 0f, 0.53f, 0.49f, 12f, 10f, -10f, 0f);
        Style.Place((RectTransform)applyButton.transform, 0.80f, 0f, 1f, 1f, 4f, 26f, -24f, -26f);
        Style.Place((RectTransform)discardButton.transform, 0.67f, 0f, 0.80f, 1f, 4f, 26f, -4f, -26f);
        Style.Place((RectTransform)reloadButton.transform, 0.53f, 0f, 0.67f, 1f, 0f, 26f, -4f, -26f);

        Style.StyleTree(panel, 19f);
        Style.StyleTree(confirmationRoot, 20f);
        Style.Text(titleText, 44f, true, Style.Light);
        Style.Text(contextText, 15f, false, Style.MutedLight);
        Style.Text(statusText, 18f, false, Style.MutedLight);
        Style.Text(detailTitleText, 38f, true, Style.Ink);
        Style.Text(detailSubtitleText, 18f, false, Style.MutedInk);
        StyleAction(newDishButton, "Añadir plato", true, "add");
        StyleAction(editDishRecipeButton, "Editar plato y receta", true, "edit");
        StyleAction(discardButton, "Descartar", false, "history");
        StyleAction(applyButton, "Guardar cambios", true, "check");
        StyleDestructive(card.Find("DiscardAndClose").GetComponent<Button>());
        Style.Selection(rulesTab, false);
        Style.Primary(menuSidebar.Find("PlatosTab").GetComponent<Button>());
        SlimScrollbar(menuList.Find("DishScroll").GetComponent<ScrollRect>());
        SlimScrollbar(menuDetail.Find("DetailScroll").GetComponent<ScrollRect>());
        scope.ApplyNow();
        RefreshMenuLayout();
    }

    private void ComposeMenuHeader(RectTransform header)
    {
        Image icon = BistroBuilderUiArt.CreateIcon(header, "chef", Style.Bronze, 46f);
        Style.Place(icon.rectTransform, 0f, 0.5f, 0f, 0.5f, 20f, -23f, 66f, 23f);
        Style.Place(titleText.rectTransform, 0f, 0f, 0.50f, 1f, 88f, 0f, 0f, 0f);
        Style.Place((RectTransform)newDishButton.transform, 0.51f, 0f, 0.646f, 1f, 0f, 16f, 0f, -16f);
        Style.Place((RectTransform)header.Find("Close"), 0.88f, 0f, 1f, 1f, 8f, 16f, 0f, -16f);
    }

    private void ComposeMenuRail()
    {
        Text label = Style.Label("CartaTitle", menuSidebar, "Carta", 47f, true, Style.Light);
        Style.Place(label.rectTransform, 0f, 1f, 1f, 1f, 76f, -91f, -10f, -19f);
        Image icon = BistroBuilderUiArt.CreateIcon(menuSidebar, "menu", Style.Bronze);
        Style.Place(icon.rectTransform, 0f, 1f, 0f, 1f, 20f, -77f, 64f, -33f);
        CreateHairline(menuSidebar, "RailTitleDivider", 96f);

        rulesTab = BistroBuilderMenuEditorUiFactory.CreateButton("RulesTab", menuSidebar, "Cartas y reglas",
            () => RequestClose(true), BistroBuilderMenuEditorUiFactory.SurfaceRaised);
        Style.Place((RectTransform)rulesTab.transform, 0f, 1f, 1f, 1f, 12f, -112f, -12f, -70f);
        Button dishes = BistroBuilderMenuEditorUiFactory.CreateButton("PlatosTab", menuSidebar, "Platos",
            null, BistroBuilderMenuEditorUiFactory.SurfaceRaised);
        dishes.transition = Selectable.Transition.None;
        dishes.navigation = new Navigation { mode = Navigation.Mode.None };
        dishes.image.raycastTarget = false;
        dishes.interactable = false;
        currentTab = (RectTransform)dishes.transform;
        StyleRailButton(rulesTab);
        StyleRailButton(dishes);
        AddRailIcon(rulesTab, "document", Style.Light);
        AddRailIcon(dishes, "chef", Style.Ink);

        categoryScroll = (RectTransform)menuSidebar.Find("Categories");
        var categoryLabel = menuSidebar.Find("CategoryLabel").GetComponent<Text>();
        Style.Text(categoryLabel, 17f, false, Style.MutedLight);
        categoryHeading = categoryLabel.rectTransform;

        var filterLabel = menuSidebar.Find("FilterLabel").GetComponent<Text>();
        Style.Text(filterLabel, 17f, false, Style.MutedLight);
        filterHeading = filterLabel.rectTransform;
        filters = (RectTransform)menuSidebar.Find("Filters");
        filterLayout = filters.GetComponent<VerticalLayoutGroup>();
    }

    private void ComposeMenuList()
    {
        Image listSurface = BistroBuilderMenuEditorUiFactory.AddImage(menuList, Color.white);
        ApplyMenuStone(listSurface);
        RectTransform table = Style.Rect("TableSurface", menuList);
        table.SetAsFirstSibling();
        Style.Place(table, 0f, 0f, 1f, 1f, 0f, 0f, 0f, -90f);
        Image tableSurface = BistroBuilderMenuEditorUiFactory.AddImage(table, Color.white);
        ApplyMenuIvory(tableSurface);
        tableSurface.raycastTarget = false;

        searchInput.transform.SetParent(menuList, false);
        Style.Place((RectTransform)searchInput.transform, 0f, 1f, 0.59f, 1f, 12f, -72f, -8f, -23f);
        Image searchIcon = BistroBuilderMenuEditorUiFactory.AddImage(Style.Rect("SearchIcon", searchInput.transform), Style.Ink);
        searchIcon.sprite = SearchGlyph();
        searchIcon.raycastTarget = false;
        Style.Place(searchIcon.rectTransform, 0f, 0.5f, 0f, 0.5f, 11f, -13.5f, 38f, 13.5f);
        AddSearchTextInset(searchInput.textComponent.rectTransform);
        if (searchInput.placeholder != null)
            AddSearchTextInset((RectTransform)searchInput.placeholder.transform);

        mealServiceButton.transform.SetParent(menuList, false);
        serviceModeButton.transform.SetParent(menuList, false);
        Style.Place((RectTransform)mealServiceButton.transform, 0.60f, 1f, 0.745f, 1f, 0f, -72f, -4f, -23f);
        Style.Place((RectTransform)serviceModeButton.transform, 0.75f, 1f, 0.89f, 1f, 0f, -72f, -4f, -23f);
        RectTransform listHeader = (RectTransform)menuList.Find("ListHeader");
        listHeader.GetComponent<Image>().color = new Color32(149, 112, 71, 30);
        Style.Place(listHeader, 0f, 1f, 1f, 1f, 5f, -144f, -20f, -91f);
        listCountText.transform.SetParent(menuList, false);
        Style.Text(listCountText, 17f, false, Style.MutedLight);
        Style.Place(listCountText.rectTransform, 0.895f, 1f, 1f, 1f, 0f, -72f, -12f, -23f);
        for (int i = 0; i < BistroBuilderMenuEditorDishRowView.ColumnLabels.Length; i++)
        {
            Text text = Style.Label("Column" + i, listHeader,
                BistroBuilderMenuEditorDishRowView.ColumnLabels[i], 18f, false, Style.Ink);
            text.font = BistroBuilderUiTypography.Emphasis;
            if (i == BistroBuilderMenuEditorDishRowView.ColumnLabels.Length - 1) text.fontSize = 16;
            BistroBuilderMenuEditorDishRowView.PlaceColumn(text, i);
        }

        Style.Place((RectTransform)menuList.Find("DishScroll"), 0f, 0f, 1f, 1f, 5f, 6f, -4f, -144f);
        VerticalLayoutGroup rows = listContent.GetComponent<VerticalLayoutGroup>();
        rows.padding = new RectOffset(0, 0, 0, 0);
        rows.spacing = 0f;
    }

    private void ComposeMenuInspector()
    {
        Text heading = Style.Label("InspectorHeading", menuDetail, "Detalle del plato", 32f, true, Style.Ink);
        Style.Place(heading.rectTransform, 0f, 1f, 1f, 1f, 68f, -62f, -14f, -11f);
        Image headingIcon = BistroBuilderUiArt.CreateIcon(menuDetail, "document", Style.Ink, 35f);
        Style.Place(headingIcon.rectTransform, 0f, 1f, 0f, 1f, 22f, -52f, 57f, -17f);
        CreateHairline(menuDetail, "InspectorDivider", 64f);
        var scroll = (RectTransform)menuDetail.Find("DetailScroll");
        Style.Place(scroll, 0f, 0f, 1f, 1f, 10f, 10f, -10f, -67f);
        detailEmpty = Style.Label("EmptySelection", menuDetail, "Selecciona un plato de la lista.", 19f, false, Style.MutedInk);
        Style.Place(detailEmpty.rectTransform, 0f, 1f, 1f, 1f, 24f, -121f, -16f, -68f);

        Transform content = detailContentRoot.transform;
        VerticalLayoutGroup contentLayout = content.GetComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(12, 4, 7, 14);
        contentLayout.spacing = 6f;
        RectTransform photoFrame = Style.Rect("DishPhotoFrame", content);
        BistroBuilderMenuEditorUiFactory.SetLayoutHeight(photoFrame, 200f);
        Image photoSurface = BistroBuilderMenuEditorUiFactory.AddImage(photoFrame, Color.white);
        ApplyMenuIvory(photoSurface);
        photoSurface.raycastTarget = false;
        photoFrame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        detailPhoto = BistroBuilderMenuEditorUiFactory.AddImage(Style.Rect("DishPhoto", photoFrame), Color.white);
        detailPhoto.raycastTarget = false;
        detailPhotoRatio = detailPhoto.gameObject.AddComponent<AspectRatioFitter>();
        detailPhotoRatio.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        detailPhotoEmpty = Style.Label("PhotoEmpty", photoFrame, "Sin fotografía", 18f, false, Style.MutedInk);
        detailPhotoEmpty.alignment = TextAnchor.MiddleCenter;
        detailPhotoCatalog = BistroBuilderDishImageCatalog.LoadDefault();

        RectTransform price = GroupInspectorField(priceInput);
        RectTransform difficulty = GroupInspectorField(preparationDifficultyInput);
        RectTransform time = GroupInspectorField(preparationTimeInput);
        detailCostValue = AddInspectorReadout(content, "Coste (por ración)", "CostPerPortion");
        detailMarginValue = AddInspectorReadout(content, "Margen bruto", "GrossMargin");
        economicsText.gameObject.SetActive(false);

        Transform[] firstFields =
        {
            detailTitleText.transform, detailSubtitleText.transform, photoFrame, price,
            enabledToggle.transform, time, moveUpButton.transform.parent,
            detailCostValue.transform.parent, detailMarginValue.transform.parent, descriptionText.transform,
            availabilityText.transform, includeButton.transform, soldOutToggle.transform, signatureToggle.transform,
            difficulty, preparationSummaryText.transform
        };
        for (int index = 0; index < firstFields.Length; index++) firstFields[index].SetSiblingIndex(index);
    }

    private static RectTransform GroupInspectorField(InputField input)
    {
        Transform parent = input.transform.parent;
        int index = input.transform.GetSiblingIndex() - 1;
        RectTransform label = (RectTransform)parent.GetChild(index);
        RectTransform row = Style.Rect(input.name + "Row", parent);
        row.SetSiblingIndex(index);
        BistroBuilderMenuEditorUiFactory.SetLayoutHeight(row, 42f);
        label.SetParent(row, false);
        label.GetComponent<Text>().alignment = TextAnchor.MiddleLeft;
        Style.Place(label, 0f, 0f, 0.55f, 1f, 0f, 0f, -9f, 0f);
        input.transform.SetParent(row, false);
        Style.Place((RectTransform)input.transform, 0.55f, 0f, 1f, 1f, 0f, 2f, 0f, -2f);
        return row;
    }

    private static Text AddInspectorReadout(Transform content, string caption, string key)
    {
        RectTransform row = Style.Rect(key + "Row", content);
        BistroBuilderMenuEditorUiFactory.SetLayoutHeight(row, 40f);
        Text label = Style.Label("Label", row, caption, 20f, false, Style.Ink);
        Style.Place(label.rectTransform, 0f, 0f, 0.55f, 1f, 0f, 0f, -9f, 0f);
        RectTransform valueFrame = Style.Rect("ValueSurface", row);
        Style.Place(valueFrame, 0.55f, 0f, 1f, 1f, 0f, 2f, 0f, -2f);
        Image surface = BistroBuilderMenuEditorUiFactory.AddImage(valueFrame, new Color32(255, 246, 229, 255));
        surface.sprite = BistroBuilderUiArt.IvoryButton;
        surface.type = Image.Type.Sliced;
        surface.raycastTarget = false;
        Text value = Style.Label("Value", row, "—", 20f, false, Style.Ink);
        value.font = BistroBuilderUiTypography.Emphasis;
        Style.Place(value.rectTransform, 0.55f, 0f, 1f, 1f, 10f, 0f, -6f, 0f);
        return value;
    }

    private void RefreshMenuLayout()
    {
        if (menuPanel == null) return;
        float width = modalRoot.rect.width;
        float height = modalRoot.rect.height;
        float pixelWidth = width * (menuCanvas != null ? menuCanvas.scaleFactor : 1f);
        float headerInset = BistroBuilderV4Layout.HeaderInset(menuPanel);
        if (width <= 0f || height <= 0f ||
            Mathf.Approximately(width, lastMenuWidth) && Mathf.Approximately(height, lastMenuHeight) &&
            Mathf.Approximately(pixelWidth, lastMenuPixelWidth) && Mathf.Approximately(headerInset, lastMenuHeaderInset)) return;
        lastMenuWidth = width;
        lastMenuHeight = height;
        lastMenuPixelWidth = pixelWidth;
        lastMenuHeaderInset = headerInset;
        float margin = width * 0.03f;
        float rail = width * 0.152f;
        float inspector = width * 0.273f;
        float listLeft = width * 0.189f - margin;
        float footerHeight = height * 0.104f;
        Style.Place(menuPanel, 0f, 0f, 1f, 1f, margin, Mathf.Max(height * 0.02f,76f), -width * 0.026f,
            -headerInset);
        var body = (RectTransform)menuSidebar.parent;
        Style.Place(body, 0f, 0f, 1f, 1f, 0f, height * 0.115f, 0f, 0f);
        Style.Place(menuSidebar, 0f, 0f, 0f, 1f, 0f, 0f, rail, 0f);
        Style.Place(menuDetail, 1f, 0f, 1f, 1f, -inspector - width * 0.002f, 4f, -width * 0.002f, -56f);
        Style.Place(menuList, 0f, 0f, 1f, 1f, listLeft, 10f, -width * 0.282f, -84f);
        Style.Place((RectTransform)menuPanel.Find("Header"), 0f, 1f, 1f, 1f, listLeft, -84f, 0f, 0f);
        Style.Place((RectTransform)menuPanel.Find("Footer"), 0f, 0f, 1f, 0f, 0f, 0f, 0f, footerHeight);
        RefreshMenuRailLayout(menuPanel.rect.height < 900f);
        ResizeInspectorText();
    }

    private void RefreshMenuRailLayout(bool compact)
    {
        float rulesTop = compact ? 96f : 108f;
        float tabHeight = compact ? 41f : 50f;
        float dishesTop = rulesTop + tabHeight + 6f;
        float categoriesTop = dishesTop + tabHeight + (compact ? 16f : 58f);
        float filterHeight = compact ? 28f : 34f;
        filterLayout.spacing = compact ? 3f : 4f;
        float filterTop = 10f + filterButtons.Count * filterHeight +
            (filterButtons.Count - 1) * filterLayout.spacing;

        Style.Place((RectTransform)rulesTab.transform, 0f, 1f, 1f, 1f, 12f, -rulesTop - tabHeight, -12f, -rulesTop);
        Style.Place(currentTab, 0f, 1f, 1f, 1f, 12f, -dishesTop - tabHeight, -12f, -dishesTop);
        Style.Place(categoryHeading, 0f, 1f, 1f, 1f, 16f, -categoriesTop - 26f, -12f, -categoriesTop);
        Style.Place(categoryScroll, 0f, 0f, 1f, 1f, 12f, filterTop + 35f, -12f, -categoriesTop - 29f);
        Style.Place(filterHeading, 0f, 0f, 1f, 0f, 16f, filterTop + 3f, -12f, filterTop + 30f);
        Style.Place(filters, 0f, 0f, 1f, 0f, 12f, 10f, -12f, filterTop);
        foreach (Button filterButton in filterButtons)
            BistroBuilderMenuEditorUiFactory.SetLayoutHeight(filterButton, filterHeight);
    }

    private void RefreshInspectorPhoto()
    {
        Sprite sprite = detailPhotoCatalog != null ? detailPhotoCatalog.GetImageOrNull(selectedSnapshot.DishId) : null;
        detailPhoto.sprite = sprite;
        if (sprite != null && sprite.rect.height > 0f)
            detailPhotoRatio.aspectRatio = sprite.rect.width / sprite.rect.height;
        detailPhoto.gameObject.SetActive(sprite != null);
        detailPhotoEmpty.gameObject.SetActive(sprite == null);
    }

    private void ResizeInspectorText()
    {
        Style.FitTextHeight(detailTitleText, 47f);
        Style.FitTextHeight(detailSubtitleText, 28f);
        Style.FitTextHeight(descriptionText, 36f);
        Style.FitTextHeight(preparationSummaryText, 32f);
        Style.FitTextHeight(availabilityText, 62f);
        Style.FitTextHeight(recipeText, 62f);
        if (selectedSnapshot == null || !selectedSnapshot.HasValidEconomics)
        {
            detailCostValue.text = detailMarginValue.text = "No disponible";
            detailMarginValue.color = Style.MutedInk;
            return;
        }
        detailCostValue.text = BistroBuilderMenuEditorUtility.FormatMoney(selectedSnapshot.CostPerPortionCents);
        detailMarginValue.text = BistroBuilderMenuEditorUtility.FormatMoney(selectedSnapshot.GrossMarginCents) +
            " · " + (selectedSnapshot.GrossMarginBasisPoints / 100f).ToString("0.0",
                System.Globalization.CultureInfo.GetCultureInfo("es-ES")) + " %";
        BistroBuilderUiTheme theme = Style.Theme;
        detailMarginValue.color = theme == null ? Style.Ink : selectedSnapshot.GrossMarginCents < 0
            ? theme.CriticalOnLight : theme.SuccessOnLight;
    }

    private static void ApplyMenuIvory(Image image)
    {
        BistroBuilderUiArt.ApplyPanel(image, true);
        image.color = new Color32(255, 245, 226, 255);
        image.pixelsPerUnitMultiplier = 0.56f;
    }

    private static void ApplyMenuStone(Image image)
    {
        BistroBuilderUiArt.ApplyPanel(image, false);
        image.color = new Color32(207, 180, 151, 255);
        image.pixelsPerUnitMultiplier = 0.65f;
    }

    private static void StyleAction(Button button, string caption, bool primary, string glyph)
    {
        if (primary) BistroBuilderUiArt.ApplyButton(button, true);
        else BistroBuilderUiArt.ApplyIvoryButton(button);
        button.image.pixelsPerUnitMultiplier = 0.65f;
        Text label = button.GetComponentInChildren<Text>(true);
        label.text = caption;
        Style.Text(label, 23f, false, Style.Ink);
        label.font = BistroBuilderUiTypography.Emphasis;
        label.alignment = TextAnchor.MiddleCenter;
        label.rectTransform.offsetMin = new Vector2(32f, 0f);
        label.rectTransform.offsetMax = new Vector2(-10f, 0f);
        if (glyph == "add" || glyph == "check")
        {
            Text mark = Style.Label("ActionIcon", button.transform, glyph == "add" ? "+" : "✓", 30f, false, Style.Ink);
            mark.alignment = TextAnchor.MiddleCenter;
            Style.Place(mark.rectTransform, 0f, 0.5f, 0f, 0.5f, 13f, -18f, 47f, 18f);
            return;
        }
        Image icon = BistroBuilderUiArt.CreateIcon(button.transform, glyph, Style.Ink, 29f);
        Style.Place(icon.rectTransform, 0f, 0.5f, 0f, 0.5f, 15f, -14.5f, 44f, 14.5f);
    }

    private static void CreateHairline(Transform parent, string key, float offsetFromTop)
    {
        RectTransform line = Style.Rect(key, parent);
        Style.Place(line, 0f, 1f, 1f, 1f, 16f, -offsetFromTop - 1f, -16f, -offsetFromTop);
        Image image = BistroBuilderMenuEditorUiFactory.AddImage(line, new Color32(173, 127, 78, 113));
        image.raycastTarget = false;
    }

    private static void SlimScrollbar(ScrollRect scroll)
    {
        Scrollbar bar = scroll.verticalScrollbar;
        if (bar == null) return;
        var rect = (RectTransform)bar.transform;
        rect.offsetMin = new Vector2(-14f, rect.offsetMin.y);
        scroll.viewport.offsetMax = new Vector2(-18f, scroll.viewport.offsetMax.y);
        Image track = bar.GetComponent<Image>();
        track.color = new Color32(145, 105, 69, 41);
        BistroBuilderUiThemeStyles.Tag(track, BistroBuilderUiStyleRole.Surface, preserveColor: true);
        bar.targetGraphic.color = new Color32(143, 115, 85, 160);
        BistroBuilderUiThemeStyles.Tag(bar.targetGraphic, BistroBuilderUiStyleRole.SelectedTab, preserveColor: true);
    }

    private static void AddSearchTextInset(RectTransform textRect)
    {
        textRect.offsetMin = new Vector2(44f, textRect.offsetMin.y);
    }

    private static Sprite SearchGlyph()
    {
        if (searchGlyph != null) return searchGlyph;
        const int size = 32;
        var pixels = new Color[size * size];
        var lens = new Vector2(13f, 19f);
        var start = new Vector2(19f, 13f);
        var handle = new Vector2(8f, -8f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var point = new Vector2(x + 0.5f, y + 0.5f);
            float ringDistance = Mathf.Abs((point - lens).magnitude - 8f);
            float projection = Mathf.Clamp01(Vector2.Dot(point - start, handle) / handle.sqrMagnitude);
            float handleDistance = Vector2.Distance(point, start + handle * projection);
            pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(2f - Mathf.Min(ringDistance, handleDistance)));
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        searchGlyph = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        searchGlyph.hideFlags = HideFlags.HideAndDontSave;
        return searchGlyph;
    }

    private static void StyleRailButton(Button button)
    {
        Text text = button.GetComponentInChildren<Text>();
        text.alignment = TextAnchor.MiddleLeft;
        Style.Place(text.rectTransform, 0f, 0f, 1f, 1f, 10f, 0f, -6f, 0f);
    }

    private static void AddRailIcon(Button button, string semantic, Color tint)
    {
        Image icon = BistroBuilderUiArt.CreateIcon(button.transform, semantic, tint);
        Style.Place(icon.rectTransform, 0f, 0.5f, 0f, 0.5f, 11f, -11f, 33f, 11f);
        Text text = button.GetComponentInChildren<Text>();
        text.rectTransform.offsetMin = new Vector2(42f, 0f);
    }

    private static void StyleDestructive(Button button)
    {
        BistroBuilderUiArt.ApplyIvoryButton(button);
        button.image.color = new Color32(142, 69, 60, 255);
        Style.Text(button.GetComponentInChildren<Text>(), 19f, false, Color.white);
    }

    private void CancelClose()
    {
        returnToPortfolio = false;
        confirmationRoot.gameObject.SetActive(false);
    }

    private void OpenRulesAfterClosing()
    {
        var portfolio = FindFirstObjectByType<BistroBuilderMenuPortfolioRuntimeView>(FindObjectsInactive.Include);
        string error = "No está disponible el gestor de cartas y reglas.";
        if (portfolio != null && portfolio.TryOpen(out error)) return;
        if (TryOpenFromInterface(out _)) ShowStatus(error, true);
    }
}
