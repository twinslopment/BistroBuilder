using UnityEngine;
using UnityEngine.UI;

/// <summary>Screen-space floor outline over the canonical furniture selection.</summary>
public sealed class BistroBuilderEditorialSelectionFootprint:MaskableGraphic
{
    private BistroBuilderEditorV2SelectionCoordinator selection;private RestaurantPlaceableRegistry registry;private RestaurantEditInteractionController interaction;
    private void LateUpdate(){SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();if(selection==null)selection=FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>();if(registry==null)registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();if(interaction==null)interaction=FindFirstObjectByType<RestaurantEditInteractionController>();
        var camera=Camera.main;if(selection==null||registry==null||interaction==null||camera==null||selection.SelectionCount!=1||!registry.TryGetByInstanceId(selection.PrimarySelection.stableId,out var item)||item==null)return;
        var bounds=BistroBuilderResizeGeometry.LocalBounds(item);var points=new Vector2[4];Vector2[] signs={new(-1,-1),new(-1,1),new(1,1),new(1,-1)};
        var ui=canvas!=null&&canvas.rootCanvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.rootCanvas.worldCamera:null;
        for(int n=0;n<4;n++){var local=bounds.center;local.x+=signs[n].x*bounds.extents.x;local.z+=signs[n].y*bounds.extents.z;local.y=bounds.min.y;var world=item.transform.TransformPoint(local)+Vector3.up*.025f;var screen=camera.WorldToScreenPoint(world);if(screen.z<0)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,ui,out points[n]);}
        float pixels=BistroBuilderUiSharpGeometry.PixelsPerUnit(this);
        for(int n=0;n<4;n++)
        {var next=points[(n+1)%4];Line(mesh,points[n],next,12,new Color(1,.56f,.12f,.025f),pixels);Line(mesh,points[n],next,7,new Color(1,.60f,.16f,.065f),pixels);Line(mesh,points[n],next,3.2f,new Color(1,.67f,.22f,.22f),pixels);Line(mesh,points[n],next,1.3f,new Color(1,.79f,.43f,1),pixels);Disc(mesh,points[n],13,new Color(1,.58f,.14f,.14f),true,pixels);Disc(mesh,points[n],5,new Color(1,.70f,.28f,.7f),true,pixels);Disc(mesh,points[n],3.2f,new Color(1,.98f,.87f,1),false,pixels);}
    }
    private static void Line(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color color,float pixels)
    {var normal=new Vector2(-(b-a).y,(b-a).x).normalized;float feather=.65f/pixels;int v=mesh.currentVertCount;for(int n=0;n<4;n++){float d=n==0?-width*.5f-feather:n==1?-width*.5f:n==2?width*.5f:width*.5f+feather;var ink=color;if(n==0||n==3)ink.a=0;mesh.AddVert(a+normal*d,ink,Vector2.zero);mesh.AddVert(b+normal*d,ink,Vector2.zero);}for(int n=0;n<3;n++){int k=v+n*2;mesh.AddTriangle(k,k+1,k+2);mesh.AddTriangle(k+2,k+1,k+3);}}
    private static void Disc(VertexHelper mesh,Vector2 p,float radius,Color color,bool glow,float pixels)
    {const int sides=40;int v=mesh.currentVertCount;mesh.AddVert(p,color,Vector2.zero);int rings=glow?5:2;for(int ring=0;ring<rings;ring++){float r=glow?radius*(ring+1)/rings:ring==0?radius-.5f/pixels:radius+.5f/pixels;var ink=color;ink.a*=glow?Mathf.Pow(1-(ring+1f)/rings,2):ring==0?1:0;for(int n=0;n<sides;n++){float a=n*Mathf.PI*2/sides;mesh.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,ink,Vector2.zero);}}for(int n=0;n<sides;n++){int next=(n+1)%sides;mesh.AddTriangle(v,v+1+n,v+1+next);for(int ring=0;ring<rings-1;ring++){int a=v+1+ring*sides+n,b=v+1+ring*sides+next;mesh.AddTriangle(a,b,a+sides);mesh.AddTriangle(a+sides,b,b+sides);}}}
}
