using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckGraphiteHeader()
    {
        report.phase = "checking the graphite Editor toolbar";
        var root = GameObject.Find("EditorEditorialReference");
        var header = root?.transform.Find("EditorialHeaderControls");
        var title = header?.Find("Modo Edición");
        var backdrop = root?.transform.Find("Cabecera")?.GetComponent<BistroBuilderEditorialHeaderBackdrop>();
        if (!ManagementCheck(title?.Find("Title")?.GetComponent<TMP_Text>()?.text == "Modo Edición" &&
                title.GetComponentInChildren<BistroBuilderEditChromeIcon>()?.Symbol == BistroBuilderEditChromeSymbol.Compass &&
                backdrop != null && !backdrop.raycastTarget && backdrop.rectTransform.rect.height > 100,
                "The graphite header renders the compass title and a non-intercepting extended fade")) yield break;

        var workshopArt = new[] { ("EditorialToggleCatalog", "WorkshopSamples"),
            ("EditorialToggleInspector", "WorkshopInspection"), ("EditDay", "WorkshopSpotlight") };
        foreach (var (key, asset) in workshopArt)
        {
            var graphic = FindButton(key)?.transform.Find(asset)?.GetComponent<RawImage>();
            if (!ManagementCheck(graphic != null && graphic.texture?.name == asset && !graphic.raycastTarget,
                    "The graphite toolbar shows the approved artwork: " + asset)) yield break;
        }

        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        var table = FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None)
            .FirstOrDefault(item => item.ItemDefinition != null && item.GetComponent<RestaurantTable>() != null);
        if (!ManagementCheck(interaction != null && table != null && interaction.TrySelectPlaceable(table),
                "Selecting a real table makes the graphite inspector control available")) yield break;
        yield return new WaitForSecondsRealtime(.35f);

        foreach (string key in new[] { "EditorialToggleCatalog", "EditorialToggleInspector",
                     "EditDay", "EditOptions", "EditorialReturnToGame" })
        {
            var button = FindButton(key);
            bool pointed = TryHoverEditorButton(button, out PointerEventData pointer);
            if (!ManagementCheck(pointed, "EventSystem reaches the graphite button: " + key)) yield break;
            var caption = button.GetComponentInChildren<TMP_Text>();
            caption.ForceMeshUpdate();
            if (!ManagementCheck(caption.textInfo.lineCount == 1, "The graphite caption stays on one line: " + key))
                yield break;
            var surface = (BistroBuilderPersonalSurface)button.targetGraphic;
            Color original = surface.TopColor;
            yield return new WaitForSecondsRealtime(.18f);
            if (!ManagementCheck(surface.TopColor != original, "Brass hover changes the actual control: " + key)) yield break;
            if (key == "EditDay")
            {
                yield return Capture("barra-grafito-taller-hover-1280.png");
                if (finished) yield break;
            }
            if (key == "EditorialReturnToGame")
            {
                yield return Capture("barra-grafito-hover-1280.png");
                if (finished) yield break;
            }
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerExitHandler);
        }
        interaction.ClearSelection();
        yield return new WaitForEndOfFrame();

        if (!PressInterface("EditDay")) yield break;
        yield return new WaitForEndOfFrame();
        if (!ManagementCheck(root.transform.Find("LightingPreviewMenu")?.gameObject.activeInHierarchy == true,
                "The graphite lighting button opens the original preview menu")) yield break;
        if (!PressInterface("EditDay")) yield break;
        yield return new WaitForEndOfFrame();
        var frame = FindFirstObjectByType<BistroBuilderEditorEditorialView>();
        var initial = frame.ViewportPixels;
        if (!PressInterface("EditorialToggleCatalog")) yield break;
        yield return new WaitForEndOfFrame();
        if (!ManagementCheck(frame.ViewportPixels.xMin < initial.xMin - 100,
                "The graphite catalog button folds the actual panel")) yield break;
        if (!PressInterface("EditorialToggleCatalog")) yield break;
        yield return new WaitForEndOfFrame();
        ManagementCheck(Mathf.Abs(frame.ViewportPixels.xMin - initial.xMin) < 2,
            "Reopening the catalog restores the viewport");
    }


    private IEnumerator CheckEditorWindowWorkArea()
    {
        report.phase = "checking the ivory toolbar in an oversized Windows window";
        var display = Screen.mainWindowDisplayInfo;
        Screen.SetResolution(display.width, display.height, FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.8f);
        if (!ManagementCheck(BistroBuilderDisplaySettings.TryFitWindowedWorkArea(),
                "The Windows player frame can be fitted above the taskbar")) yield break;
        yield return new WaitForSecondsRealtime(.8f);
        if (!ManagementCheck(BistroBuilderDisplaySettings.IsWindowedInsideWorkArea(),
                "The entire resized window is inside the current monitor work area")) yield break;
        var editor = GameObject.Find("EditorEditorialReference").transform;
        var footer = (RectTransform)editor.Find("Barra de herramientas");
        var controls = footer.GetComponentsInChildren<Button>();
        var vertices = new Vector3[4];
        bool fits = controls.Length == 11;
        foreach (var control in controls)
        {
            ((RectTransform)control.transform).GetWorldCorners(vertices);
            var low = RectTransformUtility.WorldToScreenPoint(null, vertices[0]);
            var high = RectTransformUtility.WorldToScreenPoint(null, vertices[2]);
            fits &= low.y >= 0 && high.y <= Screen.height && low.x >= 0 && high.x <= Screen.width;
        }
        if (!ManagementCheck(fits, "All eleven ivory controls fit inside the windowed client")) yield break;
        var walls = controls.First(control => control.name == "EditWalls");
        if (!ManagementCheck(TryHoverEditorButton(walls, out PointerEventData pointer),
                "The pointer reaches the ivory footer after resizing")) yield break;
        yield return new WaitForEndOfFrame();
        yield return Capture("editor-barra-marfil-ventana.png");
        ExecuteEvents.Execute(walls.gameObject, pointer, ExecuteEvents.pointerExitHandler);
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.8f);
    }

    private IEnumerator CheckIvoryFooter()
    {
        report.phase = "checking the ivory Editor toolbar";
        var root = GameObject.Find("EditorEditorialReference").transform;
        var footer = (RectTransform)root.Find("Barra de herramientas");
        var fade = footer?.Find("IvorySceneFade")?.GetComponent<BistroBuilderEditorialIvoryFooterGraphic>();
        if (!ManagementCheck(fade != null && !fade.raycastTarget && fade.rectTransform.rect.height < footer.rect.height &&
                fade.rectTransform.rect.width < footer.rect.width &&
                fade.rectTransform.anchoredPosition.y > 0 && Mathf.Abs(footer.anchoredPosition.y - footer.rect.height + root.GetComponent<RectTransform>().rect.height) < 1,
                "The full-width footer reaches the bottom and fades over the live scene without intercepting the pointer")) yield break;

        var buttons = footer.GetComponentsInChildren<Button>().ToDictionary(button => button.name);
        if (!ManagementCheck(buttons.Count == 11 && footer.Find("ToolsBrand/Caption") != null &&
                footer.Find("FooterCommands3/EditViews/Chevron") != null &&
                footer.GetComponentsInChildren<BistroBuilderEditorialIvoryFooterGraphic>()
                    .Count(graphic => graphic.Shape == BistroBuilderEditorialIvoryFooterGraphic.Kind.Divider) == 2,
                "The ivory toolbar contains the mark, three command groups and all eleven buttons")) yield break;
        if (!ManagementCheck(!buttons["EditDelete"].IsInteractable() &&
                ((BistroBuilderPersonalSurface)buttons["EditBuild"].targetGraphic).TopColor.a > .9f,
                "Colocar is highlighted and selection commands are disabled on entry")) yield break;

        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        var table = FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None)
            .FirstOrDefault(item => item.ItemDefinition != null && item.GetComponent<RestaurantTable>() != null);
        if (!ManagementCheck(interaction != null && table != null && interaction.TrySelectPlaceable(table),
                "A real table supplies the footer selection state")) yield break;
        yield return new WaitForSecondsRealtime(.4f);

        foreach (var button in buttons.Values)
        {
            var caption = button.GetComponentInChildren<TMP_Text>();
            caption.ForceMeshUpdate();
            if (!ManagementCheck(caption.textInfo.lineCount == 1 && caption.preferredWidth <= caption.rectTransform.rect.width,
                    "The footer caption fits: " + button.name)) yield break;
            var surface = (BistroBuilderPersonalSurface)button.targetGraphic;
            Color initial = surface.TopColor;
            if (!ManagementCheck(TryHoverEditorButton(button, out PointerEventData pointer),
                    "EventSystem reaches the ivory footer button: " + button.name)) yield break;
            yield return new WaitForEndOfFrame();
            if (!ManagementCheck(surface.TopColor != initial && surface.BorderColor.HasValue,
                    "The ivory footer displays the hover highlight: " + button.name)) yield break;
            if (button.name == "EditWalls")
            {
                yield return Capture("barra-inferior-marfil-hover-1280.png");
                if (finished) yield break;
            }
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerExitHandler);
            yield return new WaitForEndOfFrame();
            if (!ManagementCheck(surface.TopColor == initial, "The footer clears hover on exit: " + button.name)) yield break;
        }

        interaction.ClearSelection();
        bool previousSnapping = interaction.UsesInspectorGridSnapping;
        if (!Click(buttons["EditSnap"], out var error)) { Finish(false, error); yield break; }
        EventSystem.current.SetSelectedGameObject(null);
        yield return new WaitForEndOfFrame();
        var snapFace = (BistroBuilderPersonalSurface)buttons["EditSnap"].targetGraphic;
        if (!ManagementCheck(interaction.UsesInspectorGridSnapping != previousSnapping &&
                (snapFace.TopColor.a > .9f) == interaction.UsesInspectorGridSnapping,
                "Snapping reflects the real editor setting")) yield break;
        if (!Click(buttons["EditSnap"], out error) || !Click(buttons["EditViews"], out error))
        { Finish(false, error); yield break; }
        yield return new WaitForEndOfFrame();
        if (!ManagementCheck(root.Find("ViewMenu")?.gameObject.activeInHierarchy == true,
                "The footer Vistas button opens the original view menu")) yield break;
        if (!Click(buttons["EditViews"], out error)) { Finish(false, error); yield break; }
        if (!Click(buttons["EditWalls"], out error)) { Finish(false, error); yield break; }
        EventSystem.current.SetSelectedGameObject(null);
        yield return new WaitForSecondsRealtime(.4f);
        var catalog = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        if (!ManagementCheck(catalog != null && catalog.CurrentSection == RestaurantEditCatalogSection.Walls &&
                ((BistroBuilderPersonalSurface)buttons["EditWalls"].targetGraphic).TopColor.a > .9f,
                "Construir uses the existing workshop and moves the selected highlight")) yield break;
        if (!Click(buttons["EditBuild"], out error)) { Finish(false, error); yield break; }
    }

    private IEnumerator CheckCatalogTickets()
    {
        report.phase = "checking editorial catalog tickets";
        var catalog = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var tables = FindButton("Category_Mesas");
        var face = tables?.transform.Find("TicketFace") as RectTransform;
        if (!ManagementCheck(catalog != null && face != null, "The native category ticket is available"))
            yield break;
        var auxiliaryCaption = FindButton("Category_Muebles auxiliares")?.transform
            .Find("TicketFace/TicketCaption")?.GetComponent<TMP_Text>();
        auxiliaryCaption?.ForceMeshUpdate();
        if (!ManagementCheck(auxiliaryCaption != null && !auxiliaryCaption.isTextTruncated &&
                auxiliaryCaption.textInfo.lineCount <= 2, "The auxiliary furniture ticket fits its full caption"))
            yield break;
        var resting = face.anchoredPosition;
        bool hovering = TryHoverEditorButton(tables, out PointerEventData pointer);
        if (!ManagementCheck(hovering, "EventSystem reaches the actual ticket")) yield break;
        yield return new WaitForSecondsRealtime(.18f);
        if (!ManagementCheck(face.anchoredPosition.y > resting.y + 1 &&
                catalog.SelectedCategoryCode == -1, "Hover lifts its face independently of the active filter")) yield break;
        yield return Capture("fichas-catalogo-hover.png");
        if (finished) yield break;
        ExecuteEvents.Execute(tables.gameObject, pointer, ExecuteEvents.pointerExitHandler);
        if (!PressInterface("Category_Mesas")) yield break;
        yield return new WaitForEndOfFrame();
        if (!ManagementCheck(catalog.SelectedCategoryCode == 2004 && face.localScale != Vector3.one,
                "Selecting the table filter starts a separate settling animation")) yield break;
        yield return new WaitForSecondsRealtime(.36f);
        if (!ManagementCheck(face.anchoredPosition.x < resting.x && face.localScale == Vector3.one,
                "The selected ticket settles into its offset position")) yield break;

        if (!ManagementCheck(!FindButton("Category_Barra") && !FindButton("Category_Almacenamiento"),
                "Bars and storage are nested within auxiliary furniture") ||
            !PressInterface("Category_Muebles auxiliares")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!ManagementCheck(catalog.GalleryResults.Count > 0 && catalog.GalleryResults.All(item =>
                item.CatalogSubcategory == "bar" || item.CatalogSubcategory == "counter"),
                "Barras y mostradores uses the canonical bar and counter filter")) yield break;
        yield return Capture("fichas-catalogo-auxiliares.png");
        if (finished || !PressInterface("Category_Almacenamiento")) yield break;
        if (!ManagementCheck(catalog.GalleryResults.Count > 0 && catalog.GalleryResults.All(item =>
                item.CatalogSubcategory == "storage" || item.CatalogSubcategory == "shelving"),
                "The nested storage button uses the canonical storage filter")) yield break;
        if (!PressInterface("Category_Baño")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!ManagementCheck(catalog.GalleryResults.Count >= 5 && catalog.GalleryResults.All(item => item.IsBathroomFixture)
                && !FindButton("Category_Almacenamiento") &&
                FindObjectsByType<Button>(FindObjectsSortMode.None).Count(button =>
                    button.name.StartsWith("BathroomDoor_", System.StringComparison.Ordinal)) >= 2,
                "The live bathroom shows sanitary fixtures and two door variants")) yield break;
        report.checks.Add("Baño: " + string.Join(", ", catalog.GalleryResults.Select(item => item.DisplayName)));
        yield return Capture("fichas-catalogo-bano.png");
    }

    private IEnumerator CheckCatalogScroll()
    {
        report.phase = "checking editorial catalog scrolling";
        var catalog = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var list = catalog?.VirtualList;
        var gallery = catalog?.GetComponent<BistroBuilderGalleryViva>();
        var scroll = gallery?.GetComponentsInChildren<ScrollRect>(true).FirstOrDefault(candidate => list != null && list.OwnsScroll(candidate));
        if (!ManagementCheck(list != null && scroll != null && scroll.enabled && scroll.vertical &&
                scroll.GetComponent<BistroBuilderPagedViewport>() == null,
                "The editorial catalog uses the native continuous ScrollRect")) yield break;
        var rail = scroll.verticalScrollbar;
        var label = scroll.transform.Find("CatalogVisibleRange")?.GetComponent<TMP_Text>();
        var top = scroll.transform.Find("CatalogFadeTop")?.GetComponent<Graphic>();
        var bottom = scroll.transform.Find("CatalogFadeBottom")?.GetComponent<Graphic>();
        if (!ManagementCheck(rail != null && label != null && top != null && bottom != null &&
                !top.raycastTarget && !bottom.raycastTarget && !label.raycastTarget,
                "The brass thumb, dynamic range and independent non-blocking fades are present")) yield break;

        foreach (int width in new[] { 1280, 1920 })
        {
            Screen.SetResolution(width, width == 1280 ? 720 : 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.55f);
            if (!PressInterface("Category_Asientos")) yield break;
            yield return new WaitForSecondsRealtime(.25f);
            int total = list.FilteredCount;
            if (!ManagementCheck(total > list.ColumnCount && rail.gameObject.activeInHierarchy && label.gameObject.activeInHierarchy &&
                    !top.gameObject.activeSelf && bottom.gameObject.activeSelf && list.VisibleItemRange.x == 1 &&
                    label.text == $"1–{list.VisibleItemRange.y} de {total}",
                    $"Sillas at {width}: the upper range is drawn and only the lower edge fades")) yield break;
            if (!WheelCatalog(scroll))
            { Finish(false, "The EventSystem could not route the wheel to the catalog."); yield break; }
            yield return new WaitForSecondsRealtime(.2f);
            if (!ManagementCheck(scroll.content.anchoredPosition.y > 4 && top.gameObject.activeSelf &&
                    bottom.gameObject.activeSelf &&
                    label.text == $"{list.VisibleItemRange.x}–{list.VisibleItemRange.y} de {total}",
                    $"Sillas at {width}: wheel scrolling updates the counter and both edges")) yield break;
            yield return Capture($"scroll-sillas-{width}.png");
            if (finished) yield break;

            if (!DragCatalogThumb(rail))
            { Finish(false, "The brass handle did not receive its pointer drag."); yield break; }
            yield return new WaitForSecondsRealtime(.2f);
            if (!ManagementCheck(scroll.verticalNormalizedPosition < .02f && list.VisibleItemRange.y == total &&
                    top.gameObject.activeSelf && !bottom.gameObject.activeSelf &&
                    label.text == $"{list.VisibleItemRange.x}–{total} de {total}" &&
                    list.GetComponentsInChildren<BistroBuilderGalleryVivaCard>().Any(card =>
                        card.Definition == catalog.GalleryResults[total - 1]),
                    $"Sillas at {width}: dragging reaches the final real item through the recycled pool")) yield break;
            yield return Capture($"scroll-sillas-final-{width}.png");
            if (finished || !PressInterface("Category_Todos")) yield break;
            yield return new WaitForSecondsRealtime(.2f);
            if (!ManagementCheck(rail.gameObject.activeInHierarchy && list.FilteredCount > total &&
                    list.VisibleItemRange.x == 1 && !top.gameObject.activeSelf,
                    $"Changing to Todos resets the scroll while keeping the rail for its larger result set")) yield break;
        }
        if (!PressInterface("Category_Muebles auxiliares")) yield break;
        yield return null;
        if (!PressInterface("Category_Barra")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        if (!ManagementCheck(list.FilteredCount > 0 && !rail.gameObject.activeSelf && !label.gameObject.activeSelf &&
                !top.gameObject.activeSelf && !bottom.gameObject.activeSelf,
                "The category without overflow hides all scroll decoration")) yield break;
        yield return Capture("catalogo-sin-scroll.png");
        if (finished || !PressInterface("Category_Baño")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!ManagementCheck(rail.gameObject.activeSelf && label.gameObject.activeSelf &&
                catalog.GalleryResults.All(item => item.IsBathroomFixture),
                "The bathroom uses the same overflow controls with its canonical products")) yield break;
        yield return Capture("scroll-bano.png");
        if (finished) yield break;
        gallery.SearchField.text = "zzzzzz_catalog_no_match";
        yield return new WaitForSecondsRealtime(.2f);
        if (!ManagementCheck(list.FilteredCount == 0 && !rail.gameObject.activeSelf && !label.gameObject.activeSelf,
                "Empty search results hide the rail and range")) yield break;
        gallery.SearchField.text = "";
    }

    private static PointerEventData CatalogPointer(RectTransform rect, Vector3 local)
    {
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(local)),
            button = PointerEventData.InputButton.Left,
        };
    }

    private static bool WheelCatalog(ScrollRect scroll)
    {
        var pointer = CatalogPointer(scroll.viewport, scroll.viewport.rect.center);
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IScrollHandler>(hits[0].gameObject) != scroll.gameObject)
            return false;
        float travel = scroll.content.rect.height - scroll.viewport.rect.height;
        pointer.scrollDelta = Vector2.down * Mathf.Min(2f, travel / (2 * scroll.scrollSensitivity));
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.scrollHandler);
        return true;
    }

    private static bool DragCatalogThumb(Scrollbar bar)
    {
        var thumb = bar.handleRect;
        var pointer = CatalogPointer(thumb, thumb.rect.center);
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IBeginDragHandler>(hits[0].gameObject) != bar.gameObject)
            return false;
        pointer.pointerPressRaycast = hits[0];
        ExecuteEvents.Execute(bar.gameObject, pointer, ExecuteEvents.initializePotentialDrag);
        ExecuteEvents.Execute(bar.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(bar.gameObject, pointer, ExecuteEvents.beginDragHandler);
        var track = (RectTransform)bar.transform;
        pointer.position = CatalogPointer(track, new Vector2(track.rect.center.x, track.rect.yMin + 1)).position;
        ExecuteEvents.Execute(bar.gameObject, pointer, ExecuteEvents.dragHandler);
        ExecuteEvents.Execute(bar.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        return true;
    }

    private static bool TryHoverEditorButton(Button button, out PointerEventData pointer)
    {
        pointer = null;
        if (button == null || !button.IsInteractable()) return false;
        var rect = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        pointer = new PointerEventData(EventSystem.current)
        { position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)) };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IPointerEnterHandler>(hits[0].gameObject) != button.gameObject)
            return false;
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
        return true;
    }
}
