using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Native, resolution-independent paper, brass moulding and arched
/// stencil for the approved B inspector. Contains no product or UI text pixels.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BistroBuilderEditorialInspectorGraphic : MaskableGraphic
{
    public enum Element { Frame, ArchBorder, ArchMask }
    [SerializeField] private Element element;
    private readonly List<Vector2> contour = new List<Vector2>(140);
    public Element Kind => element;
    public void Configure(Element value) { element = value; SetVerticesDirty(); }
    public static BistroBuilderEditorialInspectorGraphic Create(string name, Transform parent,
        float x, float y, float width, float height, Element kind)
    {
        var rect = BistroBuilderGalleryViva.Node(name, parent, x, y, width, height);
        var art = rect.gameObject.AddComponent<BistroBuilderEditorialInspectorGraphic>();
        art.Configure(kind); art.raycastTarget = false;
        return art;
    }
    public static void DecorateInspector(RectTransform parent)
    {
        var previous = parent.GetComponent<Image>();
        if (previous != null) previous.enabled = false;
        var oldPaper = parent.Find("V2Paper");
        if (oldPaper != null) oldPaper.gameObject.SetActive(false);
        if (parent.Find("EditorialPaper") != null) return;
        var art = Create("EditorialPaper", parent, 0, 0, parent.rect.width, parent.rect.height, Element.Frame);
        var rect = art.rectTransform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        art.raycastTarget = true; // Empty paper also consumes the pointer.
        art.transform.SetAsFirstSibling();
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear(); Rect r = rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return;
        if (element == Element.ArchMask)
        { Arch(r, 0); Fill(mesh, Color.white, Color.white); return; }
        if (element == Element.ArchBorder)
        {
            Arch(r, 0); Fill(mesh, new Color32(93, 53, 23, 120), new Color32(93, 53, 23, 120));
            Arch(r, .6f); Fill(mesh, new Color32(249, 211, 139, 255), new Color32(127, 73, 29, 255));
            Arch(r, 1.4f); Fill(mesh, new Color32(130, 76, 30, 255), new Color32(182, 126, 53, 255));
            Arch(r, 2.1f); Fill(mesh, new Color32(255, 247, 222, 255), new Color32(241, 219, 178, 255));
            return;
        }
        PaperOutline(r, 0); Fill(mesh, new Color32(85, 48, 21, 255), new Color32(101, 59, 26, 255));
        PaperOutline(r, .8f); Fill(mesh, new Color32(255, 238, 180, 255), new Color32(206, 152, 72, 255));
        PaperOutline(r, 1.8f); Fill(mesh, new Color32(193, 131, 52, 255), new Color32(126, 75, 29, 255));
        PaperOutline(r, 2.8f); Fill(mesh, new Color32(255, 252, 231, 255), new Color32(249, 225, 179, 255));
        PaperOutline(r, 3.7f); Fill(mesh, new Color32(156, 101, 43, 255), new Color32(192, 142, 78, 255));
        PaperOutline(r, 4.4f); Fill(mesh, new Color32(253, 248, 237, 255), new Color32(244, 232, 211, 255));
        foreach (float x in new[] { r.xMin + 6.5f, r.xMax - 6.5f })
        foreach (float y in new[] { r.yMin + 6.5f, r.yMax - 6.5f })
        {
            Disc(mesh, new Vector2(x, y), 3.2f, new Color32(112, 66, 27, 255));
            Disc(mesh, new Vector2(x, y + .25f), 2.45f, new Color32(244, 209, 143, 255));
            Disc(mesh, new Vector2(x, y - .15f), 1.4f, new Color32(159, 104, 45, 255));
        }
    }
    private void PaperOutline(Rect r, float inset)
    {
        contour.Clear(); r = Inset(r, inset); const float cut = 4;
        contour.Add(new Vector2(r.xMin + cut, r.yMin));
        contour.Add(new Vector2(r.xMax - cut, r.yMin));
        contour.Add(new Vector2(r.xMax, r.yMin + cut));
        contour.Add(new Vector2(r.xMax, r.yMax - cut));
        contour.Add(new Vector2(r.xMax - cut, r.yMax));
        contour.Add(new Vector2(r.xMin + cut, r.yMax));
        contour.Add(new Vector2(r.xMin, r.yMax - cut));
        contour.Add(new Vector2(r.xMin, r.yMin + cut));
    }
    private void Arch(Rect r, float inset)
    {
        contour.Clear(); r = Inset(r, inset); float rise = r.width * .285f;
        contour.Add(new Vector2(r.xMin, r.yMin + 3));
        for (int i = 0; i <= 128; i++)
        {
            float a = Mathf.PI - Mathf.PI * i / 128f;
            contour.Add(new Vector2(r.center.x + Mathf.Cos(a) * r.width * .5f,
                r.yMax - rise + Mathf.Sin(a) * rise));
        }
        contour.Add(new Vector2(r.xMax, r.yMin + 3));
        contour.Add(new Vector2(r.xMax - 1, r.yMin + .8f));
        contour.Add(new Vector2(r.xMax - 3, r.yMin));
        contour.Add(new Vector2(r.xMin + 3, r.yMin));
        contour.Add(new Vector2(r.xMin + 1, r.yMin + .8f));
    }
    private void Fill(VertexHelper mesh, Color top, Color bottom)
    {
        int first = mesh.currentVertCount; Vector2 center = Vector2.zero;
        foreach (var p in contour) center += p;
        center /= contour.Count;
        Add(mesh, center, top, bottom);
        foreach (var p in contour) Add(mesh, p, top, bottom);
        for (int i = 0; i < contour.Count; i++) mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % contour.Count);
    }
    private void Add(VertexHelper mesh, Vector2 p, Color top, Color bottom)
    {
        var vertex = UIVertex.simpleVert; vertex.position = p; var r = rectTransform.rect;
        vertex.color = Color.Lerp(bottom, top, Mathf.InverseLerp(r.yMin, r.yMax, p.y)) * color;
        mesh.AddVert(vertex);
    }
    private void Disc(VertexHelper mesh, Vector2 center, float radius, Color tint)
    {
        contour.Clear();
        for (int i = 0; i < 32; i++)
        { float a = i * Mathf.PI * 2 / 32; contour.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius); }
        Fill(mesh, tint, tint);
    }
    private static Rect Inset(Rect r, float a) => new Rect(r.x + a, r.y + a, r.width - a * 2, r.height - a * 2);
}
