using TMPro;
using UnityEngine;
using UnityEngine.UI;
using A = BistroBuilderEditorEditorialArt;
using S = BistroBuilderEditChromeSymbol;

public sealed partial class BistroBuilderEditorEditorialView
{
    private const float HeaderLightingX = 526;
    private const float HeaderHeight = 67;
    private const float HeaderStart = 139;
    private const float HeaderActionsX = 1227;
    private RectTransform headerControls, headerActions, headerTitle;
    private BistroBuilderEditorialHeaderBackdrop headerBackdrop;

    private void BuildGraphiteHeader()
    {
        headerBackdrop = A.Node(root, "Cabecera", HeaderStart, 0, 1672 - HeaderStart, 106)
            .gameObject.AddComponent<BistroBuilderEditorialHeaderBackdrop>();
        headerBackdrop.raycastTarget = false;
        headerControls = A.Node(root, "EditorialHeaderControls", 0, 0, 1672, HeaderHeight);
        var hitArea = A.Node(headerControls, "EditorialHeaderHitArea", BrandEdge, 0, 1498, HeaderHeight);
        var background = hitArea.gameObject.AddComponent<Image>();
        background.color = Color.clear;
        background.canvasRenderer.cullTransparentMesh = false;

        headerTitle = A.Node(headerControls, "Modo Edición", 805, 13, 300, 43);
        var plaque = A.Node(headerTitle, "Compás", 0, 1, 38, 38);
        var plaqueFace = A.Skin(plaque, false, false, 5);
        plaqueFace.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Flat);
        plaqueFace.SetColors(new Color32(80, 57, 34, 255), new Color32(42, 33, 24, 255), 5,
            new Color32(167, 127, 77, 255), 1);
        plaqueFace.raycastTarget = false;
        A.Icon(plaque, S.Compass, 7, 7, 24, new Color32(235, 198, 139, 255));

        var title = A.Text(headerTitle, "Title", "Modo Edición", 52, -1, 240, 40, 28);
        title.font = BistroBuilderTypography.Title;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.color = new Color32(251, 233, 206, 255);
        var rule = A.Node(headerTitle, "Filete de latón", 53, 38, 202, 1.4f)
            .gameObject.AddComponent<BistroBuilderEditorialHeaderRule>();
        rule.raycastTarget = false;

