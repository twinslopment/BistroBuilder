using TMPro;
using UnityEngine;

/// <summary>
/// Shared, bundled typography. Fraunces is the approved free serif alternative
/// to Recoleta; Inter carries interface and numeric data.
/// No OS-font or DEMO-glyph dependency in the Player.
/// </summary>
public static class BistroBuilderUiTypography
{
    private const string Root = "BistroBuilder/UI/Typography/";
    private static Font title, titleItalic, body, emphasis;
    private static TMP_FontAsset titleTmp, titleItalicTmp, bodyTmp, emphasisTmp;
    private static BistroBuilderUiTheme theme;
    private static BistroBuilderUiTheme Theme => theme != null ? theme :
        theme = Resources.Load<BistroBuilderUiTheme>(BistroBuilderUiThemeStyles.GastronomicThemePath);
    public static Font Title => title != null ? title : title = Theme != null && Theme.LegacyTitleFont != null
        ? Theme.LegacyTitleFont : Resources.Load<Font>(Root + "Fraunces9ptSoft-SemiBold");
    public static Font Body => body != null ? body : body = Theme != null && Theme.LegacyBodyFont != null
        ? Theme.LegacyBodyFont : Resources.Load<Font>(Root + "Inter-Regular");
    public static Font Emphasis => emphasis != null ? emphasis : emphasis = Resources.Load<Font>(Root + "Inter-SemiBold");
    public static TMP_FontAsset TitleTmp => titleTmp != null ? titleTmp : titleTmp = Create(Title);
    public static TMP_FontAsset TitleItalicTmp => titleItalicTmp != null ? titleItalicTmp : titleItalicTmp = Create(
        titleItalic != null ? titleItalic : titleItalic = Resources.Load<Font>(Root + "Fraunces9ptSoft-SemiBoldItalic"));
    public static TMP_FontAsset BodyTmp => bodyTmp != null ? bodyTmp : bodyTmp = Create(Body);
    public static TMP_FontAsset EmphasisTmp => emphasisTmp != null ? emphasisTmp : emphasisTmp = Create(Emphasis);

    private static TMP_FontAsset Create(Font font)
    {
        if (font == null) return TMP_Settings.defaultFontAsset;
        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font);
        if (asset != null)
        {
            asset.name = "BB UI " + font.name;
            asset.hideFlags = HideFlags.HideAndDontSave;
        }
        return asset;
    }
}
