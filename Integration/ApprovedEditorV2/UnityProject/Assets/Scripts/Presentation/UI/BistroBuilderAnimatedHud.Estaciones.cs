using BistroBuilder.UI.Iconography;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderAnimatedHud
{
    RectTransform financeStation, timeStation, sceneFade, signatureRule, clockIcon, serviceDot;
    BistroBuilderOperationsGraphic speedGlow;
    Graphic[] speedGlyphs;
    HudControl[] stationCommands;
    int flashedControl = -1;
    float flashAmount;

    static readonly Color32 StationTop = new(58, 49, 40, 255);
    static readonly Color32 StationBottom = new(40, 37, 31, 255);
    static readonly Color32 StationEdge = new(181, 139, 90, 210);
    static readonly Color32 BrassLight = new(247, 215, 164, 255);
    static readonly Color32 BrassShade = new(210, 161, 98, 255);
    static readonly Color32 DarkInk = new(57, 39, 24, 255);

    void BuildStations()
    {
        sceneFade = AddOperationsGraphic(root, "StationSceneFade", 0,
            new Color32(38, 29, 21, 0), new Color32(38, 29, 21, 213)).rectTransform;
        financeStation = AddOperationsGraphic(root, "FinanceStation", 12, StationTop, StationBottom, StationEdge).rectTransform;
        timeStation = AddOperationsGraphic(root, "TimeStation", 12, StationTop, StationBottom, StationEdge).rectTransform;
        signatureRule = AddOperationsGraphic(root, "EditorialSignatureRule", 1,
            new Color32(162, 115, 64, 170), new Color32(222, 177, 115, 240)).rectTransform;
    }

    void BuildTimeControls(BBIconCatalog iconCatalog)
    {
        speed = Rect("SpeedControl", root);
        stationCommands = config.controls.OrderBy(command =>
            command.name == "Pause" ? -2 : command.name == "Play" ? -1 : command.part).ToArray();
        speedGlyphs = new Graphic[stationCommands.Length];
        for (int i = 0; i < stationCommands.Length; i++)
        {
            var command = stationCommands[i];
            var surface = AddOperationsGraphic(speed, command.name, 5, Color.clear, Color.clear);
            surface.raycastTarget = true;
            var control = surface.gameObject.AddComponent<Button>();
            control.targetGraphic = surface;
            var colors = control.colors;
            colors.normalColor = new Color(.90f, .90f, .90f);
            colors.highlightedColor = colors.selectedColor = new Color(1.23f, 1.15f, 1.04f);
            colors.pressedColor = new Color(.78f, .73f, .64f);
            colors.disabledColor = new Color(.68f, .65f, .60f, .55f);
            colors.fadeDuration = .10f;
            control.colors = colors;
            int index = i;
            control.onClick.AddListener(() => Press(command, index));
            controls.Add(control);
            if (command.multiplier > 0)
            {
                var label = Text("Rate", control.transform, "×" + command.multiplier.ToString("0"), 14, true);
                label.alignment = TextAlignmentOptions.Center;
                Fill(label.rectTransform);
                speedGlyphs[i] = label;
            }
            else
            {
                var icon = Picture("Symbol", control.transform,
                    iconCatalog.GetSprite(command.name == "Pause" ? BBIconId.ActionPause : BBIconId.ActionResume));
                icon.useSpriteMesh = true;
                speedGlyphs[i] = icon;
            }
        }
        speedGlow = AddOperationsGraphic(speed, "TimeControlFlash", 5,
            new Color32(242, 195, 117, 45), new Color32(234, 178, 96, 25), new Color32(255, 222, 167, 130));
        speedGlow.gameObject.SetActive(false);
        speedMarker = Rect("ActiveSpeedMarker", speed);
        Surface(speedMarker, new Color32(235, 190, 125, 255));
    }

    void LayoutTimeControls(float x, float centerY, float width, float textScale)
    {
        const float rowHeight = 42;
        Place(speed, x, centerY - rowHeight * .5f, width, rowHeight);
        float unit = width / 166;
        float offset = 0;
        for (int i = 0; i < controls.Count; i++)
        {
            string name = stationCommands[i].name;
            bool pause = name == "Pause";
            bool play = name == "Play";
            float cell = (play ? 38 : pause ? 29 : 27) * unit;
            float height = play ? 38 : pause ? 28 : 30;
            Place((RectTransform)controls[i].transform, offset, (rowHeight - height) * .5f, cell, height);
            if (speedGlyphs[i] is TMP_Text label)
                label.fontSize = Mathf.Min(12 * textScale, cell * .62f);
            else
            {
                float edge = play ? 17 : 14;
                Place(speedGlyphs[i].rectTransform, (cell-edge)*.5f, (height-edge)*.5f, edge, edge);
            }
            offset += cell + 4.5f * unit;
        }
    }

    void LayoutStationMetric(RectTransform icon, float iconWidth, float iconHeight, TMP_Text value, TMP_Text caption,
        float x, float width, float centerY, float valueHeight, float captionHeight, float textScale, bool stacked)
    {
        const float gap = 9;
        float available = Mathf.Max(1f, width - (stacked ? 0 : iconWidth + gap));
        float labelX = x + (stacked ? 0 : iconWidth + gap);
        float labelsHeight = captionHeight + valueHeight + 1;
        float captionY = centerY - (labelsHeight + (stacked ? iconHeight : 0)) * .5f;
        float iconY = stacked ? captionY + labelsHeight : centerY - iconHeight * .5f;
        Place(icon, stacked ? x + (width-iconWidth)*.5f : x, iconY, iconWidth, iconHeight);
        Place(value.rectTransform, labelX, captionY + captionHeight + 1, available, valueHeight);
        Place(caption.rectTransform, labelX, captionY, available, captionHeight);
        value.alignment = caption.alignment = stacked ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        if (value != balance)
        {
            value.enableAutoSizing = true;
            value.fontSizeMin = 13;
            value.fontSizeMax = value.fontSize;
        }
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 9;
        caption.fontSizeMax = 12 * textScale;
    }

    void UpdateSpeedAppearance()
    {
        int part = SelectedSpeedPart;
        if (part != markerPart)
        {
            markerPart = part;
            speedMarker.gameObject.SetActive(part >= 0);
            for (int i = 0; i < controls.Count; i++)
            {
                var command = stationCommands[i];
                bool play = command.name == "Play";
                bool pause = command.name == "Pause";
                bool selected = command.part == part || (play && part > 0);
                float radius = play || pause ? 20 : 5;
                Color top = selected ? BrassLight : new Color32(64, 53, 42, 255);
                Color bottom = selected ? BrassShade : new Color32(48, 41, 33, 255);
                Color edge = selected || pause || play ? StationEdge : Color.clear;
                ((BistroBuilderOperationsGraphic)controls[i].targetGraphic).Paint(radius, top, bottom, edge);
                speedGlyphs[i].color = selected ? DarkInk : BistroBuilderHudAppearance.Brass;
                if (part < 0 || command.part != part || play) continue;
                var cell = (RectTransform)controls[i].transform;
                Place(speedMarker, cell.anchoredPosition.x + cell.rect.width * .5f - 4, cell.anchoredPosition.y - 2, 8, 1);
            }
        }

        float elapsed = Time.unscaledTime - flashAt;
        flashAmount = elapsed < .55f ? Mathf.Sin(Mathf.Clamp01(elapsed / .55f) * Mathf.PI) : 0;
        bool flashing = flashedControl >= 0 && flashAmount > .001f;
        if (speedGlow.gameObject.activeSelf != flashing) speedGlow.gameObject.SetActive(flashing);
        if (!flashing) return;
        var target = (RectTransform)controls[flashedControl].transform;
        Place(speedGlow.rectTransform, target.anchoredPosition.x, target.anchoredPosition.y, target.rect.width, target.rect.height);
        speedGlow.color = new Color(1, 1, 1, flashAmount);
    }

    static BistroBuilderOperationsGraphic AddOperationsGraphic(Transform parent, string name, float radius,
        Color top, Color bottom, Color edge = default)
    {
        var graphic = Rect(name, parent).gameObject.AddComponent<BistroBuilderOperationsGraphic>();
        graphic.raycastTarget = false;
        graphic.Paint(radius, top, bottom, edge);
        return graphic;
    }
}

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class BistroBuilderOperationsGraphic : MaskableGraphic
{
    float radius;
    Color top, bottom, border;

    public void Paint(float cornerRadius, Color upper, Color lower, Color edge)
    {
        radius = cornerRadius;
        top = upper;
        bottom = lower;
        border = edge;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var bounds = rectTransform.rect;
        if (bounds.width < 2 || bounds.height < 2) return;
        float pixelScale = BistroBuilderUiSharpGeometry.PixelsPerUnit(this);
        if (border.a > 0)
        {
            BistroBuilderUiSharpGeometry.Rounded(mesh, bounds, radius, border, border, color, pixelScale);
            if (top.a == 0 && bottom.a == 0)
            {
                // A dark hollow-looking face leaves a warm, legible rim on the transport controls.
                Color face = new Color32(45, 37, 29, 255);
                BistroBuilderUiSharpGeometry.Rounded(mesh, Inset(bounds), radius-1, face, face, color, pixelScale);
                return;
            }
            bounds = Inset(bounds);
        }
        BistroBuilderUiSharpGeometry.Rounded(mesh, bounds, Mathf.Max(0, radius-(border.a > 0 ? 1 : 0)),
            top, bottom, color, pixelScale);
    }

    static Rect Inset(Rect rect) => new(rect.x+1, rect.y+1, rect.width-2, rect.height-2);
}
