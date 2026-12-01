using UnityEngine;
using UnityEngine.UI;

public sealed class BistroBuilderEditorialUtilityIcon:MaskableGraphic
{
    public bool Fullscreen;
    public int Utility;
    public bool HasCommand;
    public BistroBuilderEditChromeSymbol Command;
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();var r=rectTransform.rect;Vector2 P(float x,float y)=>new(r.xMin+x*r.width,r.yMin+y*r.height);
        if(HasCommand){DrawCommand(mesh);return;}
        if(Utility==1||Utility==2)
        {Vector2 P2(float x,float y)=>Utility==1?P(x,y):P(y,x);Line(mesh,P2(.16f,.5f),P2(.84f,.5f));Line(mesh,P2(.16f,.5f),P2(.34f,.68f));Line(mesh,P2(.16f,.5f),P2(.34f,.32f));Line(mesh,P2(.84f,.5f),P2(.66f,.68f));Line(mesh,P2(.84f,.5f),P2(.66f,.32f));}
        else if(Utility==3)
        {int start=mesh.currentVertCount;var center=P(.5f,.75f);mesh.AddVert(center,color,Vector2.zero);for(int n=0;n<24;n++){float a=n*Mathf.PI/12;mesh.AddVert(center+new Vector2(Mathf.Cos(a)*r.width,Mathf.Sin(a)*r.height)*.13f,color,Vector2.zero);}for(int n=0;n<24;n++)mesh.AddTriangle(start,start+1+n,start+1+(n+1)%24);BistroBuilderUiSharpGeometry.Rounded(mesh,new Rect(P(.25f,.14f),new Vector2(r.width*.5f,r.height*.39f)),r.width*.12f,color,color,Color.white,BistroBuilderUiSharpGeometry.PixelsPerUnit(this));}
        else if(Utility==4){Line(mesh,P(.16f,.48f),P(.41f,.24f));Line(mesh,P(.41f,.24f),P(.86f,.80f));}
        else if(Utility==5){Line(mesh,P(.2f,.2f),P(.8f,.8f));Line(mesh,P(.2f,.8f),P(.8f,.2f));}
        else if(Utility==6){Line(mesh,P(.18f,.64f),P(.5f,.32f));Line(mesh,P(.5f,.32f),P(.82f,.64f));}
        else if(Fullscreen)
        {foreach(var q in new[]{new Vector2(.16f,.16f),new Vector2(.84f,.16f),new Vector2(.84f,.84f),new Vector2(.16f,.84f)}){float dx=q.x<.5f?.21f:-.21f,dy=q.y<.5f?.21f:-.21f;Line(mesh,P(q.x+dx,q.y),P(q.x,q.y));Line(mesh,P(q.x,q.y),P(q.x,q.y+dy));}}
        else
        {
            for(int side=-1;side<=1;side+=2)for(int n=0;n<24;n++){float a=n/24f,b=(n+1)/24f;Line(mesh,P(.08f+.84f*a,.5f+side*Mathf.Sin(a*Mathf.PI)*.27f),P(.08f+.84f*b,.5f+side*Mathf.Sin(b*Mathf.PI)*.27f));}
            for(int n=0;n<32;n++){float a=n*Mathf.PI/16,b=(n+1)*Mathf.PI/16;Line(mesh,P(.5f+Mathf.Cos(a)*.115f,.5f+Mathf.Sin(a)*.115f),P(.5f+Mathf.Cos(b)*.115f,.5f+Mathf.Sin(b)*.115f));}
        }
    }
    private void DrawCommand(VertexHelper mesh)
    {
        var r=rectTransform.rect;Vector2 P(float x,float y)=>new(r.xMin+x*r.width,r.yMin+y*r.height);
        void L(float x,float y,float xx,float yy)=>Line(mesh,P(x,y),P(xx,yy));
        void Poly(params float[] v){for(int n=0;n<v.Length-2;n+=2)L(v[n],v[n+1],v[n+2],v[n+3]);}
        void Box(float x,float y,float w,float h)=>Poly(x,y,x+w,y,x+w,y+h,x,y+h,x,y);
        void Arc(float x,float y,float radius,float begin,float end){for(int n=0;n<40;n++){float a=Mathf.Lerp(begin,end,n/40f)*Mathf.Deg2Rad,b=Mathf.Lerp(begin,end,(n+1)/40f)*Mathf.Deg2Rad;L(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius,x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*radius);}}
        switch(Command)
        {
            case BistroBuilderEditChromeSymbol.Chair:
                Box(.29f,.47f,.43f,.36f);L(.24f,.45f,.77f,.45f);L(.24f,.37f,.77f,.37f);L(.28f,.37f,.18f,.09f);L(.72f,.37f,.82f,.09f);L(.29f,.66f,.72f,.66f);break;
            case BistroBuilderEditChromeSymbol.Move:
                L(.5f,.08f,.5f,.92f);L(.08f,.5f,.92f,.5f);Poly(.34f,.76f,.5f,.92f,.66f,.76f);Poly(.34f,.24f,.5f,.08f,.66f,.24f);Poly(.24f,.34f,.08f,.5f,.24f,.66f);Poly(.76f,.34f,.92f,.5f,.76f,.66f);break;
            case BistroBuilderEditChromeSymbol.Rotate:
                Arc(.5f,.5f,.36f,45,345);Poly(.77f,.81f,.81f,.5f,.52f,.54f);break;
            case BistroBuilderEditChromeSymbol.Duplicate:
                Box(.36f,.16f,.46f,.53f);Poly(.63f,.79f,.19f,.79f,.19f,.31f);break;
            case BistroBuilderEditChromeSymbol.Delete:
                Poly(.27f,.72f,.32f,.13f,.7f,.13f,.75f,.72f);L(.17f,.77f,.84f,.77f);Poly(.39f,.79f,.39f,.9f,.61f,.9f,.61f,.79f);L(.44f,.63f,.44f,.25f);L(.58f,.63f,.58f,.25f);break;
            case BistroBuilderEditChromeSymbol.Grid:
                for(int n=0;n<4;n++){float a=.19f+n*.21f;L(a,.06f,a,.94f);L(.06f,a,.94f,a);}break;
            case BistroBuilderEditChromeSymbol.Magnet:
                Arc(.47f,.44f,.3f,140,320);Arc(.47f,.44f,.15f,140,320);Poly(.24f,.63f,.45f,.88f,.56f,.78f,.35f,.53f);Poly(.7f,.25f,.91f,.5f,.8f,.6f,.59f,.35f);break;
            case BistroBuilderEditChromeSymbol.Undo:
            case BistroBuilderEditChromeSymbol.Redo:
                bool mirror=Command==BistroBuilderEditChromeSymbol.Redo;
                float X(float x)=>mirror?1-x:x;
                L(X(.38f),.83f,X(.17f),.63f);
                L(X(.17f),.63f,X(.38f),.43f);
                L(X(.17f),.63f,X(.61f),.63f);
                Arc(X(.61f),.42f,.21f,90,mirror?270:-90);
                L(X(.61f),.21f,X(.42f),.21f);
                break;
        }
    }
    private void Line(VertexHelper mesh,Vector2 a,Vector2 b)
    {
        var normal=new Vector2(-(b-a).y,(b-a).x).normalized;float stroke=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.055f,feather=.65f/BistroBuilderUiSharpGeometry.PixelsPerUnit(this);int start=mesh.currentVertCount;
        for(int n=0;n<4;n++){float d=n==0?-stroke*.5f-feather:n==1?-stroke*.5f:n==2?stroke*.5f:stroke*.5f+feather;var c=color;if(n==0||n==3)c.a=0;mesh.AddVert(a+normal*d,c,Vector2.zero);mesh.AddVert(b+normal*d,c,Vector2.zero);}
        for(int n=0;n<3;n++){int v=start+n*2;mesh.AddTriangle(v,v+1,v+2);mesh.AddTriangle(v+2,v+1,v+3);}
    }
}
