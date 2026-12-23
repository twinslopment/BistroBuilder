using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using A = BistroBuilderEditorEditorialArt;
using S = BistroBuilderEditChromeSymbol;

public sealed partial class BistroBuilderEditorEditorialView
{
    private const float BrandEdge = 174, CatalogEdge = 634, InspectorDockWidth = 327;
    private bool catalogFolded, inspectorFolded;
    public void ExpandCatalogForRoom() => catalogFolded = false;
    private Button catalogFold, inspectorFold, returnToGame;
    private TMP_Text returnCaption;
    private BistroBuilderEditorialHeaderControl catalogHeader, inspectorHeader;
    private BistroBuilderNewGameOpeningService opening;
    private RestaurantPlaceableContextPanel legacyContext;
    private RestaurantEditInteractionController placementController;
    private RectTransform placementNotice;
    private TMP_Text placementNoticeText;

    private float ViewportLeft => catalogFolded ? BrandEdge : CatalogEdge;
    private bool VisibleInspector => !inspectorFolded && BistroBuilderEditorV2ItemDetailsView.HasEditorialInspector;
    private string ReturnCommand => opening != null && opening.IsInitialDesignPhase ? "InitialContinue" : "EditPlay";

    private void BuildPanelControls()
    {
        catalogFold = A.Button(headerControls, "EditorialToggleCatalog", "Catálogo", 190, 14, 151, 39,
            () => catalogFolded = !catalogFolded);
        inspectorFold = A.Button(headerControls, "EditorialToggleInspector", "Inspector", 352, 14, 153, 39,
            () => inspectorFolded = !inspectorFolded);
        returnToGame = A.Button(headerActions, "EditorialReturnToGame", "Volver al juego", 242, 0, 188, 43,
            () => InvokeCommand(ReturnCommand), true);
        catalogHeader = StyleHeaderControl(catalogFold, panel: true, artwork: "WorkshopSamples");
        inspectorHeader = StyleHeaderControl(inspectorFold, panel: true, artwork: "WorkshopInspection");
        StyleHeaderControl(returnToGame, S.Check, primary: true);
        returnCaption = returnToGame.GetComponentInChildren<TMP_Text>();
    }

    private void UpdatePanelControls()
    {
        if (opening == null) opening = FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
        if (legacyContext == null) legacyContext = FindFirstObjectByType<RestaurantPlaceableContextPanel>(FindObjectsInactive.Include);
        legacyContext?.SetEditorialInspectorFolded(inspectorFolded);
        catalogHeader.SetOpen(!catalogFolded);
        inspectorHeader.SetOpen(VisibleInspector);
        inspectorFold.interactable = inspectorFolded || BistroBuilderEditorV2ItemDetailsView.HasEditorialInspector;
        string command = ReturnCommand;
        returnCaption.text = command == "InitialContinue" ? "Validar y continuar" : "Volver al juego";
        returnToGame.interactable = sources.TryGetValue(command,out var source) && source.interactable;
    }

    private void UpdatePlacementNotice()
    {
        if (placementController == null) placementController = FindFirstObjectByType<RestaurantEditInteractionController>();
        string placementMessage = placementController?.PlacementRejectionMessage;
        string designError = opening != null && opening.IsInitialDesignPhase ? shell.InitialDesignRejection : null;
        bool showingDesignError = string.IsNullOrEmpty(placementMessage) && !string.IsNullOrEmpty(designError);
        string message = showingDesignError ? designError : placementMessage;
        bool visible = !string.IsNullOrEmpty(message);
        if (!visible)
        {
            if (placementNotice != null) placementNotice.gameObject.SetActive(false);
            return;
        }
        if (placementNotice == null)
        {
            placementNotice = A.Node(root, "PlacementRejection", 0, 0, 420, 42);
            var background = A.Skin(placementNotice, true, true, 10, true);
            background.raycastTarget = false;
            placementNoticeText = A.Text(placementNotice, "PlacementRejectionText", "", 0, 0, 420, 42, 16);
            placementNoticeText.color = A.Paper;
            placementNoticeText.alignment = TextAlignmentOptions.Center;
            placementNoticeText.raycastTarget = false;
        }
        float right = root.rect.width - (VisibleInspector ? InspectorDockWidth : 0f);
        float width = Mathf.Min(460f, right - ViewportLeft - 24f);
        float height = showingDesignError ? 78f : 42f;
        placementNoticeText.textWrappingMode = showingDesignError ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        A.Place(placementNotice, (ViewportLeft + right - width) * .5f, 690f + extraHeight, width, height);
        A.Place(placementNoticeText.rectTransform, 12, 0, width - 24f, height);
        if (placementNoticeText.text != message) placementNoticeText.text = message;
        placementNotice.gameObject.SetActive(true);
    }

    // Keep the native content and its state alive. Hide only its rendering and input.
    internal static void SetDockContentVisibility(RectTransform panel, bool visible)
    {
        var group = panel.GetComponent<CanvasGroup>();
        if (group == null)
        {
            if (visible) return;
            group = panel.gameObject.AddComponent<CanvasGroup>();
        }
        group.alpha = visible ? 1 : 0;
        group.interactable = visible;
        group.blocksRaycasts = visible;
        if (visible) return;
        var events = EventSystem.current;
        var selected = events != null ? events.currentSelectedGameObject : null;
        if (selected != null && selected.transform.IsChildOf(panel)) events.SetSelectedGameObject(null);
    }
}
