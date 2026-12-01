using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    IEnumerator CheckEditorialFinishStates(RestaurantPlaceableObject table)
    {
        var field=FindObjectsByType<TMP_InputField>(FindObjectsSortMode.None).Where(f=>(f.name=="Width"||f.name=="EditorialPosition0")&&f.gameObject.activeInHierarchy&&f.IsInteractable()).OrderBy(f=>f.name=="Width"?0:1).First();
        var data=field.text;var pose=table.transform.position;var dimensions=table.transform.localScale;
        EventSystem.current.SetSelectedGameObject(null);var pointer=new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(field.gameObject,pointer,ExecuteEvents.pointerEnterHandler);yield return new WaitForEndOfFrame();
        if(!ManagementCheck(field.GetComponent<BistroBuilderEditorialControlFeedback>()?.Hovered==true&&field.GetComponent<BistroBuilderEditorialControlFeedback>().Interactive,"EDITOR FINISH: an editable inspector field has actual pointer feedback"))yield break;
        yield return Capture("editor-acabado-inspector-hover.png");
        ExecuteEvents.Execute(field.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForEndOfFrame();
        if(!ManagementCheck(field.text==data&&table.transform.position==pose&&table.transform.localScale==dimensions,"EDITOR FINISH: visual feedback never edits dimensions or the selected object's pose"))yield break;
        var button=FindButton("EditorialStyle");ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerEnterHandler);yield return new WaitForEndOfFrame();
        if(!ManagementCheck(button.GetComponent<BistroBuilderEditorialControlFeedback>()?.Hovered==true,"EDITOR FINISH: segmented inspector tabs have pointer feedback"))yield break;
        yield return Capture("editor-acabado-pestana-hover.png");ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForEndOfFrame();
        var toolbar=FindButton("EditWalls");ExecuteEvents.Execute(toolbar.gameObject,pointer,ExecuteEvents.pointerEnterHandler);ExecuteEvents.Execute(toolbar.gameObject,pointer,ExecuteEvents.pointerDownHandler);yield return new WaitForEndOfFrame();
        if(!ManagementCheck(toolbar.GetComponent<BistroBuilderEditorialControlFeedback>()?.Pressed==true,"EDITOR FINISH: toolbar depression is a real pointer-down state"))yield break;
        yield return Capture("editor-acabado-herramienta-presionada.png");ExecuteEvents.Execute(toolbar.gameObject,pointer,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(toolbar.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForEndOfFrame();
        if(!ManagementCheck(!toolbar.GetComponent<BistroBuilderEditorialControlFeedback>().Hovered&&!toolbar.GetComponent<BistroBuilderEditorialControlFeedback>().Pressed,"EDITOR FINISH: releasing restores idle without executing the tool"))yield break;
    }
}
