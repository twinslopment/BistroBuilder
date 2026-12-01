using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Runs on the real scene and canonical catalog. No UI-only furniture,
/// synthetic product metadata or independent editing/persistence paths.</summary>
public static class BistroBuilderEditorialInspectorAcceptance
{
    public static IEnumerator Run(Action<bool, string> check, Func<string, IEnumerator> capture)
    {
        var panel = UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var inspector = panel.GetComponent<RestaurantPlaceableInspectorPanel>();
        var gallery = panel.GetComponent<BistroBuilderGalleryViva>();
        var catalog = UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableCatalogService>();
        var interaction = UnityEngine.Object.FindFirstObjectByType<RestaurantEditInteractionController>();
        var registry = UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var finance = UnityEngine.Object.FindFirstObjectByType<BistroBuilderFinanceService>();
        var history = UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();
        var canvas = panel.GetComponentInParent<Canvas>().transform;
        long money = finance.CurrentBalanceCents; int ledger = finance.TransactionCount, undo = history.UndoCount;
        bool wasCollapsed = gallery.IsCollapsed;
        var poses = registry.RegisteredPlaceables.Where(p => p != null)
            .Select(p => (target: p, position: p.transform.position, rotation: p.transform.rotation, scale: p.transform.localScale)).ToArray();
        interaction.ClearSelection(); gallery.SetCollapsed(true);
        var captured = new HashSet<string>(); int number = 0; bool controlsExercised = false;
        foreach (var item in catalog.AvailableItems.Where(i => i != null && i.Prefab != null && i.Category != RestaurantPlaceableItemCategory.Structural))
        {
            inspector.ShowForDefinition(item);
            for (int f = 0; f < 3; f++) yield return null;
            var host = canvas.Find("BB_UIUX_PlaceableInspector");
            var view = host.Find("ReferenceDetails");
            var photo = view.Find("Preview/Image").GetComponent<Image>();
            var frame = view.Find("Preview").GetComponent<RectTransform>();
            var width = view.Find("Width").GetComponent<TMP_InputField>();
            var depth = view.Find("Depth").GetComponent<TMP_InputField>();
            var title = view.Find("Title").GetComponent<TMP_Text>(); title.ForceMeshUpdate();
            check(host.gameObject.activeInHierarchy && view.gameObject.activeInHierarchy &&
                !host.Find("Viewport").gameObject.activeSelf, "One B composition owns catalog details: " + item.DisplayName);
            check(photo.sprite == item.InspectorPreview && photo.enabled && frame.GetComponent<Mask>() != null &&
                frame.GetComponent<BistroBuilderEditorialInspectorGraphic>().Kind == BistroBuilderEditorialInspectorGraphic.Element.ArchMask,
                "The arched preview uses the actual published image: " + item.DisplayName);
            check(photo.rectTransform.anchoredPosition.sqrMagnitude < .001f &&
                photo.rectTransform.rect.width >= frame.rect.width - .01f && photo.rectTransform.rect.height >= frame.rect.height - .01f &&
                Mathf.Abs(photo.rectTransform.rect.width / photo.rectTransform.rect.height - photo.sprite.rect.width / photo.sprite.rect.height) < .001f,
                "The photo covers the arch centered and without distortion: " + item.DisplayName);
            check(title.text == item.DisplayName && title.alignment == TextAlignmentOptions.Center && !title.isTextOverflowing,
                "The full published name fits the centered editorial title: " + item.DisplayName);
            Vector3 dims = interaction.GetInspectorDimensions(item);
            check(Mathf.Abs(Read(width) - dims.x) < .06f && Mathf.Abs(Read(depth) - dims.z) < .06f && view.Find("Height") == null,
                "Width/depth show real dimensions; no height control exists: " + item.DisplayName);
            check(width.interactable == interaction.CanConfigureInspectorDimensions(item) && depth.interactable == width.interactable &&
                view.Find("DimensionRatio").GetComponent<Button>().interactable == width.interactable,
                "Each asset retains its genuine resize policy: " + item.DisplayName);
            var amount = view.Find("ResizePrice/Amount").GetComponent<TMP_Text>(); amount.ForceMeshUpdate();
            check(view.Find("ResizePrice").gameObject.activeInHierarchy && !amount.isTextOverflowing &&
                (width.interactable ? BistroBuilderEditorV2ResizeService.TryQuote(item, item.DimensionsCentimeters, dims, out long price, out _) &&
                    amount.text == BistroBuilderEditorV2ResizeService.Money(price) : amount.text == "—"),
                "The fixed footer shows the applicable expansion price clearly: " + item.DisplayName);
            int expectedVariants = Mathf.Max(1, item.FinishProfile?.Variants?.Count ?? 0);
            check(view.Find("Variants/Viewport/Content").childCount == expectedVariants &&
                view.Find("Materials/Viewport/Content").childCount > 0,
                "All actual variants and material samples are represented: " + item.DisplayName);
            check(view.Find("Materials").GetComponent<ScrollRect>().vertical == false &&
                view.Find("Variants").GetComponent<ScrollRect>().movementType == ScrollRect.MovementType.Clamped,
                "Long finish strips remain inside the panel: " + item.DisplayName);
            string family = view.Find("Eyebrow").GetComponent<TMP_Text>().text;
            if (captured.Add(family) && captured.Count <= 8)
                yield return capture("inspector_b_catalog_" + (++number).ToString("00"));
            if (!controlsExercised)
            {
                controlsExercised = true;
                bool favorite = gallery.IsFavorite(item);
                Click(view.Find("Favorite").GetComponent<Button>(), check);
                check(gallery.IsFavorite(item) != favorite, "Editorial favorite uses the canonical favorites query");
                Click(view.Find("Favorite").GetComponent<Button>(), check);
                check(gallery.IsFavorite(item) == favorite, "Favorite acceptance restores the original user state");
                if (width.interactable)
                {
                    float originalWidth = Read(width);
                    float requested = Mathf.Min(item.Prefab.GetComponent<RestaurantTableSeatingConfiguration>().ResizeDefinition.MaximumCentimeters.x, originalWidth * 1.1f);
                    width.onEndEdit.Invoke(requested.ToString(CultureInfo.InvariantCulture));
                    yield return null;
                    Vector3 configured = interaction.GetInspectorDimensions(item);
                    check(BistroBuilderEditorV2ResizeService.TryQuote(item, item.DimensionsCentimeters, configured, out long quote, out _) && quote > 0 &&
                        view.Find("ResizePrice/Amount").GetComponent<TMP_Text>().text == BistroBuilderEditorV2ResizeService.Money(quote),
                        "The fixed editorial footer shows the real Finance expansion quote from a catalog edit");
                    yield return capture("inspector_b_coste_catalogo");
                    width.onEndEdit.Invoke(originalWidth.ToString(CultureInfo.InvariantCulture));
                    yield return null;
                }
                Click(view.Find("Preview/Zoom").GetComponent<Button>(), check);
                check(view.Find("PreviewZoom").gameObject.activeInHierarchy &&
                    view.Find("PreviewZoom/LargeImage").GetComponent<Image>().sprite == item.InspectorPreview,
                    "The arched photo opens the actual full product image");
                yield return null; // Newly-created graphics receive their native raycast depth at render.
                yield return capture("inspector_b_zoom");
                Click(view.Find("PreviewZoom/CloseZoom").GetComponent<Button>(), check);
                check(!view.Find("PreviewZoom").gameObject.activeSelf, "Editorial photo zoom closes cleanly");
                // Empty ivory must block world selection, not leak clicks to a table.
                var paper = host.Find("EditorialPaper").GetComponent<BistroBuilderEditorialInspectorGraphic>();
                check(paper.raycastTarget && !host.GetComponent<Image>().enabled,
                    "Native editorial paper replaces the old frame and consumes empty-space input");
            }
        }
        check(number >= 4, "Editorial captures cover multiple real furniture families");
        foreach (var target in new[] {
            registry.RegisteredPlaceables.First(p=>p.GetComponent<RestaurantTable>()!=null),
            registry.RegisteredPlaceables.First(p=>p.GetComponent<RestaurantSeat>()!=null),
            registry.RegisteredPlaceables.First(p=>p.GetComponent<BistroBuilderBarPlaceableBinding>()!=null) })
        {
            check(interaction.TrySelectPlaceable(target), "Real world selection opens B: " + target.ItemDefinition.DisplayName);
            for (int f = 0; f < 7; f++) yield return null;
            var host = canvas.Find("BB_EditorV2_SelectionInspector"); var view = host.Find("ReferenceDetails");
            check(host.gameObject.activeInHierarchy && view.gameObject.activeInHierarchy &&
                !canvas.Find("BB_UIUX_PlaceableInspector").gameObject.activeInHierarchy,
                "The world inspector reuses B with no duplicate catalog panel");
            check(view.Find("Preview/Image").GetComponent<Image>().sprite == target.ItemDefinition.InspectorPreview,
                "World selection binds its own actual asset photograph");
            if (target.GetComponent<RestaurantTable>() != null)
                check(view.Find("TableCapacity").GetComponent<TMP_Text>().text.StartsWith(target.GetComponent<RestaurantTable>().Capacity + " plazas") &&
                    view.Find("ResizePrice/Amount").GetComponent<TMP_Text>().text == "0 €",
                    "The editorial table reports canonical capacity and idle expansion cost");
            else check(!view.Find("Width").GetComponent<TMP_InputField>().interactable &&
                view.Find("ResizePrice/Amount").GetComponent<TMP_Text>().text == "—",
                "Non-tables expose reference dimensions without fictitious expansion prices");
            yield return capture("inspector_b_world_" + (target.GetComponent<RestaurantTable>() != null ? "mesa" : target.GetComponent<RestaurantSeat>() != null ? "silla" : "barra"));
        }
        interaction.ClearSelection(); inspector.Hide(); gallery.SetCollapsed(wasCollapsed);
        for (int f = 0; f < 3; f++) yield return null;
        check(finance.CurrentBalanceCents == money && finance.TransactionCount == ledger && history.UndoCount == undo &&
            poses.All(p => p.target != null && p.target.transform.position == p.position &&
                Quaternion.Angle(p.target.transform.rotation, p.rotation) < .001f && p.target.transform.localScale == p.scale),
            "Browsing editorial inspectors changes no furniture, finances or history");
    }
    private static float Read(TMP_InputField input) => float.Parse(input.text.Replace(',', '.'), CultureInfo.InvariantCulture);
    private static void Click(Button button, Action<bool, string> check)
    {
        Canvas.ForceUpdateCanvases(); var events = EventSystem.current;
        var rect = (RectTransform)button.transform;
        var data = new PointerEventData(events) { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)), button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>(); events.RaycastAll(data, hits);
        check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button,
            "Native pointer raycast reaches editorial control: " + button.name + " depth=" + button.targetGraphic.depth +
            " culled=" + button.targetGraphic.canvasRenderer.cull + " point=" + data.position + " hits=" +
            string.Join(",",hits.Take(4).Select(h=>h.gameObject.name+"/"+h.gameObject.GetComponentInParent<Button>()?.name)));
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
    }
}
