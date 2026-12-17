using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Graphite/gold direct manipulation. Screen-space controls retain their
/// pixel size; all edits are delegated to the canonical resize coordinator.</summary>
[DefaultExecutionOrder(-200)]
[DisallowMultipleComponent]
public sealed class BistroBuilderEditorV2ResizeGizmo : MonoBehaviour
{
    private static BistroBuilderEditorV2ResizeGizmo instance;
    public static bool CapturesPointer => instance != null && instance.service != null && instance.service.IsActive;
    public static bool ReplacesSceneSelection(Transform selectedTarget) => instance != null && instance.IsVisible &&
        instance.target != null && selectedTarget != null &&
        (selectedTarget == instance.target.transform || selectedTarget.IsChildOf(instance.target.transform));
    private BistroBuilderEditorV2ResizeService service;
    private RestaurantEditInteractionController interaction;
    private BistroBuilderEditorV2SelectionCoordinator selection;
    private RestaurantPlaceableObject target;
    private Camera view;
    private BistroBuilder.CameraSystem.BistroBuilderProfessionalCameraController navigation;
    private RectTransform root;
    private Canvas canvas;
    private CanvasGroup group;
    private Image captureSurface;
    private BistroBuilderResizeGraphic art;
    private readonly RectTransform[] hitAreas = new RectTransform[3];
    private readonly TMP_Text[] labels = new TMP_Text[3];
    private readonly Vector2[] screenHandles = new Vector2[3], handles = new Vector2[3];
    private readonly Vector3[] worldHandles = new Vector3[3];
    private readonly int[] sides = new int[3];
    private readonly bool[] shown = new bool[3];
    private readonly Rect[] labelRects = new Rect[3];
    private readonly Vector3[] corners = new Vector3[4];
    private readonly List<RaycastResult> raycasts = new List<RaycastResult>(24);
    private PointerEventData pointerData;
    private EventSystem pointerSystem;
    private RectMask2D clip;
    private RestaurantEditModeService mode;
    private Rect safe;
    private Bounds bounds;

    private Vector3 dragAxis, planeStart;
    private Plane dragPlane;
    private Vector2 dragScreenStart;
    private float renderedLength, fallbackPixelsPerMeter, settleAt = -10;
    private bool planeReady;
    private bool pointerDragging;
    private int hover = -1;
    private float reveal, lastChange, lastValue;
    private Transform inspector, catalogue;
    private TMP_FontAsset font;
    public bool IsVisible => group != null && group.alpha > .01f;
    public Camera InteractionCamera => view;
    public Vector2 HandleScreenPosition(int axis) => screenHandles[axis];
    public int HandleSide(int axis) => sides[axis];
    public bool IsHandleVisible(int axis) => shown[axis];
    public bool ActiveLabelObscuresHandle
    {
        get
        {
            if (service == null || !service.IsActive || service.Axis < 0) return false;
            Rect label = labelRects[service.Axis]; label.xMin -= 11; label.xMax += 11; label.yMin -= 11; label.yMax += 11;
            return label.Contains(handles[service.Axis]);
        }
    }
    public string PointerDiagnostics => "screen=" + Screen.width + "x" + Screen.height + " safe=" + safe +
        " width=" + screenHandles[0] + "/" + shown[0] + " depth=" + screenHandles[2] + "/" + shown[2] +
        " hover=" + hover + " target=" + (target != null ? target.InstanceId : "none");

    private void Awake() { instance = this; service = GetComponent<BistroBuilderEditorV2ResizeService>(); }
    private void OnDestroy() { if (instance == this) instance = null; if (canvas != null) Destroy(canvas.gameObject); }
    private void OnDisable() { service?.Cancel(); if (group != null) group.alpha = 0; }

