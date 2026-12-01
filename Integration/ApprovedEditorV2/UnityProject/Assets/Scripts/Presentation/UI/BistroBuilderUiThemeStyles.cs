using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared explicit styles for the progressive visual migration.</summary>
public static class BistroBuilderUiThemeStyles
{
    public const string GastronomicThemePath = "BistroBuilder/UI/BistroBuilderGastronomicTheme";
    private static Sprite roundedPanel;

    public static void RoundPanel(Image image)
    {
        if (image == null) return;
        if (roundedPanel == null)
        {
            const int size = 32;
            const float radius = 8f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "BB UI rounded surface";
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius));
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius));
                float distance = Mathf.Sqrt(Mathf.Max(0f, dx) * Mathf.Max(0f, dx) + Mathf.Max(0f, dy) * Mathf.Max(0f, dy));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius + 0.5f - distance));
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            roundedPanel = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f,
                100f, 0, SpriteMeshType.FullRect, Vector4.one * radius);
            roundedPanel.name = texture.name;
            roundedPanel.hideFlags = HideFlags.HideAndDontSave;
        }
        image.sprite = roundedPanel;
        image.type = Image.Type.Sliced;
    }

    public static BistroBuilderUiStyleTag Tag(Component target, BistroBuilderUiStyleRole role,
        bool preserveColor = false, bool preserveSize = false, bool preserveFont = false)
    {
        BistroBuilderUiStyleTag tag = target.GetComponent<BistroBuilderUiStyleTag>();
        if (tag == null) tag = target.gameObject.AddComponent<BistroBuilderUiStyleTag>();
        tag.Configure(role, preserveColor, preserveSize, preserveFont);
        return tag;
    }

    public static void Apply(BistroBuilderUiStyleTag tag, BistroBuilderUiTheme theme)
    {
        if (tag == null || theme == null || tag.Role == BistroBuilderUiStyleRole.Auto) return;
        Button button = tag.GetComponent<Button>();
        Image image = tag.GetComponent<Image>();
        if (image != null && !tag.PreserveGraphicColor)
        {
            Color color = SurfaceColor(theme, tag.Role);
            if (button != null && button.transition == Selectable.Transition.ColorTint)
            {
                // Preserve the view's transition and navigation policy.
                ColorBlock colors = button.colors;
                colors.normalColor = color;
                colors.highlightedColor = Color.Lerp(color, Color.white, 0.08f);
                colors.pressedColor = Color.Lerp(color, Color.black, 0.12f);
                colors.selectedColor = colors.highlightedColor;
                colors.disabledColor = Color.Lerp(color, theme.Surface2, 0.65f);
                button.colors = colors;
                color = Color.white;
            }
            if (image.color != color) image.color = color;
            // A factory may have tinted the CanvasRenderer before the view
            // switched the Button to None. Graphic.color alone does not clear
            // that multiplier, which would turn the explicit bronze nearly black.
            if (button != null && button.transition == Selectable.Transition.None && button.targetGraphic != null)
                button.targetGraphic.CrossFadeColor(Color.white, 0f, true, true);
        }

        BistroBuilderUiStyleRole surfaceRole = NearestSurfaceRole(tag.transform);
        bool light = IsLight(surfaceRole);
        Color textColor = TextColor(theme, tag.Role, light);
        if (tag.Role == BistroBuilderUiStyleRole.Caption &&
            (surfaceRole == BistroBuilderUiStyleRole.SelectedTab || surfaceRole == BistroBuilderUiStyleRole.PrimaryButton))
            textColor = theme.TextOnLight;
        Text legacy = tag.GetComponent<Text>();
        if (legacy != null)
        {
            if (!tag.PreserveGraphicColor) legacy.color = textColor;
            Font font = IsHeading(tag.Role) ? theme.LegacyTitleFont : theme.LegacyBodyFont;
            if (!tag.PreserveFont && font != null && legacy.font != font) legacy.font = font;
            if (!tag.PreserveFontSize) legacy.fontSize = Mathf.RoundToInt(FontSize(theme, tag.Role));
        }
        TMP_Text tmp = tag.GetComponent<TMP_Text>();
        if (tmp != null)
        {
            if (!tag.PreserveGraphicColor) tmp.color = textColor;
            TMP_FontAsset font = IsHeading(tag.Role) ? theme.TitleFont : theme.BodyFont;
            if (!tag.PreserveFont && font != null && tmp.font != font) tmp.font = font;
            if (!tag.PreserveFontSize) tmp.fontSize = FontSize(theme, tag.Role);
        }
    }

    public static void AddVerticalScrollbar(ScrollRect scroll)
    {
        if (scroll == null || scroll.verticalScrollbar != null) return;
        var root = new GameObject("VerticalScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        root.layer = scroll.gameObject.layer;
        root.transform.SetParent(scroll.transform, false);
        RectTransform rect = (RectTransform)root.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.offsetMin = new Vector2(-24f, 0f);
        rect.offsetMax = Vector2.zero;
        Tag(root.GetComponent<Image>(), BistroBuilderUiStyleRole.Surface);
        RoundPanel(root.GetComponent<Image>());

        var handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.layer = root.layer;
        handleObject.transform.SetParent(root.transform, false);
        RectTransform handle = (RectTransform)handleObject.transform;
        handle.anchorMin = Vector2.zero;
        handle.anchorMax = Vector2.one;
        handle.offsetMin = new Vector2(4f, 4f);
        handle.offsetMax = new Vector2(-4f, -4f);
        Image handleImage = handleObject.GetComponent<Image>();
        Tag(handleImage, BistroBuilderUiStyleRole.SelectedTab);
        RoundPanel(handleImage);
        Scrollbar bar = root.GetComponent<Scrollbar>();
        bar.handleRect = handle;
        bar.targetGraphic = handleImage;
        bar.direction = Scrollbar.Direction.BottomToTop;
        bar.transition = Selectable.Transition.None;
        Navigation navigation = bar.navigation;
        navigation.mode = Navigation.Mode.None;
        bar.navigation = navigation;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scroll.viewport.offsetMax = new Vector2(-32f, scroll.viewport.offsetMax.y);
    }

    public static Color SurfaceColor(BistroBuilderUiTheme theme, BistroBuilderUiStyleRole role)
    {
        switch (role)
        {
            case BistroBuilderUiStyleRole.Background: return theme.Background;
            case BistroBuilderUiStyleRole.LightSurface: return theme.LightSurface;
            case BistroBuilderUiStyleRole.CreamSurface: return theme.CreamSurface;
            case BistroBuilderUiStyleRole.PrimaryButton:
            case BistroBuilderUiStyleRole.SelectedTab: return theme.Primary;
            case BistroBuilderUiStyleRole.DestructiveButton: return theme.CriticalOnLight;
            case BistroBuilderUiStyleRole.Tab:
            case BistroBuilderUiStyleRole.SecondaryButton:
            case BistroBuilderUiStyleRole.Field: return theme.Surface2;
            case BistroBuilderUiStyleRole.Divider: return new Color(theme.WarmAccent.r, theme.WarmAccent.g, theme.WarmAccent.b, 0.30f);
            case BistroBuilderUiStyleRole.Overlay: return theme.Overlay;
            case BistroBuilderUiStyleRole.SurfaceElevated: return theme.SurfaceElevated;
            default: return theme.Surface1;
        }
    }

    public static Color TextColor(BistroBuilderUiTheme theme, BistroBuilderUiStyleRole role, bool light)
    {
        switch (role)
        {
            case BistroBuilderUiStyleRole.Caption: return light ? theme.SecondaryTextOnLight : theme.TextSecondary;
            case BistroBuilderUiStyleRole.StatusSuccess: return light ? theme.SuccessOnLight : theme.Success;
            case BistroBuilderUiStyleRole.StatusAttention: return light ? theme.AttentionOnLight : theme.Attention;
            case BistroBuilderUiStyleRole.StatusCritical: return light ? theme.CriticalOnLight : theme.Critical;
            case BistroBuilderUiStyleRole.StatusInfo: return light ? theme.InfoOnLight : theme.Info;
            default: return light ? theme.TextOnLight : theme.TextPrimary;
        }
    }

    public static bool IsOnLightSurface(Transform target) => IsLight(NearestSurfaceRole(target));

    private static bool IsLight(BistroBuilderUiStyleRole role) =>
        role == BistroBuilderUiStyleRole.LightSurface || role == BistroBuilderUiStyleRole.CreamSurface ||
        role == BistroBuilderUiStyleRole.PrimaryButton || role == BistroBuilderUiStyleRole.SelectedTab;

    private static BistroBuilderUiStyleRole NearestSurfaceRole(Transform target)
    {
        for (Transform current = target; current != null; current = current.parent)
        {
            BistroBuilderUiStyleTag tag = current.GetComponent<BistroBuilderUiStyleTag>();
            if (tag != null)
            {
                switch (tag.Role)
                {
                    case BistroBuilderUiStyleRole.LightSurface:
                    case BistroBuilderUiStyleRole.CreamSurface:
                    case BistroBuilderUiStyleRole.PrimaryButton:
                    case BistroBuilderUiStyleRole.SelectedTab:
                    case BistroBuilderUiStyleRole.Background:
                    case BistroBuilderUiStyleRole.Surface:
                    case BistroBuilderUiStyleRole.SurfaceElevated:
                    case BistroBuilderUiStyleRole.Overlay:
                    case BistroBuilderUiStyleRole.Tab:
                    case BistroBuilderUiStyleRole.Field:
                    case BistroBuilderUiStyleRole.Row:
                    case BistroBuilderUiStyleRole.BottomDock:
                    case BistroBuilderUiStyleRole.SecondaryButton:
                    case BistroBuilderUiStyleRole.DestructiveButton: return tag.Role;
                }
            }
            if (current.GetComponent<BistroBuilderUiThemeScope>() != null) break;
        }
        return BistroBuilderUiStyleRole.Background;
    }

    private static bool IsHeading(BistroBuilderUiStyleRole role) =>
        role == BistroBuilderUiStyleRole.Title || role == BistroBuilderUiStyleRole.Heading;

    private static float FontSize(BistroBuilderUiTheme theme, BistroBuilderUiStyleRole role)
    {
        switch (role)
        {
            case BistroBuilderUiStyleRole.Title: return theme.TitleSize;
            case BistroBuilderUiStyleRole.Heading: return theme.HeadingSize;
            case BistroBuilderUiStyleRole.Caption: return theme.CaptionSize;
            case BistroBuilderUiStyleRole.Kpi: return theme.KpiSize;
            default: return theme.BodySize;
        }
    }
}
