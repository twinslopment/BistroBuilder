using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared analytic material: pixel-sized brass edges and dithered ivory/gold.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BistroBuilderWorkshopControlGraphic : MaskableGraphic
{
    static Material shared;
    bool selected;
    public bool Selected {get=>selected;set{if(selected==value)return;selected=value;SetVerticesDirty();}}
    public override Material defaultMaterial
    {
        get
        {
            if(BistroBuilderEditorEditorialView.Enabled)return base.defaultMaterial;
            if(shared==null)
            {
                var shader=Resources.Load<Shader>("BistroBuilder/UI/WorkshopControl");
                if(shader==null)return base.defaultMaterial;
                shared=new Material(shader){name="Workshop analytic brass",hideFlags=HideFlags.HideAndDontSave};
            }
            return shared;
        }
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var r=rectTransform.rect;if(r.width<2||r.height<2)return;
        if(BistroBuilderEditorEditorialView.Enabled)
        {var ink=selected?BistroBuilderEditorEditorialArt.Dark:BistroBuilderEditorEditorialArt.Paper;BistroBuilderUiSharpGeometry.Rounded(vh,r,7,ink,ink,color,BistroBuilderUiSharpGeometry.PixelsPerUnit(this));return;}
        float pad=1.25f/Mathf.Max(.25f,canvas!=null?canvas.scaleFactor:1);
        Add(r.xMin-pad,r.yMin-pad);Add(r.xMin-pad,r.yMax+pad);Add(r.xMax+pad,r.yMax+pad);Add(r.xMax+pad,r.yMin-pad);
        vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);
        void Add(float x,float y)
        {
            var vertex=UIVertex.simpleVert;vertex.position=new Vector3(x,y);vertex.color=color;
            vertex.uv0=new Vector4((x-r.xMin)/r.width,(y-r.yMin)/r.height,r.width*(selected?-1:1),r.height);
            vh.AddVert(vertex);
        }
    }
}
