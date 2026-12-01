using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckEditorCorrections()
    {
        yield return CheckContextualConstructionGrid();if(finished)yield break;
        report.phase="Editor corrections: surfaces, viewport, actual asset placement and hover";
        var view=FindFirstObjectByType<BistroBuilderEditorEditorialView>();var interaction=FindFirstObjectByType<RestaurantEditInteractionController>();var camera=Camera.main;
        foreach(var size in new[]{new Vector2Int(1600,840),new Vector2Int(1600,1000),new Vector2Int(1280,720),new Vector2Int(1920,1080)})
        {
            Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            var root=(RectTransform)GameObject.Find("EditorEditorialReference").transform;var canvas=root.GetComponentInParent<Canvas>().rootCanvas;var uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var edge=RectTransformUtility.WorldToScreenPoint(uiCamera,root.TransformPoint(new Vector3(634,-67)));var rect=view.ViewportPixels;
            if(!ManagementCheck(view.HasFullFrameClear&&Mathf.Abs(rect.xMin-edge.x)<1.5f&&Mathf.Abs(rect.yMax-edge.y)<1.5f,"EDITOR FIX: viewport matches actual UI coordinates and full framebuffer clears · "+size))yield break;
            if(BistroBuilderEditorV2ItemDetailsView.TryGetEditorialScreenLeft(out float right)&&!ManagementCheck(Mathf.Abs(rect.xMax-right)<1.5f,"EDITOR FIX: inspector and camera share their exact edge · "+size))yield break;
            // Move the camera between captures. A previous frame must not remain
            // outside its viewport when its dimensions or selection change.
            var before=camera.transform.position;camera.transform.position+=Vector3.right*.15f;yield return new WaitForEndOfFrame();camera.transform.position=before;
            yield return Capture("editor-corregido-ventana-"+size.x+"x"+size.y+".png");if(finished)yield break;
        }
        var button=FindButton("EditWalls");var feedback=button.GetComponent<BistroBuilderEditorialControlFeedback>();var icon=button.GetComponentsInChildren<Graphic>().First(g=>g.name=="ReferenceCommandIcon");var iconRect=icon.rectTransform;
        var pointer=new PointerEventData(EventSystem.current);EventSystem.current.SetSelectedGameObject(null);ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForEndOfFrame();var initial=iconRect.anchoredPosition;
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerEnterHandler);yield return new WaitForEndOfFrame();
        if(!ManagementCheck(feedback.Hovered&&iconRect.anchoredPosition.y>initial.y&&iconRect.localScale.x>1,"EDITOR FIX: actual pointer enter lifts the toolbar icon · hover="+feedback.Hovered+" enabled="+button.IsInteractable()+" from="+initial+" to="+iconRect.anchoredPosition))yield break;
        yield return Capture("editor-corregido-hover.png");ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerDownHandler);yield return new WaitForEndOfFrame();
        if(!ManagementCheck(iconRect.anchoredPosition.y<initial.y,"EDITOR FIX: pointer press depresses the toolbar icon"))yield break;
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForEndOfFrame();
        if(!ManagementCheck(!feedback.Hovered&&iconRect.anchoredPosition==initial&&iconRect.localScale==Vector3.one,"EDITOR FIX: pointer exit restores the exact idle geometry"))yield break;
        var category=FindButton("Category_Mesas");if(category!=null){ExecuteEvents.Execute(category.gameObject,pointer,ExecuteEvents.pointerEnterHandler);yield return new WaitForEndOfFrame();if(!ManagementCheck(category.GetComponent<BistroBuilderEditorialControlFeedback>().Hovered,"EDITOR FIX: catalog category has real hover feedback"))yield break;yield return Capture("editor-corregido-hover-categoria.png");ExecuteEvents.Execute(category.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForEndOfFrame();}
        if(!Click(FindButton("EditBuild"),out var error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.3f);
        var catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();var definitions=catalog.GalleryResults.ToArray();
        foreach(var item in definitions)
        {
            var before=FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None);var ids=before.Select(p=>p.GetInstanceID()).ToHashSet();
            if(!ManagementCheck(interaction.TryBeginPlaceableCreation(item),"EDITOR FIX: real provisional creation starts · "+item.ItemId))yield break;
            interaction.TryPreviewActivePlacementAtWorldPose(new Vector3(2,0,3),Quaternion.identity,out _,out _);yield return new WaitForEndOfFrame();
            var created=FindFirstObjectByType<RestaurantPlaceableCreationService>().ActiveProvisionalPlaceable;
            var renderers=created!=null?created.GetComponentsInChildren<Renderer>().Where(r=>r is MeshRenderer||r is SkinnedMeshRenderer).ToArray():System.Array.Empty<Renderer>();
            File.WriteAllText(Path.Combine(output,"editor-placement-diagnostic.txt"),(created!=null?created.name+" active="+created.gameObject.activeInHierarchy+" pose="+created.transform.position:"NO ACTIVE PROVISIONAL")+"\n"+string.Join("\n",created!=null?created.GetComponentsInChildren<Renderer>(true).Select(r=>r.name+" active="+r.gameObject.activeInHierarchy+" enabled="+r.enabled+" bounds="+r.bounds+" mesh="+r.GetComponent<MeshFilter>()?.sharedMesh?.name):System.Array.Empty<string>()));
            var proxy=FindFirstObjectByType<BistroBuilderFurniturePreviewProxyRenderer>();
            if(!ManagementCheck(created!=null&&proxy!=null&&proxy.HasRenderablePreviewFor(created)&&proxy.SubmittedDrawsLastFrame>0,"EDITOR FIX: actual placement proxy submits this asset's real mesh and material · "+item.ItemId))yield break;
            var photo=BistroBuilderInspectorFinishPhotography.EditorialProduct(item);if(!ManagementCheck(photo!=null&&photo.texture.width>=768&&photo.texture.mipmapCount>1&&photo.texture.filterMode==FilterMode.Trilinear,"EDITOR FIX: supersampled product with mipmaps · "+item.ItemId))yield break;
            if(item.Category==RestaurantPlaceableItemCategory.Lighting){interaction.TryPreviewActivePlacementAtWorldPose(new Vector3(2,0,3),Quaternion.identity,out _,out _);yield return new WaitForEndOfFrame();yield return Capture("editor-corregido-lampara-"+item.ItemId+".png");}
            yield return Capture("editor-corregido-colocar-"+item.ItemId+".png");
            if(!ManagementCheck(interaction.CancelActivePlacement(),"EDITOR FIX: provisional object cancels cleanly · "+item.ItemId))yield break;yield return new WaitForEndOfFrame();
            if(!ManagementCheck(FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None).Length==before.Length,"EDITOR FIX: cancellation leaves no duplicate assets · "+item.ItemId))yield break;
        }
        var gallery=FindFirstObjectByType<BistroBuilderGalleryViva>();
        var lightCategory=gallery.GetComponentsInChildren<Button>().First(b=>b.name.StartsWith("Category_")&&b.GetComponentInChildren<TMP_Text>().text=="Iluminación");
        if(!Click(lightCategory,out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        for(int index=0;index<gallery.FilteredCount;index++)
        {
            var hero=gallery.transform.GetComponentsInChildren<TMP_Text>().Where(t=>t.transform.parent.name=="Featured"&&new[]{"Name","Description","Price"}.Contains(t.name)).ToArray();
            foreach(var label in hero){label.ForceMeshUpdate();var box=label.rectTransform.rect;bool fits=label.textInfo.characterInfo.Take(label.textInfo.characterCount).Where(c=>c.isVisible).All(c=>c.bottomLeft.x>=box.xMin-1.5f&&c.topRight.x<=box.xMax+1.5f&&c.bottomLeft.y>=box.yMin-1.5f&&c.topRight.y<=box.yMax+1.5f);if(!ManagementCheck(fits,"EDITOR FIX: long product text stays inside its own field · "+label.name+" · "+gallery.Featured.ItemId))yield break;}
            var backdrop=gallery.GetComponentsInChildren<RawImage>().First(r=>r.name=="BistroBackdrop");if(!ManagementCheck(backdrop.texture!=gallery.Featured.InspectorPreview.texture,"EDITOR FIX: product backdrop contains no duplicate product"))yield break;
            yield return Capture("editor-corregido-tarjeta-luz-"+index+".png");
            if(!Click(gallery.GetComponentsInChildren<Button>().First(b=>b.name=="FeaturedNext"),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.15f);
        }
        var chairs=gallery.GetComponentsInChildren<Button>().First(b=>b.name.StartsWith("Category_")&&b.GetComponentInChildren<TMP_Text>().text=="Sillas");
        if(!Click(chairs,out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);yield return Capture("editor-corregido-miniaturas-1920.png");
        if(!Click(gallery.GetComponentsInChildren<Button>().First(b=>b.name=="Category_Todos"),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        if(!Click(FindButton("EditSurfaces"),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.3f);
        var tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();var library=BistroBuilderSurfaceLibrary.Load();
        if(!ManagementCheck(library.ForRole("floor").Count()==4&&library.ForRole("wall").Count()==4,"EDITOR FIX: all four floor and four wall finishes are included in the test"))yield break;
        int surfaceIteration=0;foreach(string role in new[]{"floor","wall","floor","wall"})foreach(var finish in library.ForRole(role))
        {
            if(!Click(FindButton("Role_"+role),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
            if(!Click(FindButton("Finish_"+finish.id),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.25f);
            if(!ManagementCheck(tool.TryGetWorkshopSurface(role,finish.id,out var patch,out _,out _,out error),"EDITOR FIX: actual UI selects a compatible surface · "+finish.id+" · "+error))yield break;
            var previews=FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="WorkshopSurfacePreview").ToArray();
            if(!ManagementCheck(previews.Length==1,"EDITOR FIX: exactly one live surface preview after replacement · "+finish.id))yield break;
            var active=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.name.StartsWith("SurfaceFinish_")).ToArray();
            if(!ManagementCheck(active.GroupBy(r=>r.name).All(g=>g.Count()==1),"EDITOR FIX: one visible renderer per surface identity · "+finish.id))yield break;
            if(!ManagementCheck(previews[0].GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterial==finish.material),"EDITOR FIX: preview uses only the latest material · "+finish.id))yield break;
            if(role=="wall")
            {
                var center=new Vector3(patch.fallbackBoundary.Average(p=>p.x),0,patch.fallbackBoundary.Average(p=>p.y));
                foreach(var filter in previews[0].GetComponentsInChildren<MeshFilter>()){var mesh=filter.sharedMesh;var vertices=mesh.vertices;var triangles=mesh.triangles;bool inward=triangles.Length>0;for(int triangle=0;triangle<triangles.Length;triangle+=3){var a=vertices[triangles[triangle]];var b=vertices[triangles[triangle+1]];var c=vertices[triangles[triangle+2]];var direction=center-(a+b+c)/3;direction.y=0;if(Vector3.Dot(Vector3.Cross(b-a,c-a),direction)<=0)inward=false;}if(!ManagementCheck(inward,"EDITOR FIX: interior finish triangles face into the restaurant"))yield break;}
            }
            yield return Capture("editor-corregido-superficie-"+(surfaceIteration++)+"-"+role+"-"+finish.id+".png");
            File.WriteAllText(Path.Combine(output,"editor-world-renderers.txt"),string.Join("\n",FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled).Select(r=>r.name+" | "+r.bounds+" | "+r.sharedMaterial?.name)));
            if(surfaceIteration%2==1){var prepare=FindButton("PrepareFinish");if(prepare==null){var toggle=FindFirstObjectByType<RestaurantArchitectureCatalogPanel>().PanelRoot.GetComponentsInChildren<Button>(true).First(b=>b.name=="Toggle"&&b.transform.parent.name=="Destination");if(!Click(toggle,out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);prepare=FindButton("PrepareFinish");}if(!Click(prepare,out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);if(!ManagementCheck(FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.name.StartsWith("SurfaceFinish_")).GroupBy(r=>r.name).All(g=>g.Count()==1),"EDITOR FIX: prepared draft and committed surfaces never draw the same identity twice"))yield break;}
        }
        tool.ClearWorkshopSurfacePreview();tool.TryCancelDraft(out _);yield return null;
        if(!ManagementCheck(!FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name=="WorkshopSurfacePreview"),"EDITOR FIX: clearing surfaces leaves no preview layer"))yield break;
        if(!Click(FindButton("EditBuild"),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.3f);
        yield return CheckEditorShadowQuality();if(finished)yield break;
        yield return CheckEditorialStyleGallery();if(finished)yield break;
    }
    private IEnumerator CheckContextualConstructionGrid()
    {
        if(!ManagementCheck(FindFirstObjectByType<BistroBuilderWaiterPreviewDebugOpener>()==null,"EDITOR GRID: visual review contains no unrelated waiter debug fixture"))yield break;
        var grid=FindFirstObjectByType<BistroBuilderEditGridOverlay>();
        if(!Click(FindButton("EditBuild"),out var error)){Finish(false,error);yield break;}yield return new WaitForEndOfFrame();
        if(!ManagementCheck(grid!=null&&grid.enabled&&!grid.IsGridVisible&&grid.HasAnalyticGuide,"EDITOR GRID: furniture catalog has no floor grid; analytic shader is supported"))yield break;
        yield return Capture("editor-cuadricula-oculta-colocar.png");
        if(!Click(FindButton("EditWalls"),out error)){Finish(false,error);yield break;}yield return new WaitForEndOfFrame();
        foreach(string name in new[]{"wall-interior","room","wall-module","door","window","divider"})
        {
            if(!Click(FindButton("Tool_"+name),out error)){Finish(false,error);yield break;}yield return new WaitForEndOfFrame();
            if(!ManagementCheck(grid.IsGridVisible,"EDITOR GRID: guide appears only for an active construction tool · "+name))yield break;
        }
        if(UnityEngine.InputSystem.Mouse.current!=null){UnityEngine.InputSystem.InputSystem.QueueDeltaStateEvent(UnityEngine.InputSystem.Mouse.current.position,Camera.main.pixelRect.center);yield return null;yield return new WaitForEndOfFrame();}
        yield return Capture("editor-cuadricula-construccion-1920.png");
        if(!Click(FindButton("EditGrid"),out error)){Finish(false,error);yield break;}yield return new WaitForEndOfFrame();
        if(!ManagementCheck(!grid.enabled&&!grid.IsGridVisible,"EDITOR GRID: player can hide construction guides"))yield break;
        if(!Click(FindButton("EditGrid"),out error)){Finish(false,error);yield break;}yield return new WaitForEndOfFrame();
        if(!ManagementCheck(grid.enabled&&grid.IsGridVisible,"EDITOR GRID: player can restore construction guides"))yield break;
        if(!Click(FindButton("EditSelect"),out error)){Finish(false,error);yield break;}yield return new WaitForEndOfFrame();
        if(!ManagementCheck(!grid.IsGridVisible,"EDITOR GRID: selecting hides the guide even while construction catalog remains open"))yield break;
        if(!Click(FindButton("EditSurfaces"),out error)){Finish(false,error);yield break;}yield return new WaitForEndOfFrame();
        if(!ManagementCheck(!grid.IsGridVisible,"EDITOR GRID: finish changes have no construction grid"))yield break;
        if(!Click(FindButton("EditBuild"),out error)){Finish(false,error);yield break;}yield return new WaitForEndOfFrame();
        if(!ManagementCheck(!grid.IsGridVisible,"EDITOR GRID: returning to furniture keeps the floor clear"))yield break;
    }
    private IEnumerator CheckEditorShadowQuality()
    {
        var quality=FindFirstObjectByType<BistroBuilderEditDisplayQuality>();var main=Camera.main;
        if(!ManagementCheck(quality!=null&&quality.ShadowResolution>=4096&&quality.SoftShadowsActive,"EDITOR FIX: high resolution atlas and soft directional shadows are active"))yield break;
        var chair=FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None).First(p=>p.ItemDefinition?.Category==RestaurantPlaceableItemCategory.Seating);
        var cameraRoot=new GameObject("QA shadow inspection");var camera=cameraRoot.AddComponent<Camera>();camera.CopyFrom(main);camera.enabled=false;camera.rect=new Rect(0,0,1,1);camera.aspect=main.pixelRect.width/main.pixelRect.height;cameraRoot.transform.SetPositionAndRotation(main.transform.position,main.transform.rotation);cameraRoot.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing=false;
        int width=1024,height=Mathf.RoundToInt(width/camera.aspect);var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){antiAliasing=4};target.Create();camera.targetTexture=target;
        var chairPoint=camera.WorldToViewportPoint(chair.transform.position);File.WriteAllText(Path.Combine(output,"shadow-inspection.json"),JsonUtility.ToJson(new ShadowInspection{atlas=quality.ShadowResolution,x=chairPoint.x,y=chairPoint.y,width=width,height=height},true));
        for(int pass=0;pass<2;pass++)
        {
            quality.enabled=pass==1;yield return new WaitForSecondsRealtime(.3f);
            var previous=RenderTexture.active;camera.Render();RenderTexture.active=target;var texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();string name=pass==0?"editor-sombras-antes.png":"editor-sombras-despues.png";File.WriteAllBytes(Path.Combine(output,name),texture.EncodeToPNG());Destroy(texture);RenderTexture.active=previous;report.frames.Add(name);
        }
        camera.targetTexture=null;target.Release();Destroy(target);Destroy(cameraRoot);
        if(!ManagementCheck(quality.enabled&&quality.ShadowResolution>=4096&&quality.SoftShadowsActive,"EDITOR FIX: disabling restores baseline settings and re-enabling reapplies editor shadows"))yield break;
    }
    [System.Serializable]private sealed class ShadowInspection{public int atlas,width,height;public float x,y;}
}