        headerActions = A.Node(headerControls, "EditorialHeaderActions", HeaderActionsX, 12, 430, 43);
        var historyRail = A.Node(headerActions, "EditorialHistoryRail", 0, 0, 114, 43);
        var historySkin = A.Skin(historyRail, false, false, 8);
        historySkin.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Flat);
        historySkin.SetColors(new Color32(27, 21, 17, 103), new Color32(24, 19, 15, 168), 8,
            new Color32(153, 114, 69, 108), 1);
        historySkin.raycastTarget = false;
        A.Line(historyRail, 57, 9, 1, 25);
        StyleHeaderControl(ProxyButton(headerActions, "EditUndo", "", S.Undo, 5, 5, 50, 33));
        StyleHeaderControl(ProxyButton(headerActions, "EditRedo", "", S.Redo, 59, 5, 50, 33));
        StyleHeaderControl(ProxyButton(headerActions, "EditOptions", "Acciones", null, 122, 1, 117, 41), S.More);
        BuildPanelControls();
        StyleHeaderControl(ProxyButton(headerControls, "EditDay", "Iluminación", null,
            HeaderLightingX, 14, 158, 39), artwork: "WorkshopSpotlight");
    }

    private void LayoutGraphiteHeader()
    {
        A.Place(headerBackdrop.rectTransform, HeaderStart, 0, 1672 + extraWidth - HeaderStart, 106);
        headerBackdrop.SetSceneStart(ViewportLeft - HeaderStart);
        A.Place(headerControls, 0, 0, 1672 + extraWidth, HeaderHeight);
        A.Place(headerControls.Find("EditorialHeaderHitArea") as RectTransform,
            BrandEdge, 0, 1672 + extraWidth - BrandEdge, HeaderHeight);
        A.Place(headerTitle, 805 + extraWidth * .5f, 13, 300, 43);
        A.Place(headerActions, HeaderActionsX + extraWidth, 12, 430, 43);
    }

    private static BistroBuilderEditorialHeaderControl StyleHeaderControl(Button button, S? glyph = null,
        bool primary = false, bool panel = false, string artwork = null)
    {
        if (button == null) return null;
        var rect = (RectTransform)button.transform;
        var caption = rect.Find("Caption")?.GetComponent<TMP_Text>();
        var icon = rect.Find("CommandIcon")?.GetComponent<Graphic>();
        if (glyph.HasValue || artwork != null)
        {
            float size = artwork != null ? 24 : glyph == S.More ? 17 : 22;
            float iconLeft = primary ? 11 : 9;
            float iconTop = (rect.rect.height - size) * .5f;
            icon = artwork != null
                ? A.Artwork(rect, artwork, iconLeft, iconTop, size, size)
                : A.Icon(rect, glyph.Value, iconLeft, iconTop, size);
            if (caption != null)
            {
                float textLeft = iconLeft + size + 8;
                A.Place(caption.rectTransform, textLeft, 0, rect.rect.width - textLeft - (panel ? 23 : 5),
                    rect.rect.height);
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                caption.font = A.Strong;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }
        var chevron = panel ? A.Icon(rect, S.Down, rect.rect.width - 18, (rect.rect.height - 11) * .5f, 11) : null;
        var surface = (BistroBuilderPersonalSurface)button.targetGraphic;
        surface.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Flat);
        var control = button.gameObject.AddComponent<BistroBuilderEditorialHeaderControl>();
        control.Bind(button, surface, caption, icon, chevron, primary);
        return control;
    }
}

[DefaultExecutionOrder(31050)]
public sealed class BistroBuilderEditorialHeaderControl : MonoBehaviour
{
    private static readonly Color32 Cream = new(239, 223, 199, 255);
    private static readonly Color32 Brass = new(213, 176, 122, 255);
    private static readonly Color32 Disabled = new(160, 143, 121, 255);
    private Button command;
    private BistroBuilderPersonalSurface surface;
    private BistroBuilderEditorialControlFeedback feedback;
    private TMP_Text caption;
    private Graphic icon, chevron;
    private bool primary, open;
    private float highlight;

    public void Bind(Button button, BistroBuilderPersonalSurface target, TMP_Text label, Graphic symbol,
        Graphic arrow, bool primaryAction)
    {
        command = button;
        surface = target;
        caption = label;
        icon = symbol;
        chevron = arrow;
        primary = primaryAction;
        feedback = GetComponent<BistroBuilderEditorialControlFeedback>() ??
            gameObject.AddComponent<BistroBuilderEditorialControlFeedback>();
        feedback.Configure(icon?.rectTransform);
        UpdateSkin();
    }

    public void SetOpen(bool panelOpen)
    {
        if (open == panelOpen) return;
        open = panelOpen;
        if (chevron != null) chevron.rectTransform.localRotation =
            Quaternion.Euler(0, 0, panelOpen ? 180 : 0);
    }

    private void LateUpdate()
    {
        if (command == null) return;
        float target = feedback.Interactive && feedback.Hovered ? 1f : 0f;
        highlight = BistroBuilderOptionsScreen.ReducedMotion ? target :
            Mathf.MoveTowards(highlight, target, Time.unscaledDeltaTime * 8f);
        UpdateSkin();
    }

    private void OnDisable()
    {
        highlight = 0f;
    }

