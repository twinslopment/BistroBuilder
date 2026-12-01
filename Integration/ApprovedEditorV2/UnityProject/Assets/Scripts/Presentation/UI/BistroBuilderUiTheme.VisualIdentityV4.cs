using TMPro;
using UnityEngine;
public sealed partial class BistroBuilderUiTheme
{
    [SerializeField] private Font legacyTitleFont;
    [SerializeField] private Font legacyBodyFont;
    [SerializeField] private Color overlay = BistroBuilderUiTokens.Overlay;
    [SerializeField] private Color lightSurface = new Color32(233, 225, 214, 255);
    [SerializeField] private Color creamSurface = new Color32(245, 239, 230, 255);
    [SerializeField] private Color textOnLight = new Color32(41, 38, 34, 255);
    [SerializeField] private Color secondaryTextOnLight = new Color32(98, 89, 79, 255);
    [SerializeField] private Color successOnLight = new Color32(54, 80, 42, 255);
    [SerializeField] private Color attentionOnLight = new Color32(117, 81, 29, 255);
    [SerializeField] private Color criticalOnLight = new Color32(145, 54, 45, 255);
    [SerializeField] private Color infoOnLight = new Color32(57, 83, 98, 255);
    [SerializeField] private float titleSize = 34f;
    [SerializeField] private float headingSize = 26f;
    [SerializeField] private float bodySize = 20f;
    [SerializeField] private float captionSize = 18f;
    [SerializeField] private float kpiSize = 32f;
    public Font LegacyTitleFont => legacyTitleFont != null ? legacyTitleFont : legacyBodyFont;
    public Font LegacyBodyFont => legacyBodyFont;
    public Color LightSurface => lightSurface;
    public Color CreamSurface => creamSurface;
    public Color TextOnLight => textOnLight;
    public Color SecondaryTextOnLight => secondaryTextOnLight;
    public Color SuccessOnLight => successOnLight;
    public Color AttentionOnLight => attentionOnLight;
    public Color CriticalOnLight => criticalOnLight;
    public Color InfoOnLight => infoOnLight;
    public float TitleSize => titleSize;
    public float HeadingSize => headingSize;
    public float BodySize => bodySize;
    public float CaptionSize => captionSize;
    public float KpiSize => kpiSize;
    public Color Overlay => overlay;
}
