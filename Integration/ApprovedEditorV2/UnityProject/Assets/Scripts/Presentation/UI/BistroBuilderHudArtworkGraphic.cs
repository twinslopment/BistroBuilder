using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>Renders supplied PNG pixels through catalogued silhouette meshes, with click-only local illumination.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BistroBuilderHudArtworkGraphic : MaskableGraphic
{
    Texture2D artwork;
    BistroBuilderAnimatedHud.HudRect crop;
    BistroBuilderAnimatedHud.HudShape[] shapes;
    float flash;
    int activePart=-1;
    Material artworkMaterial;
    int nativeFrames,nativeFirstPart=-1;
    public Vector2Int NativeFrameSize => artwork!=null&&nativeFrames>0?new Vector2Int(artwork.width/nativeFrames,artwork.height):Vector2Int.zero;
    public override Texture mainTexture => artwork != null ? artwork : Texture2D.whiteTexture;
    public int ActivePart {get=>activePart;set {if(activePart==value)return;activePart=value;SetVerticesDirty();}}
    public float Flash {get=>flash;set {if(Mathf.Abs(flash-value)<.001f)return;flash=value;SetVerticesDirty();}}
    public void Configure(Texture2D texture,BistroBuilderAnimatedHud.HudRect source,BistroBuilderAnimatedHud.HudShape[] contours)
    {artwork=texture;crop=source;shapes=contours;raycastTarget=false;
        EnsureMaterial();SetAllDirty();}
    public void ConfigureNative(Texture2D texture,int frames=6,int firstPart=-1)
    {artwork=texture;nativeFrames=frames;nativeFirstPart=firstPart;raycastTarget=false;EnsureMaterial();SetAllDirty();}
    void EnsureMaterial()
    {
        if(artworkMaterial!=null)return;
        var shader=Resources.Load<Shader>("BistroBuilder/UI/AnimatedHud/HudArtwork");
        if(shader!=null){artworkMaterial=new Material(shader);material=artworkMaterial;}
    }
    protected override void OnDestroy(){base.OnDestroy();if(artworkMaterial!=null)Destroy(artworkMaterial);}
    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();if(artwork==null)return;
        var rect=rectTransform.rect;
        if(nativeFrames>0)
        {
            for(int frame=0;frame<nativeFrames;frame++)
            {
                int start=helper.currentVertCount;Color tint=new Color(nativeFirstPart+frame==activePart?flash:0,0,0,color.a);
                float u0=frame/(float)nativeFrames,u1=(frame+1)/(float)nativeFrames;
                helper.AddVert(new Vector3(rect.xMin,rect.yMin),tint,new Vector2(u0,0));
                helper.AddVert(new Vector3(rect.xMin,rect.yMax),tint,new Vector2(u0,1));
                helper.AddVert(new Vector3(rect.xMax,rect.yMax),tint,new Vector2(u1,1));
                helper.AddVert(new Vector3(rect.xMax,rect.yMin),tint,new Vector2(u1,0));
                helper.AddTriangle(start,start+1,start+2);helper.AddTriangle(start+2,start+3,start);
            }
            return;
        }
        if(shapes==null||crop==null)return;
        foreach(var shape in shapes)
        {
            if(shape.points==null||shape.points.Length<3)continue;
            int start=helper.currentVertCount;
            Color tint=new Color(shape.part==activePart?flash:0,0,0,color.a);
            var indices=new List<int>();
            for(int i=0;i<shape.points.Length;i++)
            {
                var p=shape.points[i];var vertex=UIVertex.simpleVert;
                vertex.position=new Vector3(rect.x+(p.x-crop.x)/crop.width*rect.width,rect.y+(1-(p.y-crop.y)/crop.height)*rect.height);
                vertex.uv0=new Vector2(p.x/artwork.width,1-p.y/artwork.height);vertex.color=tint;
                helper.AddVert(vertex);indices.Add(i);
            }
            // Ear clipping handles the speech-bubble tails as well as convex metal discs.
            float area=0;for(int i=0;i<shape.points.Length;i++){var a=shape.points[i];var b=shape.points[(i+1)%shape.points.Length];area+=a.x*b.y-b.x*a.y;}
            float winding=area>=0?1:-1;
            int guard=indices.Count*indices.Count;
            while(indices.Count>2&&guard-->0)
            {
                bool clipped=false;
                for(int i=0;i<indices.Count;i++)
                {
                    int a=indices[(i+indices.Count-1)%indices.Count],b=indices[i],c=indices[(i+1)%indices.Count];
                    if(Cross(shape.points[a],shape.points[b],shape.points[c])*winding<=.001f)continue;
                    bool inside=false;
                    foreach(int other in indices)if(other!=a&&other!=b&&other!=c&&Inside(shape.points[other],shape.points[a],shape.points[b],shape.points[c],winding)){inside=true;break;}
                    if(inside)continue;
                    helper.AddTriangle(start+a,start+b,start+c);indices.RemoveAt(i);clipped=true;break;
                }
                if(!clipped)break;
            }
        }
    }
    static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
    static bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 c,float w)=>Cross(a,b,p)*w>=0&&Cross(b,c,p)*w>=0&&Cross(c,a,p)*w>=0;
}
