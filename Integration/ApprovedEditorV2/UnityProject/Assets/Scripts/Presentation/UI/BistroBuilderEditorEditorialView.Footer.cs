using TMPro;
using UnityEngine;
using UnityEngine.UI;
using A = BistroBuilderEditorEditorialArt;
using S = BistroBuilderEditChromeSymbol;

public sealed partial class BistroBuilderEditorEditorialView
{
    private const float FooterHeight = 113;
    private const float FooterFade = 32;
    private const float FooterBrandWidth = 206;
    private const float FooterGap = 16;
    private const float FooterPaddingRight = 20;
    private static readonly (float weight, (string key, string label, S icon)[] commands)[] FooterGroups =
    {
        (1.37f, new[] { ("EditSelect", "Seleccionar", S.Cursor), ("EditBuild", "Colocar", S.Chair),
            ("EditWalls", "Construir", S.Hammer), ("EditSurfaces", "Superficies", S.Layers) }),
        (1.26f, new[] { ("EditMove", "Mover", S.Move), ("EditRotate", "Girar", S.Rotate),
            ("EditDuplicate", "Duplicar", S.Duplicate), ("EditDelete", "Eliminar", S.Delete) }),
        (1.04f, new[] { ("EditGrid", "Cuadrícula", S.Grid), ("EditSnap", "Snapping", S.Magnet),
            ("EditViews", "Vistas", S.Plot) }),
    };
    private readonly RectTransform[] footerGroups = new RectTransform[FooterGroups.Length];
    private readonly RectTransform[] footerDividers = new RectTransform[FooterGroups.Length - 1];
    private RectTransform ivoryFooter, footerBackdrop, footerPaper;

    private void BuildIvoryFooter()
    {
        ivoryFooter = A.Node(root, "Barra de herramientas", 0, 828, 1672, FooterHeight);
        Layer(ivoryFooter, 215);
        var blockingArea = ivoryFooter.gameObject.AddComponent<Image>();
        blockingArea.color = Color.clear;
        blockingArea.canvasRenderer.cullTransparentMesh = false;

        footerBackdrop = A.Node(ivoryFooter, "IvorySceneFade", 0, -FooterFade, 0, FooterFade);
        footerBackdrop.gameObject.AddComponent<BistroBuilderEditorialIvoryFooterGraphic>().raycastTarget = false;
        footerPaper = A.Node(ivoryFooter, "IvoryToolbarPaper", 0, 0, 1672, FooterHeight);
        var paper = footerPaper.gameObject.AddComponent<BistroBuilderEditorialIvoryFooterGraphic>();
        paper.Shape = BistroBuilderEditorialIvoryFooterGraphic.Kind.Toolbar;
        paper.raycastTarget = false;

        var brand = A.Node(ivoryFooter, "ToolsBrand", 0, 0, FooterBrandWidth, FooterHeight);
        var brandFace = brand.gameObject.AddComponent<BistroBuilderEditorialIvoryFooterGraphic>();
        brandFace.Shape = BistroBuilderEditorialIvoryFooterGraphic.Kind.Brand;
        brandFace.raycastTarget = false;
        var cream = new Color32(239, 211, 167, 255);
        A.Icon(brand, S.Layers, 17, 44, 27, cream);
        var caption = A.Text(brand, "Caption", "HERRAMIENTAS\nDE EDICIÓN", 53, 29, 128, 54, 13);
        caption.textWrappingMode = TextWrappingModes.NoWrap;
        caption.font = A.Strong;
        caption.characterSpacing = 2;
        caption.color = cream;

        for (int group = 0; group < FooterGroups.Length; group++)
        {
            if (group > 0)
            {
                var divider = A.Node(ivoryFooter, "FooterRule", 0, 24, 1, 66);
                var graphics = divider.gameObject.AddComponent<BistroBuilderEditorialIvoryFooterGraphic>();
                graphics.Shape = BistroBuilderEditorialIvoryFooterGraphic.Kind.Divider;
                graphics.raycastTarget = false;
                footerDividers[group - 1] = divider;
            }

            var container = A.Node(ivoryFooter, "FooterCommands" + (group + 1), 0, 12, 0, 85);
            footerGroups[group] = container;
            foreach (var (key, label, icon) in FooterGroups[group].commands)
                ProxyButton(container, key, label, icon, 0, 0, 120, 85, toolbar: true);
        }
        LayoutIvoryFooter();
    }