    private void Build()
    {
        var go = new GameObject("BB_EditorV2_ResizeOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 25;
        var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
        group = go.GetComponent<CanvasGroup>(); root = go.GetComponent<RectTransform>();
        clip = go.AddComponent<RectMask2D>();
        captureSurface = Node("GestureCapture", root).gameObject.AddComponent<Image>();
        captureSurface.color = Color.clear; Stretch(captureSurface.rectTransform); captureSurface.raycastTarget = false;
        art = Node("PrecisionDrawing", root).gameObject.AddComponent<BistroBuilderResizeGraphic>();
        Stretch(art.rectTransform); art.raycastTarget = false;
        font = Resources.Load<TMP_FontAsset>("BistroBuilder/UI/Typography/Inter-Regular-SDF");
        for (int axis = 0; axis < 3; axis++)
        {
            if (axis == 1) continue;
            hitAreas[axis] = Node("ResizeHandle_" + AxisName(axis), root);
            var hit = hitAreas[axis].gameObject.AddComponent<Image>(); hit.color = Color.clear;
            hitAreas[axis].sizeDelta = new Vector2(34, 34);
            var text = Node("Measure_" + AxisName(axis), root).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font != null ? font : TMP_Settings.defaultFontAsset;
            text.fontSize = 13; text.color = new Color32(249, 246, 236, 255);
            text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Overflow;
            labels[axis] = text;
        }
    }

    private void Resolve()
    {
        if (interaction == null) interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        if (mode == null) mode = FindFirstObjectByType<RestaurantEditModeService>();
        if (mode != null && !mode.IsEditModeActive && service?.IsActive != true) return;
        if (selection == null) selection = FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>();
        if (view == null) view = interaction != null ? interaction.ResizeInteractionCamera : Camera.main;
        if (navigation == null) navigation = FindFirstObjectByType<BistroBuilder.CameraSystem.BistroBuilderProfessionalCameraController>();
        if (inspector == null) inspector = GameObject.Find("BB_EditorV2_SelectionInspector")?.transform;
        if (catalogue == null)
        {
            var gallery = FindFirstObjectByType<BistroBuilderGalleryViva>();
            if (gallery != null) catalogue = gallery.transform.Find("CatalogContent/BB_GaleriaViva_Native/Expanded");
        }
    }

    private void Update()
    {
        Resolve();
        if (service == null || interaction == null || view == null ||
            (!service.IsActive && mode != null && !mode.IsEditModeActive)) return;
        if (service.IsActive)
        {
            BistroBuilderEditorV2ResizeService.ConsumedFrame = Time.frameCount;
            // Numeric/programmatic previews are not owned by the mouse gesture.
            if (!pointerDragging) return;
            var keyboard = Keyboard.current; var mouse = Mouse.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || mouse == null || mouse.rightButton.wasPressedThisFrame)
            { CancelPointer(); return; }
            if (mouse.leftButton.isPressed) DragPointer(mouse.position.ReadValue());
            if (mouse.leftButton.wasReleasedThisFrame)
            { service.TryCommit(); pointerDragging = false; settleAt = Time.unscaledTime; }
            return;
        }
        pointerDragging = false;
        hover = -1;
        if (target == null || !IsVisible || interaction.IsWorldInputSuppressed || Mouse.current == null) return;
        Vector2 pointer = Mouse.current.position.ReadValue();
        if (PointerOverOtherUi(pointer)) return;
        float closest = 22 * canvas.scaleFactor;
        for (int axis = 0; axis < 3; axis++)
        {
            float distance = Vector2.Distance(pointer, screenHandles[axis]);
            if (shown[axis] && distance < closest) { closest = distance; hover = axis; }
        }
        if (hover >= 0 && Mouse.current.leftButton.wasPressedThisFrame) BeginPointerDrag(hover, pointer);
    }

    public bool BeginPointerDrag(int axis, Vector2 pointer)
    {
        if (target == null || axis < 0 || axis > 2 || !shown[axis] || !service.TryBegin(target, axis, sides[axis])) return false;
        pointerDragging = true;
        // Settle any existing inspection damping through the camera authority.
        // A stable camera is essential for a stable ray/axis drag plane.
        if (navigation != null) navigation.SetTargetState(navigation.CurrentState, true);

        dragScreenStart = pointer;
        Vector3 localAxis = axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;
        dragAxis = target.transform.TransformDirection(localAxis).normalized;
        renderedLength = Mathf.Max(.001f, target.transform.TransformVector(localAxis * bounds.size[axis]).magnitude);
        Vector3 normal = view.transform.forward - dragAxis * Vector3.Dot(view.transform.forward, dragAxis);
        dragPlane = new Plane(normal.sqrMagnitude > .001f ? normal.normalized : view.transform.forward, worldHandles[axis]);
        var ray = view.ScreenPointToRay(pointer);
        float distance = 0;
        planeReady = normal.sqrMagnitude > .01f && dragPlane.Raycast(ray, out distance);
        planeStart = planeReady ? ray.GetPoint(distance) : worldHandles[axis];
        fallbackPixelsPerMeter = Mathf.Max(20, Vector2.Distance(view.WorldToScreenPoint(worldHandles[axis]),
            view.WorldToScreenPoint(worldHandles[axis] + view.transform.up)));
        lastValue = service.OriginalDimensions[axis]; lastChange = Time.unscaledTime;
        return true;
    }

