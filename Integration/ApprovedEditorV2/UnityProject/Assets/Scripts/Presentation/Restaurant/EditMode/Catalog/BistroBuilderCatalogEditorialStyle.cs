using UnityEngine;
using UnityEngine.UI;

/// <summary>Compact adaptation of the approved editorial product card.
/// Only presentation: canonical photos, definitions, queries and actions keep their authorities.</summary>
public static class BistroBuilderCatalogEditorialStyle
{
    public const float GridHeight = 164;
    public const float RelatedHeight = 104;
    public static readonly Color Ink = new Color32(28, 34, 27, 255);
    public static readonly Color Olive = new Color32(119, 121, 96, 255);
    private static Sprite paper, selectedPaper;

    public static Sprite Paper(bool selected)
    {
        if (selected ? selectedPaper != null : paper != null) return selected ? selectedPaper : paper;
        const int size = 96;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float edge = Mathf.Min(x, y, size - 1 - x, size - 1 - y);
            Color fill = new Color32(251, 248, 239, 255);
            // One quiet edge; no nested gold frame and no yellow fill over the photograph.
            if (edge < 1) fill = selected ? new Color32(170, 135, 75, 255) : new Color32(216, 207, 189, 255);
            else if (selected && edge < 2) fill = new Color32(241, 226, 195, 255);
            pixels[x + y * size] = fill;
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
            name = selected ? "Editorial ivory selected" : "Editorial ivory paper",
            filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels); texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f,
            100, 0, SpriteMeshType.FullRect, Vector4.one * 5);
        sprite.name = texture.name;
        if (selected) selectedPaper = sprite; else paper = sprite;
        return sprite;
    }

    public static RectTransform ImagePlate(Transform parent, float width, float height)
    {
        var rect = BistroBuilderGalleryViva.Node("ThumbnailStage", parent, 4, 4, width, height);
        // The canonical image now includes its physical room and contact shadow.
        // A quiet fallback only; never stack a second photograph or fake shadow.
        var fallback = rect.gameObject.AddComponent<Image>();
        fallback.color = new Color32(205, 194, 171, 255);
        fallback.raycastTarget = false;
        return rect;
    }

    public static RectTransform Divider(Transform parent)
    {
        var rect = BistroBuilderGalleryViva.Node("EditorialRule", parent, 15, 130, 50, .6f);
        var rule = rect.gameObject.AddComponent<Image>();
        rule.color = new Color32(170, 165, 140, 105); rule.raycastTarget = false;
        return rect;
    }

    public static void ConfigureButton(Button button)
    {
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color32(255, 252, 242, 255);
        colors.pressedColor = new Color32(241, 233, 216, 255);
        colors.selectedColor = Color.white;
        colors.fadeDuration = .09f;
        button.colors = colors;
    }
}
