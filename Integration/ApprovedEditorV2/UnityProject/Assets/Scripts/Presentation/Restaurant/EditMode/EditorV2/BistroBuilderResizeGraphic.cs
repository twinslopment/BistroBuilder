using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Resolution-independent rings, fine lines and graphite pills. No
/// bitmap enlargement, scene materials, colliders or imported texture assets.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BistroBuilderResizeGraphic : MaskableGraphic
{
    private const int VertexBudget = 56000;
    private readonly List<UIVertex> vertices = new List<UIVertex>(4096);
    private readonly List<int> indices = new List<int>(6144);
    public int VertexCount => vertices.Count;
    public BistroBuilderResizeGraphic() { useLegacyMeshGeneration = false; }
    public void Clear() { vertices.Clear(); indices.Clear(); }
    protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); vh.AddUIVertexStream(vertices, indices); }
    private int Vertex(Vector2 p, Color color)
    {
        var v = UIVertex.simpleVert; v.position = p; v.color = color; vertices.Add(v); return vertices.Count - 1;
    }
    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        if (vertices.Count + 4 > VertexBudget) return;
        int n = vertices.Count; Vertex(a,color); Vertex(b,color); Vertex(c,color); Vertex(d,color);
        indices.Add(n); indices.Add(n+1); indices.Add(n+2); indices.Add(n); indices.Add(n+2); indices.Add(n+3);
    }
    public void Line(Vector2 a, Vector2 b, float width, Color color)
    {
        if (!ClipToCanvas(ref a, ref b)) return;
        Vector2 normal = new Vector2(-(b-a).y, (b-a).x).normalized * width * .5f;
        Quad(a-normal, a+normal, b+normal, b-normal, color);
    }
    public void Dashed(Vector2 a, Vector2 b, float width, Color color)
    {
        // Clip before tessellating: a distant/near-plane projection must never
        // produce an unbounded number of dash quads in a single UGUI mesh.
        if (!ClipToCanvas(ref a, ref b)) return;
        float length = Vector2.Distance(a,b); if(length < .1f) return;
        for(float d=0;d<length;d+=11) Line(Vector2.Lerp(a,b,d/length),Vector2.Lerp(a,b,Mathf.Min(d+6,length)/length),width,color);
    }
    public void Disc(Vector2 center, float radius, Color color)
    {
        if(vertices.Count + 50 > VertexBudget) return;
        const int count=48; int n=Vertex(center,color);
        for(int i=0;i<=count;i++)
        {
            float angle=i*Mathf.PI*2/count; Vertex(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,color);
            if(i>0){indices.Add(n);indices.Add(n+i);indices.Add(n+i+1);}
        }
    }
    public void Ring(Vector2 center, float radius, float width, Color color)
    {
        if(vertices.Count + 512 > VertexBudget) return;
        const int count=64;
        for(int i=0;i<count;i++)
        {
            float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;
            var x=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var y=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
            Quad(center+x*(radius-width),center+x*radius,center+y*radius,center+y*(radius-width),color);
            Color transparent=new Color(color.r,color.g,color.b,0);
            int n=vertices.Count;
            Vertex(center+x*radius,color);Vertex(center+x*(radius+.6f),transparent);
            Vertex(center+y*(radius+.6f),transparent);Vertex(center+y*radius,color);
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
        }
    }
    private static Vector2 Corner(Rect r,float radius,int index)
    {
        int corner=index/9;float angle=(-90+corner*90+(index%9)*90f/8)*Mathf.Deg2Rad;
        Vector2 center=corner==0?new Vector2(r.xMax-radius,r.yMin+radius):corner==1?new Vector2(r.xMax-radius,r.yMax-radius):
            corner==2?new Vector2(r.xMin+radius,r.yMax-radius):new Vector2(r.xMin+radius,r.yMin+radius);
        return center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
    }
    public void RoundRect(Rect rect,float radius,Color color)
    {
        if(vertices.Count + 38 > VertexBudget) return;
        int n=Vertex(rect.center,color);
        for(int i=0;i<=36;i++)
        {
            Vertex(Corner(rect,radius,i%36),color);
            if(i>0){indices.Add(n);indices.Add(n+i);indices.Add(n+i+1);}
        }
    }
    public void RoundBorder(Rect rect,float radius,float width,Color color)
    {
        for(int i=0;i<36;i++)Line(Corner(rect,radius,i),Corner(rect,radius,(i+1)%36),width,color);
    }
    private bool ClipToCanvas(ref Vector2 a, ref Vector2 b)
    {
        if(float.IsNaN(a.x+a.y+b.x+b.y)||float.IsInfinity(a.x+a.y+b.x+b.y)) return false;
        Rect r=rectTransform.rect; r.xMin-=32; r.yMin-=32; r.xMax+=32; r.yMax+=32;
        Vector2 d=b-a; float enter=0,exit=1;
        if(!Clip(-d.x,a.x-r.xMin,ref enter,ref exit)||!Clip(d.x,r.xMax-a.x,ref enter,ref exit)||
            !Clip(-d.y,a.y-r.yMin,ref enter,ref exit)||!Clip(d.y,r.yMax-a.y,ref enter,ref exit)) return false;
        b=a+d*exit; a+=d*enter; return true;
    }
    private static bool Clip(float p,float q,ref float enter,ref float exit)
    {
        if(Mathf.Abs(p)<.00001f)return q>=0;
        float t=q/p;
        if(p<0){if(t>exit)return false;enter=Mathf.Max(enter,t);}
        else {if(t<enter)return false;exit=Mathf.Min(exit,t);}
        return true;
    }
}
