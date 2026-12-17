using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Shell definitivo del HUD 21A. Presentation pura: organiza accesos ya existentes,
/// muestra read-models globales y mantiene el restaurante como superficie principal.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bistro Builder/UI/Definitive HUD Shell")]
public sealed partial class BistroBuilderUiShell : MonoBehaviour
{
    public const string RuntimeRevision = "21A-UIUX-SHELL-V2.0";
    public const string RootName = "BB_UIUX_Shell";
    public const string TopBarName = "BB_UIUX_TopNavigation";
    public const string BottomBarName = "BB_UIUX_BottomOperations";
    public const string ActivityPanelName = "BB_UIUX_ActivityPanel";
    public const string ContextPanelName = "BB_UIUX_ContextPanel";
    public const string ServiceActionName = "BB_UIUX_ServiceAction";
    public const string SecondaryContextActionName = "BB_UIUX_SecondaryContextAction";
    public const string TertiaryContextActionName = "BB_UIUX_TertiaryContextAction";
    public bool HasManagementScreenOpen => IsAnyManagementScreenOpen() || (topPopup != null && topPopup.gameObject.activeSelf) || GetComponent<BistroBuilderOptionsScreen>()?.IsOpen == true;

    public float ContentTopInset(Canvas targetCanvas)
    {
        float scale = targetCanvas != null ? Mathf.Max(.01f, targetCanvas.scaleFactor) : 1f;
        if (topNavigation == null || !topNavigation.gameObject.activeInHierarchy) return 86f;
        var corners = new Vector3[4]; topNavigation.GetWorldCorners(corners);
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        float bottom = RectTransformUtility.WorldToScreenPoint(camera, corners[0]).y;
        return ((canvas != null ? canvas.pixelRect.height : Screen.height) - bottom) / scale + 12f;
    }

    private RestaurantEditModeService overlayEditMode;
    private CanvasGroup normalTimeDockGroup;

    private void ReconcileOverlayVisibility()
    {
        if (overlayEditMode == null) overlayEditMode = FindScene<RestaurantEditModeService>();
        if (normalTimeDockGroup == null)
        {
            var dock = GameObject.Find("BB_368B_TimeControlsDock");
            if (dock != null)
            {
                normalTimeDockGroup = dock.GetComponent<CanvasGroup>();
                if (normalTimeDockGroup == null) normalTimeDockGroup = dock.AddComponent<CanvasGroup>();
            }
        }
        if (normalTimeDockGroup != null)
        {
            bool visible = !(overlayEditMode != null && overlayEditMode.IsEditModeActive) && !BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking;
            normalTimeDockGroup.alpha = visible ? 1f : 0f;
            normalTimeDockGroup.interactable = normalTimeDockGroup.blocksRaycasts = visible;
        }
        // Panel owners may refresh later than navigation; enforce visibility at the end of the frame.
        if (activityPanel != null && (HasManagementScreenOpen || BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking))
            activityPanel.gameObject.SetActive(false);
    }

    private static readonly NavSpec[] Navigation =
    {
        new NavSpec("Actividad", null),
        new NavSpec("Personal", "OpenStaffButton"),
        new NavSpec("Carta", "OpenMenuPortfolio", "OpenMenuEditor"),
        new NavSpec("Inventario", "OpenInventoryWarehouse", "OpenInventoryPlanning"),
        new NavSpec("Proveedores", "OpenSuppliers"),
        new NavSpec("Reservas", "OpenReservationsButton"),
        new NavSpec("Economía", "OpenFinance"),
        new NavSpec("Marketing", "OpenMarketingButton"),
        new NavSpec("Reputación", "OpenReputationButton"),
    };
    private static readonly string[] ServiceLaunchers =
        { "OpenAdvancedOrdersButton", "OpenAdvancedKitchenButton", "OpenProgressionButton", "OpenWaiterOperations", "OpenEndOfDayOperations", "OpenFrontOfHouseOperations", "OpenScheduleButton" };

    [SerializeField] private RectTransform shellRoot;
    [SerializeField] private RectTransform topNavigation;
    [SerializeField] private RectTransform navContent;
    [SerializeField] private RectTransform bottomOperations;
    [SerializeField] private RectTransform bottomStatusContent;
    [SerializeField] private RectTransform activityPanel;
    [SerializeField] private TMP_Text activityText;
    [SerializeField] private TMP_Text cashText;
    [SerializeField] private TMP_Text satisfactionText;
    [SerializeField] private TMP_Text kitchenText;
    [SerializeField] private TMP_Text waitingText;
    [SerializeField] private TMP_Text bottomDateTimeText;
    [SerializeField] private RectTransform contextPanel;
    [SerializeField] private TMP_Text contextTitle;
    [SerializeField] private TMP_Text contextBody;
    [SerializeField] private Button serviceActionButton;
    [SerializeField] private TMP_Text serviceActionLabel;
    [SerializeField] private Button secondaryContextActionButton;
    [SerializeField] private TMP_Text secondaryContextActionLabel;
    [SerializeField] private Button tertiaryContextActionButton;
    [SerializeField] private TMP_Text tertiaryContextActionLabel;
    [SerializeField] private Button closeManagementButton;

    private readonly Dictionary<string, Button> proxyButtons =
        new Dictionary<string, Button>(StringComparer.Ordinal);
    private readonly List<string> recentActivity = new List<string>(8);
    private readonly List<BistroBuilderInventoryAlertSnapshot> inventoryAlerts =
        new List<BistroBuilderInventoryAlertSnapshot>(24);

    private Canvas canvas;
    private BistroBuilderUiDesignSystem designSystem;
    private BistroBuilderFinanceService finance;
    private BistroBuilderInventoryPlanningService inventoryPlanning;
    private BistroBuilderAdvancedKitchenService kitchen;
    private BistroBuilderAdvancedKitchenPlayerScreen kitchenScreen;
    private BistroBuilderAdvancedFrontOfHouseService frontOfHouse;
    private BistroBuilderCustomerExperienceTrackingService experience;
    private BistroBuilderTableContextActionService tableContextActions;
    private RestaurantEditInteractionController editController;
    private RestaurantServiceStateService serviceState;
    private BistroBuilderEndOfDayService endOfDay;
    private RestaurantSeatRegistry seatRegistry;
    private BistroBuilderEditRuntimeCoordinator editCoordinator;
    private BistroBuilderEditFinanceTariffTable editTariffs;
    private readonly List<BistroBuilderPricedEditEconomicLine> editPricingBuffer = new List<BistroBuilderPricedEditEconomicLine>(32);
    private float nextRefreshAt;
    private bool activityVisible = true;
    private bool subscribed;
    private bool tableSelectionSubscribed;
    private BistroBuilderTableSelectionController tableSelection;

    public string CurrentContextTitle => contextTitle != null ? contextTitle.text : string.Empty;
    public string CurrentContextBody => contextBody != null ? contextBody.text : string.Empty;

    private void Awake()
    {
        ResolveDependencies();
        EnsureShell();
        BindRuntime();
        ReconcileNavigation();
        RefreshReadModels();
    }

