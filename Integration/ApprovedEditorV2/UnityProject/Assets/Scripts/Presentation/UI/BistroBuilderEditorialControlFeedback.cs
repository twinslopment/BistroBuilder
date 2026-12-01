using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Pointer and keyboard focus feedback over the existing command.</summary>
[DefaultExecutionOrder(31000)]
public sealed class BistroBuilderEditorialControlFeedback:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler,ISelectHandler,IDeselectHandler
{
    public bool Hovered=>pointer||focused;
    public bool Pressed=>pressed&&Interactive;
    public bool Interactive{get{if(control==null)control=GetComponent<Selectable>();return control!=null&&control.IsInteractable();}}
    private bool pointer,focused,pressed;private RectTransform icon;private Vector2 origin;private Selectable control;
    public void Configure(RectTransform target){if(icon==target&&control!=null)return;icon=target;if(icon!=null)origin=icon.anchoredPosition;control=GetComponent<Selectable>();}
    public void OnPointerEnter(PointerEventData e){pointer=true;}public void OnPointerExit(PointerEventData e){pointer=false;focused=false;pressed=false;}
    public void OnPointerDown(PointerEventData e){pressed=true;}public void OnPointerUp(PointerEventData e){pressed=false;}
    public void OnSelect(BaseEventData e){focused=true;}public void OnDeselect(BaseEventData e){focused=false;pressed=false;}
    private void LateUpdate(){if(icon==null)return;bool active=Interactive;icon.anchoredPosition=origin+Vector2.up*(active&&Hovered?(pressed?-.6f:1.2f):0);icon.localScale=Vector3.one*(active&&Hovered&&!pressed?1.018f:1);}
    private void OnDisable(){pointer=focused=pressed=false;if(icon!=null){icon.anchoredPosition=origin;icon.localScale=Vector3.one;}}
}
