using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderEditorV2ItemDetailsView
{
    private Func<BistroBuilderResizeFeedback> readResizeFeedback;
    private RectTransform resizePriceRow;
    private TMP_Text resizePriceCaption, resizePriceValue;
    private TMP_Text tableCapacity;
    private GameObject capacityIcon;

    private void BuildResizePrice()
    {
        tableCapacity = gallery.Label("TableCapacity", root, "", 42, 354, 255, 23, 11.5f,
            false, new Color32(79, 56, 32, 255));
        var icon = BistroBuilderGalleryViva.Node("CapacityIcon", root, 21, 356, 16, 17).gameObject.AddComponent<BistroBuilderResizeGraphic>();
        capacityIcon = icon.gameObject; icon.raycastTarget = false;
        Color brass = new Color32(121, 86, 42, 255);
        icon.Disc(new Vector2(8, -3), 2.4f, brass);
        icon.Disc(new Vector2(2, -5), 1.8f, brass);
        icon.Disc(new Vector2(14, -5), 1.8f, brass);
        icon.RoundRect(new Rect(3.5f, -15, 9, 8.5f), 2, brass);
        icon.RoundRect(new Rect(0, -15, 3, 6), 1, brass);
        icon.RoundRect(new Rect(13, -15, 3, 6), 1, brass);
        icon.SetVerticesDirty();
        resizePriceRow = BistroBuilderGalleryViva.Node("ResizePrice", root, 16, 688, 286, 35);
        var backing = BistroBuilderGalleryViva.Node("Paper", resizePriceRow, 0, 0, 286, 35).gameObject.AddComponent<Image>();
        backing.color = new Color32(249,239,220,255); backing.raycastTarget = false;
        var rule = BistroBuilderGalleryViva.Node("Rule", resizePriceRow, 0, 0, 286, .6f).gameObject.AddComponent<Image>();
        rule.color = new Color32(179, 139, 86, 160); rule.raycastTarget = false;
        resizePriceCaption = gallery.Label("Caption", resizePriceRow, "Coste de ampliación", 5, 6, 183, 25, 13,
            true, new Color32(76, 47, 24, 255));
        resizePriceValue = gallery.Label("Amount", resizePriceRow, "0 €", 188, 3, 91, 29, 18,
            true, new Color32(105, 68, 27, 255));
        resizePriceValue.alignment = TextAlignmentOptions.MidlineRight;
        resizePriceValue.enableAutoSizing = true; resizePriceValue.fontSizeMin = 12; resizePriceValue.fontSizeMax = 18;
    }

    private void RefreshResizeFeedback()
    {
        var configuration = definition?.Prefab?.GetComponent<RestaurantTableSeatingConfiguration>();
        var state = readResizeFeedback != null ? readResizeFeedback() : default;
        if (configuration != null)
        {
            int capacity = state.Capacity;
            if (capacity <= 0)
            {
                Vector3 dims = readDimensions != null ? readDimensions() : definition.DimensionsCentimeters;
                capacity = configuration.ResizeDefinition != null
                    ? configuration.ResizeDefinition.ResolveLayout(dims.x * .01f, dims.z * .01f, configuration.Definition).Capacity
                    : configuration.MaximumCustomers;
            }
            tableCapacity.text = capacity + " plazas" + (readResizeFeedback != null
                ? " · " + state.UsableSeats + " con silla" : " · según dimensiones");
        }
        else
        {
            var bar = definition?.Prefab?.GetComponent<BistroBuilderBarPlaceableBinding>();
            if (bar != null) tableCapacity.text = bar.Spots.Count + " plazas de barra";
            else if (definition != null && definition.Category == RestaurantPlaceableItemCategory.Seating)
                tableCapacity.text = "Asiento individual";
            else tableCapacity.text = definition == null ? "Artículo seleccionado" :
                definition.PlacementScope == RestaurantPlaceableEnvironmentScope.InteriorOnly ? "Uso interior" :
                definition.PlacementScope == RestaurantPlaceableEnvironmentScope.ExteriorOnly ? "Uso exterior" : "Interior y exterior";
        }
        bool seating = configuration != null || definition?.Prefab?.GetComponent<BistroBuilderBarPlaceableBinding>() != null ||
            definition != null && definition.Category == RestaurantPlaceableItemCategory.Seating;
        capacityIcon.SetActive(seating);
        BistroBuilderGalleryViva.Place(tableCapacity.rectTransform, seating ? 42 : 21, 354, seating ? 255 : 276, 23);
        bool configured = readResizeFeedback != null && resize != null;
        var feedback = configured ? state : default;
        long catalogQuote = 0;
        bool catalogPricing = !configured && resize != null && definition != null &&
            BistroBuilderEditorV2ResizeService.TryQuote(definition, definition.DimensionsCentimeters,
                readDimensions != null ? readDimensions() : definition.DimensionsCentimeters, out catalogQuote, out _);
        resizePriceValue.text = configured ? BistroBuilderEditorV2ResizeService.Money(feedback.Visible ? feedback.CostCents : 0)
            : catalogPricing ? BistroBuilderEditorV2ResizeService.Money(catalogQuote) : "—";
        resizePriceCaption.text = feedback.Active || catalogPricing && catalogQuote > 0 ? "Ampliación prevista"
            : feedback.Visible && feedback.Valid ? "Ampliación aplicada" : resize == null ? "Medidas fijas" : "Coste de ampliación";
        if (feedback.Visible && transformStatus != null) transformStatus.text = feedback.Message;
        FocusResizeField(width, feedback.Active && feedback.Axis == 0, feedback.Valid);
        FocusResizeField(depth, feedback.Active && feedback.Axis == 2, feedback.Valid);
        if (feedback.Active) CloseNumericMenu();
    }
    private static void FocusResizeField(TMP_InputField field, bool focused, bool valid)
    {
        var surface = field.targetGraphic as Image;
        if (surface == null) return;
        surface.sprite = BistroBuilderGalleryVivaArt.Surface(focused);
        surface.color = focused && !valid ? new Color32(255, 216, 197, 255) : Color.white;
    }
}
