using UnityEngine;
using UnityEngine.UI;

/// <summary>Native studio paper and a soft ground shadow behind the published photo.
/// Vertex gradients keep the backdrop sharp at every canvas scale; no product pixels are changed.</summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderCatalogPreviewStage : MaskableGraphic
{
    [SerializeField] private bool editorial;
    [SerializeField] private bool restaurant;
    private Rect? productFootprint;
    public bool HasProductShadow => productFootprint.HasValue && productFootprint.Value.width > 0;

    public void SetProductFootprint(Rect value)
    {
        restaurant = true;
        productFootprint = value;
        SetVerticesDirty();
    }
    public void SetRestaurant(bool value)
    {
        restaurant = value;
        SetVerticesDirty();
    }
    public void SetEditorial(bool value)
    {
        editorial = value;
        SetVerticesDirty();
    }
    public static RectTransform Create(Transform parent, string name, float x, float y, float width, float height)
    {
        var frame = BistroBuilderGalleryViva.Surface(name, parent, x, y, width, height);
        Decorate(frame);
        return frame.rectTransform;
    }

    public static void Decorate(Image frame)
    {
        frame.sprite = BistroBuilderGalleryVivaArt.Surface();
        frame.type = Image.Type.Sliced;
        frame.fillCenter = true;
        frame.color = Color.white;
        frame.raycastTarget = false;
        if (frame.transform.Find("WarmStudio") != null) return;
        var rect = BistroBuilderGalleryViva.Node("WarmStudio", frame.transform, 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * 3;
        rect.offsetMax = Vector2.one * -3;
        var stage = rect.gameObject.AddComponent<BistroBuilderCatalogPreviewStage>();
        stage.color = Color.white;
        stage.raycastTarget = false;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        const int columns = 24, rows = 18;
        if (!restaurant)
        for (int y = 0; y <= rows; y++)
        for (int x = 0; x <= columns; x++)
        {
            float u = x / (float)columns, v = y / (float)rows;
            float dx = (u - .5f) * 1.9f, dy = (v - .61f) * 1.25f;
            float glow = Mathf.Exp(-(dx * dx + dy * dy) * 2.15f);
            Color paper = editorial
                ? Color.Lerp(new Color32(232, 225, 207, 255), new Color32(253, 250, 240, 255), glow)
                : Color.Lerp(new Color32(228, 207, 177, 255), new Color32(255, 248, 231, 255), glow);
            float floor = 1 - Mathf.SmoothStep(0, .28f, v);
            paper = Color.Lerp(paper, editorial ? new Color32(226, 216, 195, 255) : new Color32(229, 207, 176, 255), floor * .6f);
            Add(mesh, rect, u, v, paper * color);
            if (x == 0 || y == 0) continue;
            int i = y * (columns + 1) + x;
            mesh.AddTriangle(i - columns - 2, i - 1, i);
            mesh.AddTriangle(i - columns - 2, i, i - columns - 1);
        }
        if (productFootprint.HasValue)
        {
            if (!HasProductShadow) return;
            var footprint = productFootprint.Value;
            var center = footprint.center;
            var spread = footprint.size;
            AddGroundPool(mesh, rect, center + new Vector2(spread.x * .14f, spread.y * .09f),
                new Vector2(spread.x * .88f, spread.y * .79f), new Color(.19f,.116f,.064f,.36f));
            AddGroundPool(mesh, rect, center,
                new Vector2(spread.x * .65f, spread.y * .67f), new Color(.13f,.079f,.043f,.34f));
            return;
        }
        // A subtle contact pool grounds the cutout without baking it into its source PNG.
        AddGroundPool(mesh, rect, new Vector2(.5f,.13f), new Vector2(.29f,.045f),
            new Color(.36f,.24f,.12f,editorial ? .11f : .16f));
    }

    private void AddGroundPool(VertexHelper mesh, Rect rect, Vector2 center, Vector2 spread, Color tint)
    {
        const int rings = 7, segments = 64;
        int start = mesh.currentVertCount;
        for (int ring = 0; ring <= rings; ring++)
        for (int segment = 0; segment <= segments; segment++)
        {
            float radius = ring / (float)rings;
            float angle = segment * Mathf.PI * 2 / segments;
            var shade = tint;
            shade.a *= Mathf.Pow(1 - radius * radius, 2);
            Add(mesh, rect, center.x + Mathf.Cos(angle) * radius * spread.x,
                center.y + Mathf.Sin(angle) * radius * spread.y, shade * color);
            if (ring == 0 || segment == 0) continue;
            int i = start + ring * (segments + 1) + segment;
            mesh.AddTriangle(i - segments - 2, i - 1, i);
            mesh.AddTriangle(i - segments - 2, i, i - segments - 1);
        }
    }

    private static void Add(VertexHelper mesh, Rect rect, float u, float v, Color tint)
    {
        var vertex = UIVertex.simpleVert;
        vertex.position = new Vector3(rect.xMin + u * rect.width, rect.yMin + v * rect.height);
        vertex.color = tint;
        mesh.AddVert(vertex);
    }
}
