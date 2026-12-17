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
