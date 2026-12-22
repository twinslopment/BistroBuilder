using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BistroBuilderWorkshopUI;

public sealed partial class RestaurantArchitectureCatalogPanel
{
    private RectTransform roomContext;
    private TMP_Text roomContextTitle;
    private Button roomObjects, roomSurfaces;
    private long contextRevision = long.MinValue;
    private string contextSession;
    private BistroBuilderEditId shownRoom;

    private void RefreshRoomContext()
    {
        bool active = mode != null && mode.IsEditModeActive && catalog != null && catalog.ContextRoomId.IsValid &&
            tool != null && !tool.IsRoomPurposePending && (shell == null || !shell.HasManagementScreenOpen);
        if (active && (contextRevision != tool.DraftRevision || contextSession != tool.WorkshopSessionId ||
            shownRoom != catalog.ContextRoomId))
        {
            shownRoom = catalog.ContextRoomId;
            contextRevision = tool.DraftRevision;
            contextSession = tool.WorkshopSessionId;
            string zone = tool.WorkshopRoomZone(shownRoom);
            if (tool.HasDraftSession && BistroBuilderRoomUses.Label(zone) != catalog.ContextRoomLabel)
            {
                catalog.CloseRoomContext();
                active = false;
            }
        }
        if (active && roomContext == null) BuildRoomContext();
        if (roomContext == null) return;
        if (roomContext.gameObject.activeSelf != active) roomContext.gameObject.SetActive(active);
        if (!active) return;
        float scale = BistroBuilderEditorV2ReferenceLayout.Scale((RectTransform)roomContext.parent);
        roomContext.localScale = new Vector3(scale, scale, 1);
        roomContext.anchoredPosition = new Vector2(0, -82 * scale);
        roomContextTitle.text = catalog.ContextRoomLabel;
        bool objectsActive = catalog.CurrentSection == RestaurantEditCatalogSection.Build;
        bool surfacesActive = catalog.CurrentSection == RestaurantEditCatalogSection.Surfaces;
        State(roomObjects, objectsActive);
        State(roomSurfaces, surfacesActive);
        roomObjects.GetComponentInChildren<TMP_Text>().color = objectsActive ? new Color32(255, 242, 219, 255) : Ink;
        roomSurfaces.GetComponentInChildren<TMP_Text>().color = surfacesActive ? new Color32(255, 242, 219, 255) : Ink;
    }

    private void BuildRoomContext()
    {
        var parent = GetComponentInParent<Canvas>(true);
        if (parent == null) return;
        roomContext = Node("RoomContext", parent.rootCanvas.transform);
        roomContext.anchorMin = roomContext.anchorMax = new Vector2(.70f, 1f);
        roomContext.pivot = new Vector2(.5f, 1f);
        roomContext.sizeDelta = new Vector2(460, 54);
        var canvas = roomContext.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 217;
        roomContext.gameObject.AddComponent<GraphicRaycaster>();
        roomContext.gameObject.AddComponent<BistroBuilderEditChromeSurface>();
        roomContext.gameObject.AddComponent<Image>();
        BistroBuilderEditorialInspectorGraphic.DecorateInspector(roomContext);
        roomContextTitle = Text("RoomContextTitle", roomContext, "", 23, true);
        At(roomContextTitle.rectTransform, 16, 8, 177, 38);
        roomContextTitle.alignment = TextAlignmentOptions.MidlineLeft;
        roomObjects = Button("RoomContextObjects", roomContext, "Objetos",
            () => catalog.SelectRoomContextSection(RestaurantEditCatalogSection.Build));
        At((RectTransform)roomObjects.transform, 198, 10, 98, 34);
        roomSurfaces = Button("RoomContextSurfaces", roomContext, "Superficies",
            () => catalog.SelectRoomContextSection(RestaurantEditCatalogSection.Surfaces));
        At((RectTransform)roomSurfaces.transform, 305, 10, 104, 34);
        var close = Button("RoomContextClose", roomContext, "×", () => catalog.CloseRoomContext());
        At((RectTransform)close.transform, 418, 10, 28, 34);
    }
}
