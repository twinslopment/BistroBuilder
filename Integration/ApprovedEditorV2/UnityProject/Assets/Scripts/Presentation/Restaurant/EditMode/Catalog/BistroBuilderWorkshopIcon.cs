using UnityEngine;
using UnityEngine.UI;

public enum BistroBuilderWorkshopGlyph { Room,Wall,Module,Door,Window,Divider,Floor,Ceiling,Skirting,Exterior }

/// <summary>Architectural miniatures on one square optical grid. No sprite rescaling or per-frame animation.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BistroBuilderWorkshopIcon : MaskableGraphic
{
    public BistroBuilderWorkshopGlyph glyph;
    VertexHelper mesh;
    float scale,feather;
    Vector2 origin;
    static readonly Color Ink=new Color32(101,73,40,255),Stone=new Color32(230,214,184,255),Shade=new Color32(177,152,113,255),
        Brass=new Color32(187,133,51,255),Wood=new Color32(137,95,52,255),Glass=new Color32(133,169,165,255),Light=new Color32(255,248,225,255);
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        mesh=vh;mesh.Clear();var r=rectTransform.rect;scale=Mathf.Min(r.width,r.height)/64;
        if(scale<=0)return;origin=r.center-Vector2.one*(32*scale);
        feather=.72f/(scale*Mathf.Max(.25f,canvas!=null?canvas.scaleFactor:1));
        Face(new Color(.28f,.19f,.09f,.10f),V(7,12),V(31,3),V(59,14),V(34,24));
        switch(glyph)
        {
            case BistroBuilderWorkshopGlyph.Room: Room();break;
            case BistroBuilderWorkshopGlyph.Wall: Wall();break;
            case BistroBuilderWorkshopGlyph.Module: Module();break;
            case BistroBuilderWorkshopGlyph.Door: Door();break;
            case BistroBuilderWorkshopGlyph.Window: Window();break;
            case BistroBuilderWorkshopGlyph.Divider: Divider();break;
            case BistroBuilderWorkshopGlyph.Floor: Floor();break;
            case BistroBuilderWorkshopGlyph.Ceiling: Ceiling();break;
            case BistroBuilderWorkshopGlyph.Skirting: Skirting();break;
            case BistroBuilderWorkshopGlyph.Exterior: Exterior();break;
        }
    }
    void Room()
    {
        Slab();
        for(int i=1;i<4;i++)Stroke(Vector2.Lerp(V(8,20),V(32,9),i/4f),Vector2.Lerp(V(33,33),V(57,22),i/4f),.9f,Shade);
        Face(Stone,V(8,20),V(33,33),V(33,56),V(8,43));
        Face(Shade,V(33,33),V(57,22),V(57,45),V(33,56));
        Face(Light,V(7,43),V(33,57),V(35,55),V(9,41));
        Face(Stone,V(33,57),V(59,45),V(57,43),V(33,54));
        Face(Glass,V(40,35),V(50,30),V(50,40),V(40,45));
        Stroke(V(45,32.5f),V(45,42.5f),1.4f,Light);
        Edge(V(8,20),V(33,33),V(57,22));Edge(V(8,20),V(8,43),V(33,56),V(57,45),V(57,22));
        Stroke(V(33,33),V(33,54),1.4f,Ink);
    }
    void Wall()
    {
        Panel();
        for(int row=0;row<4;row++)
        {
            float y=16+row*8;Stroke(V(12,y),V(51,y+10),1.1f,Shade);
            float x=row%2==0?25:39;Stroke(V(x,y+(x-12)*.256f),V(x,y+7+(x-12)*.256f),1.1f,Shade);
        }
        Stroke(V(11,9),V(52,19),2,Brass);
    }
    void Module()
    {
        Face(Shade,V(17,11),V(43,18),V(43,52),V(17,45));
        Face(Stone,V(14,13),V(40,20),V(40,54),V(14,47));
        Face(Light,V(14,47),V(40,54),V(43,52),V(17,45));
        Edge(V(14,13),V(40,20),V(40,54),V(14,47),V(14,13));
        Stroke(V(40,20),V(43,18),1.5f,Ink);Stroke(V(43,18),V(43,52),1.5f,Ink);
        for(int i=0;i<3;i++)
        {
            float y=23+i*9;Face(Brass,V(40,y),V(48,y+2),V(48,y+6),V(40,y+4));
            Face(Light,V(11,y-5),V(14,y-4),V(14,y+1),V(11,y));
        }
        Stroke(V(18,17),V(35,21.5f),1,Brass);
    }
    void Door()
    {
        Face(Shade,V(12,10),V(48,19),V(48,57),V(12,48));
        Face(Light,V(16,11),V(44,18),V(44,52),V(16,45));
        Face(new Color32(91,100,87,255),V(20,13),V(41,18),V(41,49),V(20,44));
        Face(Wood,V(20,13),V(34,7),V(34,39),V(20,44));
        Face(Stone,V(22,16),V(31,12),V(31,37),V(22,40));
        Edge(V(12,10),V(12,48),V(48,57),V(48,19));Edge(V(20,13),V(34,7),V(34,39),V(20,44),V(20,13));
        Stroke(V(29,24),V(32,23),2.2f,Brass);
        Stroke(V(14,8),V(48,17),2.4f,Brass);
    }
    void Window()
    {
        Panel();
        Face(Wood,V(17,22),V(46,29),V(46,49),V(17,42));
        Face(Glass,V(20,24),V(43,30),V(43,46),V(20,40));
        Face(new Color32(184,208,201,255),V(21,38),V(31,33),V(31,43),V(21,40));
        Stroke(V(31.5f,27),V(31.5f,43),1.7f,Light);Stroke(V(20,32),V(43,38),1.6f,Light);
        Face(Stone,V(14,20),V(46,28),V(51,25),V(19,17));
        Stroke(V(19,17),V(51,25),1.6f,Ink);
        Edge(V(17,22),V(17,42),V(46,49),V(46,29));
    }
    void Divider()
    {
        Stroke(V(16,11),V(16,48),2.8f,Wood);Stroke(V(48,19),V(48,56),2.8f,Wood);
        Face(Stone,V(16,47),V(48,55),V(48,58),V(16,50));
        for(int i=0;i<6;i++)
        {
            float x=20+i*4.6f,y=(x-16)*.25f;
            Face(Shade,V(x,15+y),V(x+2,15.5f+y),V(x+2,47.5f+y),V(x,47+y));
            Stroke(V(x,16+y),V(x,47+y),1.5f,Light);
        }
        Stroke(V(16,15),V(48,23),2.5f,Wood);
        Face(Brass,V(9,9),V(16,7),V(23,11),V(16,13));Face(Brass,V(41,17),V(48,15),V(55,19),V(48,21));
        Stroke(V(16,50),V(48,58),1.5f,Ink);
    }
    void Floor()
    {
        Slab();
        var a=V(8,20);var b=V(32,9);var c=V(57,22);var d=V(33,33);
        for(int row=0;row<4;row++)for(int col=0;col<4;col++)
        {
            Vector2 Tile(float u,float v)=>Vector2.Lerp(Vector2.Lerp(a,b,u),Vector2.Lerp(d,c,u),v);
            float x=col/4f,y=row/4f;
            Face((row+col)%2==0?Stone:new Color32(196,166,117,255),Tile(x+.025f,y+.025f),Tile(x+.225f,y+.025f),Tile(x+.225f,y+.225f),Tile(x+.025f,y+.225f));
        }
        Edge(a,b,c,d,a);Stroke(V(8,17),V(32,6),1.5f,Brass);Stroke(V(32,6),V(57,19),1.5f,Brass);
    }
    void Ceiling()
    {
        Face(Shade,V(8,43),V(32,31),V(57,44),V(33,57));
        Face(Stone,V(8,46),V(32,34),V(57,47),V(33,60));
        Edge(V(8,46),V(32,34),V(57,47),V(33,60),V(8,46));
        Stroke(V(11,43),V(11,16),1.3f,Shade);Stroke(V(54,44),V(54,17),1.3f,Shade);
        Stroke(V(32,43),V(32,26),1.7f,Wood);
        Face(Brass,V(22,19),V(32,28),V(42,19),V(32,14));
        Face(Light,V(24,18),V(32,14),V(40,18),V(32,21));
        Stroke(V(12,14),V(32,4),1.2f,Shade);Stroke(V(32,4),V(53,15),1.2f,Shade);
    }
    void Skirting()
    {
        Slab();Face(Stone,V(8,20),V(33,33),V(33,55),V(8,42));Face(Shade,V(33,33),V(57,22),V(57,44),V(33,55));
        Face(Brass,V(8,20),V(33,33),V(33,40),V(8,27));Face(Wood,V(33,33),V(57,22),V(57,29),V(33,40));
        Stroke(V(8,27),V(33,40),2.1f,Light);Stroke(V(33,40),V(57,29),2.1f,Light);
        Edge(V(8,20),V(33,33),V(57,22));Stroke(V(33,40),V(33,55),1.4f,Ink);
    }
    void Exterior()
    {
        Face(Stone,V(13,9),V(46,9),V(46,45),V(13,45));Face(Shade,V(46,9),V(53,15),V(53,48),V(46,45));
        Face(Wood,V(9,45),V(31,60),V(54,46),V(31,42));
        Face(Light,V(12,45),V(31,57),V(50,46),V(31,45));
        Face(Wood,V(19,26),V(40,26),V(40,40),V(19,40));Face(Glass,V(22,29),V(37,29),V(37,37),V(22,37));
        Stroke(V(29.5f,29),V(29.5f,37),1.5f,Light);Stroke(V(22,33),V(37,33),1.5f,Light);
        Face(Shade,V(17,23),V(42,23),V(44,26),V(19,26));
        Stroke(V(13,9),V(46,9),2,Brass);Edge(V(13,9),V(13,45));Edge(V(46,9),V(46,45),V(53,48),V(53,15));
        for(int i=0;i<3;i++)Stroke(V(18+i*9,14),V(23+i*9,14),1,Shade);
    }
    void Panel()
    {
        Face(Shade,V(11,9),V(52,19),V(52,55),V(11,45));
        Face(Stone,V(8,12),V(49,22),V(49,58),V(8,48));
        Face(Light,V(8,48),V(49,58),V(52,55),V(11,45));
        Edge(V(8,12),V(49,22),V(49,58),V(8,48),V(8,12));Stroke(V(49,22),V(52,19),1.5f,Ink);Stroke(V(52,19),V(52,55),1.5f,Ink);
    }
    void Slab()
    {
        Face(Shade,V(8,17),V(32,6),V(32,9),V(8,20));Face(Wood,V(32,6),V(57,19),V(57,22),V(32,9));
        Face(Stone,V(8,20),V(32,9),V(57,22),V(33,33));Edge(V(8,17),V(32,6),V(57,19));
    }
    static Vector2 V(float x,float y)=>new Vector2(x,y);
    void Edge(params Vector2[] points){for(int i=1;i<points.Length;i++)Stroke(points[i-1],points[i],1.5f,Ink);}
    void Stroke(Vector2 a,Vector2 b,float width,Color tint)
    {
        var t=(b-a).normalized;var n=new Vector2(-t.y,t.x);var points=new Vector2[10];
        for(int i=0;i<5;i++){float angle=(90+i*45)*Mathf.Deg2Rad;points[i]=a+(t*Mathf.Cos(angle)+n*Mathf.Sin(angle))*width*.5f;angle=(-90+i*45)*Mathf.Deg2Rad;points[i+5]=b+(t*Mathf.Cos(angle)+n*Mathf.Sin(angle))*width*.5f;}
        Face(tint,points);
    }
    void Face(Color tint,params Vector2[] points)
    {
        int count=points.Length,start=mesh.currentVertCount;Vector2 center=Vector2.zero;float winding=0;
        for(int i=0;i<count;i++){center+=points[i];var next=points[(i+1)%count];winding+=points[i].x*next.y-next.x*points[i].y;}
        center/=count;Add(center,tint);
        for(int i=0;i<count;i++)
        {
            var p=points[i];var previous=(p-points[(i+count-1)%count]).normalized;var next=(points[(i+1)%count]-p).normalized;
            Vector2 Out(Vector2 v)=>new Vector2(v.y,-v.x)*(winding>=0?1:-1);
            var normal=(Out(previous)+Out(next)).normalized;float miter=Mathf.Min(2.5f,1/Mathf.Max(.4f,Vector2.Dot(normal,Out(next))));
            var c=Color.Lerp(tint,Light,Mathf.Clamp01((p.y-10)/50)*.09f*tint.a);c.a=tint.a;Add(p,c);c.a=0;Add(p+normal*feather*miter,c);
        }
        for(int i=0;i<count;i++){int a=start+1+i*2,b=start+1+(i+1)%count*2;mesh.AddTriangle(start,a,b);mesh.AddTriangle(a,a+1,b+1);mesh.AddTriangle(a,b+1,b);}
    }
    void Add(Vector2 p,Color tint)=>mesh.AddVert(origin+p*scale,tint*color,Vector2.zero);
}
