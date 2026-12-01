using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckEditorialReference(int width)
    {
        var view=FindFirstObjectByType<BistroBuilderEditorEditorialView>();if(view==null)yield break;
        var actual=GameObject.Find("EditorEditorialReference");if(!ManagementCheck(actual!=null&&actual.activeInHierarchy,"EDITOR REFERENCE: complete native composition is active · "+width))yield break;
        if(!ManagementCheck(actual.GetComponentsInChildren<RawImage>().All(a=>a.texture!=null),"EDITOR REFERENCE: original decorative artwork and paper material loaded"))yield break;
        var controller=FindFirstObjectByType<RestaurantEditInteractionController>();var worldCamera=Camera.main;var screenTarget=new Vector2(Screen.width*.59f,Screen.height*.48f);var table=FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None).Where(p=>p.ItemDefinition!=null&&p.GetComponent<RestaurantTable>()!=null).OrderBy(p=>Vector2.Distance(worldCamera.WorldToScreenPoint(p.transform.TransformPoint(BistroBuilderResizeGeometry.LocalBounds(p).center)),screenTarget)).FirstOrDefault();
        if(!ManagementCheck(table!=null&&controller.TrySelectPlaceable(table),"EDITOR REFERENCE: real published table selected through the editor authority"))yield break;
        controller.TrySetInspectorPosition(table.ItemDefinition,table,table.transform.position);
        if(!Click(FindButton("EditSelect"),out var error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.4f);
        yield return new WaitForSecondsRealtime(.4f);
        var properties=FindButton("EditorialProperties");var style=FindButton("EditorialStyle");
        if(!ManagementCheck(properties!=null&&style!=null,"EDITOR REFERENCE: live Properties and Style tabs are present"))yield break;
        var furnitureBefore=FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None);
        if(!ManagementCheck(furnitureBefore.Where(p=>p.GetComponent<RestaurantTable>()!=null).All(p=>p.GetComponentsInChildren<MeshFilter>(true).Any(f=>f.sharedMesh!=null&&f.sharedMesh.vertexCount>0)),"EDITOR REFERENCE: every starting table has its real visible published mesh"))yield break;
        var product=BistroBuilderInspectorFinishPhotography.EditorialProduct(table.ItemDefinition);
        if(!ManagementCheck(product!=null&&product!=table.ItemDefinition.InspectorPreview,"EDITOR REFERENCE: isolated photograph uses the actual published meshes · "+table.ItemDefinition.ItemId+" · renderers "+table.ItemDefinition.Prefab.GetComponentsInChildren<MeshRenderer>(true).Length))yield break;
        if(!ManagementCheck(FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None).Length==furnitureBefore.Length,"EDITOR REFERENCE: product photography creates no gameplay furniture"))yield break;
        yield return Capture("editor-referencia-propiedades-"+width+".png");if(finished)yield break;
        if(width==1920){yield return CheckEditorialFinishStates(table);if(finished)yield break;}
        if(width==1280)System.IO.File.WriteAllText(System.IO.Path.Combine(output,"editor-text-diagnostic.tsv"),string.Join("\n",FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t=>VisibleForAudit(t.transform)).Select(t=>t.transform.parent.name+"/"+t.name+"\t"+t.text.Replace('\n',' ')+"\t"+t.font.name+"\t"+t.font.faceInfo.familyName+"\t"+t.fontWeight+"\t"+t.fontSize+"\t"+string.Join(",",t.textInfo.characterInfo.Take(t.textInfo.characterCount).Where(c=>c.isVisible).Select(c=>c.fontAsset!=null?c.fontAsset.name:"NULL").Distinct()))));
        if(!Click(style,out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);yield return Capture("editor-referencia-estilo-"+width+".png");
        if(!Click(properties,out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        bool snap=controller.UsesInspectorGridSnapping;
        if(!Click(FindButton("EditorialOption1"),out error)){Finish(false,error);yield break;}yield return null;
        if(!ManagementCheck(controller.UsesInspectorGridSnapping!=snap,"EDITOR REFERENCE: grid checkbox changes the existing placement controller"))yield break;
        if(!Click(FindButton("EditorialOption1"),out error)){Finish(false,error);yield break;}yield return null;
        var before=table.transform.position;var scale=table.transform.localScale;var linkedBefore=furnitureBefore.ToDictionary(p=>p.transform,p=>p.transform.position);
        bool invalid=controller.TrySetInspectorPosition(table.ItemDefinition,table,new Vector3(100000,before.y,100000));
        if(!ManagementCheck(!invalid&&table.transform.position==before&&table.transform.localScale==scale,"EDITOR REFERENCE: out-of-bounds position rejected by canonical placement with exact rollback"))yield break;
        invalid=controller.TrySetInspectorPosition(table.ItemDefinition,table,new Vector3(float.NaN,before.y,before.z));
        if(!ManagementCheck(!invalid&&table.transform.position==before,"EDITOR REFERENCE: non-finite position rejected without moving the object"))yield break;
        yield return Capture("editor-referencia-validacion-"+width+".png");
        controller.TrySetInspectorPosition(table.ItemDefinition,table,before);
        bool moved=false;
        foreach(var delta in new[]{Vector3.right*.1f,Vector3.left*.1f,Vector3.forward*.1f,Vector3.back*.1f})
        {if(controller.TrySetInspectorPosition(table.ItemDefinition,table,before+delta)){moved=true;break;}if(table.transform.position!=before){Finish(false,"Rejected position did not restore its original pose");yield break;}}
        if(!ManagementCheck(moved,"EDITOR REFERENCE: valid numeric position commits through canonical placement · "+controller.InspectorTransformMessage))yield break;
        var movedPose=table.transform.position;yield return null;
        yield return WaitForEditorialHistory("EditUndo");
        if(width==1920)yield return Capture("editor-cabecera-deshacer.png");
        if(!Click(FindButton("EditUndo"),out error)){Finish(false,error);yield break;}yield return null;
        if(!ManagementCheck(table.transform.position==before,"EDITOR REFERENCE: header Undo restores numeric position exactly"))yield break;
        if(!ManagementCheck(linkedBefore.All(p=>p.Key!=null&&p.Key.position==p.Value),"EDITOR REFERENCE: Undo also restores every linked chair exactly"))yield break;
        yield return WaitForEditorialHistory("EditRedo");
        if(width==1920)yield return Capture("editor-cabecera-rehacer.png");
        if(!Click(FindButton("EditRedo"),out error)){Finish(false,error);yield break;}yield return null;
        if(!ManagementCheck(table.transform.position==movedPose,"EDITOR REFERENCE: header Redo reapplies numeric position exactly"))yield break;
        yield return WaitForEditorialHistory("EditUndo");
        if(!Click(FindButton("EditUndo"),out error)){Finish(false,error);yield break;}yield return null;
        controller.TrySetInspectorPosition(table.ItemDefinition,table,before);
        var gallery=FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None).First(g=>g.OwnsPresentation);
        var card=gallery.GetComponentsInChildren<BistroBuilderGalleryVivaCard>().First(c=>c.Definition!=null);var item=card.Definition;bool wasFavorite=gallery.IsFavorite(item);
        if(!wasFavorite){if(!Click(card.transform.Find("Favorite").GetComponent<Button>(),out error)){Finish(false,error);yield break;}}
        if(!Click(gallery.GetComponentsInChildren<Button>().First(b=>b.name=="Tab_Favoritos"),out error)){Finish(false,error);yield break;}yield return null;
        if(!ManagementCheck(gallery.SelectedTab==1&&gallery.FilteredCount>0&&gallery.IsFavorite(item),"EDITOR REFERENCE: actual heart and Favorites tab share the native catalog query"))yield break;
        yield return Capture("editor-referencia-favoritos-"+width+".png");
        if(!wasFavorite)gallery.ToggleFavorite(item);
        gallery.SetTab(0);yield return null;
        if(!Click(gallery.GetComponentsInChildren<Button>().First(b=>b.name=="EditorialSearch"),out error)){Finish(false,error);yield break;}yield return null;
        var query=gallery.GetComponentsInChildren<TMP_InputField>().First(f=>f.name=="Search");query.text="__qa_sin_resultados__";yield return null;
        if(!ManagementCheck(gallery.FilteredCount==0,"EDITOR REFERENCE: search reaches a real empty state without stale cards"))yield break;
        yield return Capture("editor-referencia-busqueda-vacia-"+width+".png");query.text="";yield return null;
        if(!Click(gallery.GetComponentsInChildren<Button>().First(b=>b.name=="EditorialSearch"),out error)){Finish(false,error);yield break;}yield return null;
        if(!Click(gallery.GetComponentsInChildren<Button>().First(b=>b.name=="Details"),out error)){Finish(false,error);yield break;}yield return null;
        if(!ManagementCheck(controller.HasActivePlacement,"EDITOR REFERENCE: Add starts the real catalog creation flow"))yield break;
        if(!ManagementCheck(controller.CancelActivePlacement()&&!controller.HasActivePlacement,"EDITOR REFERENCE: cancelling Add removes its provisional placement"))yield break;
        controller.TrySelectPlaceable(table);yield return null;
    }
    private IEnumerator WaitForEditorialHistory(string name)
    {
        float deadline=Time.realtimeSinceStartup+2;
        while(Time.realtimeSinceStartup<deadline){var button=FindButton(name);if(button!=null&&button.IsActive()&&button.IsInteractable())yield break;yield return null;}
        var globals=FindObjectsByType<BistroBuilderEditorV2GlobalHistory>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(h=>h.name+"#"+h.GetInstanceID()+" active="+h.isActiveAndEnabled+" undo="+h.UndoCount+" redo="+h.RedoCount);
        var placements=FindObjectsByType<RestaurantPlacementHistoryService>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(h=>h.name+"#"+h.GetInstanceID()+" active="+h.isActiveAndEnabled+" canUndo="+h.CanUndo+" canRedo="+h.CanRedo);
        var buttons=FindObjectsByType<Button>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(b=>b.name==name).Select(b=>b.transform.parent.name+" active="+b.IsActive()+" own="+b.interactable+" effective="+b.IsInteractable()+" groups="+string.Join(",",b.GetComponentsInParent<CanvasGroup>().Select(g=>g.name+":"+g.alpha+":"+g.interactable)));
        System.IO.File.WriteAllText(System.IO.Path.Combine(output,"history-diagnostic.txt"),string.Join("\n",globals)+"\nPLACEMENT\n"+string.Join("\n",placements)+"\nBUTTONS\n"+string.Join("\n",buttons));
    }
    private IEnumerator CheckEditorialArchitecture(int width)
    {
        var workshop=FindFirstObjectByType<RestaurantArchitectureCatalogPanel>();
        foreach(string command in new[]{"EditWalls","EditSurfaces"})
        {
            if(!Click(FindButton(command),out var error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.45f);
            if(!ManagementCheck(workshop!=null&&workshop.IsVisible&&workshop.IsSurfaces==(command=="EditSurfaces"),"EDITOR REFERENCE: "+command+" opens its actual architecture workshop · "+width))yield break;
            if(!ManagementCheck(workshop.PanelRoot.GetComponent<Canvas>().sortingOrder==213,"EDITOR REFERENCE: architecture stays visible above the reference paper"))yield break;
            yield return Capture("editor-referencia-"+command+"-"+width+".png");
        }
        if(!Click(FindButton("EditBuild"),out var why)){Finish(false,why);yield break;}yield return new WaitForSecondsRealtime(.35f);
    }
}
