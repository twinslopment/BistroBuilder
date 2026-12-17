using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class BistroBuilderIvoryCardSurface : Image
{
    private GameObject plate, activePlate;
    private RectTransform cutlery;
    private Vector2 cutleryRest;
    private bool chosen;
    private float selectedAt;

    public void Bind(GameObject idle, GameObject active, RectTransform icon)
    {
        plate = idle;
        activePlate = active;
        cutlery = icon;
        cutleryRest = icon.anchoredPosition;
    }

    public void Select(bool selected)
    {
        if (selected && !chosen) selectedAt = Time.unscaledTime;
        chosen = selected;
        plate.SetActive(!selected);
        activePlate.SetActive(selected);
        SetVerticesDirty();
        if (selected) PositionCutlery();
    }

    private void LateUpdate()
    {
        if (chosen) PositionCutlery();
    }

    private void PositionCutlery()
    {
        float progress = BistroBuilderOptionsScreen.ReducedMotion ? 1 :
            Mathf.SmoothStep(0, 1, (Time.unscaledTime - selectedAt) / .27f);
        cutlery.anchoredPosition = cutleryRest + new Vector2(6, 8) * (1 - progress);
        cutlery.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-13, 8, progress));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = GetPixelAdjustedRect();
        Fill(mesh, bounds, 16, chosen ? new Color32(252, 216, 162, 255) : new Color32(111, 133, 121, 255),
            chosen ? new Color32(174, 122, 79, 255) : new Color32(62, 86, 77, 255));
        bounds = Rect.MinMaxRect(bounds.xMin + 3, bounds.yMin + 3, bounds.xMax - 3, bounds.yMax - 3);
        Fill(mesh, bounds, 13, chosen ? new Color32(73, 87, 67, 255) : new Color32(48, 70, 63, 255),
            chosen ? new Color32(39, 67, 55, 255) : new Color32(30, 48, 44, 255));
    }

    private static void Fill(VertexHelper mesh, Rect rect, float bevel, Color32 top, Color32 bottom)
    {
        float l = rect.xMin, r = rect.xMax, b = rect.yMin, t = rect.yMax;
        var points = new[] {
            new Vector2(l, b + bevel), new Vector2(l, t - bevel), new Vector2(l + bevel, t), new Vector2(r - bevel, t),
            new Vector2(r, t - bevel), new Vector2(r, b + bevel), new Vector2(r - bevel, b), new Vector2(l + bevel, b)
        };
        int first = mesh.currentVertCount;
        foreach (var point in points)
        {
            float light = .72f * Mathf.InverseLerp(b, t, point.y) + .28f * Mathf.InverseLerp(r, l, point.x);
            mesh.AddVert(point, Color32.Lerp(bottom, top, light), Vector2.zero);
        }
        for (int i = 1; i < points.Length - 1; i++) mesh.AddTriangle(first, first + i, first + i + 1);
    }
}