    private void UpdateSkin()
    {
        bool enabled = command.IsInteractable();
        Color ink = enabled ? Color.Lerp(Cream, new Color32(255, 242, 219, 255), highlight) : (Color)Disabled;
        Color symbol = enabled ? Color.Lerp(Brass, new Color32(255, 220, 163, 255), highlight) : (Color)Disabled;
        if (primary)
        {
            ink = enabled ? new Color32(44, 29, 16, 255) : new Color32(66, 51, 38, 255);
            symbol = ink;
            Color face = enabled ? Color.Lerp(new Color32(235, 203, 160, 255),
                new Color32(255, 230, 187, 255), highlight) : new Color32(166, 142, 113, 255);
            Color baseTone = enabled ? Color.Lerp(new Color32(201, 153, 102, 255),
                new Color32(230, 182, 122, 255), highlight) : new Color32(132, 108, 81, 255);
            if (feedback.Pressed) face = Color.Lerp(face, baseTone, .24f);
            var border = Color.Lerp(new Color32(249, 218, 174, 255), new Color32(255, 244, 215, 255), highlight);
            surface.SetColors(face, baseTone, 7, border, 1);
        }
        else
        {
            Color quiet = enabled && open ? new Color32(132, 98, 56, 64) : new Color32(100, 74, 46, 0);
            Color raised = feedback.Pressed ? new Color32(111, 79, 45, 202) : new Color32(128, 93, 52, 235);
            var face = Color.Lerp(quiet, raised, highlight);
            var baseTone = Color.Lerp(quiet, new Color32(67, 48, 30, 226), highlight);
            var border = Color.Lerp(new Color32(192, 147, 90, 0), new Color32(218, 166, 101, 190), highlight);
            surface.SetColors(face, baseTone, 7, highlight > 0f ? border : (Color?)null, 1);
        }
        if (caption != null) caption.color = ink;
        if (icon is RawImage)
            icon.color = enabled ? Color.Lerp(new Color(.92f, .92f, .92f), Color.white, highlight) :
                new Color(1f, 1f, 1f, .48f);
        else if (icon != null) icon.color = symbol;
        if (chevron != null) chevron.color = symbol;
    }
}

public sealed class BistroBuilderEditorialHeaderBackdrop : MaskableGraphic
{
    // The short fade keeps the catalog title clean. The longer fade sits over the live camera.
    private static readonly float[] Depth = { 0, 42, 59, 67, 77, 88, 98, 106 };
    private static readonly byte[] CatalogOpacity = { 255, 255, 255, 239, 76, 0, 0, 0 };
    private static readonly byte[] SceneOpacity = { 255, 255, 255, 247, 158, 78, 20, 0 };
    private float sceneStart = -1;

    public void SetSceneStart(float offset)
    {
        if (Mathf.Approximately(sceneStart, offset)) return;
        sceneStart = offset;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f) return;
        float leftBlend = Mathf.Clamp(sceneStart - 12, 26, rect.width);
        float rightBlend = Mathf.Clamp(sceneStart + 32, leftBlend, rect.width);
        var columns = new[] { 0f, 23f, leftBlend, rightBlend, rect.width };

        for (int row = 0; row < Depth.Length; row++)
        for (int column = 0; column < columns.Length; column++)
        {
            float x = columns[column];
            var ink = Color32.Lerp(new Color32(50, 42, 32, 255), new Color32(44, 37, 29, 255),
                (x / rect.width + Depth[row] / 106f) * .5f);
            ink.a = column == 0 ? (byte)0 : column < 3 ? CatalogOpacity[row] : SceneOpacity[row];
            mesh.AddVert(new Vector3(rect.xMin + x, rect.yMax - Depth[row]), ink, Vector2.zero);
        }

        for (int row = 0; row < Depth.Length - 1; row++)
        for (int column = 0; column < columns.Length - 1; column++)
        {
            int a = row * columns.Length + column;
            int b = a + columns.Length;
            mesh.AddTriangle(a, a + 1, b + 1);
            mesh.AddTriangle(b + 1, b, a);
        }
    }
}

public sealed class BistroBuilderEditorialHeaderRule : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        var brass = new Color32(221, 175, 109, 208);
        var clear = new Color32(221, 175, 109, 0);
        mesh.AddVert(new Vector3(rect.xMin, rect.yMin), brass, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMin, rect.yMax), brass, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMax), clear, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMin), clear, Vector2.zero);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);
    }
}
