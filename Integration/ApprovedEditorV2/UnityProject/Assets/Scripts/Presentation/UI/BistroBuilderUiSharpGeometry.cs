using UnityEngine;
using UnityEngine.UI;

/// <summary>Resolution-independent rounded UI with a one-screen-pixel coverage edge.</summary>
public static class BistroBuilderUiSharpGeometry
{
    public static float PixelsPerUnit(Graphic graphic)
    {
        var root=graphic.canvas!=null?graphic.canvas.rootCanvas:null;
        var camera=root!=null&&root.renderMode!=RenderMode.ScreenSpaceOverlay?root.worldCamera:null;
        var t=graphic.rectTransform;
        var origin=RectTransformUtility.WorldToScreenPoint(camera,t.TransformPoint(Vector3.zero));
        var right=RectTransformUtility.WorldToScreenPoint(camera,t.TransformPoint(Vector3.right));
        return Mathf.Max(.01f,Vector2.Distance(origin,right));
    }
    public static void Rounded(VertexHelper mesh,Rect rect,float radius,Color top,Color bottom,Color tint,float pixels)
    {
        float r=Mathf.Clamp(radius,0,Mathf.Min(rect.width,rect.height)*.5f);
        if(r<.01f)
        {
            int start=mesh.currentVertCount;
            mesh.AddVert(new(rect.xMin,rect.yMin),bottom*tint,Vector2.zero);mesh.AddVert(new(rect.xMin,rect.yMax),top*tint,Vector2.zero);
            mesh.AddVert(new(rect.xMax,rect.yMax),top*tint,Vector2.zero);mesh.AddVert(new(rect.xMax,rect.yMin),bottom*tint,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);return;
        }
        float feather=1/pixels,half=feather*.5f;
        var inner=new Rect(rect.xMin+half,rect.yMin+half,Mathf.Max(.01f,rect.width-feather),Mathf.Max(.01f,rect.height-feather));
        var outer=new Rect(rect.xMin-half,rect.yMin-half,rect.width+feather,rect.height+feather);
        int arc=Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(r*pixels)*4),10,48),count=4*(arc+1),first=mesh.currentVertCount;
        Color At(float y,float alpha){var c=Color.Lerp(bottom,top,Mathf.InverseLerp(rect.yMin,rect.yMax,y))*tint;c.a*=alpha;return c;}
        mesh.AddVert(inner.center,At(inner.center.y,1),Vector2.zero);
        for(int ring=0;ring<2;ring++)
        {
            Rect box=ring==0?inner:outer;float corner=ring==0?Mathf.Max(0,r-half):r+half;
            corner=Mathf.Min(corner,Mathf.Min(box.width,box.height)*.5f);
            for(int q=0;q<4;q++)
            {
                var center=new Vector2(q==0||q==3?box.xMax-corner:box.xMin+corner,q<=1?box.yMax-corner:box.yMin+corner);
                for(int i=0;i<=arc;i++){float a=(q+(float)i/arc)*Mathf.PI*.5f;var p=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*corner;mesh.AddVert(p,At(p.y,ring==0?1:0),Vector2.zero);}
            }
        }
        for(int i=0;i<count;i++)
        {
            int next=(i+1)%count;mesh.AddTriangle(first,first+1+i,first+1+next);
            mesh.AddTriangle(first+1+i,first+1+count+i,first+1+count+next);mesh.AddTriangle(first+1+i,first+1+count+next,first+1+next);
        }
    }
    public static void Ring(VertexHelper mesh,Rect rect,float width,Color color,float pixels)
    {
        float half=.5f/Mathf.Max(.01f,pixels),radius=Mathf.Min(7,rect.width*.5f,rect.height*.5f);
        int arc=Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(radius*pixels)*4),10,48),count=4*(arc+1),start=mesh.currentVertCount;
        float[] inset={-half,half,Mathf.Max(half,width-half),width+half};
        for(int ring=0;ring<4;ring++)
        {
            float d=inset[ring];var box=new Rect(rect.xMin+d,rect.yMin+d,Mathf.Max(0,rect.width-2*d),Mathf.Max(0,rect.height-2*d));
            float r=Mathf.Clamp(radius-d,0,Mathf.Min(box.width,box.height)*.5f);var c=color;if(ring==0||ring==3)c.a=0;
            for(int q=0;q<4;q++)for(int n=0;n<=arc;n++)
            {
                float a=(q+(float)n/arc)*Mathf.PI*.5f;var center=new Vector2(q==0||q==3?box.xMax-r:box.xMin+r,q<2?box.yMax-r:box.yMin+r);
                mesh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,c,Vector2.zero);
            }
        }
        for(int ring=0;ring<3;ring++)for(int n=0;n<count;n++)
        {int a=start+ring*count+n,b=start+ring*count+(n+1)%count;mesh.AddTriangle(a,b,a+count);mesh.AddTriangle(a+count,b,b+count);}
    }
}
