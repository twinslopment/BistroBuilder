using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Read-only chair guidance. Placement, topology and Finance keep all authority.</summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderResizeSurplusView : MonoBehaviour
{
    private BistroBuilderEditorV2ResizeService service;
    private RestaurantEditInteractionController interaction;
    private RectTransform root, panel;
    private Canvas canvas;
    private CanvasGroup group;
    private BistroBuilderResizeGraphic surface;
    private BistroBuilderEditorV2SelectionEnvelope envelope;
    private TMP_Text body;
    private Transform inspector, catalogue;
    private readonly Vector3[] corners = new Vector3[4];
    public bool IsNoticeVisible => panel != null && panel.gameObject.activeInHierarchy;
    public int HighlightedSeatCount { get; private set; }
    private static RectTransform Node(string name, Transform parent, Vector2 size)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false); r.sizeDelta = size; return r;
    }
    private TMP_Text Text(string name, Transform parent, string value, float size, Vector2 position, Vector2 dimensions)
    {
        var t = Node(name, parent, dimensions).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Resources.Load<TMP_FontAsset>("BistroBuilder/UI/Typography/Inter-Regular-SDF") ?? TMP_Settings.defaultFontAsset;
        t.fontSize = size; t.text = value; t.color = new Color32(247, 240, 222, 255);
        t.alignment = TextAlignmentOptions.MidlineLeft; t.raycastTarget = false;
        t.rectTransform.anchoredPosition = position; return t;
    }
    private void Build()
    {
        root = Node("BB_EditorV2_ResizeChairGuidance", null, Vector2.zero);
        canvas = root.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 26;
        var scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
        root.gameObject.AddComponent<GraphicRaycaster>(); group = root.gameObject.AddComponent<CanvasGroup>();
        panel = Node("ReductionNotice", root, new Vector2(460, 166));
        var blocker = panel.gameObject.AddComponent<Image>(); blocker.color = Color.clear;
        surface = Node("Surface", panel, panel.sizeDelta).gameObject.AddComponent<BistroBuilderResizeGraphic>(); surface.raycastTarget = false;
        Text("Title", panel, "Hay sillas que necesitan espacio", 18, new Vector2(0, 51), new Vector2(416, 25));
        body = Text("Message", panel, "", 14, new Vector2(0, 4), new Vector2(416, 59));
        body.textWrappingMode = TextWrappingModes.Normal;
        Text("Restored", panel, "Tamaño anterior restaurado · sin coste", 11, new Vector2(-57, -53), new Vector2(300, 25));
        var buttonRect = Node("Understood", panel, new Vector2(99, 30)); buttonRect.anchoredPosition = new Vector2(158, -52);
        var image = buttonRect.gameObject.AddComponent<Image>(); image.sprite = BistroBuilderGalleryVivaArt.Surface(true);
        var button = buttonRect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(service.DismissSurplusNotice);
        var label = Text("Caption", buttonRect, "Entendido", 12, Vector2.zero, buttonRect.sizeDelta);
        label.color = new Color32(64, 45, 24, 255); label.alignment = TextAlignmentOptions.Center;
    }
    private Vector2 Local(Vector3 screen) { RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var p); return p; }
    private Rect SafeRect()
    {
        Rect safe = root.rect; safe.xMin += 20; safe.xMax -= 20; safe.yMin += 105; safe.yMax -= 100;
        if (inspector == null) inspector = GameObject.Find("BB_EditorV2_SelectionInspector")?.transform;
        if (catalogue == null)
            catalogue = FindFirstObjectByType<BistroBuilderGalleryViva>()?.transform.Find("CatalogContent/BB_GaleriaViva_Native/Expanded");
        if (inspector != null && inspector.gameObject.activeInHierarchy)
        { ((RectTransform)inspector).GetWorldCorners(corners); safe.xMax = Mathf.Min(safe.xMax, Local(corners[0]).x - 12); }
        if (catalogue != null && catalogue.gameObject.activeInHierarchy)
        { ((RectTransform)catalogue).GetWorldCorners(corners); safe.xMin = Mathf.Max(safe.xMin, Local(corners[2]).x + 12); }
        return safe;
    }
    private void LateUpdate()
    {
        if (service == null) service = GetComponent<BistroBuilderEditorV2ResizeService>();
        if (service == null) return;
        bool visible = service.HighlightedSeats.Count > 0;
        if (!visible) { if (group != null) group.alpha = 0; if (panel != null) panel.gameObject.SetActive(false); HighlightedSeatCount = 0; return; }
        if (root == null) Build();
        if (interaction == null) interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        Camera view = interaction != null ? interaction.ResizeInteractionCamera : Camera.main;
        if (view == null) return;
        group.alpha = 1; Rect safe = SafeRect(); HighlightedSeatCount = 0;
        Color gold = new Color32(250, 184, 79, 255);
        if (envelope == null) envelope = GetComponent<BistroBuilderEditorV2SelectionEnvelope>();
        foreach (var seat in service.HighlightedSeats)
            if (seat != null && envelope != null && envelope.IsRendered(seat.transform)) HighlightedSeatCount++;
        panel.gameObject.SetActive(service.SurplusNoticeVisible);
        if (service.SurplusNoticeVisible)
        {
            float width = Mathf.Clamp(safe.width - 16, 290, 460); panel.sizeDelta = new Vector2(width, 166);
            panel.anchoredPosition = new Vector2(safe.center.x, safe.yMax - 90);
            body.rectTransform.sizeDelta = new Vector2(width - 44, 59); body.text = service.SurplusNoticeText;
            // Narrow windows wrap the title instead of leaking into panels.
            var title = panel.Find("Title").GetComponent<TMP_Text>(); title.rectTransform.sizeDelta = new Vector2(width - 44, 44); title.enableAutoSizing = true; title.fontSizeMin = 13; title.fontSizeMax = 18;
            panel.Find("Understood").GetComponent<RectTransform>().anchoredPosition = new Vector2(width * .5f - 72, -52);
            var note = panel.Find("Restored").GetComponent<TMP_Text>(); note.rectTransform.anchoredPosition = new Vector2(-58, -53); note.rectTransform.sizeDelta = new Vector2(width - 150, 29); note.enableAutoSizing = true; note.fontSizeMin = 9; note.fontSizeMax = 11;
            surface.rectTransform.sizeDelta = panel.sizeDelta; surface.Clear();
            Rect box = new Rect(-width*.5f, -83, width, 166);
            surface.RoundRect(new Rect(box.x + 2, box.y - 4, box.width, box.height), 10, new Color(0, 0, 0, .3f));
            surface.RoundRect(box, 10, new Color32(42, 42, 38, 253)); surface.RoundBorder(box, 10, 1, gold);
            surface.SetVerticesDirty();
        }
    }
    private void OnDisable() { if (group != null) group.alpha = 0; }
    private void OnDestroy() { if (root != null) Destroy(root.gameObject); }
}
