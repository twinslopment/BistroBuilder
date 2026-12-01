using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared V4 presentation for the existing menu/portfolio/recipe views.</summary>
internal static class BistroBuilderMenuVisualStyle
{
    private static BistroBuilderUiTheme theme;
    public static BistroBuilderUiTheme Theme => theme != null ? theme : theme =
        Resources.Load<BistroBuilderUiTheme>(BistroBuilderUiThemeStyles.GastronomicThemePath);
    public static Color Ink => Theme != null ? Theme.TextOnLight : new Color32(41, 38, 34, 255);
    public static Color MutedInk => Theme != null ? Theme.SecondaryTextOnLight : new Color32(98, 89, 79, 255);
    public static Color Light => Theme != null ? Theme.TextPrimary : new Color32(245, 239, 230, 255);
    public static Color MutedLight => Theme != null ? Theme.TextSecondary : new Color32(200, 191, 179, 255);
    public static Color Bronze => Theme != null ? Theme.Primary : new Color32(176, 142, 99, 255);

    public static BistroBuilderUiThemeScope Own(Transform root)
    {
        var scope = root.GetComponent<BistroBuilderUiThemeScope>();
        if (scope == null) scope = root.gameObject.AddComponent<BistroBuilderUiThemeScope>();
        scope.Configure(Theme);
        foreach (var inherited in root.GetComponentsInChildren<BistroBuilder.UI.Iconography.BBIconButton>(true))
        {
            inherited.enabled = false;
            inherited.transform.Find("BB_Icon21B")?.gameObject.SetActive(false);
        }
        return scope;
    }

    public static void Text(Text text, float size, bool title, Color color)
    {
        if (text == null) return;
        text.font = title ? BistroBuilderUiTypography.Title : BistroBuilderUiTypography.Body;
        text.fontStyle = FontStyle.Normal;
        text.fontSize = Mathf.RoundToInt(size);
        text.color = color;
        text.resizeTextForBestFit = false;
        text.raycastTarget = false;
        BistroBuilderUiThemeStyles.Tag(text, title ? BistroBuilderUiStyleRole.Heading : BistroBuilderUiStyleRole.Body,
            preserveColor: true, preserveSize: true, preserveFont: true);
    }

    public static void StyleTree(Transform root, float bodySize = 20f)
    {
        if (root == null) return;
        foreach (InputField input in root.GetComponentsInChildren<InputField>(true))
        {
            if (input.targetGraphic is Image image)
            {
                image.sprite = BistroBuilderUiArt.IvoryButton;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
                BistroBuilderUiThemeStyles.Tag(image, BistroBuilderUiStyleRole.CreamSurface, preserveColor: true);
                input.targetGraphic.CrossFadeColor(Color.white, 0f, true, true);
            }
            ColorBlock colors = input.colors;
            colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.95f, 0.93f, 0.88f);
            colors.disabledColor = new Color(0.78f, 0.77f, 0.74f, 1f);
            input.colors = colors;
            input.caretColor = Ink;
            input.selectionColor = new Color(Bronze.r, Bronze.g, Bronze.b, 0.32f);
            Text(input.textComponent, bodySize, false, Ink);
            if (input.placeholder is Text placeholder) Text(placeholder, bodySize, false, MutedInk);
        }
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            bool light = BistroBuilderUiThemeStyles.IsOnLightSurface(button.transform.parent);
            if (light) BistroBuilderUiArt.ApplyIvoryButton(button);
            else BistroBuilderUiArt.ApplyButton(button, false);
            foreach (Text label in button.GetComponentsInChildren<Text>(true))
                Text(label, 18f, false, light ? Ink : Light);
        }
        foreach (Toggle toggle in root.GetComponentsInChildren<Toggle>(true))
        {
            if (toggle.targetGraphic is Image box)
            {
                box.sprite = BistroBuilderUiArt.IvoryButton;
                box.type = Image.Type.Sliced;
                box.color = Color.white;
                box.CrossFadeColor(Color.white, 0f, true, true);
                ColorBlock colors = toggle.colors;
                colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
                colors.pressedColor = new Color(0.94f, 0.92f, 0.86f);
                colors.disabledColor = new Color(0.78f, 0.77f, 0.74f);
                toggle.colors = colors;
            }
            if (toggle.graphic != null) toggle.graphic.color = Bronze;
        }
        foreach (Text text in root.GetComponentsInChildren<Text>(true))
        {
            if (text.GetComponent<BistroBuilderUiStyleTag>() != null) continue;
            bool light = BistroBuilderUiThemeStyles.IsOnLightSurface(text.transform);
            Text(text, bodySize, false, light ? Ink : Light);
        }
        foreach (ScrollRect scroll in root.GetComponentsInChildren<ScrollRect>(true))
        {
            if (scroll.GetComponent<Image>() is Image background) background.color = Color.clear;
            if (scroll.viewport != null && scroll.viewport.GetComponent<Image>() is Image viewport) viewport.color = Color.clear;
            BistroBuilderUiThemeStyles.AddVerticalScrollbar(scroll);
        }
    }

    public static void Primary(Button button)
    {
        if (button == null) return;
        BistroBuilderUiArt.ApplyButton(button, true);
        foreach (Text label in button.GetComponentsInChildren<Text>(true)) Text(label, 20f, false, Ink);
    }

    public static void Selection(Button button, bool selected)
    {
        if (button == null) return;
        BistroBuilderUiArt.ApplyButton(button, selected);
        foreach (Text label in button.GetComponentsInChildren<Text>(true)) Text(label, 20f, false, selected ? Ink : Light);
    }

    public static void Place(RectTransform rect, float minX, float minY, float maxX, float maxY,
        float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(right, top);
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        return BistroBuilderMenuEditorUiFactory.CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    }

    public static Text Label(string name, Transform parent, string value, float size, bool title, Color color)
    {
        Text text = BistroBuilderMenuEditorUiFactory.CreateText(name, parent, value, Mathf.RoundToInt(size), TextAnchor.MiddleLeft, color);
        Text(text, size, title, color);
        return text;
    }

    public static void FitTextHeight(Text text, float minimum)
    {
        if (text == null) return;
        LayoutElement element = text.GetComponent<LayoutElement>();
        if (element == null) element = text.gameObject.AddComponent<LayoutElement>();
        element.minHeight = minimum;
        element.preferredHeight = Mathf.Max(minimum, text.preferredHeight + 4f);
        element.flexibleHeight = 0f;
        text.verticalOverflow = VerticalWrapMode.Overflow;
    }
}
