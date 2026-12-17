using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

public sealed partial class BistroBuilderNewGameOpeningPlayerScreen
{
    private Canvas ivoryCanvas;
    private RectTransform ivoryPanel;
    private GameObject newGamePage, homePage;
    private TMP_InputField nameField;
    private TMP_Text ivoryStatus;
    private Button createButton, continueButton;
    private Button[] choiceButtons;
    private BistroBuilderIvoryCardSurface[] ivoryCards;
    private Texture2D ivoryNight, ivoryHouse, ivoryFork, ivoryPlate, ivoryPlateSelected, ivoryShade;
    private Sprite roundedIvory, ivoryGold;
    private bool creating, returningHome;
    private int lastWidth, lastHeight;
    private static readonly Color Ink = new Color32(37, 37, 30, 255);
    private static readonly Color Ivory = new Color32(248, 239, 222, 255);


    private void Update()
    {
        RefreshInitialActions();
        bool show = Application.isPlaying && IsVisible && openingService != null &&
                    openingService.Phase == BistroBuilderNewGamePhase.StartMenu;
        if (show && ivoryCanvas == null) BuildIvoryMenu();
        if (ivoryCanvas != null) ivoryCanvas.gameObject.SetActive(show);
        if (!show) return;
        RestoreModalInputState();
        if (lastWidth != Screen.width || lastHeight != Screen.height)
        {
            lastWidth = Screen.width; lastHeight = Screen.height;
            ivoryCanvas.scaleFactor = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        }
        continueButton.interactable = openingService.CanContinue && !openingService.IsSaveBusy;
        createButton.interactable = !creating && !openingService.IsSaveBusy && !string.IsNullOrWhiteSpace(nameField.text);
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !creating)
            SetHome(!returningHome);
    }

    private void BuildIvoryMenu()
    {
        if (EventSystem.current == null)
            new GameObject("OpeningEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var root = new GameObject("NewGameIvoryCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(BistroBuilderUiThemeScope));
        ivoryCanvas = root.GetComponent<Canvas>();
        ivoryCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        ivoryCanvas.sortingOrder = 30000;
        if (roundedIvory == null) roundedIvory = CreateIvoryRound();
        ivoryGold = CreateIvoryRound(true);
        ivoryNight = IvoryAsset("Night");
        ivoryHouse = BistroBuilderBrandLockup.House;
        ivoryFork = IvoryAsset("ForkLight");
        ivoryPlate = IvoryAsset("Plate");
        ivoryPlateSelected = IvoryAsset("PlateActive");
        ivoryShade = CreateIvoryShade();
        Stretch(Surface(root.transform, "Backdrop", new Color32(15, 25, 23, 255), false).rectTransform);
        ivoryPanel = Surface(root.transform, "IvoryFrame", new Color32(28, 47, 43, 255), false).rectTransform;
        ivoryPanel.anchorMin = ivoryPanel.anchorMax = ivoryPanel.pivot = new Vector2(.5f, .5f);
        ivoryPanel.sizeDelta = new Vector2(1600, 900);
        newGamePage = IvoryPage("NewGamePage");
        var page = newGamePage.transform;
        IvoryPicture(page, "DiningRoom", ivoryNight, 736, 0, 864, 900);
        Place(Surface(page, "PhotoDivider", new Color32(173, 149, 111, 105), false).rectTransform, 736, 0, 1, 900);
        BuildIvoryBrand(page, 25, 22, .45f);
        Place(Surface(page, "Divider", new Color32(184, 162, 127, 54), false).rectTransform, 25, 119, 687, 1);
        IvoryText(page, "NewGameTitle", "Nueva partida", 25, 169, 223, 47, BistroBuilderInterfaceLanguage.Selected >= 2 ? 28 : 33, true);
        IvoryText(page, "NameLabel", "Nombre del restaurante", 250, 133, 462, 27, 18);
        Image field = Surface(page, "RestaurantName", new Color32(15, 26, 24, 255));
        Place(field.rectTransform, 250, 164, 462, 58);
        var border = field.gameObject.AddComponent<Outline>();
        border.effectColor = new Color32(118, 137, 121, 160);
        border.effectDistance = new Vector2(1, -1);
        nameField = field.gameObject.AddComponent<TMP_InputField>();
        var viewport = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
        viewport.transform.SetParent(field.transform, false);
        Place((RectTransform)viewport.transform, 16, 5, 430, 48);
        TMP_Text nameText = IvoryText(viewport.transform, "Text", restaurantName, 0, 0, 430, 48, 25);
        nameText.alignment = TextAlignmentOptions.MidlineLeft;
        nameField.textViewport = (RectTransform)viewport.transform;
        nameField.textComponent = (TextMeshProUGUI)nameText;
        nameField.text = restaurantName;
        nameField.characterLimit = 80;
        nameField.lineType = TMP_InputField.LineType.SingleLine;
        nameField.caretColor = Ivory;
        nameField.selectionColor = new Color(0.75f, .59f, .34f, .42f);
        nameField.onValueChanged.AddListener(value => restaurantName = value);

        choiceButtons = new Button[3];
        ivoryCards = new BistroBuilderIvoryCardSurface[3];
        Choice(0, "Desde cero", "Local vacío");
        Choice(1, "Lo esencial", "Distribución y equipo básicos");
        Choice(2, "Últimos retoques", "Casi listo para abrir");

        var back = IvoryAction(page, "Back", "Atrás", 24, 810, 150, 66, false, () => SetHome(true));
        ActionIcon(back.transform, "Arrow", BistroBuilderOpeningActionIcon.Shape.BackArrow, 20, 24, 24, 18);
        Place(back.transform.Find("Label").GetComponent<RectTransform>(), 48, 0, 85, 66);
        back.GetComponent<BistroBuilderOpeningButtonFeedback>().Icon = back.transform.Find("Arrow") as RectTransform;
        createButton = IvoryAction(page, "CreateRestaurant", "Crear restaurante", 456, 810, 256, 66, true, BeginCreate);
        ActionIcon(createButton.transform, "Bell", BistroBuilderOpeningActionIcon.Shape.ServiceBell, 224, 24, 19, 19);
        Place(createButton.transform.Find("Label").GetComponent<RectTransform>(), 7, 0, 218, 66);
        var feedback = createButton.GetComponent<BistroBuilderOpeningButtonFeedback>();
        feedback.Icon = createButton.transform.Find("Bell") as RectTransform;
        feedback.IsBell = true;
        ivoryStatus = IvoryText(page, "Status", "", 25, 738, 687, 60, 19);
        ivoryStatus.color = new Color32(255, 215, 164, 255);
        BuildHomePage();
        SelectPreparation(0);
        SetHome(false);
    }

    private GameObject IvoryPage(string name)
    {
        var page = new GameObject(name, typeof(RectTransform));
        page.transform.SetParent(ivoryPanel, false);
        Stretch((RectTransform)page.transform);
        return page;
    }

    private void Choice(int index, string title, string description)
    {
        var target = Surface(newGamePage.transform, "Choice" + index, new Color(1, 1, 1, .01f), false);
        target.canvasRenderer.cullTransparentMesh = false;
        var choice = target.gameObject;
        Place(target.rectTransform, 24, 283 + index * 145, 688, 133);
        var visual = new GameObject("Bevel", typeof(RectTransform), typeof(BistroBuilderIvoryCardSurface));
        visual.transform.SetParent(choice.transform, false);
        var surface = visual.GetComponent<BistroBuilderIvoryCardSurface>();
        Stretch(surface.rectTransform);
        surface.raycastTarget = false;
        var button = choice.AddComponent<Button>();
        button.targetGraphic = surface;
        choice.AddComponent<BistroBuilderOpeningButtonFeedback>();
        var colors = button.colors;
        colors.normalColor = new Color32(235, 235, 235, 255);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color32(215, 215, 215, 255);
        colors.fadeDuration = .15f;
        button.colors = colors;
        button.onClick.AddListener(() => SelectPreparation(index));
        IvoryPicture(choice.transform, "PremisesPreview", IvoryAsset("Premises" + index), 443, 8, 233, 117);
        IvoryText(choice.transform, "Title", title, 80, 31, 354, 36, 31, true);
        IvoryText(choice.transform, "Description", description, 80, 72, 347, 34, 20);
        var plate = IvoryPicture(choice.transform, "Plate", ivoryPlate, 20, 43, 47, 47);
        var selected = IvoryPicture(choice.transform, "Selected", ivoryPlateSelected, 20, 43, 47, 47);
        ActionIcon(selected.transform, "Cutlery", BistroBuilderOpeningActionIcon.Shape.Cutlery, 10, 10, 27, 27);
        surface.Bind(plate.gameObject, selected.gameObject, (RectTransform)selected.transform.Find("Cutlery"));
        choiceButtons[index] = button;
        ivoryCards[index] = surface;
    }

    private void SelectPreparation(int index)
    {
        premises = index == 0 ? BistroBuilderStartingPremisesProfile.Empty : index == 1
            ? BistroBuilderStartingPremisesProfile.Essentials : BistroBuilderStartingPremisesProfile.FinishingTouches;
        for (int i = 0; i < ivoryCards.Length; i++) ivoryCards[i].Select(i == index);
    }

    private void BuildHomePage()
    {
        homePage = IvoryPage("MainMenu");
        var page = homePage.transform;
        IvoryPicture(page, "DiningRoom", ivoryNight, 0, 0, 1600, 900);
        IvoryPicture(page, "PhotoShade", ivoryShade, 0, 0, 1600, 900, false);
        BuildIvoryBrand(page, 128, 270, 1);
        IvoryAction(page, "NewGame", "Nueva partida", 128, 510, 232, 69, true, () => SetHome(false));
        continueButton = IvoryAction(page, "Continue", "Continuar partida", 128, 597, 232, 58, false, () =>
        {
            if (!openingService.TryContinue(out statusMessage))
            { SetHome(false); ivoryStatus.text = BistroBuilderInterfaceLanguage.Text(statusMessage); }
        });
        IvoryAction(page, "Quit", "Salir", 128, 671, 146, 55, false, Application.Quit);
    }

    private void BuildIvoryBrand(Transform parent, float x, float y, float scale)
    {
        var logo = new GameObject("Logo", typeof(RectTransform), typeof(BistroBuilderIvoryBrandMotion));
        logo.transform.SetParent(parent, false);
        var rect = (RectTransform)logo.transform;
        Place(rect, x, y, 620, 181);
        rect.localScale = Vector3.one * scale;
        var house = IvoryPicture(rect, "House", ivoryHouse, 0, 0, 182, 174, false);
        house.rectTransform.pivot = new Vector2(.5f, .5f);
        house.rectTransform.anchoredPosition = new Vector2(91, -87);
        var glow = IvoryPicture(house.transform, "ForkLight", ivoryFork, 0, 0, 182, 174, false);
        var bistro = Label(rect, "Bistro", "BISTRO", 201, 2, 415, 105, 96, true);
        bistro.fontStyle = FontStyles.Normal;
        bistro.color = Ivory;
        bistro.characterSpacing = -1.5f;
        bistro.textWrappingMode = TextWrappingModes.NoWrap;
        var builder = IvoryText(rect, "Builder", "BUILDER", 207, 116, 398, 57, 48);
        builder.color = new Color32(244, 223, 185, 255);
        builder.characterSpacing = 17;
        BistroBuilderLocalizedView.Preserve(bistro);
        BistroBuilderLocalizedView.Preserve(builder);
        logo.GetComponent<BistroBuilderIvoryBrandMotion>().Bind(house.rectTransform, glow, bistro, builder);
    }

    private TMP_Text IvoryText(Transform parent, string name, string value, float x, float y, float w, float h,
        float size, bool serif = false)
    {
        var text = Label(parent, name, value, x, y, w, h, size);
        if (name == "Text") BistroBuilderLocalizedView.Preserve(text);
        if (serif) text.font = BistroBuilderEditorV2ApprovedTypography.Heading;
        text.color = Ivory;
        return text;
    }

    private Button IvoryAction(Transform parent, string name, string text, float x, float y, float w, float h,
        bool primary, UnityEngine.Events.UnityAction action)
    {
        var button = ActionButton(parent, name, text, x, y, w, h, action);
        if (primary) ((Image)button.targetGraphic).sprite = ivoryGold;
        var colors = button.colors;
        colors.normalColor = primary ? Color.white : new Color32(33, 54, 49, 255);
        colors.highlightedColor = primary ? new Color(1.13f, 1.13f, 1.13f) : new Color32(65, 92, 83, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = primary ? new Color32(215, 199, 183, 255) : new Color32(48, 69, 61, 255);
        colors.disabledColor = new Color32(42, 49, 43, 175);
        button.colors = colors;
        button.GetComponent<Outline>().effectColor = primary ? new Color32(255, 221, 175, 220) : new Color32(123, 143, 132, 210);
        var label = button.GetComponentInChildren<TMP_Text>();
        label.font = BistroBuilderEditorV2ApprovedTypography.Heading;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = primary ? Ink : Ivory;
        return button;
    }

    private static Texture2D IvoryAsset(string name) => Resources.Load<Texture2D>("BistroBuilder/UI/Opening/NightIvory/" + name);

    private static RawImage IvoryPicture(Transform parent, string name, Texture texture, float x, float y,
        float w, float h, bool cover = true)
    {
        var picture = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        picture.transform.SetParent(parent, false);
        var image = picture.GetComponent<RawImage>();
        Place(image.rectTransform, x, y, w, h);
        image.texture = texture;
        image.raycastTarget = false;
        if (texture != null && cover)
        {
            float ratio = (w / h) / (texture.width / (float)texture.height);
            float cropX = Mathf.Min(1, ratio), cropY = Mathf.Min(1, 1 / ratio);
            image.uvRect = new Rect((1 - cropX) * .45f, (1 - cropY) * .43f, cropX, cropY);
        }
        return image;
    }

    private static Texture2D CreateIvoryShade()
    {
        var shade = new Texture2D(128, 1, TextureFormat.RGBA32, false)
        { name = "Ivory night gradient", wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[128];
        for (int i = 0; i < pixels.Length; i++)
        {
            float x = i / 127f;
            float alpha = x < .35f ? Mathf.Lerp(1, .94f, x / .35f) : Mathf.Lerp(.94f, .16f, (x - .35f) / .65f);
            pixels[i] = new Color(.082f, .137f, .125f, alpha);
        }
        shade.SetPixels(pixels);
        shade.Apply(false, true);
        return shade;
    }


    private void SetHome(bool home)
    {
        if (creating || openingService.IsSaveBusy) return;
        returningHome = home;
        newGamePage.SetActive(!home); homePage.SetActive(home);
        EventSystem.current?.SetSelectedGameObject(home ? homePage.transform.Find("NewGame").gameObject : choiceButtons[0].gameObject);
    }

    private void BeginCreate()
    {
        if (creating || string.IsNullOrWhiteSpace(nameField.text)) return;
        creating = true; createButton.interactable = false;
        ivoryStatus.text = BistroBuilderInterfaceLanguage.Text("Preparando tu restaurante…");
        StartCoroutine(CreateAfterFeedback());
    }

    private IEnumerator CreateAfterFeedback()
    {
        yield return null; yield return null;
        if (openingService.TryCreateNewGame(nameField.text, premises, out statusMessage))
        { statusMessage = string.Empty; Hide(); ivoryCanvas.gameObject.SetActive(false); }
        else ivoryStatus.text = BistroBuilderInterfaceLanguage.Text(statusMessage);
        creating = false;
    }

    private Image Surface(Transform parent, string name, Color color, bool rounded = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>(); image.color = color;
        if (rounded) { image.sprite = roundedIvory; image.type = Image.Type.Sliced; }
        return image;
    }
    private TMP_Text Label(Transform parent, string name, string value, float x, float y, float w, float h,
        float size, bool heading = false, TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, x, y, w, h);
        var text = go.GetComponent<TextMeshProUGUI>();
        text.font = heading ? BistroBuilderTypography.Title : BistroBuilderTypography.Body;
        text.fontStyle = heading ? FontStyles.Bold : FontStyles.Normal; text.fontSize = size; text.enableAutoSizing = true; text.fontSizeMax = size; text.fontSizeMin = size * .8f; text.color = Ink; text.text = value; text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false;
        return text;
    }
    private Button ActionButton(Transform parent, string name, string text, float x, float y, float w, float h, UnityEngine.Events.UnityAction action)
    {
        Image image = Surface(parent, name, Color.white); Place(image.rectTransform, x, y, w, h);
        var outline = image.gameObject.AddComponent<Outline>(); outline.effectColor = new Color32(192, 176, 151, 255); outline.effectDistance = new Vector2(1, -1);
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.normalColor = new Color32(246, 234, 213, 255);
        colors.highlightedColor = new Color32(255, 240, 203, 255); colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color32(222, 197, 152, 255); colors.disabledColor = new Color32(218, 210, 194, 255);
        colors.fadeDuration = .12f; button.colors = colors;
        Label(image.transform, "Label", text, 0, 0, w, h, 26, false, TextAlignmentOptions.Center);
        button.onClick.AddListener(action);
        image.gameObject.AddComponent<BistroBuilderOpeningButtonFeedback>();
        return button;
    }
    private void ActionIcon(Transform parent, string name, BistroBuilderOpeningActionIcon.Shape shape, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(BistroBuilderOpeningActionIcon));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, x, y, w, h);
        go.GetComponent<BistroBuilderOpeningActionIcon>().Configure(shape);
    }
    private static void Place(RectTransform rect, float x, float y, float w, float h)
    { rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); }
    private static void Stretch(RectTransform rect)
    { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private static Sprite CreateIvoryRound(bool gold = false)
    {
        var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = "Opening rounded panel", filterMode = FilterMode.Bilinear };
        var pixels = new Color[4096];
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        { float dx = Mathf.Max(16 - x, x - 47, 0), dy = Mathf.Max(16 - y, y - 47, 0); Color tone = gold ? Color.Lerp(new Color32(191, 142, 83, 255), new Color32(255, 222, 171, 255), y / 63f) : Color.white;
          tone.a = Mathf.Clamp01(16 - Mathf.Sqrt(dx * dx + dy * dy)); pixels[y * 64 + x] = tone; }
        texture.SetPixels(pixels); texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(18, 18, 18, 18));
    }
    private void OnDestroy()
    {
        RestoreModalInputState();
        if (ivoryCanvas != null) Destroy(ivoryCanvas.gameObject);
        if (initialActionsCanvas != null) Destroy(initialActionsCanvas.gameObject);
        if (roundedIvory != null) { Destroy(roundedIvory.texture); Destroy(roundedIvory); }
        if (ivoryGold != null) { Destroy(ivoryGold.texture); Destroy(ivoryGold); }
        if (ivoryShade != null) Destroy(ivoryShade);
    }
}