    public bool DragPointer(Vector2 pointer)
    {
        if (!service.IsActive || service.Target == null) return false;
        float delta;
        Ray ray = view.ScreenPointToRay(pointer);
        if (planeReady && dragPlane.Raycast(ray, out float distance))
            delta = Vector3.Dot(ray.GetPoint(distance) - planeStart, dragAxis);
        else delta = (pointer.y - dragScreenStart.y) / fallbackPixelsPerMeter;
        Vector3 next = service.OriginalDimensions;
        float centimeters = delta / renderedLength * next[service.Axis] * service.Side;
        var keyboard = Keyboard.current;
        bool fine = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        bool coarse = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
        float step = fine ? .1f : coarse ? 5f : 1f;
        var item = service.Target.ItemDefinition;
        float value = Mathf.Round((next[service.Axis] + centimeters) / step) * step;
        value = Mathf.Clamp(value, item.DimensionsCentimeters[service.Axis] * item.EditableDefinition.MinimumInspectorScale,
            item.DimensionsCentimeters[service.Axis] * item.EditableDefinition.MaximumInspectorScale);
        var construction = item.Prefab.GetComponent<RestaurantTableSeatingConfiguration>().ResizeDefinition;
        value = Mathf.Clamp(value, construction.MinimumCentimeters[service.Axis], construction.MaximumCentimeters[service.Axis]);
        next[service.Axis] = value;
        if (Mathf.Abs(value - lastValue) > .005f) { lastChange = Time.unscaledTime; lastValue = value; }
        return service.TryPreview(next);
    }

    public void CancelPointer() { service.Cancel(); pointerDragging = false; settleAt = Time.unscaledTime; }

