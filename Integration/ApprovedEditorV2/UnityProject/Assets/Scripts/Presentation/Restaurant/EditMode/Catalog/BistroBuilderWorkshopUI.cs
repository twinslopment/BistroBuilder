using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Native ivory/brass layout primitives, shared by the two workshop modes.</summary>
public static class BistroBuilderWorkshopUI
{
    public static readonly Color Ink=new Color32(58,37,21,255),Muted=new Color32(99,83,65,255),Line=new Color32(202,175,132,255);
    public static RectTransform Node(string name,Transform parent)
    {var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
    public static void At(RectTransform r,float x,float y,float w,float h)
    {r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
    public static void Fill(RectTransform r,float left=0,float bottom=0,float right=0,float top=0)
    {r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(left,bottom);r.offsetMax=new Vector2(-right,-top);}
    public static void Height(RectTransform r,float value)
    {var layout=r.GetComponent<LayoutElement>()??r.gameObject.AddComponent<LayoutElement>();layout.minHeight=layout.preferredHeight=value;layout.flexibleHeight=0;}
    public static Image Surface(RectTransform r,bool active=false)
    {
        var image=r.gameObject.AddComponent<Image>();image.color=Color.clear;
        var relief=Node("VectorRelief",r);Fill(relief);var art=relief.gameObject.AddComponent<BistroBuilderWorkshopControlGraphic>();art.Selected=active;
        return image;
    }
    public static TMP_Text Text(string name,Transform parent,string value,float size,bool heading=false)
    {var r=Node(name,parent);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.text=value;t.font=heading?BistroBuilderEditorV2ReferenceLayout.Heading:BistroBuilderEditorV2ReferenceLayout.Body;t.fontSize=size;t.color=Ink;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;}
    public static Button Button(string name,Transform parent,string label,Action action,bool active=false)
    {
        var r=Node(name,parent);Surface(r,active);var art=r.Find("VectorRelief").GetComponent<BistroBuilderWorkshopControlGraphic>();
        var button=r.gameObject.AddComponent<Button>();button.targetGraphic=art;
        button.navigation=new Navigation{mode=Navigation.Mode.None};button.onClick.AddListener(()=>action?.Invoke());
        var t=Text("Label",r,label,13);Fill(t.rectTransform,5,3,5,3);t.alignment=TextAlignmentOptions.Center;
        var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color32(255,246,217,255);colors.pressedColor=new Color32(224,197,150,255);colors.disabledColor=new Color32(202,195,178,255);colors.fadeDuration=.1f;button.colors=colors;return button;
    }
    public static TMP_InputField Field(string name,Transform parent,string unit,Action<string> changed)
    {
        var r=Node(name,parent);Surface(r);var field=r.gameObject.AddComponent<TMP_InputField>();field.targetGraphic=r.Find("VectorRelief").GetComponent<Graphic>();field.contentType=TMP_InputField.ContentType.DecimalNumber;
        var viewport=Node("Viewport",r);Fill(viewport,8,2,61,2);viewport.gameObject.AddComponent<RectMask2D>();
        var t=Text("Value",viewport,"",14);Fill(t.rectTransform);t.alignment=TextAlignmentOptions.MidlineLeft;field.textViewport=viewport;field.textComponent=(TextMeshProUGUI)t;
        var u=Text("Unit",r,unit,11);At(u.rectTransform,94,0,28,30);u.alignment=TextAlignmentOptions.Center;u.color=Muted;
        for(int i=0;i<2;i++)
        {
            bool increase=i==0;var node=Node(increase?"Increase":"Decrease",r);At(node,127,i*15,22,15);
            var image=node.gameObject.AddComponent<Image>();image.color=Color.white;
            var button=node.gameObject.AddComponent<Button>();button.targetGraphic=image;button.navigation=new Navigation{mode=Navigation.Mode.None};
            var colors=button.colors;colors.normalColor=Color.clear;colors.highlightedColor=new Color(1,.76f,.26f,.25f);colors.pressedColor=new Color(1,.65f,.1f,.4f);colors.selectedColor=Color.clear;button.colors=colors;
            var icon=Node("Chevron",node);Fill(icon,5,2,5,2);icon.localRotation=Quaternion.Euler(0,0,increase?180:0);var glyph=icon.gameObject.AddComponent<BistroBuilderEditChromeIcon>();glyph.Configure(BistroBuilderEditChromeSymbol.Down,Ink);glyph.raycastTarget=false;
            button.onClick.AddListener(()=>
            {
                if(!float.TryParse(field.text.Replace(',','.'),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float value))return;
                value=(float)Math.Round(value+(increase?1:-1)*(unit=="m"?.1f:1f),2);field.SetTextWithoutNotify(value.ToString("0.##",System.Globalization.CultureInfo.CurrentCulture));field.onEndEdit.Invoke(field.text);
            });
        }
        field.onEndEdit.AddListener(value=>changed?.Invoke(value));field.navigation=new Navigation{mode=Navigation.Mode.Automatic};return field;
    }
    public static RectTransform Column(string name,Transform parent,float spacing=8)
    {
        var r=Node(name,parent);var layout=r.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=spacing;layout.childControlHeight=layout.childControlWidth=true;layout.childForceExpandHeight=false;layout.childForceExpandWidth=true;
        r.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;return r;
    }
    public static void State(Button button,bool active)
    {
        var approved=button.transform.Find("ApprovedArtwork")?.GetComponent<BistroBuilderWorkshopATile>();if(approved!=null){approved.Selected=active;return;}
        var art=button.transform.Find("VectorRelief")?.GetComponent<BistroBuilderWorkshopControlGraphic>();if(art!=null)art.Selected=active;
    }
}
