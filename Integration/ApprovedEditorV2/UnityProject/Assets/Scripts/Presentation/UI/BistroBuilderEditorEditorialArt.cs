using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Native controls and decorative material from the 1672×941 reference.</summary>
public static class BistroBuilderEditorEditorialArt
{
    public static readonly Color Ink=new Color32(38,32,24,255),Muted=new Color32(111,94,73,255),Paper=new Color32(242,232,215,255),Dark=new Color32(43,35,25,255),Gold=new Color32(222,184,132,255);
    private static TMP_FontAsset body,strong;
    public static TMP_FontAsset Body=>body!=null?body:(body=Resources.Load<TMP_FontAsset>("BistroBuilder/UI/Typography/Inter-Regular-SDF"));
    public static TMP_FontAsset Strong=>strong!=null?strong:(strong=Resources.Load<TMP_FontAsset>("BistroBuilder/UI/Typography/Inter-SemiBold-SDF"));
    public static RectTransform Node(Transform p,string name,float x,float y,float w,float h)
    {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);Place(r,x,y,w,h);return r;}
    public static void Place(RectTransform r,float x,float y,float w,float h)
    {if(r==null)return;r.anchorMin=r.anchorMax=r.pivot=Vector2.up;r.anchoredPosition=new(x,-y);r.sizeDelta=new(w,h);}
    public static TMP_Text Text(Transform p,string name,string value,float x,float y,float w,float h,float fs,bool title=false)
    {var t=Node(p,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=title?BistroBuilderEditorV2ReferenceLayout.HeadingRegular:Body;t.text=value;t.fontSize=fs;t.color=Ink;t.alignment=TextAlignmentOptions.MidlineLeft;t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=TextOverflowModes.Overflow;t.raycastTarget=false;return t;}
    public static RawImage Artwork(Transform p,string asset,float x,float y,float w,float h,bool hit=false)
    {var a=Node(p,asset,x,y,w,h).gameObject.AddComponent<RawImage>();a.texture=Resources.Load<Texture2D>("BistroBuilder/UI/EditorEditorial/"+asset);a.raycastTarget=hit;if(asset.StartsWith("PaperFold"))a.color=new Color(1,1,1,.72f);return a;}
    public static RectTransform PaperPanel(Transform p,string name,float x,float y,float w,float h)
    {var r=Node(p,name,x,y,w,h);var basePaper=r.gameObject.AddComponent<Image>();basePaper.color=new Color32(241,231,215,255);basePaper.raycastTarget=true;
     var grain=Node(r,"PaperMaterial",0,0,w,h);grain.anchorMin=Vector2.zero;grain.anchorMax=Vector2.one;grain.offsetMin=grain.offsetMax=Vector2.zero;var a=grain.gameObject.AddComponent<RawImage>();a.texture=Resources.Load<Texture2D>("BistroBuilder/UI/EditorEditorial/PaperGrain");a.uvRect=new Rect(0,0,w/512f,h/512f);a.color=new Color(1,1,1,.66f);a.raycastTarget=false;return r;}
    public static BistroBuilderPersonalSurface Skin(RectTransform r,bool selected=false,bool dark=false,float radius=7,bool outlined=false)
    {var image=r.GetComponent<Image>();if(image!=null)image.enabled=false;var s=r.GetComponent<BistroBuilderPersonalSurface>();
     if(s==null&&r.GetComponent<Graphic>()!=null)
     {var child=r.Find("EditorialSurface") as RectTransform;if(child==null){child=Node(r,"EditorialSurface",0,0,r.rect.width,r.rect.height);child.anchorMin=Vector2.zero;child.anchorMax=Vector2.one;child.offsetMin=child.offsetMax=Vector2.zero;child.SetAsFirstSibling();s=child.gameObject.AddComponent<BistroBuilderPersonalSurface>();}else s=child.GetComponent<BistroBuilderPersonalSurface>();}
     if(s==null)s=r.gameObject.AddComponent<BistroBuilderPersonalSurface>();
     Color top=selected?(dark?new Color32(52,42,30,255):new Color32(237,211,176,255)):new Color32(249,241,229,255),bottom=selected?(dark?new Color32(39,31,22,255):new Color32(216,178,127,255)):new Color32(239,226,207,255);
     s.SetColors(top,bottom,radius,outlined?new Color32(206,187,159,255):(Color?)null,.7f);s.raycastTarget=true;s.canvasRenderer.cullTransparentMesh=false;
     var relief=s.GetComponent<BistroBuilderEditorialRelief>()??s.gameObject.AddComponent<BistroBuilderEditorialRelief>();relief.Configure(radius,outlined||selected);
     var selectable=r.GetComponent<Selectable>();if(selectable!=null){selectable.targetGraphic=s;selectable.transition=Selectable.Transition.None;s.canvasRenderer.SetColor(Color.white);}return s;}
    public static Button Button(Transform p,string name,string caption,float x,float y,float w,float h,Action action,bool selected=false,bool dark=false)
    {var r=Node(p,name,x,y,w,h);var s=Skin(r,selected,dark);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=s;b.onClick.AddListener(()=>action?.Invoke());var t=Text(r,"Caption",caption,7,0,w-14,h,14);t.alignment=TextAlignmentOptions.Center;t.color=selected&&dark?Paper:Ink;return b;}
    public static BistroBuilderEditChromeIcon Icon(Transform p,BistroBuilderEditChromeSymbol symbol,float x,float y,float size,Color? color=null)
    {var icon=Node(p,"Icon",x,y,size,size).gameObject.AddComponent<BistroBuilderEditChromeIcon>();icon.Configure(symbol,color??Ink);icon.raycastTarget=false;return icon;}
    public static void Quiet(Button button,Graphic icon=null)
    {var skin=Skin((RectTransform)button.transform,false,false,5);skin.SetColors(Color.clear,Color.clear,5,null,0);var feedback=button.GetComponent<BistroBuilderEditorialControlFeedback>()??button.gameObject.AddComponent<BistroBuilderEditorialControlFeedback>();if(icon!=null)feedback.Configure(icon.rectTransform);}
    public static void Line(Transform p,float x,float y,float w,float h=1)
    {var a=Node(p,"Rule",x,y,w,h).gameObject.AddComponent<Image>();a.color=new Color32(174,148,112,90);a.raycastTarget=false;}
    public static void DockShade(Transform parent,string name,float x,float y,float w,float h,bool vertical=false,bool reverse=false)
    {var shade=Node(parent,name,x,y,w,h).gameObject.AddComponent<BistroBuilderEditorialDockShade>();shade.Vertical=vertical;shade.Reverse=reverse;shade.raycastTarget=false;}
}