    private void LateUpdate()
    {
        Resolve();
        bool permitted = service != null && interaction != null && selection != null && selection.SelectionCount == 1 &&
            selection.PrimarySelection.kind == BistroBuilderEditorV2SelectionKind.Furniture &&
            interaction.SelectedMember != null && interaction.SelectedMember.TryGetComponent(out RestaurantPlaceableObject selected) &&
            BistroBuilderEditorV2ResizeService.CanResize(selected.ItemDefinition) &&
            (!interaction.HasActivePlacement || service.IsActive) &&
            mode != null && mode.IsEditModeActive;
        if(BistroBuilderEditorEditorialView.Enabled&&!BistroBuilderEditorEditorialView.ShowDimensionGizmos&&service?.IsActive!=true)permitted=false;
        if (!permitted)
        {
            target = null; hover = -1;
            if (group != null) { group.alpha = 0; group.blocksRaycasts = false; }
            reveal = 0; return;
        }
        var nextTarget = interaction.SelectedMember.GetComponent<RestaurantPlaceableObject>();
        if (target != nextTarget) { target = nextTarget; bounds = BistroBuilderResizeGeometry.LocalBounds(target); reveal = 0; }
        if (root == null) Build();
        group.blocksRaycasts = true;
        reveal = Mathf.MoveTowards(reveal, 1, Time.unscaledDeltaTime / .18f); group.alpha = reveal;
        captureSurface.raycastTarget = service.IsActive;
        UpdateSafeRect();
        art.Clear();
        bool active = service.IsActive && service.Target == target;
        Color gold = active && !service.PreviewValid ? new Color32(229, 116, 87, 255) : new Color32(231, 185, 91, 255);
        Vector3 dims = BistroBuilderEditorV2ResizeService.Dimensions(target);
        Matrix4x4 matrix = target.transform.localToWorldMatrix;
        RenderTop(matrix, gold, false);
        if (active)
        {
            RenderTop(service.OriginalWorldMatrix, new Color(1, .94f, .78f, .48f), true);
            RenderFace(matrix, gold);
        }
        for (int axis = 0; axis < 3; axis++)
        {
            if (axis == 1) { shown[axis] = false; continue; }
            var positive = bounds.center; positive.y = bounds.max.y; positive[axis] = bounds.max[axis];
            var negative = positive; negative[axis] = bounds.min[axis];
            if (axis == 1)
            { positive.x = bounds.min.x; positive.z = bounds.min.z; negative = positive; negative.y = bounds.min.y; }
            Vector3 plus = target.transform.TransformPoint(positive), minus = target.transform.TransformPoint(negative);
            if (!active || axis != service.Axis)
                sides[axis] = axis == 1 ? 1 : axis == 0 ? (view.WorldToScreenPoint(plus).x >= view.WorldToScreenPoint(minus).x ? 1 : -1) :
                    (view.WorldToScreenPoint(plus).y < view.WorldToScreenPoint(minus).y ? 1 : -1);
            worldHandles[axis] = sides[axis] > 0 ? plus : minus;
            Vector3 projected = view.WorldToScreenPoint(worldHandles[axis]); screenHandles[axis] = projected;
            handles[axis] = Local(projected);
            shown[axis] = projected.z > view.nearClipPlane && safe.Contains(handles[axis]);
            hitAreas[axis].gameObject.SetActive(shown[axis]); labels[axis].gameObject.SetActive(shown[axis]);
            if (!shown[axis]) continue;
            hitAreas[axis].anchoredPosition = handles[axis];
            bool hot = active ? service.Axis == axis : hover == axis;
            float radius = hot ? 10 : 8;
            art.Ring(handles[axis] + new Vector2(0, -1.5f), radius + 2, 3, new Color(0, 0, 0, .32f));
            art.Disc(handles[axis], radius + 1, new Color32(49, 43, 34, 255));
            art.Ring(handles[axis], radius, 2, hot ? gold : new Color32(192, 154, 89, 255));
            art.Disc(handles[axis], radius - 4, new Color32(255, 248, 222, 255));
            if (hot)
            {
                float pulse = Mathf.Repeat(Time.unscaledTime * 1.5f, 1);
                art.Ring(handles[axis], radius + 3 + pulse * 5, 1, new Color(gold.r, gold.g, gold.b, (1 - pulse) * .3f));
            }
            if (axis == 1)
            {
                Vector2 foot = Local(view.WorldToScreenPoint(target.transform.TransformPoint(negative)));
                art.Dashed(handles[axis], foot, 1, new Color(1, .97f, .87f, .5f));
                art.Disc(foot, 2, gold);
            }
            string number = dims[axis].ToString("0.#") + " cm";
            labels[axis].text = hot ? AxisName(axis) + " <b>" + number + "</b>" +
                (active ? "  <color=#EDC475>│ " + BistroBuilderEditorV2ResizeService.Money(service.CostCents) + " · " + service.FeedbackFor(target).Capacity + " plazas</color>" : "") : number;
            labels[axis].fontSize = hot ? 13 : 12;
            float width = Mathf.Clamp(labels[axis].GetPreferredValues(labels[axis].text).x + 25, 69, 390);
            float height = hot ? 34 : 27;
            Vector2 offset = axis == 0 ? new Vector2(width * .5f + 22, 0) : axis == 1 ? new Vector2(-width * .5f - 24, -32) : new Vector2(-width * .5f - 22, 22);
            Vector2 center = handles[axis] + offset;
            if (center.x + width * .5f > safe.xMax) center.x = handles[axis].x - width * .5f - 22;
            if (center.x - width * .5f < safe.xMin) center.x = handles[axis].x + width * .5f + 22;
            center.x = Mathf.Clamp(center.x, safe.xMin + width * .5f, safe.xMax - width * .5f);
            if (Mathf.Abs(center.x - handles[axis].x) < width * .5f + 14 &&
                Mathf.Abs(center.y - handles[axis].y) < height * .5f + 14)
                center.y = handles[axis].y + height * .5f + 23;
            center.y = Mathf.Clamp(center.y, safe.yMin + height * .5f, safe.yMax - height * .5f);
            var rect = new Rect(center - new Vector2(width, height) * .5f, new Vector2(width, height));
            labelRects[axis] = rect;
            art.Line(handles[axis], new Vector2(Mathf.Clamp(handles[axis].x, rect.xMin, rect.xMax), center.y), .8f, new Color(1, .94f, .8f, .42f));
            art.RoundRect(new Rect(rect.x + 1, rect.y - 2, rect.width, rect.height), 6, new Color(0, 0, 0, .2f));
            art.RoundRect(rect, 6, new Color32(43, 43, 39, 248));
            art.RoundBorder(rect, 6, .8f, hot ? new Color(gold.r, gold.g, gold.b, .85f) : new Color(1, 1, .9f, .28f));
            labels[axis].rectTransform.anchoredPosition = center; labels[axis].rectTransform.sizeDelta = new Vector2(width - 12, height);
        }
        if (!active && Time.unscaledTime - settleAt < .45f && service.Axis >= 0 && shown[service.Axis])
        {
            float t = (Time.unscaledTime - settleAt) / .45f;
            art.Ring(handles[service.Axis], 12 + t * 18, 1.2f,
                new Color(gold.r, gold.g, gold.b, (1 - t) * .65f));
        }
        art.SetVerticesDirty();
    }

