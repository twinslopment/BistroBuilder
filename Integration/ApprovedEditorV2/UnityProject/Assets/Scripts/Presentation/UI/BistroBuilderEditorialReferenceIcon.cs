using UnityEngine;
using UnityEngine.UI;

/// <summary>The creator's supplied silhouettes, with pixel-adaptive SDF antialiasing.</summary>
public sealed class BistroBuilderEditorialReferenceIcon:MaskableGraphic
{
    private Texture2D texture;private static Material referenceMaterial;
    private Shadow cast,rim;private BistroBuilderEditorialControlFeedback feedback;
    public override Texture mainTexture=>texture!=null?texture:Texture2D.whiteTexture;
    public void Configure(int category)=>Configure("Category"+category);
    public void Configure(string asset)
    {
        texture=Resources.Load<Texture2D>("BistroBuilder/UI/EditorEditorial/Glyphs/"+asset);
        if(referenceMaterial==null){var shader=Resources.Load<Shader>("BistroBuilder/UI/EditorEditorial/EditorialGlyph");if(shader!=null)referenceMaterial=new Material(shader){name="Editorial reference silhouettes",hideFlags=HideFlags.HideAndDontSave};}
        material=referenceMaterial;raycastTarget=false;
        cast=GetComponent<Shadow>()??gameObject.AddComponent<Shadow>();cast.useGraphicAlpha=true;
        var shadows=GetComponents<Shadow>();rim=shadows.Length>1?shadows[1]:gameObject.AddComponent<Shadow>();rim.useGraphicAlpha=true;
        SetAllDirty();
    }
    void LateUpdate()
    {if(cast==null||rim==null)return;if(feedback==null)feedback=GetComponentInParent<BistroBuilderEditorialControlFeedback>();bool hover=feedback!=null&&feedback.Interactive&&feedback.Hovered;bool press=feedback!=null&&feedback.Pressed;cast.effectColor=new Color(.29f,.20f,.11f,press ? .08f : hover ? .24f : .16f);cast.effectDistance=press?new Vector2(.2f,-.35f):hover?new Vector2(.65f,-1.3f):new Vector2(.45f,-.8f);rim.effectColor=new Color(1,.96f,.87f,hover ? .62f : .42f);rim.effectDistance=new Vector2(-.3f,.45f);}
    protected override void OnPopulateMesh(VertexHelper mesh)
    {mesh.Clear();var r=rectTransform.rect;mesh.AddVert(new Vector3(r.xMin,r.yMin),color,new Vector2(0,0));mesh.AddVert(new Vector3(r.xMin,r.yMax),color,new Vector2(0,1));mesh.AddVert(new Vector3(r.xMax,r.yMax),color,new Vector2(1,1));mesh.AddVert(new Vector3(r.xMax,r.yMin),color,new Vector2(1,0));mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);}
}
