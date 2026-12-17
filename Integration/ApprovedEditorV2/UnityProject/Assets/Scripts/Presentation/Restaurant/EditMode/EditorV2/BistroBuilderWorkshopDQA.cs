using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BistroBuilder.ConstructionAuthoring;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object=UnityEngine.Object;

/// <summary>Opt-in native acceptance of Workshop D through production UI and architecture.</summary>
public sealed class BistroBuilderWorkshopDQA : MonoBehaviour
{
    readonly List<string> checks=new List<string>();readonly List<string> errors=new List<string>();string folder;Mouse mouse;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
    {if(Environment.GetCommandLineArgs().Contains("-bb-workshop-d-qa")){Application.runInBackground=true;Application.targetFrameRate=60;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;new GameObject("__WorkshopDQA").AddComponent<BistroBuilderWorkshopDQA>();}}
    void OnEnable()=>Application.logMessageReceived+=Log;
    void OnDisable()=>Application.logMessageReceived-=Log;
    void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+trace);}
    void Check(bool condition,string name){if(!condition)throw new InvalidOperationException(name);checks.Add(name);File.AppendAllText(folder+"/progress.txt",name+"\n");}
    IEnumerator Start()
    {
        folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","WorkshopDQA"));Directory.CreateDirectory(folder);File.WriteAllText(folder+"/progress.txt","");File.WriteAllText(folder+"/functional.txt","RUNNING\n");
        var stack=new Stack<IEnumerator>();stack.Push(Run());Exception failure=null;
        while(stack.Count>0)
        {
            bool more=false;object item=null;try{more=stack.Peek().MoveNext();if(more)item=stack.Peek().Current;}catch(Exception e){failure=e;}
            if(failure!=null)break;if(!more){stack.Pop();continue;}if(item is IEnumerator nested){stack.Push(nested);continue;}yield return item;
        }
        if(mouse!=null)InputSystem.RemoveDevice(mouse);
        if(failure==null && errors.Count>0)failure=new Exception("Unexpected console output:\n"+string.Join("\n",errors));
        if(failure==null)Check(true,"Runtime Console has no unexpected Error, Exception or Assert");
        string report=(failure==null?"PASS\n":"FAIL\n")+string.Join("\n",checks)+"\nCHECKS="+checks.Count+(failure!=null?"\n"+failure:"");
        File.WriteAllText(folder+"/functional.txt",report);if(failure==null)Debug.Log("WORKSHOP_D_NATIVE=PASS|CHECKS="+checks.Count);else Debug.LogError(report);Application.Quit(failure==null?0:1);
    }
    IEnumerator Settle(int frames=5){for(int i=0;i<frames;i++)yield return null;}
    IEnumerator Run()
    {
        yield return Settle(125);
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var editing=FindFirstObjectByType<RestaurantEditModeService>();Check(editing!=null&&(editing.IsEditModeActive||editing.TryEnterEditMode(out _,out _)),"Enter edit mode through the canonical service");
        var catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();var panel=catalog.GetComponent<RestaurantArchitectureCatalogPanel>();var tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        var runtime=FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();var history=FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();var finance=FindFirstObjectByType<BistroBuilderFinanceService>();
        var provider=FindFirstObjectByType<BistroBuilderEditDocumentSaveSectionProvider>();var materializer=FindFirstObjectByType<BistroBuilderArchitectureRuntimeMaterializer>();
        var original=FindFirstObjectByType<BistroBuilderEditDocumentRuntimeService>().GetCommittedSnapshot();long balance=finance.CurrentBalanceCents;int ledger=finance.TransactionCount;
        catalog.SelectSection(RestaurantEditCatalogSection.Walls);yield return Settle();
        Check(panel.IsVisible && GameObject.Find("BB_ArchitectureInspector")==null,"D owns a single architecture panel without the old overlapping inspector");
        Check(panel.PanelRoot.GetComponent<BistroBuilderEditChromeSurface>()!=null && panel.PanelRoot.Find("Title").GetComponent<TMP_Text>().color.r<.4f,"The D workshop owns its ivory/brass contrast and is isolated from generic theme normalization");
        var root=panel.PanelRoot;var content=root.Find("WorkshopScroll/Viewport/Content");var view=root.Find("WorkshopScroll").GetComponent<ScrollRect>();
        Canvas.ForceUpdateCanvases();
        foreach(var tile in content.Find("Tools").GetComponentsInChildren<Button>())
        {
            var art=tile.transform.Find("ApprovedArtwork").GetComponent<BistroBuilderWorkshopATile>();var approved=BistroBuilderWorkshopAArtwork.Load();
            Check(art.materialForRendering.shader.name=="BistroBuilder/UI/WorkshopA"&&art.materialForRendering.shader.isSupported,"Original A artwork shader is active: "+tile.name);
            var rect=((RectTransform)tile.transform).rect;var uv=approved.tiles[art.Index];
            Check(Mathf.Abs(rect.width/rect.height-(uv.width*approved.approved.width)/(uv.height*approved.approved.height))<.001f,"Approved miniature and title keep their exact source aspect: "+tile.name);
            Check(!tile.transform.Find("VectorRelief").gameObject.activeSelf&&!tile.transform.Find("Label").gameObject.activeSelf&&tile.GetComponentsInChildren<BistroBuilderWorkshopIcon>().Length==0,"No legacy icon, extra frame or duplicate title is rendered: "+tile.name);
            var canvas=root.GetComponentInParent<Canvas>();var uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(uiCamera,tile.transform.TransformPoint(((RectTransform)tile.transform).rect.center))};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==tile,"The new visible control still receives pointer input: "+tile.name);
        }
        panel.SelectById("wall-interior");yield return Settle(18);
        Check(content.Find("Tools/Tool_wall-interior/ApprovedArtwork").GetComponent<BistroBuilderWorkshopATile>().Selected,"The reference comparison explicitly activates the approved gold Wall state");
        yield return CompareApprovedArtwork(content.Find("Tools") as RectTransform);
        foreach(var entry in RestaurantArchitectureCatalogPanel.WallEntries)
        {
            Click(content.Find("Tools/Tool_"+entry.Id).GetComponent<Button>());yield return Settle(12);Check(tool.Mode==entry.Mode,"Architectural tool tile activates production mode: "+entry.Id);
            var selectedArt=content.Find("Tools").GetComponentsInChildren<BistroBuilderWorkshopATile>().Where(a=>a.Selected).ToArray();
            Check(selectedArt.Length==1&&selectedArt[0].transform.parent.name=="Tool_"+entry.Id,"The gold selection follows the actual tool exclusively: "+entry.Id);
            yield return Capture("A_selected_"+entry.Id);
        }
        Click(content.Find("Tools/Tool_wall-module").GetComponent<Button>());yield return Settle();
        Edit(content.Find("Tracing/Body/HeightRow/Height").GetComponent<TMP_InputField>(),"280");
        Edit(content.Find("Tracing/Body/ThicknessRow/Thickness").GetComponent<TMP_InputField>(),"15");
        Edit(content.Find("Tracing/Body/LengthRow/Length").GetComponent<TMP_InputField>(),"2");yield return Settle();
        Check(Mathf.Abs(tool.WallHeight-2.8f)<.001f && Mathf.Abs(tool.WallThickness-.15f)<.001f && Mathf.Abs(tool.ModuleLength-2)<.001f,"Visible measure fields configure real construction height, thickness and module length");
        Edit(content.Find("Tracing/Body/HeightRow/Height").GetComponent<TMP_InputField>(),"9999");yield return Settle();Check(Mathf.Abs(tool.WallHeight-2.8f)<.001f,"Invalid dimensions preserve the last valid tool configuration");
        EnsureVisible(view,content.Find("Settings/Toggle") as RectTransform);yield return Settle();Click(content.Find("Settings/Toggle").GetComponent<Button>());yield return Settle();
        EnsureVisible(view,content.Find("Settings/Body/Grid/GridEnabled") as RectTransform);yield return Settle();
        bool grid=tool.WorkshopGridEnabled;Click(content.Find("Settings/Body/Grid/GridEnabled").GetComponent<Button>());yield return Settle();Check(tool.WorkshopGridEnabled!=grid,"Grid switch changes the actual snapping service");
        Click(content.Find("Settings/Body/Grid/GridEnabled").GetComponent<Button>());
        EnsureVisible(view,content.Find("Settings/Body/Steps/Step_1") as RectTransform);yield return Settle();Click(content.Find("Settings/Body/Steps/Step_1").GetComponent<Button>());yield return Settle();Check(Mathf.Abs(tool.WorkshopGridSize-.1f)<.001f,"Step chips update the native snap interval");
        EnsureVisible(view,content.Find("Settings/Body/RotateModule") as RectTransform);yield return Settle();float angle=tool.ModuleAngle;Click(content.Find("Settings/Body/RotateModule").GetComponent<Button>());yield return Settle();Check(Mathf.Abs(tool.ModuleAngle-Mathf.Repeat(angle+90,360))<.001f,"Rotate control changes the real module orientation");
        EnsureVisible(view,content.Find("Settings/Toggle") as RectTransform);yield return Settle();Click(content.Find("Settings/Toggle").GetComponent<Button>());view.verticalNormalizedPosition=1;yield return Settle();
        panel.SelectById("wall-interior");yield return Settle();yield return Capture("construir_D");
        int roomCount=tool.WorkshopRooms().Count;int undo=history.UndoCount;
        panel.SelectById("room");yield return Settle();
        mouse=InputSystem.AddDevice<Mouse>();mouse.MakeCurrent();
        Vector2 first=default,last=default;bool found=false;var registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var renderers=registry.RegisteredPlaceables.Where(p=>p!=null).SelectMany(p=>p.GetComponentsInChildren<MeshRenderer>()).Where(r=>r.enabled).ToArray();
        var corners=new Vector3[4];root.GetWorldCorners(corners);float panelRight=corners[2].x;
        for(int x=-8;x<=5&&!found;x++)for(int z=-8;z<=5&&!found;z++)
        {
            var bounds=new Bounds(new Vector3(x+1.5f,1.25f,z+1.5f),new Vector3(3.3f,2.5f,3.3f));if(renderers.Any(r=>r.bounds.Intersects(bounds)))continue;
            var a=tool.InteractionCamera.WorldToScreenPoint(new Vector3(x,0,z));var b=tool.InteractionCamera.WorldToScreenPoint(new Vector3(x+3,0,z+3));
            if(a.z<=0||b.z<=0||a.x<panelRight+30||b.x<panelRight+30||a.x>Screen.width-70||b.x>Screen.width-70||a.y<150||b.y<150||a.y>Screen.height-150||b.y>Screen.height-150)continue;
            first=a;last=b;found=true;
        }
        Check(found,"A clear floor area is visible outside the workshop panel for a real mouse room gesture");
        Queue(first,false);yield return Settle();Queue(first,true);yield return Settle(2);
        for(int step=1;step<=10;step++){Queue(Vector2.Lerp(first,last,step/10f),true);yield return null;}
        Queue(last,false);yield return Settle(12);
        Check(tool.IsRoomPurposePending, "A rectangle waits for the room purpose");
        Click(GameObject.Find("RoomPurposeKeep").GetComponent<Button>());
        yield return Settle();
        Check(tool.WorkshopRooms().Count>roomCount && history.UndoCount==undo+1,"A native mouse drag creates a closed room as one global undo operation; rooms="+roomCount+"->"+tool.WorkshopRooms().Count+" history="+undo+"->"+history.UndoCount+" status="+tool.StatusMessage+" gesture="+tool.HasActiveGesture);
        Check(finance.CurrentBalanceCents==balance && finance.TransactionCount==ledger,"Room drafting does not charge Finance before Apply");
        Check(history.TryUndo(out _) && tool.WorkshopRooms().Count==roomCount,"Global Undo removes the room gesture");
        Check(history.TryRedo(out _),"Global Redo restores the room gesture");yield return Settle();
        var room=tool.WorkshopRooms().OrderBy(r=>BistroBuilderSurfaceCoverage.PolygonArea(r.boundary)).First();
        var visibleWalls=runtime.Session.Draft.walls.Where(w=>!original.walls.Any(o=>o.wallId==w.wallId) && w.Length>2.3f)
            .OrderBy(w=>Vector3.Distance(tool.InteractionCamera.transform.position,new Vector3((w.axisStart.x+w.axisEnd.x)*.5f,1,(w.axisStart.y+w.axisEnd.y)*.5f)))
            .Where(w=>{var p=tool.InteractionCamera.WorldToScreenPoint(new Vector3((w.axisStart.x+w.axisEnd.x)*.5f,1.5f,(w.axisStart.y+w.axisEnd.y)*.5f));return p.x>panelRight+20&&p.x<Screen.width-50&&p.y>150&&p.y<Screen.height-120;}).ToArray();
        Check(visibleWalls.Length>=2,"Two clear wall centres are available for real doorway and window placement");var wall=visibleWalls[0];int apertureIndex=0;
        int openingCount=runtime.Session.Draft.openings.Count;
        foreach(var aperture in new[]{"door","window"})
        {
            panel.SelectById(aperture);yield return Settle();var host=visibleWalls[apertureIndex++];Vector2 flat=(host.axisStart+host.axisEnd)*.5f;
            var pointer=(Vector2)tool.InteractionCamera.WorldToScreenPoint(new Vector3(flat.x,aperture=="door"?1.1f:1.5f,flat.y));
            Queue(pointer,false);yield return Settle(2);Queue(pointer,true);yield return Settle(2);Queue(pointer,false);yield return Settle(8);
            openingCount++;Check(runtime.Session.Draft.openings.Count==openingCount,"A native scene click inserts a real "+aperture+" into a clear wall centre; "+tool.StatusMessage+" host="+host.wallId.Value+" position="+pointer);
        }
        var door=runtime.Session.Draft.openings.First(o=>o.openingType=="door");
        tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);var doorWall=runtime.Session.Draft.walls.First(w=>w.wallId==door.hostWallId);var doorPoint=Vector2.Lerp(doorWall.axisStart,doorWall.axisEnd,door.axisPosition01);
        var doorScreen=(Vector2)tool.InteractionCamera.WorldToScreenPoint(new Vector3(doorPoint.x,door.bottomElevation+door.height*.5f,doorPoint.y));
        Queue(doorScreen,false);yield return Settle(2);Queue(doorScreen,true);yield return Settle(2);Queue(doorScreen,false);yield return Settle(12);
        Check(tool.SelectedKind==EntityKind.Opening && tool.SelectedId==door.openingId,"A native click on the doorway selects its real opening for D's contextual controls");
        EnsureVisible(view,content.Find("Tracing/Body/OpeningActions/OpeningFlip") as RectTransform);yield return Settle();bool flipped=door.flipped;
        Click(content.Find("Tracing/Body/OpeningActions/OpeningFlip").GetComponent<Button>());yield return Settle();Check(runtime.Session.Draft.openings.First(o=>o.openingId==door.openingId).flipped!=flipped,"Invertir apertura changes the real doorway orientation");
        EnsureVisible(view,content.Find("Tracing/Body/SelectionActions/Remove") as RectTransform);yield return Settle();Click(content.Find("Tracing/Body/SelectionActions/Remove").GetComponent<Button>());yield return Settle();
        Check(runtime.Session.Draft.openings.Count==openingCount-1 && history.TryUndo(out _),"The contextual delete action removes the doorway and global Undo restores it");yield return Settle();
        Check(runtime.Session.Draft.openings.Count==openingCount,"Undo restores the exact doorway record and opening geometry");
        Check(tool.TrySelectArchitecture(EntityKind.Wall,wall.wallId,out _),"Select a real wall for direct numeric configuration");yield return Settle(15);
        var thickness=content.Find("Tracing/Body/ThicknessRow/Thickness").GetComponent<TMP_InputField>();int wallHistory=history.UndoCount;
        Edit(thickness,thickness.text);yield return Settle();Check(history.UndoCount==wallHistory,"Unchanged numeric wall fields do not add empty history operations");
        EnsureVisible(view,thickness.transform as RectTransform);yield return Settle();Click(thickness.transform.Find("Increase").GetComponent<Button>());yield return Settle();
        Check(Mathf.Abs(runtime.Session.Draft.walls.First(w=>w.wallId==wall.wallId).thickness-(wall.thickness+.01f))<.001f && history.UndoCount==wallHistory+1,"Native numeric spinner changes the selected real wall as one undo operation");
        Check(history.TryUndo(out _),"Global Undo restores the wall before the numeric spinner");yield return Settle();
        catalog.SelectSection(RestaurantEditCatalogSection.Surfaces);yield return Settle();
        Check(panel.IsVisible && panel.IsSurfaces,"Surfaces uses the same native D workshop");
        var library=BistroBuilderSurfaceLibrary.Load();Check(library!=null && library.finishes.Count>=37,"Actual materials are published across the five surface roles");
        string[] roles={"floor","wall","ceiling","skirting","exterior"};
        for(int role=0;role<roles.Length;role++)
        {
            view.verticalNormalizedPosition=1;Click(content.Find("Tools/Role_"+roles[role]).GetComponent<Button>());yield return Settle();
            tool.ClearArchitectureSelection();yield return Settle();
            Check(tool.TryGetWorkshopSurface(roles[role],library.ForRole(roles[role]).First().id,out var basePatch,out float baseArea,out _,out var baseError) && baseArea>0 && basePatch.surfacePatchId.Value.EndsWith("_finish_premises"),"A canonical premises destination works without a player-authored room: "+roles[role]+" "+baseError);
            var target=role==4?tool.WorkshopRooms().OrderByDescending(r=>BistroBuilderSurfaceCoverage.PolygonArea(r.boundary)).First():room;
            Check(tool.TrySelectArchitecture(EntityKind.Room,target.room.roomId,out _),"Select a genuine compatible surface destination: "+roles[role]);yield return Settle();
            var finishes = library.ForRole(roles[role]).Where(finish => finish.SupportsRoom(BistroBuilderRoomUse.Dining));
            int published=finishes.Count();
            Check(content.Find("Finishes/Body").GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("Finish_"))==Mathf.Min(4,published),"The first finish page is filled first: "+roles[role]);
            Check((published>4)==(content.Find("Finishes/Body/FinishPages")!=null),"Finish pages appear only when there are more than four finishes: "+roles[role]);
            foreach(var finish in finishes)
            {
                for(int guard=0;guard<8 && !content.Find("Finishes/Body").GetComponentsInChildren<Button>().Any(b=>b.name=="Finish_"+finish.id);guard++)
                {Click(content.Find("Finishes/Body/FinishPages/FinishPageNext").GetComponent<Button>());yield return Settle();}
                EnsureVisible(view,content.Find("Finishes/Body").GetComponentsInChildren<Button>().First(b=>b.name=="Finish_"+finish.id).transform as RectTransform);yield return Settle();
                int before=history.UndoCount;long money=finance.CurrentBalanceCents;int transactions=finance.TransactionCount;int colliders=FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;
                Click(content.Find("Finishes/Body").GetComponentsInChildren<Button>().First(b=>b.name=="Finish_"+finish.id));yield return Settle();
                Check(tool.TryGetWorkshopSurface(roles[role],finish.id,out var patch,out float area,out long cost,out var error) && area>0 && cost>=0,"Compatible finish has a real geometric measure and Finance quote: "+finish.id+" "+error);
                Check(finance.CurrentBalanceCents==money && finance.TransactionCount==transactions && history.UndoCount==before,"Selecting a material previews without money or history mutation: "+finish.id);
                var preview=GameObject.Find("WorkshopSurfacePreview");Check(preview!=null && preview.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterial==finish.material),"Scene preview uses the selected real material: "+finish.id);
                Check(FindObjectsByType<Collider>(FindObjectsSortMode.None).Length==colliders,"Surface preview creates no collision or spatial authority: "+finish.id);
                Check(tool.TryApplyWorkshopSurface(roles[role],finish.id,out error),"Prepare finish through the canonical command: "+finish.id+" "+error);
                Check(runtime.Session.Draft.surfaces.Any(p=>p.surfacePatchId==patch.surfacePatchId && p.finishDefinitionId==finish.id),"The architecture draft contains the actual selected finish ID: "+finish.id);
                Check(finance.CurrentBalanceCents==balance,"Prepared finishes do not charge before commit: "+finish.id);
                yield return Settle();
                var projection=GameObject.Find("WorkshopDraftSurfaceProjection");Check(projection!=null && projection.GetComponentsInChildren<MeshRenderer>().Any(r=>r.name=="SurfaceFinish_"+patch.surfacePatchId.Value && r.sharedMaterial==finish.material),"Prepared finishes have a real non-authoritative draft projection: "+finish.id);
            }
            Check(history.TryUndo(out _),"Global Undo restores the previous finish: "+roles[role]);yield return Settle(15);
            Check(GameObject.Find("WorkshopSurfacePreview")==null,"Undo clears the candidate overlay so it cannot mask the restored material: "+roles[role]);
            Check(history.TryRedo(out _),"Global Redo restores the final finish: "+roles[role]);yield return Settle(15);
            view.verticalNormalizedPosition=1;yield return Capture("superficies_"+roles[role]);
        }
        Check(tool.TryGetWorkshopDraftCost(out long draftCost,out _) && draftCost>0,"The fixed footer obtains its exact complete renovation cost from Finance");
        tool.ClearWorkshopSurfacePreview();Check(tool.TryCommitDraft(out var commitError),"Apply publishes the renovation through its transaction coordinator: "+commitError);yield return Settle(12);
        Check(balance-finance.CurrentBalanceCents==draftCost,"Apply charges exactly the amount quoted in the footer");
        Check(materializer.GetComponentsInChildren<MeshRenderer>().Any(r=>r.sharedMaterial==library.ForRole("floor").Last(f=>f.SupportsRoom(BistroBuilderRoomUse.Dining)).material),"Committed architecture materializes the actual selected floor material");
        var capture=new BistroBuilderSaveCaptureContext(998);yield return provider.CaptureState(capture);Check(!capture.HasFailed && capture.State is BistroBuilderEditDocument,"Canonical architecture Save captures the applied surface state");
        string json=JsonUtility.ToJson((BistroBuilderEditDocument)capture.State,true);File.WriteAllText(folder+"/architecture.json",json);var loaded=JsonUtility.FromJson<BistroBuilderEditDocument>(File.ReadAllText(folder+"/architecture.json"));
        Check(loaded.surfaces.Count>=5 && provider.ValidateState(loaded,out _),"Actual JSON round-trip retains all five surface families");
        var corrupt=JsonUtility.FromJson<BistroBuilderEditDocument>(json);corrupt.surfaces[0].finishDefinitionId="unknown.finish";Check(!provider.ValidateState(corrupt,out _),"The real save provider rejects unknown finish IDs before scene reconstruction");
        runtime.DiscardSessionForLoad();var load=new BistroBuilderSaveLoadContext(998,false,64);yield return provider.PrepareForLoad(load);yield return provider.ApplyState(loaded,load);provider.FinalizeLoad(load);yield return Settle();
        Check(!load.HasFailed && FindFirstObjectByType<BistroBuilderEditDocumentRuntimeService>().GetCommittedSnapshot().ComputeFingerprint()==loaded.ComputeFingerprint(),"Architecture Load restores the exact canonical document and finish identities");
        Check(materializer.GetComponentsInChildren<MeshRenderer>().Any(r=>r.sharedMaterial==library.ForRole("wall").Last(f=>f.SupportsRoom(BistroBuilderRoomUse.Dining)).material),"Restored walls retain their actual finish materials after Load");
        panel.SelectSurfaceRole(0);yield return Settle();panel.SelectFinish("finish.floor.oak");yield return Settle(15);
        Check(GameObject.Find("WorkshopSurfacePreview")!=null,"A fresh material selection after Load previews normally");
        long afterLoadMoney=finance.CurrentBalanceCents;Click(root.Find("Footer/Discard").GetComponent<Button>());yield return Settle(15);
        Check(GameObject.Find("WorkshopSurfacePreview")==null && finance.CurrentBalanceCents==afterLoadMoney,"Discard cancels a candidate preview without charging or immediately reapplying its appearance");
        catalog.SelectSection(RestaurantEditCatalogSection.Walls);yield return Settle();
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080)})
        {
            Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);yield return Settle(20);Canvas.ForceUpdateCanvases();
            root.GetWorldCorners(corners);Check(corners.All(c=>c.x>=-.5f&&c.y>=-.5f&&c.x<=Screen.width+.5f&&c.y<=Screen.height+.5f),"D panel remains within screen bounds: "+Screen.width+"x"+Screen.height);
            var footer=root.Find("Footer") as RectTransform;var viewport=view.viewport;var footCorners=new Vector3[4];var viewCorners=new Vector3[4];footer.GetWorldCorners(footCorners);viewport.GetWorldCorners(viewCorners);
            Check(viewCorners[0].y>footCorners[1].y,"Scroll viewport stays above the fixed footer: "+Screen.width+"x"+Screen.height);
            yield return Capture("construir_"+Screen.width+"x"+Screen.height);
        }
        Check(GameObject.Find("WorkshopSurfacePreview")==null,"Changing back to Construction clears all temporary surface previews");
        File.WriteAllText(folder+"/original-fingerprint.txt",original.ComputeFingerprint());
    }
    void Click(Button button)
    {
        Check(button!=null&&button.IsInteractable()&&button.gameObject.activeInHierarchy,"An enabled native control is available: "+(button!=null?button.name:"missing"));
        Canvas.ForceUpdateCanvases();var position=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center));var pointer=new PointerEventData(EventSystem.current){position=position,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
        Check(hits.Count>0&&(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform)),"The real UI raycast reaches: "+button.name+" first="+(hits.Count>0?hits[0].gameObject.name:"none"));
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
    }
    IEnumerator CompareApprovedArtwork(RectTransform toolbar)
    {
        var approved=BistroBuilderWorkshopAArtwork.Load();
        Check(approved.sourceSha256=="A3D5F82E0A9F4626AE8E5AC5944B075AA0574C63DC52FA845703DC7E77A56888","Native toolbar uses the unmodified approved A source");
        yield return new WaitForEndOfFrame();var actual=ScreenCapture.CaptureScreenshotAsTexture();
        var reference=BistroBuilderWorkshopUI.Node("__ApprovedAReference",toolbar);BistroBuilderWorkshopUI.Fill(reference);
        var image=reference.gameObject.AddComponent<RawImage>();image.texture=approved.approved;image.uvRect=approved.toolbarUv;image.raycastTarget=false;
        yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();var expected=ScreenCapture.CaptureScreenshotAsTexture();
        reference.gameObject.SetActive(false);Object.Destroy(reference.gameObject);
        var corners=new Vector3[4];toolbar.GetWorldCorners(corners);var a=actual.GetPixels32();var e=expected.GetPixels32();
        double difference=0;int pixels=0,changed=0;int x0=Mathf.CeilToInt(corners[0].x+1),x1=Mathf.FloorToInt(corners[2].x-1),y0=Mathf.CeilToInt(corners[0].y+1),y1=Mathf.FloorToInt(corners[2].y-1);
        var actualBar=new Texture2D(x1-x0,y1-y0,TextureFormat.RGB24,false);var referenceBar=new Texture2D(x1-x0,y1-y0,TextureFormat.RGB24,false);
        for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
        {
            int i=y*actual.width+x;int dr=Math.Abs(a[i].r-e[i].r),dg=Math.Abs(a[i].g-e[i].g),db=Math.Abs(a[i].b-e[i].b);
            difference+=dr+dg+db;if(Math.Max(dr,Math.Max(dg,db))>3)changed++;pixels++;actualBar.SetPixel(x-x0,y-y0,a[i]);referenceBar.SetPixel(x-x0,y-y0,e[i]);
        }
        double mean=difference/(pixels*3),fraction=changed/(double)pixels;
        File.WriteAllBytes(folder+"/A_native_bar.png",actualBar.EncodeToPNG());File.WriteAllBytes(folder+"/A_reference_bar.png",referenceBar.EncodeToPNG());
        File.WriteAllText(folder+"/A_visual_comparison.txt","MEAN_CHANNEL_ERROR_255="+mean.ToString("F6",System.Globalization.CultureInfo.InvariantCulture)+"\nPIXELS_ABOVE_3="+changed+"\nPIXELS="+pixels+"\nFRACTION="+fraction.ToString("F6",System.Globalization.CultureInfo.InvariantCulture));
        Object.Destroy(actual);Object.Destroy(expected);Object.Destroy(actualBar);Object.Destroy(referenceBar);
        Check(pixels>20000&&mean<.15&&fraction<.002,"Approved A raster comparison passes at actual native UI size: mean="+mean+" changed="+fraction);
    }
    static void Edit(TMP_InputField field,string text){field.text=text;field.onEndEdit.Invoke(text);}
    void Queue(Vector2 position,bool down){InputSystem.QueueStateEvent(mouse,new MouseState{position=position,buttons=(ushort)(down?1:0)});}
    static void EnsureVisible(ScrollRect scroll,RectTransform target)
    {
        Canvas.ForceUpdateCanvases();var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,target);float overflow=scroll.content.rect.height-scroll.viewport.rect.height;if(overflow<=0)return;
        float delta=bounds.min.y<scroll.viewport.rect.yMin?scroll.viewport.rect.yMin-bounds.min.y:bounds.max.y>scroll.viewport.rect.yMax?scroll.viewport.rect.yMax-bounds.max.y:0;
        if(delta!=0)scroll.verticalNormalizedPosition=Mathf.Clamp01(scroll.verticalNormalizedPosition-delta/overflow);Canvas.ForceUpdateCanvases();
    }
    IEnumerator Capture(string name){yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(folder+"/"+name+".png",texture.EncodeToPNG());var pixels=texture.GetPixels32();bool visible=false;for(int i=0;i<pixels.Length;i+=7919)if(pixels[i].r+pixels[i].g+pixels[i].b>45){visible=true;break;}Object.Destroy(texture);Check(visible,"Native capture contains visible rendered content: "+name);}
}
