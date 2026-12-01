using UnityEngine;
using UnityEngine.UI;

/// <summary>Subtle warm graphite gradient, independent of texture resampling.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BistroBuilderHudSurface:MaskableGraphic
{
    bool edgeAtTop;
    public static void Attach(RectTransform parent,bool top)
    {
        var found=parent.Find("WarmGraphiteSurface");
        var go=found!=null?found.gameObject:new GameObject("WarmGraphiteSurface",typeof(RectTransform));
        go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        var graphic=go.GetComponent<BistroBuilderHudSurface>()??go.AddComponent<BistroBuilderHudSurface>();
        graphic.edgeAtTop=top;graphic.raycastTarget=false;graphic.SetVerticesDirty();
        var layout=go.GetComponent<LayoutElement>()??go.AddComponent<LayoutElement>();layout.ignoreLayout=true;
        rect.SetAsFirstSibling();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var r=rectTransform.rect;
        Color low=new Color32(31,32,28,255),high=new Color32(46,45,39,255);
        vh.AddVert(new Vector3(r.xMin,r.yMin),low,new Vector2(0,0));
        vh.AddVert(new Vector3(r.xMin,r.yMax),high,new Vector2(0,1));
        vh.AddVert(new Vector3(r.xMax,r.yMax),high,new Vector2(1,1));
        vh.AddVert(new Vector3(r.xMax,r.yMin),low,new Vector2(1,0));
        vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);
        float y=edgeAtTop?r.yMax-1:r.yMin;Color edge=new Color32(146,124,82,145);
        vh.AddVert(new Vector3(r.xMin,y),edge,Vector2.zero);vh.AddVert(new Vector3(r.xMin,y+1),edge,Vector2.zero);
        vh.AddVert(new Vector3(r.xMax,y+1),edge,Vector2.zero);vh.AddVert(new Vector3(r.xMax,y),edge,Vector2.zero);
        vh.AddTriangle(4,5,6);vh.AddTriangle(6,7,4);
    }
}