    private void LayoutIvoryFooter()
    {
        float width = 1672 + extraWidth;
        float top = 828 + extraHeight;
        float sceneLeft = ViewportLeft;
        float sceneRight = width - (VisibleInspector ? InspectorDockWidth : 0f);
        A.Place(footerBackdrop, sceneLeft, -FooterFade, Mathf.Max(0, sceneRight - sceneLeft), FooterFade);
        if (ivoryFooter.rect.width == width && ivoryFooter.anchoredPosition.y == -top &&
            footerGroups[0].rect.width > 0) return;

        A.Place(ivoryFooter, 0, top, width, FooterHeight);
        A.Place(footerPaper, 0, 0, width, FooterHeight);
        float content = width - FooterBrandWidth - FooterPaddingRight - FooterGroups.Length * FooterGap;
        float start = FooterBrandWidth + FooterGap;
        for (int i = 0; i < FooterGroups.Length; i++)
        {
            float groupWidth = content * (FooterGroups[i].weight / (1.37f + 1.26f + 1.04f));
            var group = footerGroups[i];
            A.Place(group, start, 12, groupWidth, 85);
            if (i > 0) A.Place(footerDividers[i - 1], start - FooterGap / 2, 24, 1, 66);
            float step = groupWidth / group.childCount;
            for (int j = 0; j < group.childCount; j++)
                A.Place((RectTransform)group.GetChild(j), step * j + 2, 0, step - 4, 85);
            start += groupWidth + FooterGap;
        }
    }

    private static void FitIvoryFooterContents(RectTransform controlIcon, TMP_Text caption, RectTransform chevron)
    {
        controlIcon.anchorMin = controlIcon.anchorMax = controlIcon.pivot = new Vector2(.5f, 1);
        controlIcon.anchoredPosition = new Vector2(0, -12);
        var rect = caption.rectTransform;
        rect.anchorMin = Vector2.up;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, 1);
        rect.sizeDelta = new Vector2(-8, 24);
        rect.anchoredPosition = new Vector2(0, -49);
        caption.textWrappingMode = TextWrappingModes.NoWrap;
        if (chevron == null) return;
        rect.anchoredPosition = new Vector2(-7, -49);
        chevron.anchorMin = chevron.anchorMax = chevron.pivot = new Vector2(.5f, 1);
        chevron.anchoredPosition = new Vector2(30, -55);
    }

    private static void UpdateIvoryFooterControl(Proxy control, bool selected)
    {
        bool enabled = control.button.IsInteractable();
        bool hover = enabled && control.feedback.Hovered;
        Color face = Color.clear, baseTone = Color.clear;
        Color? rim = null;
        if (selected)
        {
            face = hover ? new Color32(255, 241, 210, 255) : new Color32(247, 225, 192, 255);
            baseTone = hover ? new Color32(218, 179, 125, 255) : new Color32(205, 163, 110, 255);
            rim = new Color32(186, 135, 75, 255);
        }
        else if (hover)
        {
            face = new Color32(251, 233, 202, 255);
            baseTone = new Color32(237, 210, 171, 255);
            rim = new Color32(185, 134, 73, 255);
        }
        control.surface.SetColors(face, baseTone, 11, rim, 1);
        control.surface.GetComponent<BistroBuilderEditorialRelief>().Configure(11, selected || hover);
        var ink = enabled ? new Color32(65, 49, 34, 255) : new Color32(148, 129, 106, 255);
        var iconInk = enabled ? new Color32(95, 69, 45, 255) : ink;
        control.text.color = ink;
        if (control.icon != null) control.icon.color = iconInk;
        if (control.utility != null) control.utility.color = iconInk;
        if (control.chevron != null) control.chevron.color = iconInk;
    }
}

public sealed class BistroBuilderEditorialIvoryFooterGraphic : MaskableGraphic
{
    public enum Kind { Paper, Brand, Divider, Toolbar }
    public Kind Shape { get; set; }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        if (rect.width <= 0 || rect.height <= 0) return;

        if (Shape == Kind.Paper)
        {
            AddRow(mesh, rect, 0, new Color32(243, 229, 209, 0));
            AddRow(mesh, rect, rect.height * .45f, new Color32(243, 229, 209, 45));
            AddRow(mesh, rect, rect.height, new Color32(243, 229, 209, 255));
        }
        else if (Shape == Kind.Toolbar)
        {
            AddRow(mesh, rect, 0, new Color32(243, 229, 209, 255));
            AddRow(mesh, rect, rect.height, new Color32(237, 219, 193, 255));
        }
        else if (Shape == Kind.Brand)
        {
            AddRow(mesh, rect, 0, new Color32(48, 37, 26, 0));
            AddRow(mesh, rect, 15, new Color32(48, 37, 26, 255), 3);
            AddRow(mesh, rect, rect.height, new Color32(76, 56, 36, 255), 25);
        }
        else
        {
            AddRow(mesh, rect, 0, new Color32(176, 139, 95, 0));
            AddRow(mesh, rect, 18, new Color32(176, 139, 95, 112));
            AddRow(mesh, rect, rect.height - 18, new Color32(176, 139, 95, 112));
            AddRow(mesh, rect, rect.height, new Color32(176, 139, 95, 0));
        }
    }

    private static void AddRow(VertexHelper mesh, Rect rect, float depth, Color32 color, float taper = 0)
    {
        int index = mesh.currentVertCount;
        float y = rect.yMax - depth;
        mesh.AddVert(new Vector3(rect.xMin, y), color, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMax - taper, y), color, Vector2.zero);
        if (index == 0) return;
        mesh.AddTriangle(index - 2, index - 1, index);
        mesh.AddTriangle(index, index - 1, index + 1);
    }
}
