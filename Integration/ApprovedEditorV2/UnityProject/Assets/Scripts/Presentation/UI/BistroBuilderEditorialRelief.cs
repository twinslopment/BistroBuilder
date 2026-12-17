using UnityEngine;
using UnityEngine.UI;

/// <summary>Matte paper controls: contact shadow, a shallow edge and a restrained light rim.
/// Only installed by the editorial editor skin; no global gameplay theme changes.</summary>
[DefaultExecutionOrder(31500)]
public sealed class BistroBuilderEditorialRelief:BaseMeshEffect
{
    public enum Finish{Control,Toolbar,Segment,Card,Capsule,Flat}
    float radius=7;
    bool raised,previousHover,previousPress,previousEnabled=true;
    Finish finish;
    Selectable owner;
    BistroBuilderEditorialControlFeedback feedback;
    BistroBuilderPersonalSurface surface;
    public void Configure(float corner,bool visible)
    {if(Mathf.Abs(radius-corner)<.01f&&raised==visible)return;radius=corner;raised=visible;if(graphic!=null)graphic.SetVerticesDirty();}
    public void Profile(Finish value){if(finish==value)return;finish=value;if(graphic!=null)graphic.SetVerticesDirty();}
    void LateUpdate()
    {
        if(owner==null)owner=GetComponentInParent<Selectable>();
        if(owner!=null)
        {
            if(feedback==null)feedback=owner.GetComponent<BistroBuilderEditorialControlFeedback>()??owner.gameObject.AddComponent<BistroBuilderEditorialControlFeedback>();
            owner.transition=Selectable.Transition.None;
            if(graphic!=null)graphic.canvasRenderer.SetColor(Color.white);
        }
        bool hover=feedback!=null&&feedback.Interactive&&feedback.Hovered;
        bool press=feedback!=null&&feedback.Pressed;
        bool enabled=owner==null||owner.IsInteractable();
        if(hover!=previousHover||press!=previousPress||enabled!=previousEnabled)
        {previousHover=hover;previousPress=press;previousEnabled=enabled;if(graphic!=null)graphic.SetVerticesDirty();}
    }
    public override void ModifyMesh(VertexHelper mesh)
    {
        if(!IsActive()||finish==Finish.Flat)return;
        if(surface==null)surface=GetComponent<BistroBuilderPersonalSurface>();
        if(surface==null)return;
        var rect=graphic.GetPixelAdjustedRect();if(rect.width<=0||rect.height<=0)return;
        float pixels=BistroBuilderUiSharpGeometry.PixelsPerUnit(graphic);
        Color top=surface.TopColor,bottom=surface.BottomColor;
        bool clear=top.a<.01f&&bottom.a<.01f;
        bool dark=!clear&&(top.r+top.g+top.b)<1.05f;
        bool hover=previousHover,press=previousPress;
        bool toolbar=finish==Finish.Toolbar;
        if((finish==Finish.Segment&&!dark&&!hover)||(clear&&!hover)){HitPlane(mesh,rect);return;}
        if(clear){top=new Color32(249,240,225,247);bottom=new Color32(235,219,195,247);}
        if(hover)
        {
            top=Color.Lerp(top,dark?new Color32(83,65,43,255):Color.white,dark ? .22f : toolbar ? .10f : .16f);
            bottom=Color.Lerp(bottom,dark?new Color32(56,43,29,255):new Color32(224,192,147,255),dark ? .25f : .12f);
        }
        if(press){top=Color.Lerp(top,Color.black,.045f);bottom=Color.Lerp(bottom,Color.black,.025f);}
        mesh.Clear();
        float depth=toolbar?2.1f:finish==Finish.Capsule?1.5f:.95f;
        if(dark)depth*=.7f;
        if(!raised&&!hover)depth*=.65f;
        if(press)depth=.25f;
        float strength=previousEnabled?1:.4f;
        for(int ring=9;ring>=1;ring--)
        {
            float spread=ring*(toolbar ? .52f : .65f),drop=depth+(toolbar ? .6f : 1f);
            var box=rect;box.xMin-=spread;box.xMax+=spread;box.yMin-=spread+drop;box.yMax+=spread-drop;
            float alpha=(toolbar?(ring<=3 ? .025f : .0075f):(ring<=3 ? .023f : .009f))*strength*(hover?1.2f:1);
            var shade=new Color(.22f,.14f,.075f,alpha);
            BistroBuilderUiSharpGeometry.Rounded(mesh,box,radius+spread,shade,shade,Color.white,pixels);
        }
        var edge=rect;edge.position+=Vector2.down*depth;
        Color lower=dark?new Color32(36,28,19,255):Color.Lerp(bottom,new Color32(138,99,55,255),toolbar ? .28f : .25f);
        BistroBuilderUiSharpGeometry.Rounded(mesh,edge,radius,lower,lower,Color.white,pixels);
        Color rimTop=dark?new Color32(106,86,61,255):Color.Lerp(top,Color.white,toolbar ? .28f : .58f);
        Color rimBottom=dark?new Color32(37,29,20,255):Color.Lerp(bottom,new Color32(156,119,75,255),hover ? .35f : .22f);
        if (toolbar && surface.BorderColor is Color outline)
        {
            rimTop = Color.Lerp(outline, Color.white, .13f);
            rimBottom = outline;
        }
        BistroBuilderUiSharpGeometry.Rounded(mesh,rect,radius,rimTop,rimBottom,Color.white,pixels);
        float inset=Mathf.Max(.65f,.8f/pixels);
        var face=rect;face.xMin+=inset;face.xMax-=inset;face.yMin+=inset;face.yMax-=inset;
        if(press)face.position+=Vector2.down*.35f;
        bool bronze=!clear&&!dark&&surface.TopColor.b<.76f&&surface.TopColor.g<.88f&&
            surface.TopColor.r>surface.TopColor.g&&surface.TopColor.g-surface.TopColor.b>.07f;
        if(bronze)
            BrushedFace(mesh,face,Mathf.Max(0,radius-inset),pixels,hover,press);
        else BistroBuilderUiSharpGeometry.Rounded(mesh,face,Mathf.Max(0,radius-inset),top,bottom,Color.white,pixels);
    }
    // Shared bronze finish, based on the reference and the creator's later
    // request for a slightly deeper, softer middle shade.
    // The broad middle shade and lower reflected light require interior rows;
    // a perimeter fan can only interpolate a largely linear fill.
    static readonly Color32[] faceProfile={
        new(234,199,157,255),new(230,195,153,255),new(225,190,148,255),
        new(220,184,141,255),new(215,177,133,255),new(209,170,126,255),
        new(204,165,120,255),new(207,168,123,255),new(214,176,132,255),
        new(222,186,142,255),new(226,193,150,255)};
    static void BrushedFace(VertexHelper mesh,Rect rect,float corner,float pixels,bool hover,bool press)
    {
        float half=.5f/pixels;
        float radius=Mathf.Clamp(corner,half,Mathf.Min(rect.width,rect.height)*.5f);
        int first=mesh.currentVertCount,rows=Mathf.CeilToInt((rect.height+2*half)*pixels);
        for(int row=0;row<=rows;row++)
        {
            float y=Mathf.Lerp(rect.yMax+half,rect.yMin-half,row/(float)rows);
            float dy=Mathf.Max(0,Mathf.Abs(y-rect.center.y)-(rect.height*.5f-radius));
            float outer=radius+half,inner=Mathf.Max(0,radius-half);
            float ox=radius-Mathf.Sqrt(Mathf.Max(0,outer*outer-dy*dy));
            float ix=radius-Mathf.Sqrt(Mathf.Max(0,inner*inner-dy*dy));
            float coverage=Mathf.Clamp01((rect.height*.5f+half-Mathf.Abs(y-rect.center.y))/(2*half));
            float t=Mathf.Clamp01((rect.yMax-y)/rect.height)*(faceProfile.Length-1);
            int stop=Mathf.Min(faceProfile.Length-2,Mathf.FloorToInt(t));
            Color p0=faceProfile[Mathf.Max(0,stop-1)],p1=faceProfile[stop];
            Color p2=faceProfile[stop+1],p3=faceProfile[Mathf.Min(faceProfile.Length-1,stop+2)];
            Color tangent0=(p2-p0)*.5f,tangent1=(p3-p1)*.5f;
            float u=t-stop,u2=u*u,u3=u2*u;
            Color ink=p1*(2*u3-3*u2+1)+tangent0*(u3-2*u2+u)+p2*(-2*u3+3*u2)+tangent1*(u3-u2);
            if(hover)ink=Color.Lerp(ink,Color.white,.025f);
            if(press)ink=Color.Lerp(ink,Color.black,.03f);
            var clear=ink;clear.a=0;ink.a*=coverage;
            mesh.AddVert(new Vector3(rect.xMin+ox,y),clear,Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin+ix,y),ink,Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMax-ix,y),ink,Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMax-ox,y),clear,Vector2.zero);
        }
        for(int row=0;row<rows;row++)for(int column=0;column<3;column++)
        {int a=first+row*4+column,b=a+4;mesh.AddTriangle(a,b,a+1);mesh.AddTriangle(a+1,b,b+1);}
    }
    static void HitPlane(VertexHelper mesh,Rect rect)
    {mesh.Clear();mesh.AddVert(new Vector3(rect.xMin,rect.yMin),Color.clear,Vector2.zero);mesh.AddVert(new Vector3(rect.xMin,rect.yMax),Color.clear,Vector2.zero);mesh.AddVert(new Vector3(rect.xMax,rect.yMax),Color.clear,Vector2.zero);mesh.AddVert(new Vector3(rect.xMax,rect.yMin),Color.clear,Vector2.zero);mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);}
}
