using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using A = BistroBuilderEditorEditorialArt;

public sealed partial class BistroBuilderEditorEditorialView
{
    private const float BrandEdge = 174, CatalogEdge = 634;
    private bool catalogFolded, inspectorFolded;
    private Button catalogFold, inspectorFold, returnToGame;
    private TMP_Text catalogCaption, inspectorCaption, returnCaption;
    private BistroBuilderNewGameOpeningService opening;
    private RestaurantPlaceableContextPanel legacyContext;

    private float ViewportLeft => catalogFolded ? BrandEdge : CatalogEdge;
    private bool VisibleInspector => !inspectorFolded && BistroBuilderEditorV2ItemDetailsView.HasEditorialInspector;
    private string ReturnCommand => opening != null && opening.IsInitialDesignPhase ? "InitialContinue" : "EditPlay";

    private void BuildPanelControls()
    {
        catalogFold = A.Button(root,"EditorialToggleCatalog","Plegar catálogo",196,14,163,39,
            () => catalogFolded = !catalogFolded);
        inspectorFold = A.Button(root,"EditorialToggleInspector","Plegar inspector",370,14,174,39,
            () => inspectorFolded = !inspectorFolded);
        returnToGame = A.Button(root,"EditorialReturnToGame","Volver al juego",1493,12,160,43,
            () => InvokeCommand(ReturnCommand),true);
        catalogCaption = catalogFold.GetComponentInChildren<TMP_Text>();
        inspectorCaption = inspectorFold.GetComponentInChildren<TMP_Text>();
        returnCaption = returnToGame.GetComponentInChildren<TMP_Text>();
        foreach (var caption in new[] { catalogCaption, inspectorCaption, returnCaption }) caption.font = A.Strong;
    }

    private void UpdatePanelControls()
    {
        if (opening == null) opening = FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
        if (legacyContext == null) legacyContext = FindFirstObjectByType<RestaurantPlaceableContextPanel>(FindObjectsInactive.Include);
        legacyContext?.SetEditorialInspectorFolded(inspectorFolded);
        catalogCaption.text = catalogFolded ? "Mostrar catálogo" : "Plegar catálogo";
        inspectorCaption.text = inspectorFolded ? "Mostrar inspector" : "Plegar inspector";
        inspectorFold.interactable = inspectorFolded || BistroBuilderEditorV2ItemDetailsView.HasEditorialInspector;
        inspectorCaption.color = inspectorFold.interactable ? A.Ink : A.Muted;
        string command = ReturnCommand;
        returnCaption.text = command == "InitialContinue" ? "Validar y continuar" : "Volver al juego";
        returnToGame.interactable = sources.TryGetValue(command,out var source) && source.interactable;
        A.Place((RectTransform)returnToGame.transform,1493+extraWidth,12,160,43);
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