    private void RenderTop(Matrix4x4 matrix, Color color, bool dashed)
    {
        Vector3 min = bounds.min, max = bounds.max;
        Vector3[] points = { new Vector3(min.x,max.y,min.z), new Vector3(max.x,max.y,min.z), new Vector3(max.x,max.y,max.z), new Vector3(min.x,max.y,max.z) };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = view.WorldToScreenPoint(matrix.MultiplyPoint3x4(points[i]));
            Vector3 b = view.WorldToScreenPoint(matrix.MultiplyPoint3x4(points[(i + 1) % 4]));
            if (a.z <= 0 || b.z <= 0) continue;
            if (dashed) art.Dashed(Local(a), Local(b), .85f, color);
            else art.Line(Local(a), Local(b), .85f, new Color(color.r, color.g, color.b, .65f));
        }
    }

    private void RenderFace(Matrix4x4 matrix, Color color)
    {
        int axis = service.Axis; float plane = service.Side > 0 ? bounds.max[axis] : bounds.min[axis];
        int u = axis == 0 ? 2 : 0, v = axis == 1 ? 2 : 1;
        var quad = new Vector2[4];
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = bounds.center; p[axis] = plane;
            p[u] = i == 0 || i == 3 ? bounds.min[u] : bounds.max[u];
            p[v] = i < 2 ? bounds.min[v] : bounds.max[v];
            Vector3 projected = view.WorldToScreenPoint(matrix.MultiplyPoint3x4(p));
            if (projected.z <= 0) return; quad[i] = Local(projected);
        }
        art.Quad(quad[0], quad[1], quad[2], quad[3], new Color(color.r, color.g, color.b, .065f));
        // A short traveling glint indicates a live surface rather than a static selection.
        float t = Mathf.Repeat(Time.unscaledTime * .65f, 1);
        Vector2 start = Vector2.Lerp(quad[0], quad[1], t), end = Vector2.Lerp(quad[3], quad[2], t);
        art.Line(start, end, 1, new Color(color.r, color.g, color.b, .26f));
        float tick = Mathf.Clamp01(1 - (Time.unscaledTime - lastChange) / .12f);
        if (tick > 0) art.Line(quad[2], quad[3], 1 + tick, new Color(color.r, color.g, color.b, tick * .5f));
    }

    private bool PointerOverOtherUi(Vector2 pointer)
    {
        if (EventSystem.current == null) return false;
        if (pointerData == null || pointerSystem != EventSystem.current)
        { pointerSystem = EventSystem.current; pointerData = new PointerEventData(pointerSystem); }
        pointerData.position = pointer; raycasts.Clear(); EventSystem.current.RaycastAll(pointerData, raycasts);
        for (int i = 0; i < raycasts.Count; i++)
            if (!raycasts[i].gameObject.transform.IsChildOf(root)) return true;
        return false;
    }

    private void UpdateSafeRect()
    {
        safe = new Rect(root.rect.xMin + 22, root.rect.yMin + 105, root.rect.width - 44, root.rect.height - 205);
        if (inspector != null && inspector.gameObject.activeInHierarchy)
        {
            ((RectTransform)inspector).GetWorldCorners(corners);
            float left = Local(RectTransformUtility.WorldToScreenPoint(null, corners[0])).x;
            if (left > root.rect.center.x) safe.xMax = Mathf.Min(safe.xMax, left - 14);
        }
        if (catalogue != null && catalogue.gameObject.activeInHierarchy)
        {
            ((RectTransform)catalogue).GetWorldCorners(corners);
            float right = Local(RectTransformUtility.WorldToScreenPoint(null, corners[2])).x;
            if (right < root.rect.center.x) safe.xMin = Mathf.Max(safe.xMin, right + 14);
        }
        clip.padding = new Vector4(safe.xMin - root.rect.xMin, safe.yMin - root.rect.yMin,
            root.rect.xMax - safe.xMax, root.rect.yMax - safe.yMax);
    }
    private Vector2 Local(Vector2 screen) { RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local); return local; }
    public static string AxisName(int axis) => axis == 0 ? "Ancho" : axis == 1 ? "Altura" : "Profundidad";
    private static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }
    private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero; }
}