    private void OnEnable()
    {
        ResolveDependencies();
        EnsureShell();
        BindRuntime();
        ReconcileNavigation();
        RefreshReadModels();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        TickTopMenuInput();
        if (TickEditV2ConfirmationInput()) return;
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true && IsAnyManagementScreenOpen())
        {
            if (BistroBuilderManagementDropdown.TryConsumeEscape()) return;
            // Each native view dismisses its own dialog before returning to the restaurant.
            if (FindScene<BistroBuilderCartaView>()?.IsOpen != true &&
                FindScene<BistroBuilderMarketingView>()?.IsOpen != true &&
                FindScene<BistroBuilderEconomiaView>()?.IsOpen != true &&
                FindScene<BistroBuilderInventarioView>()?.IsOpen != true &&
                FindScene<BistroBuilderProveedoresView>()?.IsOpen != true &&
                FindScene<BistroBuilderReservasView>()?.IsOpen != true &&
                FindScene<BistroBuilderReputacionView>()?.IsOpen != true)
                CloseCurrentManagementScreen();
            return;
        }
        if (Time.unscaledTime < nextRefreshAt) return;
        ResolveDependencies();
        BindRuntime();
        ReconcileNavigation();
        RefreshReadModels();
        nextRefreshAt = Time.unscaledTime + 0.35f;
        RefreshIconNavigation();
    }

    public bool ValidateConfiguration(out string error)
    {
        ResolveDependencies();
        EnsureShell();
        if (canvas == null || shellRoot == null || topNavigation == null ||
            bottomOperations == null || activityPanel == null || contextPanel == null ||
            serviceActionButton == null || secondaryContextActionButton == null ||
            tertiaryContextActionButton == null)
        {
            error = "El shell 21A no pudo resolver su Canvas o sus superficies principales.";
            return false;
        }
        error = string.Empty;
        return true;
    }

    public bool TryOpenNavigationFromInterface(string label, out string error)
    {
        ResolveDependencies();
        EnsureShell();
        ReconcileNavigation();
        if (string.IsNullOrWhiteSpace(label) ||
            !proxyButtons.TryGetValue(label, out Button proxy) || proxy == null || !proxy.interactable)
        {
            error = "La sección no está disponible en este momento.";
            return false;
        }
        proxy.onClick.Invoke();
        error = string.Empty;
        return true;
    }

    public void EnsureShell()
    {
        ResolveDependencies();
        if (canvas == null) return;

        Transform existing = canvas.transform.Find(RootName);
        if (existing != null) shellRoot = existing as RectTransform;
        if (shellRoot == null)
        {
            GameObject root = NewUi(RootName, canvas.transform);
            shellRoot = root.GetComponent<RectTransform>();
            Stretch(shellRoot);
            shellRoot.SetAsLastSibling();
        }

        topNavigation = EnsureBar(shellRoot, TopBarName, true);
        bottomOperations = EnsureBar(shellRoot, BottomBarName, false);
        EnsureIconNavigationContent();
        EnsureBottomStatus();
        EnsureBottomDateTime();
        EnsureActivityPanel();
        EnsureContextPanel();
        EnsureIconNavigationButtons();
        EnsureServiceAction();
        EnsureSecondaryContextAction();
        EnsureTertiaryContextAction();
        EnsureEditModeChrome();
        EnsureModeSelector();
        ReconcileTimeDock();
        foreach (var panel in new[] { topNavigation, bottomOperations, activityPanel, contextPanel })
        {
            if (panel == topNavigation) continue;
            var image = panel.GetComponent<Image>();
            image.color = panel == topNavigation ? BistroBuilderUiTokens.Background : BistroBuilderUiTokens.Surface1;
            BistroBuilderSurface.Apply(image, BistroBuilderSurfaceLevel.Panel, true);
        }

        if (designSystem != null) designSystem.ApplyAllNow(true);
    }

    private RectTransform EnsureBar(RectTransform parent, string name, bool top)
    {
        Transform found = parent.Find(name);
        RectTransform rect = found as RectTransform;
        if (rect == null)
        {
            GameObject go = NewUi(name, parent);
            rect = go.GetComponent<RectTransform>();
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.09f, 0.13f, 0.12f, 0.94f);
            image.raycastTarget = true;
        }
        rect.anchorMin = top ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
        rect.anchorMax = top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rect.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, top ? 64f : 64f);
        return rect;
    }

    private void EnsureNavigationContent()
    {
        Transform found = topNavigation.Find("NavigationContent");
        navContent = found as RectTransform;
        if (navContent == null)
        {
            GameObject go = NewUi("NavigationContent", topNavigation);
            navContent = go.GetComponent<RectTransform>();
            HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 8, 8);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
        }
        Stretch(navContent);
    }

    private void EnsureNavigationButtons()
    {
        EnsureBrandLabel();
        for (int i = 0; i < Navigation.Length; i++)
        {
            NavSpec spec = Navigation[i];
            string key = "BBNav_" + Sanitize(spec.Label);
            Button proxy = EnsureButton(navContent, key, spec.Label, 92f);
            proxyButtons[spec.Label] = proxy;
        }
        Button edit = EnsureButton(navContent, "BBNav_Edicion", "Edición", 112f);
        proxyButtons["Edición"] = edit;
        closeManagementButton = EnsureButton(navContent, "BBNav_Cerrar", "Cerrar", 80f);
    }

    private void EnsureBrandLabel()
    {
        Transform found = navContent.Find("Brand");
        TMP_Text label = found != null ? found.GetComponent<TMP_Text>() : null;
        if (label == null)
        {
            GameObject go = NewUi("Brand", navContent);
            label = go.AddComponent<TextMeshProUGUI>();
            LayoutElement element = go.AddComponent<LayoutElement>();
            element.minWidth = 178f;
            element.preferredWidth = 178f;
            element.flexibleWidth = 0f;
        }
        label.text = "BISTRO BUILDER";
        label.fontSize = 19f;
        label.fontStyle = FontStyles.Bold;
        label.color = BistroBuilderUiTokens.ContentLight;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
    }

    private void EnsureBottomStatus()
    {
        Transform found = bottomOperations.Find("StatusContent");
        bottomStatusContent = found as RectTransform;
        if (bottomStatusContent == null)
        {
            GameObject go = NewUi("StatusContent", bottomOperations);
            bottomStatusContent = go.GetComponent<RectTransform>();
            HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 250, 8, 8);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
        }
        Stretch(bottomStatusContent);

        cashText = EnsureStatusPill("Cash", "Caja —", 150f);
        satisfactionText = EnsureStatusPill("Satisfaction", "Satisfacción —", 170f);
        kitchenText = EnsureStatusPill("Kitchen", "Cocina —", 150f);
        waitingText = EnsureStatusPill("Waiting", "Espera: 0 clientes", 165f);
    }

    private void EnsureBottomDateTime()
    {
        Transform found = bottomOperations.Find("BottomDateTime");
        GameObject go = found != null ? found.gameObject : NewUi("BottomDateTime", bottomOperations);
        bottomDateTimeText = go.GetComponent<TMP_Text>();
        if (bottomDateTimeText == null) bottomDateTimeText = go.AddComponent<TextMeshProUGUI>();
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-418f, 0f);
        rect.sizeDelta = new Vector2(220f, 44f);
        bottomDateTimeText.fontSize = 13f;
        bottomDateTimeText.color = BistroBuilderUiTokens.TextPrimary;
        bottomDateTimeText.alignment = TextAlignmentOptions.MidlineRight;
        bottomDateTimeText.raycastTarget = false;
    }

    private TMP_Text EnsureStatusPill(string name, string value, float width)
    {
        Transform found = bottomStatusContent.Find(name);
        GameObject container = found != null ? found.gameObject : NewUi(name, bottomStatusContent);
        Image image = container.GetComponent<Image>();
        if (image == null) image = container.AddComponent<Image>();
        image.color = new Color(0.17f, 0.23f, 0.21f, 0.96f);
        image.raycastTarget = false;

        LayoutElement element = container.GetComponent<LayoutElement>();
        if (element == null) element = container.AddComponent<LayoutElement>();
        element.minWidth = width;
        element.preferredWidth = width;
        element.flexibleWidth = 0f;

        Transform labelTransform = container.transform.Find("Label");
        TMP_Text text = labelTransform != null ? labelTransform.GetComponent<TMP_Text>() : null;
        if (text == null)
        {
            GameObject label = NewUi("Label", container.transform);
            text = label.AddComponent<TextMeshProUGUI>();
            Stretch(label.GetComponent<RectTransform>());
        }        text.text = value;
        text.fontSize = 14f;
        text.color = BistroBuilderUiTokens.TextPrimary;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private void EnsureActivityPanel()
    {
        Transform found = shellRoot.Find(ActivityPanelName);
        activityPanel = found as RectTransform;
        if (activityPanel == null)
        {
            GameObject panel = NewUi(ActivityPanelName, shellRoot);
            activityPanel = panel.GetComponent<RectTransform>();
            Image image = panel.AddComponent<Image>();
            image.color = new Color(0.09f, 0.13f, 0.12f, 0.90f);
            image.raycastTarget = true;
        }

        activityPanel.anchorMin = new Vector2(0f, 1f);
        activityPanel.anchorMax = new Vector2(0f, 1f);
        activityPanel.pivot = new Vector2(0f, 1f);
        activityPanel.anchoredPosition = new Vector2(12f, -76f);
        activityPanel.sizeDelta = new Vector2(284f, 176f);

        var activityHeading = HeaderLabel(activityPanel, "ActivityHeading", "Actividad", 24);
        BistroBuilderTypography.Apply(activityHeading, BistroBuilderUiStyleRole.Heading);
        PlaceHeader(activityHeading.rectTransform, 16, 14, 252, 36);

        Transform textTransform = activityPanel.Find("ActivityText");
        activityText = textTransform != null ? textTransform.GetComponent<TMP_Text>() : null;
        if (activityText == null)
        {
            GameObject go = NewUi("ActivityText", activityPanel);
            activityText = go.AddComponent<TextMeshProUGUI>();
            RectTransform rect = go.GetComponent<RectTransform>();
            Stretch(rect);
            rect.offsetMin = new Vector2(16f, 16f);
            rect.offsetMax = new Vector2(-16f, -56f);
        }
        activityText.fontSize = 13.5f;
        activityText.color = BistroBuilderUiTokens.TextPrimary;
        activityText.alignment = TextAlignmentOptions.TopLeft;
        activityText.textWrappingMode = TextWrappingModes.Normal;
        activityText.raycastTarget = false;
    }

    private void EnsureContextPanel()
    {
        Transform found = shellRoot.Find(ContextPanelName);
        contextPanel = found as RectTransform;
        if (contextPanel == null)
        {
            GameObject panel = NewUi(ContextPanelName, shellRoot);
            contextPanel = panel.GetComponent<RectTransform>();
            Image image = panel.AddComponent<Image>();
            image.color = new Color(0.09f, 0.13f, 0.12f, 0.90f);
            image.raycastTarget = true;
        }
        contextPanel.anchorMin = new Vector2(1f, 0f);
        contextPanel.anchorMax = new Vector2(1f, 1f);
        contextPanel.pivot = new Vector2(1f, 0.5f);
        contextPanel.anchoredPosition = new Vector2(-12f, 0f);
        contextPanel.sizeDelta = new Vector2(304f, -152f);
        Transform titleTransform = contextPanel.Find("Title");
        contextTitle = titleTransform != null ? titleTransform.GetComponent<TMP_Text>() : null;
        if (contextTitle == null)
        {
            GameObject title = NewUi("Title", contextPanel);
            contextTitle = title.AddComponent<TextMeshProUGUI>();
            RectTransform rect = contextTitle.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f); rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(-32f, 52f);
        }
        contextTitle.text = "Contexto";
        contextTitle.fontSize = 18f; contextTitle.fontStyle = FontStyles.Bold;
        contextTitle.color = BistroBuilderUiTokens.ContentLight;
        contextTitle.alignment = TextAlignmentOptions.MidlineLeft;
        contextTitle.raycastTarget = false;

        Transform bodyTransform = contextPanel.Find("Body");
        contextBody = bodyTransform != null ? bodyTransform.GetComponent<TMP_Text>() : null;
        if (contextBody == null)
        {
            GameObject body = NewUi("Body", contextPanel);
            contextBody = body.AddComponent<TextMeshProUGUI>();
            RectTransform rect = contextBody.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(16f, 16f); rect.offsetMax = new Vector2(-16f, -58f);
        }
        contextBody.fontSize = 13.5f;
        contextBody.color = BistroBuilderUiTokens.TextPrimary;
        contextBody.alignment = TextAlignmentOptions.TopLeft;
        contextBody.textWrappingMode = TextWrappingModes.Normal;
        contextBody.raycastTarget = false;
    }

    private void EnsureServiceAction()
    {
        Transform found = bottomOperations.Find(ServiceActionName);
        serviceActionButton = found != null ? found.GetComponent<Button>() : null;
        if (serviceActionButton == null)
        {
            GameObject go = NewUi(ServiceActionName, bottomOperations);
            Image image = go.AddComponent<Image>(); image.color = BistroBuilderUiTokens.Primary;
            serviceActionButton = go.AddComponent<Button>();
            serviceActionButton.colors = BistroBuilderUiTokens.ButtonColors(BistroBuilderUiTokens.Primary, BistroBuilderUiTokens.PrimaryHover, BistroBuilderUiTokens.PrimaryPressed);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f); rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f); rect.anchoredPosition = new Vector2(-588f, 0f);
            rect.sizeDelta = new Vector2(220f, 44f);
            GameObject labelGo = NewUi("Label", go.transform);
            serviceActionLabel = labelGo.AddComponent<TextMeshProUGUI>();
            Stretch(serviceActionLabel.rectTransform);
            serviceActionLabel.fontSize = 14f; serviceActionLabel.fontStyle = FontStyles.Bold;
            serviceActionLabel.alignment = TextAlignmentOptions.Center;
            serviceActionLabel.color = BistroBuilderUiTokens.ContentLight;
            serviceActionLabel.raycastTarget = false;
        }
        else
        {
            Transform label = serviceActionButton.transform.Find("Label");
            serviceActionLabel = label != null ? label.GetComponent<TMP_Text>() : null;
        }

        RectTransform actionRect = serviceActionButton.transform as RectTransform;
        if (actionRect != null)
        {
            actionRect.anchorMin = new Vector2(1f, 0.5f);
            actionRect.anchorMax = new Vector2(1f, 0.5f);
            actionRect.pivot = new Vector2(1f, 0.5f);
            actionRect.anchoredPosition = new Vector2(-588f, 0f);
            actionRect.sizeDelta = new Vector2(220f, 44f);
        }

        serviceActionButton.onClick.RemoveAllListeners();
        serviceActionButton.onClick.AddListener(HandleServiceActionClicked);
    }

    private void EnsureSecondaryContextAction()
    {
        Transform found = bottomOperations.Find(SecondaryContextActionName);
        secondaryContextActionButton = found != null ? found.GetComponent<Button>() : null;
        if (secondaryContextActionButton == null)
        {
            GameObject go = NewUi(SecondaryContextActionName, bottomOperations);
            Image image = go.AddComponent<Image>();
            image.color = BistroBuilderUiTokens.Primary;
            secondaryContextActionButton = go.AddComponent<Button>();
            secondaryContextActionButton.colors = BistroBuilderUiTokens.ButtonColors(
                BistroBuilderUiTokens.Primary,
                BistroBuilderUiTokens.PrimaryHover,
                BistroBuilderUiTokens.PrimaryPressed);
            GameObject labelGo = NewUi("Label", go.transform);
            secondaryContextActionLabel = labelGo.AddComponent<TextMeshProUGUI>();
            Stretch(secondaryContextActionLabel.rectTransform);
            secondaryContextActionLabel.fontSize = 14f;
            secondaryContextActionLabel.fontStyle = FontStyles.Bold;
            secondaryContextActionLabel.alignment = TextAlignmentOptions.Center;
            secondaryContextActionLabel.color = BistroBuilderUiTokens.ContentLight;
            secondaryContextActionLabel.raycastTarget = false;
        }
        else
        {
            Transform label = secondaryContextActionButton.transform.Find("Label");
            secondaryContextActionLabel = label != null ? label.GetComponent<TMP_Text>() : null;
        }

        PositionBottomAction(secondaryContextActionButton, 820f);
        secondaryContextActionButton.onClick.RemoveAllListeners();
        secondaryContextActionButton.onClick.AddListener(HandleExplainDelayClicked);
        secondaryContextActionButton.gameObject.SetActive(false);
    }

    private void EnsureTertiaryContextAction()
    {
        Transform found = bottomOperations.Find(TertiaryContextActionName);
        tertiaryContextActionButton =
            found != null ? found.GetComponent<Button>() : null;
        if (tertiaryContextActionButton == null)
        {
            GameObject go = NewUi(TertiaryContextActionName, bottomOperations);
            Image image = go.AddComponent<Image>();
            image.color = BistroBuilderUiTokens.Critical;
            tertiaryContextActionButton = go.AddComponent<Button>();
            tertiaryContextActionButton.colors =
                BistroBuilderUiTokens.ButtonColors(
                    BistroBuilderUiTokens.Critical,
                    BistroBuilderUiTokens.Terracotta,
                    BistroBuilderUiTokens.Critical
                );
            GameObject labelGo = NewUi("Label", go.transform);
            tertiaryContextActionLabel =
                labelGo.AddComponent<TextMeshProUGUI>();
            Stretch(tertiaryContextActionLabel.rectTransform);
            tertiaryContextActionLabel.fontSize = 14f;
            tertiaryContextActionLabel.fontStyle = FontStyles.Bold;
            tertiaryContextActionLabel.alignment =
                TextAlignmentOptions.Center;
            tertiaryContextActionLabel.color =
                BistroBuilderUiTokens.ContentLight;
            tertiaryContextActionLabel.raycastTarget = false;
        }
        else
        {
            Transform label =
                tertiaryContextActionButton.transform.Find("Label");
            tertiaryContextActionLabel =
                label != null ? label.GetComponent<TMP_Text>() : null;
        }

        PositionBottomAction(tertiaryContextActionButton, 1052f);
        tertiaryContextActionButton.onClick.RemoveAllListeners();
        tertiaryContextActionButton.onClick.AddListener(
            HandleApologyClicked
        );
        tertiaryContextActionButton.gameObject.SetActive(false);
    }

    private void LayoutContextActions(
        bool showAccelerate,
        bool showExplainDelay,
        bool showApology)
    {
        float rightOffset = 588f;

        if (showAccelerate)
        {
            PositionBottomAction(serviceActionButton, rightOffset);
            rightOffset += 232f;
        }

        if (showExplainDelay)
        {
            PositionBottomAction(
                secondaryContextActionButton,
                rightOffset
            );
            rightOffset += 232f;
        }

        if (showApology)
        {
            PositionBottomAction(
                tertiaryContextActionButton,
                rightOffset
            );
        }
    }

    private static void PositionBottomAction(Button button, float rightOffset)
    {
        if (button == null) return;
        RectTransform rect = button.transform as RectTransform;
        if (rect == null) return;
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-rightOffset, 0f);
        rect.sizeDelta = new Vector2(220f, 44f);
    }

    private void ReconcileNavigation()
    {
        if (canvas == null || navContent == null) return;
        // A single traversal instead of rescanning every button for each
        // alternative name of each tab. Preserve first match and name priority.
        legacyByName.Clear();
        var scene = gameObject.scene;
        foreach (var candidate in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (candidate == null) continue;
            string key = candidate.name;
            if (!launcherNames.Contains(key) || candidate.gameObject.scene != scene ||
                candidate.transform.IsChildOf(shellRoot)) continue;
            if (!legacyByName.ContainsKey(key)) legacyByName.Add(key, candidate);
            SuppressLegacyLauncher(candidate);
        }

        for (int i = 0; i < Navigation.Length; i++)
        {
            NavSpec spec = Navigation[i];
            if (!proxyButtons.TryGetValue(spec.Label, out Button proxy) || proxy == null) continue;
            proxy.onClick.RemoveAllListeners();

            if (spec.TargetNames == null || spec.TargetNames.Length == 0)
            {
                proxy.interactable = true;
                proxy.onClick.AddListener(() =>
                {
                    if (GetComponent<BistroBuilderActividadView>() != null) { NavigateApprovedActivity(); return; }
                    if (!TryCloseManagementScreensBeforeOpening("Actividad")) return;
                    selectedNavigation = "Actividad"; activityVisible = true;
                    if (activityPanel != null) activityPanel.gameObject.SetActive(HasMeaningfulActivity());
                    RefreshIconNavigation();
                });
                continue;
            }

            Button legacy = null;
            foreach (string key in spec.TargetNames)
                if (legacyByName.TryGetValue(key, out legacy)) break;

            string capturedLabel = spec.Label;
            if (HasDirectNavigation(capturedLabel))
            {
                proxy.interactable = true;
                proxy.onClick.AddListener(() => OpenDirectNavigation(capturedLabel));
            }
            else if (legacy != null)
            {
                proxy.interactable = legacy.interactable;
                Button captured = legacy;
                proxy.onClick.AddListener(() => captured.onClick.Invoke());
            }
            else
            {
                proxy.interactable = false;
            }
        }

        if (proxyButtons.TryGetValue("Edición", out Button editProxy) && editProxy != null)
        {
            editProxy.onClick.RemoveAllListeners();
            editProxy.interactable = editController != null;
            editProxy.onClick.AddListener(HandleEditModeClicked);
        }

        if (closeManagementButton != null)
        {
            closeManagementButton.onClick.RemoveAllListeners();
            closeManagementButton.interactable = IsAnyManagementScreenOpen();
            closeManagementButton.onClick.AddListener(() =>
            {
                if (topPopup != null) topPopup.gameObject.SetActive(false);
                CloseCurrentManagementScreen();
            });
        }
    }

    private static bool HasDirectNavigation(string label)
    {
        switch (label)
        {
            case "Personal": return FindScene<BistroBuilderStaffPlayerScreen>() != null;
            case "Carta":
                return FindScene<BistroBuilderMenuPortfolioRuntimeView>() != null ||
                    FindScene<BistroBuilderMenuEditorRuntimeView>() != null;
            case "Inventario":
                return FindScene<BistroBuilderInventoryWarehouseRuntimeView>() != null ||
                    FindScene<BistroBuilderInventoryPlanningRuntimeView>() != null;
            case "Proveedores": return FindScene<BistroBuilderSupplierPlayerRuntimeView>() != null;
            case "Reservas": return FindScene<BistroBuilderReservationPlayerScreen>() != null;
            case "Economía": return FindScene<BistroBuilderFinanceRuntimeView>() != null;
            case "Marketing": return FindScene<BistroBuilderMarketingPlayerScreen>() != null;
            case "Reputación": return FindScene<BistroBuilderReputationPlayerScreen>() != null;
            case "Progreso": return FindScene<BistroBuilderProgressionPlayerScreen>() != null;
            default: return false;
        }
    }

    private void OpenDirectNavigation(string label)
    {
        if (!TryCloseManagementScreensBeforeOpening(label)) return;

        string error = string.Empty;
        bool opened = false;
        switch (label)
        {
            case "Personal":
                var staff = FindScene<BistroBuilderStaffPlayerScreen>();
                if (staff != null) { staff.Show(); opened = staff.IsVisible; }
                break;
            case "Carta":
                var approvedCarta = FindScene<BistroBuilderMenuPortfolioRuntimeView>();
                opened = approvedCarta != null && approvedCarta.TryOpen(out error);
                break;
            case "Inventario":
                var warehouse = FindScene<BistroBuilderInventoryWarehouseRuntimeView>();
                opened = warehouse != null && warehouse.TryOpenFromInterface(out error);
                if (!opened)
                {
                    var planning = FindScene<BistroBuilderInventoryPlanningRuntimeView>();
                    if (planning != null) opened = planning.TryOpenFromInterface(out error);
                }
                break;
            case "Proveedores":
                var suppliers = FindScene<BistroBuilderSupplierPlayerRuntimeView>();
                opened = suppliers != null && suppliers.TryOpenFromInterface(out error);
                break;
            case "Reservas":
                var reservations = FindScene<BistroBuilderReservationPlayerScreen>();
                if (reservations != null) { reservations.Show(); opened = reservations.IsVisible; }
                break;
            case "Economía":
                var financeView = FindScene<BistroBuilderFinanceRuntimeView>();
                opened = financeView != null && financeView.TryOpenFromInterface(out error);
                break;
            case "Marketing":
                var marketing = FindScene<BistroBuilderMarketingPlayerScreen>();
                if (marketing != null) { marketing.Show(); opened = marketing.IsVisible; }
                break;
            case "Reputación":
                var reputation = FindScene<BistroBuilderReputationPlayerScreen>();
                if (reputation != null) { reputation.Show(); opened = reputation.IsVisible; }
                break;
            case "Progreso":
                var progression = FindScene<BistroBuilderProgressionPlayerScreen>();
                if (progression != null) { progression.Show(); opened = progression.IsVisible; }
                break;
        }

        if (opened) { selectedNavigation = label; RefreshIconNavigation(); }
        if (!opened)
        {
            if (string.IsNullOrWhiteSpace(error)) error = "La pantalla todavía no está disponible.";
            AddActivity(label + " · " + error);
            RefreshActivityText();
        }
    }

    private bool TryCloseManagementScreensBeforeOpening(string nextLabel)
    {
        // Approved management forms and confirmations retain their input gate.
        var inventory03 = FindScene<BistroBuilderInventarioView>();
        if (nextLabel != "Inventario" && inventory03 != null && !inventory03.TryCloseForNavigation()) return false;
        var suppliers04 = FindScene<BistroBuilderProveedoresView>();
        if (nextLabel != "Proveedores" && suppliers04 != null && !suppliers04.TryCloseForNavigation()) return false;
        var reservations05 = FindScene<BistroBuilderReservasView>();
        if (nextLabel != "Reservas" && reservations05 != null && !reservations05.TryCloseForNavigation()) return false;
        var approvedOptions = GetComponent<BistroBuilderOptionsScreen>();
        if (approvedOptions != null && approvedOptions.IsOpen && !approvedOptions.TryCloseForNavigation()) return false;
        var carta = FindScene<BistroBuilderMenuPortfolioRuntimeView>();
        if (carta != null && carta.IsOpen && nextLabel != "Carta")
        {
            carta.Close();
            if (carta.IsOpen) return false;
        }
        var editor = FindScene<BistroBuilderMenuEditorRuntimeView>();
        if (editor != null && editor.IsOpen && nextLabel != "Carta")
        {
            editor.RequestCloseFromInterface();
            if (editor.IsOpen) return false;
        }
        CloseSimpleManagementScreens(nextLabel);
        return true;
    }

    private void CloseSimpleManagementScreens(string exceptLabel = null)
    {
        BistroBuilderOperationalPanel.CloseAll();
        FindScene<BistroBuilderAdvancedOrderPlayerScreen>()?.Hide();
        FindScene<BistroBuilderAdvancedKitchenPlayerScreen>()?.Hide();
        FindScene<BistroBuilderAdvancedWaiterPlayerScreen>()?.Hide();
        FindScene<BistroBuilderAdvancedFrontOfHousePlayerScreen>()?.Hide();
        FindScene<BistroBuilderEndOfDayPlayerScreen>()?.Hide();
        FindScene<BistroBuilderStaffSchedulePlayerScreen>()?.Hide();
        var staff = FindScene<BistroBuilderStaffPlayerScreen>();
        if (staff != null && staff.IsVisible && exceptLabel != "Personal") staff.Hide();
        var portfolio = FindScene<BistroBuilderMenuPortfolioRuntimeView>();
        if (portfolio != null && portfolio.IsOpen && exceptLabel != "Carta") portfolio.Close();
        var warehouse = FindScene<BistroBuilderInventoryWarehouseRuntimeView>();
        if (warehouse != null && warehouse.IsOpen && exceptLabel != "Inventario") warehouse.Close();
        var planning = FindScene<BistroBuilderInventoryPlanningRuntimeView>();
        if (planning != null && planning.IsOpen && exceptLabel != "Inventario") planning.Close();
        var suppliers = FindScene<BistroBuilderSupplierPlayerRuntimeView>();
        if (suppliers != null && suppliers.IsOpen && exceptLabel != "Proveedores") suppliers.Close();
        var reservations = FindScene<BistroBuilderReservationPlayerScreen>();
        if (reservations != null && reservations.IsVisible && exceptLabel != "Reservas") reservations.Hide();
        var financeView = FindScene<BistroBuilderFinanceRuntimeView>();
        if (financeView != null && financeView.IsOpen && exceptLabel != "Economía") financeView.Close();
        var marketing = FindScene<BistroBuilderMarketingPlayerScreen>();
        if (marketing != null && marketing.IsVisible && exceptLabel != "Marketing") marketing.Hide();
        var reputation = FindScene<BistroBuilderReputationPlayerScreen>();
        if (reputation != null && reputation.IsVisible && exceptLabel != "Reputación") reputation.Hide();
        var progression = FindScene<BistroBuilderProgressionPlayerScreen>();
        if (progression != null && progression.IsVisible && exceptLabel != "Progreso") progression.Hide();
    }

    private bool IsAnyManagementScreenOpen()
    {
        if (BistroBuilderOperationalPanel.AnyOpen || FindScene<BistroBuilderAdvancedOrderPlayerScreen>()?.IsOpen == true ||
            FindScene<BistroBuilderAdvancedKitchenPlayerScreen>()?.IsOpen == true ||
            FindScene<BistroBuilderAdvancedWaiterPlayerScreen>()?.IsOpen == true ||
            FindScene<BistroBuilderAdvancedFrontOfHousePlayerScreen>()?.IsOpen == true ||
            FindScene<BistroBuilderEndOfDayPlayerScreen>()?.IsOpen == true ||
            FindScene<BistroBuilderStaffSchedulePlayerScreen>()?.IsVisible == true) return true;
        var editor = FindScene<BistroBuilderMenuEditorRuntimeView>();
        if (editor != null && editor.IsOpen) return true;
        var portfolio = FindScene<BistroBuilderMenuPortfolioRuntimeView>();
        if (portfolio != null && portfolio.IsOpen) return true;
        var warehouse = FindScene<BistroBuilderInventoryWarehouseRuntimeView>();
        if (warehouse != null && warehouse.IsOpen) return true;
        var planning = FindScene<BistroBuilderInventoryPlanningRuntimeView>();
        if (planning != null && planning.IsOpen) return true;
        var suppliers = FindScene<BistroBuilderSupplierPlayerRuntimeView>();
        if (suppliers != null && suppliers.IsOpen) return true;
        var financeView = FindScene<BistroBuilderFinanceRuntimeView>();
        if (financeView != null && financeView.IsOpen) return true;
        var staff = FindScene<BistroBuilderStaffPlayerScreen>();
        if (staff != null && staff.IsVisible) return true;
        var reservations = FindScene<BistroBuilderReservationPlayerScreen>();
        if (reservations != null && reservations.IsVisible) return true;
        var marketing = FindScene<BistroBuilderMarketingPlayerScreen>();
        if (marketing != null && marketing.IsVisible) return true;
        var reputation = FindScene<BistroBuilderReputationPlayerScreen>();
        if (reputation != null && reputation.IsVisible) return true;
        var progression = FindScene<BistroBuilderProgressionPlayerScreen>();
        return progression != null && progression.IsVisible;
    }

    private void CloseCurrentManagementScreen()
    {
        var editor = FindScene<BistroBuilderMenuEditorRuntimeView>();
        if (editor != null && editor.IsOpen) { editor.RequestCloseFromInterface(); return; }
        CloseSimpleManagementScreens();
    }
    private Button FindLegacyLauncher(string[] names, Button[] buttons)
    {
        for (int n = 0; n < names.Length; n++)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                Button candidate = buttons[i];
                if (candidate == null || candidate.gameObject.scene != gameObject.scene || candidate.transform.IsChildOf(shellRoot)) continue;
                if (string.Equals(candidate.name, names[n], StringComparison.Ordinal)) return candidate;
            }
        }
        return null;
    }

    private readonly Dictionary<string, Button> legacyByName = new Dictionary<string, Button>(StringComparer.Ordinal);
    private static readonly HashSet<string> launcherNames = BuildLauncherNames();

    private static HashSet<string> BuildLauncherNames()
    {
        var names = new HashSet<string>(ServiceLaunchers, StringComparer.Ordinal);
        foreach (var spec in Navigation)
            if (spec.TargetNames != null) names.UnionWith(spec.TargetNames);
        return names;
    }

    private static void SuppressLegacyLauncher(Button target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null) group = target.gameObject.AddComponent<CanvasGroup>();
        if (group.alpha != 0f) group.alpha = 0f;
        if (group.interactable) group.interactable = false;
        if (group.blocksRaycasts) group.blocksRaycasts = false;
    }

    private void ToggleActivityPanel()
    {
        activityVisible = !activityVisible;
        if (activityPanel != null) activityPanel.gameObject.SetActive(activityVisible && HasMeaningfulActivity());
    }

    private void HandleEditModeClicked()
    {
        if (editController == null) return;
        RestaurantEditModeService editMode =
            UnityEngine.Object.FindFirstObjectByType<RestaurantEditModeService>(FindObjectsInactive.Include);
        if (editMode != null && editMode.IsEditModeActive)
            editController.TryExitEditMode(false);
        else
            editController.TryEnterEditMode();
    }

    private void RefreshReadModels()
    {
        RestaurantEditModeService editMode = FindScene<RestaurantEditModeService>();
        bool editing = editMode != null && editMode.IsEditModeActive;
        bool managing = IsAnyManagementScreenOpen() || GetComponent<BistroBuilderOptionsScreen>()?.IsOpen == true;
        RefreshEditModeChrome(editing, managing);
        RefreshModeSelector(editing, managing);
        bool hasActivity = HasMeaningfulActivity();
        if (activityPanel != null) activityPanel.gameObject.SetActive(!editing && !managing && activityVisible && hasActivity);
        RestaurantTable selectedTable = !editing && !managing && tableSelection != null ? tableSelection.SelectedTable : null;
        if (contextPanel != null) contextPanel.gameObject.SetActive(selectedTable != null);
        if (bottomStatusContent != null) bottomStatusContent.gameObject.SetActive(!editing && !managing);
        if (cashText != null)
        {
            cashText.text = finance != null
                ? (editing ? "Presupuesto  " : "Caja  ") + BistroBuilderFinanceUiFormat.Money(finance.CurrentBalanceCents)
                : (editing ? "Presupuesto  —" : "Caja  —");
        }

        if (satisfactionText != null)
        {
            if (editing)
            {
                satisfactionText.text = ResolveEditCostText();
            }
            else
            {
            int satisfaction = experience != null
                ? experience.LastRecordedSatisfactionBasisPoints : 0;
            satisfactionText.text = satisfaction > 0
                ? "Satisfacción  " + (satisfaction / 100f).ToString("0") + "%"
                : "Satisfacción  —";
            }
        }

        if (kitchenText != null)
        {
            if (editing)
            {
                kitchenText.text = "Aforo  " + (seatRegistry != null ? seatRegistry.RegisteredSeatCount : 0);
                kitchenText.color = BistroBuilderUiTokens.TextPrimary;
            }
            else
            {
            kitchenText.text = "Cocina  " + KitchenLabel(kitchen != null
                ? kitchen.LoadState : BistroBuilderKitchenLoadState.Fluid);
            kitchenText.color = KitchenColor(kitchen != null
                ? kitchen.LoadState : BistroBuilderKitchenLoadState.Fluid);
            }
        }

        if (waitingText != null)
        {
            if (editing)
            {
                waitingText.text = "Edición  fuera de servicio";
                waitingText.color = BistroBuilderUiTokens.TextPrimary;
            }
            else
            {
            int waiting = ResolveWaitingClientCount();
            waitingText.text = "Espera: " + waiting + " clientes";
            waitingText.color = waiting > 0 ? BistroBuilderUiTokens.Attention : BistroBuilderUiTokens.TextPrimary;
            }
        }
        RefreshActivityText();
        RefreshContextAndServiceAction();
    }

    private string ResolveEditCostText()
    {
        BistroBuilderEditorV2RenovationSession renovation =
            FindScene<BistroBuilderEditorV2RenovationSession>();
        if (renovation != null && renovation.IsActive)
        {
            if (!renovation.HasPendingChanges)
                return "Coste cambios  0";
            if (renovation.TryGetSnapshot(
                    out BistroBuilderEditorV2RenovationSnapshot snapshot,
                    out _))
            {
                return "Coste cambios  " +
                       BistroBuilderFinanceUiFormat.Money(snapshot.totalSignedCostCents);
            }
            return "Coste cambios  —";
        }

        if (editCoordinator == null || !editCoordinator.HasSession || !editCoordinator.IsDirty)
            return "Coste cambios  0";
        if (editTariffs == null) return "Coste cambios  —";
        BistroBuilderEditEconomicProposal proposal = BistroBuilderEditEconomicProposalBuilder.Build(editCoordinator.Session);
        if (!BistroBuilderEditFinancePricingPolicy.TryPrice(proposal, editTariffs.Rates, editPricingBuffer,
            out long creditCents, out long debitCents, out _)) return "Coste cambios  —";
        long net = debitCents - creditCents;
        return "Coste cambios  " + BistroBuilderFinanceUiFormat.Money(net);
    }

    private void RefreshContextAndServiceAction()
    {
        RestaurantEditModeService editMode = FindScene<RestaurantEditModeService>();
        bool editing = editMode != null && editMode.IsEditModeActive;

        if (!editing && TryRefreshKitchenContextActions())
        {
            if (contextPanel != null) contextPanel.gameObject.SetActive(false);
            return;
        }

        RestaurantTable selected = !editing && !HasManagementScreenOpen && tableSelection != null ? tableSelection.SelectedTable : null;
        if (contextPanel != null) contextPanel.gameObject.SetActive(selected != null);

        if (selected != null)
        {
            BistroBuilderServiceWaitContextActionSnapshot
                serviceWaitSnapshot = default;
            bool hasServiceWaitSnapshot =
                tableContextActions != null &&
                tableContextActions.TryGetActiveWaitSnapshot(
                    selected,
                    out serviceWaitSnapshot
                );

            BistroBuilderBillContextActionSnapshot billSnapshot = default;
            bool hasBillSnapshot = tableContextActions != null &&
                tableContextActions.TryGetBillSnapshot(
                    selected,
                    out billSnapshot
                );

            BistroBuilderApologyContextActionSnapshot apologySnapshot =
                default;
            bool hasApologySnapshot = tableContextActions != null &&
                tableContextActions.TryGetApologySnapshot(
                    selected,
                    out apologySnapshot
                );

            if (contextTitle != null)
                contextTitle.text = "Mesa " + selected.TableId;
            if (contextBody != null)
            {
                contextBody.text = BuildSelectedTableContext(
                    selected,
                    hasServiceWaitSnapshot,
                    serviceWaitSnapshot,
                    hasBillSnapshot,
                    billSnapshot,
                    hasApologySnapshot,
                    apologySnapshot
                );
            }

            bool showAccelerate =
                hasBillSnapshot && billSnapshot.CanAccelerate;
            bool showExplainDelay =
                hasServiceWaitSnapshot &&
                serviceWaitSnapshot.CanExplainDelay;
            bool showApology =
                hasApologySnapshot && apologySnapshot.CanApologize;

            LayoutContextActions(
                showAccelerate,
                showExplainDelay,
                showApology
            );

            if (serviceActionButton != null && serviceActionLabel != null)
            {
                serviceActionButton.gameObject.SetActive(showAccelerate);
                serviceActionButton.interactable = showAccelerate;
                serviceActionLabel.text = "AGILIZAR CUENTA";

                Image actionImage = serviceActionButton.targetGraphic as Image;
                if (actionImage != null)
                {
                    actionImage.color =
                        billSnapshot.TimingState ==
                        BistroBuilderServiceTimingState.Attention
                            ? BistroBuilderUiTokens.Primary
                            : BistroBuilderUiTokens.Attention;
                }
            }

            if (secondaryContextActionButton != null &&
                secondaryContextActionLabel != null)
            {
                secondaryContextActionButton.gameObject.SetActive(
                    showExplainDelay
                );
                secondaryContextActionButton.interactable =
                    showExplainDelay;
                secondaryContextActionLabel.text = "EXPLICAR DEMORA";
                Image explainImage =
                    secondaryContextActionButton.targetGraphic as Image;
                if (explainImage != null)
                    explainImage.color = BistroBuilderUiTokens.Primary;
            }

            if (tertiaryContextActionButton != null &&
                tertiaryContextActionLabel != null)
            {
                tertiaryContextActionButton.gameObject.SetActive(
                    showApology
                );
                tertiaryContextActionButton.interactable = showApology;
                tertiaryContextActionLabel.text = "DISCULPA";
                Image apologyImage =
                    tertiaryContextActionButton.targetGraphic as Image;
                if (apologyImage != null)
                    apologyImage.color = BistroBuilderUiTokens.Critical;
            }
            return;
        }

        if (serviceActionButton != null)
        {
            PositionBottomAction(serviceActionButton, 588f);
            serviceActionButton.gameObject.SetActive(!editing && !HasManagementScreenOpen);
        }
        if (secondaryContextActionButton != null)
            secondaryContextActionButton.gameObject.SetActive(false);
        if (tertiaryContextActionButton != null)
            tertiaryContextActionButton.gameObject.SetActive(false);

        if (contextTitle != null) contextTitle.text = "Contexto";
        if (contextBody != null)
        {
            string modeLine = editing
                ? "MODO EDICI\u00D3N\nConstrucci\u00F3n y mobiliario disponibles. El servicio permanece cerrado."
                : "MODO SERVICIO\nSelecciona una mesa o abre un sistema desde la barra superior.";
            string serviceLine = serviceState != null ? "\n\nServicio: " + ServiceStateLabel(serviceState.CurrentState) : string.Empty;
            string kitchenLine = kitchen != null ? "\nCocina: " + KitchenLabel(kitchen.LoadState) : string.Empty;
            string waitingLine = "\nEspera: " + ResolveWaitingClientCount() + " clientes";
            contextBody.text = modeLine + serviceLine + kitchenLine + waitingLine;
        }

        if (serviceActionButton == null || serviceActionLabel == null) return;
        Image defaultActionImage = serviceActionButton.targetGraphic as Image;
        if (defaultActionImage != null)
            defaultActionImage.color = BistroBuilderUiTokens.Primary;
        RestaurantServiceState state = serviceState != null ? serviceState.CurrentState : RestaurantServiceState.Closed;
        serviceActionButton.interactable = state == RestaurantServiceState.Open && endOfDay != null;
        serviceActionLabel.text = state == RestaurantServiceState.Open ? "FIN DE SERVICIO" :
            state == RestaurantServiceState.Closing ? "CIERRE EN CURSO" :
            state == RestaurantServiceState.Preparing ? "PREPARANDO SERVICIO" : "RESTAURANTE CERRADO";
    }

    private bool TryRefreshKitchenContextActions()
    {
        if (kitchenScreen == null || !kitchenScreen.IsOpen)
            return false;

        bool hasSnapshot = kitchenScreen.TryGetContextSelection(
            out BistroBuilderAdvancedKitchenSnapshot snapshot,
            out BistroBuilderKitchenTaskSnapshot task);

        if (!hasSnapshot || snapshot == null)
        {
            if (serviceActionButton != null)
                serviceActionButton.gameObject.SetActive(false);
            if (secondaryContextActionButton != null)
                secondaryContextActionButton.gameObject.SetActive(false);
            if (tertiaryContextActionButton != null)
                tertiaryContextActionButton.gameObject.SetActive(false);
            return true;
        }

        bool showReduceIntake =
            snapshot.intakeMode == BistroBuilderKitchenIntakeMode.Normal &&
            snapshot.loadState != BistroBuilderKitchenLoadState.Fluid;
        bool showPauseDish =
            task != null &&
            !kitchenScreen.IsSelectedDishPaused();
        bool showPrioritizeOrder =
            task != null &&
            !task.active &&
            task.priority != BistroBuilderKitchenPriorityKind.PlayerPriority &&
            kitchen != null &&
            kitchen.PlayerPriorityOrderCount <
                BistroBuilderAdvancedKitchenPolicy.MaxPlayerPriorityOrders;

        LayoutContextActions(
            showReduceIntake,
            showPauseDish,
            showPrioritizeOrder);

        if (serviceActionButton != null && serviceActionLabel != null)
        {
            serviceActionButton.gameObject.SetActive(showReduceIntake);
            serviceActionButton.interactable = showReduceIntake;
            serviceActionLabel.text = "REDUCIR ENTRADA";
            Image image = serviceActionButton.targetGraphic as Image;
            if (image != null) image.color = BistroBuilderUiTokens.Attention;
        }

        if (secondaryContextActionButton != null &&
            secondaryContextActionLabel != null)
        {
            secondaryContextActionButton.gameObject.SetActive(showPauseDish);
            secondaryContextActionButton.interactable = showPauseDish;
            secondaryContextActionLabel.text = "PAUSAR PLATO";
            Image image = secondaryContextActionButton.targetGraphic as Image;
            if (image != null) image.color = BistroBuilderUiTokens.Critical;
        }

        if (tertiaryContextActionButton != null &&
            tertiaryContextActionLabel != null)
        {
            tertiaryContextActionButton.gameObject.SetActive(showPrioritizeOrder);
            tertiaryContextActionButton.interactable = showPrioritizeOrder;
            tertiaryContextActionLabel.text = "PRIORIZAR COMANDA";
            Image image = tertiaryContextActionButton.targetGraphic as Image;
            if (image != null) image.color = BistroBuilderUiTokens.Primary;
        }

        return true;
    }

    private string BuildSelectedTableContext(
        RestaurantTable table,
        bool hasServiceWaitSnapshot,
        BistroBuilderServiceWaitContextActionSnapshot serviceWaitSnapshot,
        bool hasBillSnapshot,
        BistroBuilderBillContextActionSnapshot billSnapshot,
        bool hasApologySnapshot,
        BistroBuilderApologyContextActionSnapshot apologySnapshot)
    {
        string state = TableStateLabel(table.CurrentState);
        CustomerGroup group = table.AssignedCustomerGroup;
        string occupancy = group != null
            ? "Ocupaci\u00F3n: " + group.GroupSize + " / " + table.Capacity
            : "Ocupaci\u00F3n: 0 / " + table.Capacity;
        string guidance;
        switch (table.CurrentState)
        {
            case TableState.Dirty:
                guidance =
                    "Necesita limpieza antes de volver a estar disponible.";
                break;
            case TableState.WaitingForWaiter:
                guidance = BuildWaitGuidance(
                    hasServiceWaitSnapshot,
                    serviceWaitSnapshot,
                    "El grupo espera atención del camarero.",
                    "La atención del camarero"
                );
                break;
            case TableState.WaitingForFood:
                guidance = BuildWaitGuidance(
                    hasServiceWaitSnapshot,
                    serviceWaitSnapshot,
                    "La comanda está en curso. Doble clic para revisar comandas.",
                    "La espera de la comida"
                );
                break;
            case TableState.WaitingForBill:
                if (!hasBillSnapshot)
                    guidance = "La mesa espera la cuenta.";
                else if (billSnapshot.IsBeingHandled)
                    guidance = billSnapshot.IsDelayExplained
                        ? "Demora explicada. Cuenta en camino."
                        : billSnapshot.CanExplainDelay
                            ? "Cuenta en camino. Puedes explicar la demora."
                            : "Cuenta en camino.";
                else if (billSnapshot.IsAlreadyAccelerated)
                    guidance = billSnapshot.IsDelayExplained
                        ? "Demora explicada. Cuenta priorizada."
                        : billSnapshot.CanExplainDelay
                            ? "Cuenta priorizada. Puedes explicar la demora mientras espera."
                            : "Cuenta priorizada. Se atenderá en cuanto haya un camarero disponible.";
                else if (billSnapshot.CanAccelerate && billSnapshot.CanExplainDelay)
                    guidance = "Hay demora. Puedes agilizar la cuenta o explicar la espera.";
                else if (billSnapshot.CanExplainDelay)
                    guidance = "Hay demora. Puedes explicar la espera.";
                else if (billSnapshot.CanAccelerate)
                    guidance = billSnapshot.IsDelayExplained
                        ? "Demora explicada. Puedes seguir agilizando la cuenta."
                        : "La espera requiere atención. Puedes agilizar la cuenta.";
                else if (billSnapshot.IsDelayExplained)
                    guidance = "La demora ha sido explicada.";
                else
                    guidance = "La cuenta está dentro del tiempo normal de servicio.";
                break;
            case TableState.Free: guidance = "Mesa disponible para un nuevo grupo."; break;
            default: guidance = group != null ? "Doble clic para abrir las comandas de servicio." : "Sin incidencias activas."; break;
        }
        string timingLine = string.Empty;
        if (hasServiceWaitSnapshot)
        {
            timingLine = "\n" +
                ServiceWaitLabel(serviceWaitSnapshot.Phase) +
                ": " +
                FormatWaitTime(serviceWaitSnapshot.WaitSeconds);

            if (serviceWaitSnapshot.Phase ==
                    BistroBuilderServiceTimingPhase.FoodDelivery &&
                serviceWaitSnapshot.ExpectedFoodSeconds > 0f)
            {
                timingLine +=
                    " / esperado " +
                    FormatWaitTime(
                        serviceWaitSnapshot.ExpectedFoodSeconds
                    );
            }

            timingLine +=
                " · " +
                TimingStateLabel(serviceWaitSnapshot.TimingState);
        }

        string recoveryLine = string.Empty;
        if (hasApologySnapshot)
        {
            if (apologySnapshot.CanApologize)
            {
                if (apologySnapshot.HasTimingIncident &&
                    apologySnapshot.HasExplicitServiceIncident)
                {
                    recoveryLine =
                        "\nIncidencia: demora grave y fallo de servicio. Disculpa disponible.";
                }
                else if (apologySnapshot.HasTimingIncident)
                {
                    recoveryLine =
                        "\nIncidencia: " +
                        ServiceWaitIncidentLabel(
                            apologySnapshot.TimingPhase
                        ) +
                        " admite Disculpa.";
                }
                else if (apologySnapshot.HasExplicitServiceIncident)
                {
                    recoveryLine =
                        "\nIncidencia de servicio: Disculpa disponible.";
                }
            }
            else if (apologySnapshot.TimingIncidentAlreadyApologized ||
                     apologySnapshot.ApologizedServiceIncidentCount > 0)
            {
                recoveryLine =
                    "\nRecuperación: disculpa realizada.";
            }
        }

        return "ESTADO  " + state + "\n" + occupancy + timingLine +
            recoveryLine + "\n\n" + guidance +
            "\n\n<color=#A59B8C>Esc o clic en espacio vac\u00EDo para deseleccionar.</color>";
    }

    private static string BuildWaitGuidance(
        bool hasSnapshot,
        BistroBuilderServiceWaitContextActionSnapshot snapshot,
        string normalGuidance,
        string subject)
    {
        if (!hasSnapshot)
            return normalGuidance;

        if (snapshot.IsDelayExplained &&
            snapshot.IsTimingIncidentApologized)
        {
            return "Demora explicada y disculpa realizada. " +
                normalGuidance;
        }

        if (snapshot.HasTimingIncident &&
            !snapshot.IsTimingIncidentApologized &&
            snapshot.CanExplainDelay)
        {
            return subject +
                " está en incidencia. Puedes explicar la demora y disculparte.";
        }

        if (snapshot.HasTimingIncident &&
            !snapshot.IsTimingIncidentApologized)
        {
            return subject +
                " está en incidencia. Disculpa disponible.";
        }

        if (snapshot.CanExplainDelay)
        {
            return "Hay demora. Puedes explicar la espera.";
        }

        if (snapshot.IsDelayExplained)
        {
            return "Demora explicada. " + normalGuidance;
        }

        if (snapshot.TimingState ==
            BistroBuilderServiceTimingState.Attention)
        {
            return subject + " requiere atención.";
        }

        return normalGuidance;
    }

    private static string ServiceWaitLabel(
        BistroBuilderServiceTimingPhase phase)
    {
        switch (phase)
        {
            case BistroBuilderServiceTimingPhase.TakeOrder:
                return "Espera camarero";
            case BistroBuilderServiceTimingPhase.FoodDelivery:
                return "Espera comida";
            case BistroBuilderServiceTimingPhase.BillDelivery:
                return "Espera cuenta";
            default:
                return "Espera";
        }
    }

    private static string ServiceWaitIncidentLabel(
        BistroBuilderServiceTimingPhase phase)
    {
        switch (phase)
        {
            case BistroBuilderServiceTimingPhase.TakeOrder:
                return "la espera para tomar comanda";
            case BistroBuilderServiceTimingPhase.FoodDelivery:
                return "la espera de la comida";
            case BistroBuilderServiceTimingPhase.BillDelivery:
                return "la espera de cuenta";
            default:
                return "la espera";
        }
    }

    private static string FormatWaitTime(float seconds)
    {
        int totalSeconds =
            Mathf.Max(0, Mathf.FloorToInt(seconds));
        return
            (totalSeconds / 60).ToString("0") +
            ":" +
            (totalSeconds % 60).ToString("00");
    }

    private void HandleTableSelectionChanged(RestaurantTable table)
    {
        RefreshReadModels();
    }

    private void HandleTableActivated(RestaurantTable table)
    {
        if (table == null || table.AssignedCustomerGroup == null) return;
        BistroBuilderAdvancedOrderPlayerScreen orders = FindScene<BistroBuilderAdvancedOrderPlayerScreen>();
        if (orders == null)
        {
            AddActivity("Mesa " + table.TableId + " \u00B7 comandas no disponibles.");
            RefreshActivityText();
            return;
        }
        orders.Show();
        AddActivity("Mesa " + table.TableId + " \u00B7 comandas abiertas.");
        RefreshReadModels();
    }

    private void HandleServiceActionClicked()
    {
        ResolveDependencies();
        if (kitchenScreen != null && kitchenScreen.IsOpen)
        {
            if (kitchenScreen.TryReduceIntake(out string kitchenError))
                AddActivity("Cocina · entrada reducida.");
            else if (!string.IsNullOrWhiteSpace(kitchenError))
                AddActivity("Cocina · " + kitchenError);
            RefreshReadModels();
            return;
        }

        RestaurantTable selected = tableSelection != null ? tableSelection.SelectedTable : null;
        if (selected != null)
        {
            string actionError = string.Empty;
            if (tableContextActions != null &&
                tableContextActions.TryAccelerateBill(selected, out actionError))
            {
                AddActivity("Mesa " + selected.TableId + " · cuenta priorizada.");
            }
            else if (!string.IsNullOrWhiteSpace(actionError))
            {
                AddActivity("Mesa " + selected.TableId + " · " + actionError);
            }
            RefreshReadModels();
            return;
        }
        if (endOfDay == null)
        {
            AddActivity("Cierre \u00B7 sistema no disponible.");
            return;
        }
        if (endOfDay.TryBeginEndOfService(out string error))
            AddActivity("Cierre \u00B7 fin de servicio iniciado.");
        else
            AddActivity("Cierre \u00B7 " + (string.IsNullOrWhiteSpace(error) ? "no disponible ahora." : error));
        RefreshReadModels();
    }

    private void HandleExplainDelayClicked()
    {
        ResolveDependencies();
        if (kitchenScreen != null && kitchenScreen.IsOpen)
        {
            if (kitchenScreen.TryPauseSelectedDish(out string kitchenError))
                AddActivity("Cocina · nuevas comandas del plato pausadas.");
            else if (!string.IsNullOrWhiteSpace(kitchenError))
                AddActivity("Cocina · " + kitchenError);
            RefreshReadModels();
            return;
        }

        RestaurantTable selected =
            tableSelection != null ? tableSelection.SelectedTable : null;
        if (selected == null)
            return;

        string actionError = string.Empty;
        if (tableContextActions != null &&
            tableContextActions.TryExplainDelay(selected, out actionError))
        {
            AddActivity("Mesa " + selected.TableId + " · demora explicada.");
        }
        else if (!string.IsNullOrWhiteSpace(actionError))
        {
            AddActivity("Mesa " + selected.TableId + " · " + actionError);
        }

        RefreshReadModels();
    }

    private void HandleApologyClicked()
    {
        ResolveDependencies();
        if (kitchenScreen != null && kitchenScreen.IsOpen)
        {
            if (kitchenScreen.TryPrioritizeSelectedOrder(out string kitchenError))
                AddActivity("Cocina · comanda priorizada.");
            else if (!string.IsNullOrWhiteSpace(kitchenError))
                AddActivity("Cocina · " + kitchenError);
            RefreshReadModels();
            return;
        }

        RestaurantTable selected =
            tableSelection != null ? tableSelection.SelectedTable : null;
        if (selected == null)
            return;

        string actionError = string.Empty;
        if (tableContextActions != null &&
            tableContextActions.TryApologize(selected, out actionError))
        {
            AddActivity(
                "Mesa " + selected.TableId + " · disculpa realizada."
            );
        }
        else if (!string.IsNullOrWhiteSpace(actionError))
        {
            AddActivity(
                "Mesa " + selected.TableId + " · " + actionError
            );
        }

        RefreshReadModels();
    }

    private static string TableStateLabel(TableState state)
    {
        switch (state)
        {
            case TableState.WaitingForWaiter: return "Esperando camarero";
            case TableState.TakingOrder: return "Tomando comanda";
            case TableState.WaitingForFood: return "Esperando platos";
            case TableState.Eating: return "Comiendo";
            case TableState.WaitingForBill: return "Esperando cuenta";
            case TableState.Paying: return "Pagando";
            case TableState.Dirty: return "Pendiente de limpieza";
            default: return "Libre";
        }
    }

    private static string TimingStateLabel(BistroBuilderServiceTimingState state)
    {
        switch (state)
        {
            case BistroBuilderServiceTimingState.Attention: return "Atención";
            case BistroBuilderServiceTimingState.Delay: return "Demora";
            case BistroBuilderServiceTimingState.Incident: return "Incidencia";
            case BistroBuilderServiceTimingState.Critical: return "Crítico";
            case BistroBuilderServiceTimingState.Resolution: return "Resolución";
            default: return "Normal";
        }
    }

    private static string ServiceStateLabel(RestaurantServiceState state)
    {
        switch (state)
        {
            case RestaurantServiceState.Preparing: return "Preparaci\u00F3n";
            case RestaurantServiceState.Open: return "Abierto";
            case RestaurantServiceState.Closing: return "Cierre";
            default: return "Cerrado";
        }
    }
    private void ResolveDependencies()
    {
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = GetComponent<Canvas>();
        if (designSystem == null && canvas != null) designSystem = canvas.GetComponent<BistroBuilderUiDesignSystem>();
        if (tableSelection == null && canvas != null) tableSelection = canvas.GetComponent<BistroBuilderTableSelectionController>();
        if (finance == null) finance = FindScene<BistroBuilderFinanceService>();
        if (inventoryPlanning == null) inventoryPlanning = FindScene<BistroBuilderInventoryPlanningService>();
        if (kitchen == null) kitchen = FindScene<BistroBuilderAdvancedKitchenService>();
        if (kitchenScreen == null) kitchenScreen = FindScene<BistroBuilderAdvancedKitchenPlayerScreen>();
        if (frontOfHouse == null) frontOfHouse = FindScene<BistroBuilderAdvancedFrontOfHouseService>();
        if (experience == null) experience = FindScene<BistroBuilderCustomerExperienceTrackingService>();
        if (tableContextActions == null) tableContextActions = FindScene<BistroBuilderTableContextActionService>();
        if (editController == null) editController = FindScene<RestaurantEditInteractionController>();
        if (serviceState == null) serviceState = FindScene<RestaurantServiceStateService>();
        if (endOfDay == null) endOfDay = FindScene<BistroBuilderEndOfDayService>();
        if (seatRegistry == null) seatRegistry = FindScene<RestaurantSeatRegistry>();
        if (editCoordinator == null) editCoordinator = FindScene<BistroBuilderEditRuntimeCoordinator>();
        if (editTariffs == null) editTariffs = Resources.Load<BistroBuilderEditFinanceTariffTable>("BistroBuilder/Finance/BB_EditMode_PlaytestTariffs");
    }

    private void BindRuntime()
    {
        if (!Application.isPlaying) return;
        if (!subscribed)
        {
            if (inventoryPlanning != null)
            {
                inventoryPlanning.AlertActivated += HandleInventoryAlertActivated;
                inventoryPlanning.AlertCleared += HandleInventoryAlertCleared;
            }
            if (kitchen != null) kitchen.LoadStateChanged += HandleKitchenStateChanged;
            if (frontOfHouse != null) frontOfHouse.QueueChanged += HandleQueueChanged;
            subscribed = true;
        }
        if (!tableSelectionSubscribed && tableSelection != null)
        {
            tableSelection.SelectionChanged += HandleTableSelectionChanged;
            tableSelection.TableActivated += HandleTableActivated;
            tableSelectionSubscribed = true;
        }
    }

    private void Unsubscribe()
    {
        if (subscribed)
        {
            if (inventoryPlanning != null)
            {
                inventoryPlanning.AlertActivated -= HandleInventoryAlertActivated;
                inventoryPlanning.AlertCleared -= HandleInventoryAlertCleared;
            }
            if (kitchen != null) kitchen.LoadStateChanged -= HandleKitchenStateChanged;
            if (frontOfHouse != null) frontOfHouse.QueueChanged -= HandleQueueChanged;
            subscribed = false;
        }
        if (tableSelectionSubscribed && tableSelection != null)
        {
            tableSelection.SelectionChanged -= HandleTableSelectionChanged;
            tableSelection.TableActivated -= HandleTableActivated;
        }
        tableSelectionSubscribed = false;
    }

    private void HandleInventoryAlertActivated(BistroBuilderInventoryAlertSnapshot alert)
    {
        AddActivity("Inventario · " + alert.Message);
        RefreshReadModels();
    }

    private void HandleInventoryAlertCleared(BistroBuilderInventoryAlertSnapshot alert)
    {
        AddActivity("Resuelto · " + alert.Message);
        RefreshReadModels();
    }

    private void HandleKitchenStateChanged(BistroBuilderKitchenLoadState state)
    {
        AddActivity("Cocina · " + KitchenLabel(state));
        RefreshReadModels();
    }

    private void HandleQueueChanged()
    {
        int waitingClients = ResolveWaitingClientCount();
        if (waitingClients > 0) AddActivity("Sala · Espera: " + waitingClients + " clientes");
        RefreshReadModels();
    }

    private void AddActivity(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        if (recentActivity.Count > 0 && string.Equals(recentActivity[0], message, StringComparison.Ordinal)) return;
        recentActivity.Insert(0, message.Trim());
        if (recentActivity.Count > 6) recentActivity.RemoveAt(recentActivity.Count - 1);
    }

    private bool HasMeaningfulActivity()
    {
        if (GetComponent<BistroBuilderActividadView>() != null) return true;
        if (ActivityPanelController.HasActiveController)
            return ActivityPanelController.ActiveInstance.HasEntries;

        inventoryAlerts.Clear();
        if (inventoryPlanning != null) inventoryPlanning.CopyActiveAlertsTo(inventoryAlerts);
        return recentActivity.Count > 0 || inventoryAlerts.Count > 0;
    }

    private void RefreshActivityText()
    {
        if (ActivityPanelController.HasActiveController)
        {
            if (activityText != null)
            {
                activityText.text = string.Empty;
                activityText.enabled = false;
            }

            if (activityPanel != null)
            {
                RestaurantEditModeService editMode =
                    FindScene<RestaurantEditModeService>();
                bool editing =
                    editMode != null && editMode.IsEditModeActive;
                activityPanel.gameObject.SetActive(
                    !editing && !HasManagementScreenOpen && !BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking &&
                    activityVisible &&
                    HasMeaningfulActivity()
                );
            }
            return;
        }

        if (activityText == null) return;
        inventoryAlerts.Clear();
        if (inventoryPlanning != null) inventoryPlanning.CopyActiveAlertsTo(inventoryAlerts);

        bool hasActivity = recentActivity.Count > 0 || inventoryAlerts.Count > 0;
        if (!hasActivity)
        {
            activityText.text = string.Empty;
            if (activityPanel != null) activityPanel.gameObject.SetActive(false);
            return;
        }

        System.Text.StringBuilder builder = new System.Text.StringBuilder(256);
        int lineCount = 0;
        for (int i = 0; i < recentActivity.Count; i++)
        {
            builder.AppendLine("? " + recentActivity[i]);
            lineCount++;
        }
        if (recentActivity.Count == 0)
        {
            int shown = Mathf.Min(5, inventoryAlerts.Count);
            for (int i = 0; i < shown; i++)
            {
                builder.AppendLine("? " + inventoryAlerts[i].Message);
                lineCount++;
            }
        }
        activityText.text = builder.ToString();
        if (activityPanel != null)
        {
            activityPanel.sizeDelta = new Vector2(284f, Mathf.Clamp(88f + lineCount * 28f, 120f, 300f));
            RestaurantEditModeService editMode = FindScene<RestaurantEditModeService>();
            bool editing = editMode != null && editMode.IsEditModeActive;
            activityPanel.gameObject.SetActive(!editing && activityVisible && !HasManagementScreenOpen && !BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking);
        }
    }

    private int ResolveWaitingClientCount()
    {
        return frontOfHouse != null ? frontOfHouse.WaitingCustomerCount : 0;
    }

    private void ReconcileTimeDock()
    {
        if (canvas == null) return;
        Transform dock = canvas.transform.Find("BB_368B_TimeControlsDock");
        RectTransform rect = dock as RectTransform;
        if (rect == null) return;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-16f, 9f);
        rect.sizeDelta = new Vector2(390f, 46f);
        rect.SetAsLastSibling();
    }

    private static string KitchenLabel(BistroBuilderKitchenLoadState state)
    {
        switch (state)
        {
            case BistroBuilderKitchenLoadState.Loaded: return "Cargada";
            case BistroBuilderKitchenLoadState.Saturated: return "Saturada";
            case BistroBuilderKitchenLoadState.Blocked: return "Bloqueada";
            default: return "Fluida";
        }
    }

    private static Color KitchenColor(BistroBuilderKitchenLoadState state)
    {
        switch (state)
        {
            case BistroBuilderKitchenLoadState.Loaded: return BistroBuilderUiTokens.Attention;
            case BistroBuilderKitchenLoadState.Saturated:
            case BistroBuilderKitchenLoadState.Blocked: return BistroBuilderUiTokens.Critical;
            default: return BistroBuilderUiTokens.Success;
        }
    }

    private static Button EnsureButton(Transform parent, string name, string label, float width)
    {
        Transform found = parent.Find(name);
        GameObject go = found != null ? found.gameObject : NewUi(name, parent);
        Image image = go.GetComponent<Image>();
        if (image == null) image = go.AddComponent<Image>();
        Button button = go.GetComponent<Button>();
        if (button == null) button = go.AddComponent<Button>();
        button.targetGraphic = image;

        LayoutElement element = go.GetComponent<LayoutElement>();
        if (element == null) element = go.AddComponent<LayoutElement>();
        element.minWidth = width;
        element.preferredWidth = width;
        element.flexibleWidth = 0f;

        TMP_Text text = go.GetComponentInChildren<TMP_Text>(true);
        if (text == null)
        {
            GameObject textGo = NewUi("Label", go.transform);
            text = textGo.AddComponent<TextMeshProUGUI>();
            Stretch(textGo.GetComponent<RectTransform>());
        }
        text.text = label;
        text.fontSize = 14f;
        text.color = BistroBuilderUiTokens.TextPrimary;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return button;
    }

    private static GameObject NewUi(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = parent != null ? parent.gameObject.layer : 5;
        return go;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private static T FindScene<T>() where T : Component
    {
        var type=typeof(T);
        if(sceneReferences.TryGetValue(type,out var value)&&value!=null)return (T)value;
        if(sceneMissFrames.TryGetValue(type,out int frame)&&frame==Time.frameCount)return null;
        var found=UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        if(found!=null){sceneReferences[type]=found;sceneMissFrames.Remove(type);}else sceneMissFrames[type]=Time.frameCount;
        return found;
    }
    private static readonly Dictionary<Type,Component> sceneReferences=new Dictionary<Type,Component>();
    private static readonly Dictionary<Type,int> sceneMissFrames=new Dictionary<Type,int>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearSceneReferences(){sceneReferences.Clear();sceneMissFrames.Clear();}

    private static string Sanitize(string value)
    {
        if (string.IsNullOrEmpty(value)) return "Item";
        return value.Replace("ó", "o").Replace("í", "i").Replace("é", "e")
            .Replace("á", "a").Replace("ú", "u").Replace(" ", string.Empty);
    }

    private readonly struct NavSpec
    {
        public NavSpec(string label, params string[] targetNames)
        {
            Label = label;
            TargetNames = targetNames;
        }

        public string Label { get; }
        public string[] TargetNames { get; }
    }
}
