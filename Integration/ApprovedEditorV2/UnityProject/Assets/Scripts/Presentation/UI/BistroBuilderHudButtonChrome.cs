using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Visible service-menu affordance with separate mouse, keyboard and open states.</summary>
public sealed class BistroBuilderHudButtonChrome:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler,ICancelHandler
{
    Image image;Outline border;bool hover,focus,open;Action cancel;
    public bool IsHovered=>hover;
    public void Initialize(Action onCancel)
    {
        cancel=onCancel;image=GetComponent<Image>();GetComponent<Button>().transition=Selectable.Transition.None;
        border=GetComponent<Outline>()??gameObject.AddComponent<Outline>();border.effectDistance=new Vector2(1,-1);border.useGraphicAlpha=false;Refresh();
    }
    public void SetOpen(bool value){open=value;Refresh();}
    void Refresh()
    {
        if (image == null) return;
        bool highlighted = open || hover || focus;
        // Outline duplicates the fill geometry, so a translucent fill would show brass behind the label.
        image.color = highlighted ? new Color32(60, 54, 40, 255) : new Color32(35, 35, 30, 255);
        border.effectDistance = focus ? new Vector2(2, -2) : new Vector2(1, -1);
        border.effectColor = focus
            ? new Color32(213, 185, 127, 255)
            : new Color32(178, 148, 93, highlighted ? (byte)205 : (byte)78);
    }
    public void OnPointerEnter(PointerEventData e){hover=true;Refresh();}
    public void OnPointerExit(PointerEventData e){hover=false;Refresh();}
    public void OnSelect(BaseEventData e){focus=true;Refresh();}
    public void OnDeselect(BaseEventData e){focus=false;Refresh();}
    public void OnCancel(BaseEventData e){cancel?.Invoke();}
}
