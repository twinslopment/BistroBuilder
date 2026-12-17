using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class BistroBuilderPersonalSurface : MaskableGraphic
{
    private Color top, bottom;
    private Color? border;
    private float radius, stroke, density;
    public Color TopColor => top;
    public Color BottomColor => bottom;
    public Color? BorderColor => border;
    private void LateUpdate()
    {float next=BistroBuilderUiSharpGeometry.PixelsPerUnit(this);if(Mathf.Abs(next-density)>.01f){density=next;SetVerticesDirty();}}

    public void SetColors(Color light, Color dark, float corner, Color? rim, float thickness)
    {
        if (top == light && bottom == dark && radius == corner && border == rim && stroke == thickness) return;
        top = light;
        bottom = dark;
        radius = corner;
        border = rim;
        stroke = thickness;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        if (rect.width <= 0 || rect.height <= 0) return;
        float pixels=BistroBuilderUiSharpGeometry.PixelsPerUnit(this);
        float crispStroke=Mathf.Max(1,Mathf.Round(stroke*pixels))/pixels;
        if (border.HasValue)
        {
            AddRounded(mesh, rect, radius, border.Value, border.Value);
            rect.xMin += crispStroke;
            rect.xMax -= crispStroke;
            rect.yMin += crispStroke;
            rect.yMax -= crispStroke;
        }
        if (rect.width > 0 && rect.height > 0)
            AddRounded(mesh, rect, Mathf.Max(0, radius - (border.HasValue ? crispStroke : 0)), top, bottom);
    }

    private void AddRounded(VertexHelper mesh, Rect rect, float corner, Color light, Color dark)
    {
        BistroBuilderUiSharpGeometry.Rounded(mesh,rect,corner,light,dark,color,BistroBuilderUiSharpGeometry.PixelsPerUnit(this));
    }
}
