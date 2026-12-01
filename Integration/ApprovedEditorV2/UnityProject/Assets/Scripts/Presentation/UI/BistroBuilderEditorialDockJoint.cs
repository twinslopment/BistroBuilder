using UnityEngine;
using UnityEngine.UI;

/// <summary>Raised paper lip at a dock boundary; decorative and never a hit target.</summary>
public sealed class BistroBuilderEditorialDockJoint:MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();var r=rectTransform.rect;
        // Upper ambient occlusion falls away from the raised toolbar edge.
        for(int n=0;n<16;n++)
        {
            float a=n/16f,b=(n+1)/16f;
            Strip(mesh,r.xMin,r.xMax,r.yMax-8*b,r.yMax-8*a,
                new Color(.16f,.10f,.045f,.21f*b*b),new Color(.16f,.10f,.045f,.21f*a*a));
        }
        float edge=r.yMax-8;
        Strip(mesh,r.xMin,r.xMax,edge-1.1f,edge,new Color32(182,152,111,175),new Color32(255,248,230,235));
        Strip(mesh,r.xMin,r.xMax,edge-2.2f,edge-1.1f,new Color32(249,240,221,235),new Color32(255,251,240,255));
        Strip(mesh,r.xMin,r.xMax,r.yMin,edge-2.2f,new Color(1,.96f,.88f,0),new Color(1,.96f,.88f,.28f));
    }
    static void Strip(VertexHelper mesh,float left,float right,float bottom,float top,Color low,Color high)
    {int first=mesh.currentVertCount;mesh.AddVert(new Vector3(left,bottom),low,Vector2.zero);mesh.AddVert(new Vector3(left,top),high,Vector2.zero);mesh.AddVert(new Vector3(right,top),high,Vector2.zero);mesh.AddVert(new Vector3(right,bottom),low,Vector2.zero);mesh.AddTriangle(first,first+1,first+2);mesh.AddTriangle(first,first+2,first+3);}
}
