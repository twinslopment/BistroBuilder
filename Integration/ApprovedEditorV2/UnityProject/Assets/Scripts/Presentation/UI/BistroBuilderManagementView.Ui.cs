using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract partial class BistroBuilderManagementView : MonoBehaviour
{
    protected static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    protected static readonly Color Cream = new Color32(248, 239, 224, 255);
    protected static readonly Color Paper = new Color32(239, 225, 203, 255);
    protected static readonly Color Ink = new Color32(40, 34, 28, 255);
    protected static readonly Color Ivory = new Color32(250, 239, 216, 255);
    protected static readonly Color Brass = new Color32(222, 183, 117, 255);
    protected static readonly Color Edge = new Color32(125, 108, 83, 255);
    protected static readonly Color Stone = new Color32(99, 93, 85, 255);
    protected static readonly Color Coal = new Color32(54, 49, 42, 255);
    protected static readonly Color GoldTop = new Color32(255, 233, 185, 255);
    protected static readonly Color GoldBottom = new Color32(229, 178, 96, 255);
    protected static readonly Color Green = new Color32(85, 119, 41, 255);
    protected static readonly Color GoldInk = new Color32(139, 87, 37, 255);

    public enum ButtonStyle { Dark, Gold, Selected, Rail, Paper, SelectedPaper, Danger }

    protected RectTransform Button(RectTransform parent, string name, string text, float x, float y,
        float w, float h, Action click, ButtonStyle style = ButtonStyle.Dark, bool enabled = true, float textSize = 18)
    {
        Color top = Stone, bottom = Coal, rim = Edge, ink = Ivory;
        float radius = 9;
        switch (style)
        {
            case ButtonStyle.Gold: top = GoldTop; bottom = GoldBottom; rim = GoldTop; ink = Ink; break;
            case ButtonStyle.Selected: top = new Color32(124, 92, 48, 255); bottom = new Color32(88, 62, 32, 255); rim = Brass; break;
            case ButtonStyle.Rail: top = bottom = new Color(0,0,0,0); rim = Color.clear; break;
            case ButtonStyle.SelectedPaper: top = new Color32(244,220,181,255); bottom=Paper; ink=Ink; rim=Brass; radius=6; break;
            case ButtonStyle.Paper: top = Cream; bottom = Paper; ink = Ink; rim = new Color32(192, 163, 120, 255); radius = 6; break;
            case ButtonStyle.Danger: top = new Color32(251, 228, 216, 255); bottom = new Color32(231, 199, 181, 255); ink = new Color32(110, 49, 34, 255); radius = 6; break;
        }
        var rect = Box(parent, name, x, y, w, h, radius, top, bottom, rim);
        if(style==ButtonStyle.SelectedPaper)Box(rect,"Selección",0,2,3,h-4,0,Brass,GoldInk);
        var graphic = rect.GetComponent<BistroBuilderPersonalSurface>();
        graphic.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        rect.gameObject.AddComponent<BistroBuilderOptionsFocusOutline>();
        button.interactable = enabled;
        var colors = button.colors;
        colors.highlightedColor = new Color(1, .95f, .83f);
        colors.selectedColor = new Color(1, .93f, .77f);
        colors.pressedColor = new Color(.83f, .75f, .63f);
        colors.disabledColor = new Color(.65f, .64f, .60f, .65f);
        colors.fadeDuration = BistroBuilderOptionsScreen.ReducedMotion?0:.08f;
        button.colors = colors;
        button.onClick.AddListener(() => click());
        if (text.Length != 0) Label(rect, "Texto", text, 5, 0, w - 10, h, textSize, ink,
            TextAlignmentOptions.Center, style == ButtonStyle.Gold);
        return rect;
    }

    protected RectTransform Box(RectTransform parent, string name, float x, float y, float w, float h,
        float radius, Color top, Color bottom, Color? border = null)
    {
        var rect = Place(parent, name, x, y, w, h);
        var graphic = rect.gameObject.AddComponent<BistroBuilderPersonalSurface>();
        graphic.raycastTarget = false;
        graphic.SetColors(top, bottom, radius * unit, border, Mathf.Max(.8f, unit));
        return rect;
    }

    protected TMP_Text Label(RectTransform parent, string name, string text, float x, float y,
        float w, float h, float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
        bool bold = false, TMP_FontAsset overrideFont = null)
    {
        var label = Place(parent, name, x, y, w, Mathf.Max(h,fontSize*1.35f)).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = overrideFont != null ? overrideFont : font != null ? font : BistroBuilderTypography.Body;
        label.fontSize = fontSize * unit;
        label.color = color;
        label.alignment = alignment;
        label.richText = false;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.text = text;
        return label;
    }

    protected RectTransform Place(RectTransform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x * sx, -y * sy);
        rect.sizeDelta = new Vector2(w * sx, h * sy);
        return rect;
    }

    protected RawImage Art(RectTransform parent, string name, Texture texture, Rect uv, float x, float y, float w, float h)
    {
        var art = Place(parent, name, x, y, w, h).gameObject.AddComponent<RawImage>();
        art.texture = texture;
        art.uvRect = uv;
        art.raycastTarget = false;
        return art;
    }

    protected static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    protected static void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }


    protected void Icon(RectTransform parent, string glyph, float x, float y, float width, Color color)
    {
        var icon = Place(parent, glyph, x, y, width, width).gameObject.AddComponent<BistroBuilderPersonalIcon>();
        icon.Glyph = glyph;
        icon.color = color;
        icon.raycastTarget = false;
    }

    protected RectTransform Dialog(string title, float width, float height)
    {
        DismissModal();
        modalError=null;
        bodyGroup.interactable = bodyGroup.blocksRaycasts = false;
        var shade = new Color(0, 0, 0, .6f);
        modal = Box(surface, "Diálogo de gestión", 0, 0, 1280, 564, 0, shade, shade);
        modal.GetComponent<BistroBuilderPersonalSurface>().raycastTarget = true;
        var card = Box(modal, title, (1280-width)/2, (564-height)/2, width, height, 14, Stone, Coal, Edge);
        // Use the same logical coordinate system as the surrounding screen.
        // A second transform scale can desynchronise camera-canvas raycasts.
        Box(card, "Marfil", 2, 43, width-4, height-45, 12, Cream, Paper, Ivory);
        Label(card, "Cabecera", title, 18, 0, width-70, 43, 23, Ivory);
        Button(card, "Cerrar diálogo", "×", width-43, 8, 30, 28, DismissModal, textSize:22);
        return card;
    }

    public void DismissModal()
    {
        confirmationGeneration++;
        if (modal != null) { modal.gameObject.SetActive(false); Destroy(modal.gameObject); modal = null; }
        if (bodyGroup != null) bodyGroup.interactable = bodyGroup.blocksRaycasts = true;
    }

    protected void Confirm(string title, string message, string action, Action accept)
    {
        var card = Dialog(title, 650, 350);
        var text = Label(card, "Mensaje", message, 24, 58, 602, 190, 21, Ink);
        text.textWrappingMode = TextWrappingModes.Normal;
        modalError=Label(card,"Validación","",24,253,602,40,17,GoldInk);
        Button(card, "Cancelar", "Seguir revisando", 24, 300, 230, 34, DismissModal, ButtonStyle.Paper);
        Button(card, "Confirmar", action, 304, 300, 322, 34, accept, ButtonStyle.Gold);
    }

    protected TMP_InputField Input(RectTransform parent, string name, string value, float x, float y, float width,
        Action<string> changed = null, float height = 34)
    {
        var rect = Box(parent, name, x, y, width, height, 5, Cream, Paper, Brass);
        var background = rect.GetComponent<BistroBuilderPersonalSurface>();
        background.raycastTarget = true;
        var field = rect.gameObject.AddComponent<TMP_InputField>();
        var viewport = Place(rect, "Área", 10, 1, width-20, height-2);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = Label(viewport, "Texto", "", 0, 0, width-20, height-2, 17, Ink);
        field.textViewport = viewport; field.textComponent = text; field.targetGraphic = background;
        field.richText = false; field.characterLimit = 280;
        field.customCaretColor = true; field.caretColor = Ink; field.selectionColor = new Color(.6f,.45f,.2f,.3f);
        var placeholder=Label(viewport,"Indicación de búsqueda",name+"…",0,0,width-20,height-2,16,GoldInk);
        field.placeholder=placeholder;
        field.SetTextWithoutNotify(value);
        if (changed != null) field.onValueChanged.AddListener(s=>changed(s));
        return field;
    }

    protected void Choices(RectTransform parent, string name, IList<string> options, int selected,
        float x, float y, float width, Action<int> change, bool enabled = true)
    {
        Button(parent, name, options[Mathf.Clamp(selected,0,options.Count-1)], x,y,width,38, () =>
        {
            var card = Dialog(name, 430, Mathf.Min(430, 100+options.Count*39));
            var list = Scroll(card, "Opciones", 19,54,392,Mathf.Min(318,options.Count*39),options.Count*39);
            for (int index=0;index<options.Count;index++)
            {
                int choice=index;
                Button(list, "Opción "+index, options[index],0,index*39,392,36,()=>
                { DismissModal(); change(choice); Invalidate(); }, choice==selected?ButtonStyle.Gold:ButtonStyle.Paper);
            }
        }, enabled:enabled, textSize:16);
        Icon(parent,"chevron",x+width-20,y+12,12,Ivory);
    }

    protected TMP_Dropdown Dropdown(RectTransform parent,string name,IList<string> options,int selected,
        float x,float y,float width,Action<int> change,bool enabled=true)
    {
        var rect=Box(parent,name,x,y,width,34,5,Cream,Paper,Brass);
        var background=rect.GetComponent<BistroBuilderPersonalSurface>();
        background.raycastTarget=true;
        var caption=Label(rect,"Selección","",10,0,width-35,34,17,Ink);
        Icon(rect,"chevron",width-24,10,14,GoldInk);
        var dropdown=rect.gameObject.AddComponent<TMP_Dropdown>();
        dropdown.targetGraphic=background;
        dropdown.captionText=caption;
        dropdown.alphaFadeSpeed=BistroBuilderOptionsScreen.ReducedMotion?0:.08f;
        var template=Box(rect,"Plantilla",0,36,width,170,5,Cream,Paper,Brass);
        var viewport=Place(template,"Viewport",2,2,width-4,166);
        var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();
        viewport.gameObject.AddComponent<BistroBuilderCustomScrollLayout>();
        scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.viewport=viewport;
        var content=Place(viewport,"Contenido",0,0,width-4,34);
        scroll.content=content;
        var item=Box(content,"Item",0,0,width-4,34,0,Cream,Paper);
        var itemSurface=item.GetComponent<BistroBuilderPersonalSurface>();itemSurface.raycastTarget=true;
        var toggle=item.gameObject.AddComponent<Toggle>();toggle.targetGraphic=itemSurface;
        var itemText=Label(item,"Etiqueta","",10,0,width-24,34,17,Ink);
        dropdown.template=template;dropdown.itemText=itemText;
        dropdown.AddOptions(new List<string>(options));
        dropdown.SetValueWithoutNotify(selected);dropdown.RefreshShownValue();
        dropdown.interactable=enabled;
        dropdown.onValueChanged.AddListener(index=>change(index));
        template.gameObject.SetActive(false);
        return dropdown;
    }

    protected RectTransform Scroll(RectTransform parent, string name, float x, float y, float width, float height, float contentHeight)
    {
        var viewport = Place(parent,name,x,y,width,height);
        var hit = viewport.gameObject.AddComponent<Image>(); hit.color=Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();
        viewport.gameObject.AddComponent<BistroBuilderCustomScrollLayout>();
        scroll.viewport=viewport; scroll.horizontal=false; scroll.movementType=ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity=32*unit;
        var content=Place(viewport,"Contenido",0,0,width,Mathf.Max(height,contentHeight));
        scroll.content=content;
        var track=Place(viewport,"Desplazamiento",width-6,2,5,height-4);
        var trackImage=track.gameObject.AddComponent<Image>();trackImage.color=new Color(.6f,.49f,.32f,.10f);
        var handle=Place(track,"Control",0,0,5,30);Stretch(handle);var handleImage=handle.gameObject.AddComponent<Image>();
        handleImage.color=new Color(.63f,.52f,.35f,.48f);
        var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=handleImage;
        bar.direction=Scrollbar.Direction.BottomToTop;bar.transition=Selectable.Transition.None;
        scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        BistroBuilderPagedViewport.Install(scroll);
        return content;
    }

    protected void Check(RectTransform parent, string name, string label, bool value, float x, float y, float width, Action click, bool enabled=true)
    {
        var rect=Button(parent,name,"",x,y,width,28,click,ButtonStyle.Paper,enabled);
        Label(rect,"Casilla",value?"✓":"□",3,0,23,28,18,Ink,TextAlignmentOptions.Center);
        Label(rect,"Etiqueta",label,30,0,width-33,28,16,Ink);
    }

    protected void Pill(RectTransform parent,string text,float x,float y,float width,bool positive)
    {
        var rect=Box(parent,"Estado "+text,x,y,width,24,12,
            positive?new Color32(120,155,60,255):Cream,
            positive?Green:new Color32(234,213,174,255),positive?Green:Brass);
        Label(rect,"Etiqueta",positive?"✓ "+text:text,3,0,width-6,24,14,positive?Ivory:GoldInk,TextAlignmentOptions.Center);
    }

    protected static string Money(long cents) => BistroBuilderFinanceUiFormat.Money(cents);
}
