using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class BistroBuilderBrandLockup
{
    private static Texture2D houseTexture;
    private static Sprite houseSprite;
    public static Texture2D House => houseTexture != null ? houseTexture :
        houseTexture = Resources.Load<Texture2D>("BistroBuilder/UI/Opening/NightIvory/House");

    public static RectTransform Add(Transform parent, string name, bool stacked)
    {
        var root = Box(parent, name, 0, 0, 1, 1);
        var image = Box(root, "House", stacked ? .24f : 0f, stacked ? .43f : .07f,
            stacked ? .76f : .38f, stacked ? 1f : .93f).gameObject.AddComponent<Image>();
        if (houseSprite == null && House != null)
        {
            var texture = House;
            houseSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f);
            houseSprite.name = "Bistro Builder House and Fork";
        }
        image.sprite = houseSprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        float left = stacked ? 0f : .42f;
        var bistro = Label(root, "Bistro", "BISTRO", left, stacked ? .17f : .36f,
            stacked ? .46f : .88f, 35, BistroBuilderTypography.Title, new Color32(249, 235, 213, 255), stacked);
        bistro.characterSpacing = -1.5f;
        var builder = Label(root, "Builder", "BUILDER", left, stacked ? 0f : .10f,
            stacked ? .18f : .37f, 18, BistroBuilderTypography.Body, new Color32(244, 223, 185, 255), stacked);
        builder.characterSpacing = 17;
        return root;
    }

    private static TMP_Text Label(Transform parent, string name, string value, float left, float bottom,
        float top, float maximumSize, TMP_FontAsset font, Color ink, bool centered)
    {
        var label = Box(parent, name, left, bottom, 1, top).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = value;
        BistroBuilderLocalizedView.Preserve(label);
        label.color = ink;
        label.fontSize = maximumSize;
        label.enableAutoSizing = true;
        label.fontSizeMin = 6;
        label.fontSizeMax = maximumSize;
        label.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Box(Transform parent, string name, float left, float bottom, float right, float top)
    {
        var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(parent, false);
        box.anchorMin = new Vector2(left, bottom);
        box.anchorMax = new Vector2(right, top);
        box.offsetMin = Vector2.zero;
        box.offsetMax = Vector2.zero;
        return box;
    }
}