public sealed class BistroBuilderEditorialDockShade:MaskableGraphic
{
    public bool Vertical,Reverse;
    protected override void OnPopulateMesh(VertexHelper mesh)
    {mesh.Clear();var r=rectTransform.rect;var ink=new Color(.18f,.12f,.07f,.14f);var clear=new Color(.18f,.12f,.07f,0);Color Shade(bool far)=>far!=Reverse?clear:ink;
     mesh.AddVert(new Vector3(r.xMin,r.yMin),Shade(!Vertical),Vector2.zero);mesh.AddVert(new Vector3(r.xMin,r.yMax),Shade(false),Vector2.zero);mesh.AddVert(new Vector3(r.xMax,r.yMax),Shade(Vertical),Vector2.zero);mesh.AddVert(new Vector3(r.xMax,r.yMin),Shade(true),Vector2.zero);mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);}
}

// Covers the baked artwork using an unlettered part of the same rail texture.
public sealed class BistroBuilderEditorialBrandBackdrop : RawImage
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        var sample = uvRect;
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            float u = FeatherPosition(x);
            float v = FeatherPosition(y);
            bool inside = x > 0 && x < 3 && y > 0 && y < 3;
            var position = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, u), Mathf.Lerp(rect.yMin, rect.yMax, v));
            var uv = new Vector2(Mathf.Lerp(sample.xMin, sample.xMax, u), Mathf.Lerp(sample.yMin, sample.yMax, v));
            mesh.AddVert(position, new Color32(255, 255, 255, (byte)(inside ? 255 : 0)), uv);
        }
        for (int row = 0; row < 3; row++)
        for (int col = 0; col < 3; col++)
        {
            int lowerLeft = row * 4 + col;
            mesh.AddTriangle(lowerLeft, lowerLeft + 4, lowerLeft + 5);
            mesh.AddTriangle(lowerLeft + 5, lowerLeft + 1, lowerLeft);
        }
    }

    private static float FeatherPosition(int index) => index switch
    {
        1 => .085f,
        2 => .915f,
        _ => index / 3f
    };
}
