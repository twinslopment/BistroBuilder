using UnityEngine;
using UnityEngine.UI;

/// <summary>One atlas slice per real native Button. Selection changes the background, never redraws the miniature.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BistroBuilderWorkshopATile : MaskableGraphic
{
    BistroBuilderWorkshopAArtwork artwork;
    int index;
    bool selected;
    static Material shared;
    public int Index=>index;
    public bool Selected {get=>selected;set{if(selected==value)return;selected=value;SetVerticesDirty();}}
    public override Texture mainTexture=>artwork!=null?artwork.approved:Texture2D.whiteTexture;
    public override Material defaultMaterial
    {
        get
        {
            if(shared==null)
            {
                var data=BistroBuilderWorkshopAArtwork.Load();
                var shader=Resources.Load<Shader>("BistroBuilder/UI/WorkshopA");
                if(data==null||shader==null)return base.defaultMaterial;
                shared=new Material(shader){name="Workshop A · approved artwork",hideFlags=HideFlags.HideAndDontSave};
                shared.SetTexture("_BackgroundMask",data.backgroundMask);shared.SetTexture("_BackgroundRamps",data.backgroundRamps);
                shared.SetVector("_ToolbarUv",new Vector4(data.toolbarUv.x,data.toolbarUv.y,data.toolbarUv.width,data.toolbarUv.height));
            }
            return shared;
        }
    }
    public void Configure(BistroBuilderWorkshopAArtwork data,int tile)
    {artwork=data;index=tile;raycastTarget=true;SetAllDirty();}
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(artwork==null||artwork.tiles==null||index<0||index>=artwork.tiles.Length)return;
        var rect=rectTransform.rect;var uv=artwork.tiles[index];float state=selected?1:0,baked=index==1?1:0;
        var vertex=UIVertex.simpleVert;vertex.color=color;
        vertex.position=new Vector3(rect.xMin,rect.yMin);vertex.uv0=new Vector4(uv.xMin,uv.yMin,state,baked);vh.AddVert(vertex);
        vertex.position=new Vector3(rect.xMin,rect.yMax);vertex.uv0=new Vector4(uv.xMin,uv.yMax,state,baked);vh.AddVert(vertex);
        vertex.position=new Vector3(rect.xMax,rect.yMax);vertex.uv0=new Vector4(uv.xMax,uv.yMax,state,baked);vh.AddVert(vertex);
        vertex.position=new Vector3(rect.xMax,rect.yMin);vertex.uv0=new Vector4(uv.xMax,uv.yMin,state,baked);vh.AddVert(vertex);
        vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
    }
}
