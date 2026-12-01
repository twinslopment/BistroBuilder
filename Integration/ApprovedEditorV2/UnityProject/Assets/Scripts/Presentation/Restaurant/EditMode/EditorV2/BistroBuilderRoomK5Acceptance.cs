using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using BistroBuilder.CameraSystem;

public static class BistroBuilderRoomK5Acceptance
{
    public static IEnumerator Run(Action<bool,string> check,Func<string,IEnumerator> capture,string folder)
    {
        var registry=UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var bars=UnityEngine.Object.FindFirstObjectByType<BistroBuilderBarServiceRegistry>();
        var interaction=UnityEngine.Object.FindFirstObjectByType<RestaurantEditInteractionController>();
        var validation=UnityEngine.Object.FindFirstObjectByType<RestaurantPlacementValidationService>();
        var projection=UnityEngine.Object.FindFirstObjectByType<BistroBuilderArchitectureRuntimeMaterializer>();
        var document=UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditDocumentRuntimeService>();
        var finance=UnityEngine.Object.FindFirstObjectByType<BistroBuilderFinanceService>();
        var history=UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();
        var envelope=UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditorV2SelectionEnvelope>();
        check(!UnityEngine.Object.FindObjectsByType<BistroBuilder367HInstalledFixture>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(f=>f.IsRetired),"Retired gray bar fixture no longer exists in the scene");
        check(!UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(t=>t.name=="Kitchen_Test" || t.name=="ProvisionalCounter" || t.name=="ProvisionalStool"),"Gray kitchen block, counter and cylinder stools are permanently absent");
        var barObjects=registry.RegisteredPlaceables.Where(p=>p!=null && p.GetComponent<BistroBuilderBarPlaceableBinding>()!=null).ToArray();
        check(barObjects.Length==1,"Exactly one real published-geometry bar replaces the gray prototype");
        var bar=barObjects[0];var binding=bar.GetComponent<BistroBuilderBarPlaceableBinding>();
        check(binding.IsRuntimeRegistered && binding.Spots.Count==4 && bars.RegisteredSpotCount==4,"The four authored bar places are registered through native service authority");
        var stools=registry.RegisteredPlaceables.Where(p=>p!=null && p.GetComponent<BistroBuilderBarSeatBinding>()!=null).ToArray();
        var diagnostics=new List<string>();
        foreach(var seat in UnityEngine.Object.FindObjectsByType<BistroBuilderBarSeatBinding>(FindObjectsSortMode.None))
        {
            var result=validation.ValidatePlacement(seat.GetComponent<RestaurantAreaMember>(),seat.transform.position,seat.transform.rotation);
            bool configured=seat.ValidateConfiguration(out var configurationError);
            bool resolved=seat.TryResolveSpotAtPose(seat.transform.position,seat.transform.rotation,out var spot,out var poseError);
            diagnostics.Add(seat.name+"|REGISTERED="+registry.ContainsPlaceable(seat.GetComponent<RestaurantPlaceableObject>())+"|CONFIG="+configured+":"+configurationError+"|RESOLVE="+resolved+":"+poseError+"|PLACEMENT="+result.Status+":"+result.TechnicalMessage+"|CONFLICT="+result.ConflictingFootprint);
        }
        File.WriteAllLines(folder+"/bar-seat-diagnostics.txt",diagnostics);
        check(stools.Length==4,"Four real catalog stools replace the four cylinders");
        check(binding.Spots.Select(s=>s.BarSpotId).Distinct().Count()==4,"All four bar places have unique canonical identities");
        foreach(var stool in stools)
        {
            var seat=stool.GetComponent<BistroBuilderBarSeatBinding>();
            check(seat.ValidateRuntimeAssociation(out var error),"Real stool native association: "+stool.InstanceId+" "+error);
            var result=validation.ValidatePlacement(stool.GetComponent<RestaurantAreaMember>(),stool.transform.position,stool.transform.rotation);
            check(result.IsValid,"Real stool passes placement/BBSIS: "+stool.InstanceId+" "+result.TechnicalMessage);
        }
        var barResult=validation.ValidatePlacement(bar.GetComponent<RestaurantAreaMember>(),bar.transform.position,bar.transform.rotation);
        check(barResult.IsValid,"Real curved bar and access pass BBSIS: "+barResult.TechnicalMessage);
        var collision=validation.ValidatePlacement(stools[0].GetComponent<RestaurantAreaMember>(),bar.transform.TransformPoint(new Vector3(-.22f,0,-1.26f)),stools[0].transform.rotation);
        check(!collision.IsValid,"The curved bar's real solid body still rejects a stool inside it");
        check(projection.PremisesWallCount==4 && projection.PremisesOpeningCount==5,"The original premises have four real walls, four windows and an entrance");
        check(!document.GetCommittedSnapshot().walls.Any(w=>BistroBuilderPremisesBoundaryRuntimeProvider.IsBoundaryWall(w.wallId)),"Immutable premises are projected from their existing boundary without duplicating the player document");
        var shell=projection.GetComponent<BistroBuilderPremisesShellSettings>();
        var walls=new List<BistroBuilderWallRecord>();var openings=new List<BistroBuilderOpeningRecord>();shell.TryWrite(walls,openings);
        check(walls.All(w=>Mathf.Abs(w.Length-20)<.001f),"Walls retain the original 20 by 20 metre premises footprint");
        var colliders=projection.GetComponentsInChildren<MeshCollider>();
        foreach(var opening in openings)
        {
            var wall=walls.First(w=>w.wallId==opening.hostWallId);var collider=colliders.First(c=>c.name=="Wall_"+wall.wallId.Value);
            Vector2 direction=(wall.axisEnd-wall.axisStart).normalized;Vector3 axis=new Vector3(direction.x,0,direction.y);
            Vector3 center=new Vector3(wall.axisStart.x,wall.baseElevation+opening.bottomElevation+opening.height*.5f,wall.axisStart.y)+axis*(wall.Length*opening.axisPosition01);
            Vector3 normal=Vector3.Cross(axis,Vector3.up);
            check(!collider.Raycast(new Ray(center-normal,normal),out _,2),"Wall geometry has a genuine aperture: "+opening.openingId.Value);
            Vector3 solid=center+axis*(opening.width*.5f+.2f);
            check(collider.Raycast(new Ray(solid-normal,normal),out _,2),"Solid wall beside the opening retains collision: "+opening.openingId.Value);
        }
        var catalog=UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableCatalogService>();
        check(catalog.AvailableItems.Count(i=>i.Prefab.GetComponent<BistroBuilderBarPlaceableBinding>()!=null)==1,"Catalog shows one bar entry, with no original/variant duplicate");
        check(UnityEngine.Object.FindFirstObjectByType<BistroBuilderSaveDefinitionCatalog>().TryGetDefinition("bb_barcounter_a790cc592bd44915a934db197178564d",out var legacyBar) && legacyBar.Prefab.GetComponent<BistroBuilderBarPlaceableBinding>().Spots.Count==1,
            "Older saves can still resolve the unchanged original single-place bar definition");
        var camera=UnityEngine.Object.FindFirstObjectByType<BistroBuilderCameraInspectionService>();
        var gallery=UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableCatalogPanel>().GetComponent<BistroBuilderGalleryViva>();gallery.SetCollapsed(true);
        interaction.ClearSelection();camera.TryInspect(GameObject.Find("Floor_Test"),false,true);
        for(int f=0;f<30;f++)yield return null;
        yield return capture("00_local_barra_paredes_ventanas");
        var selected=registry.RegisteredPlaceables.First(p=>p!=null && p.GetComponent<RestaurantSeat>()!=null);
        var all=registry.RegisteredPlaceables.Where(p=>p!=null).ToArray();var positions=all.Select(p=>p.transform.position).ToArray();var rotations=all.Select(p=>p.transform.rotation).ToArray();var scales=all.Select(p=>p.transform.localScale).ToArray();
        long balance=finance.CurrentBalanceCents;int ledger=finance.TransactionCount, undo=history.UndoCount;
        check(interaction.TrySelectPlaceable(selected),"A real chair can be selected for the K5 visual");camera.TryInspect(selected.gameObject,false,true);
        for(int f=0;f<30;f++)yield return null;
        check(envelope!=null && envelope.IsAvailable && envelope.IsRendered(selected.transform),"The native K5 shader actually renders the selected chair silhouette");
        check(GameObject.Find("ChairOutlines")==null,"No chair bounding-box overlay is created");
        Vector2 shift=envelope.CurrentMicroShift;float largest=0,travel=0;
        for(int f=0;f<35;f++){yield return null;var next=envelope.CurrentMicroShift;largest=Mathf.Max(largest,Mathf.Abs(next.x),Mathf.Abs(next.y));travel=Mathf.Max(travel,Vector2.Distance(next,shift));}
        check(largest<=1 && travel>.05f,"Micro-oscillation is alive and remains below one pixel per axis");
        check(all.Select((p,i)=>(p.transform.position-positions[i]).sqrMagnitude<1e-10f && Quaternion.Angle(p.transform.rotation,rotations[i])<.001f && (p.transform.localScale-scales[i]).sqrMagnitude<1e-10f).All(v=>v),"K5 movement changes no real furniture pose or dimensions");
        check(finance.CurrentBalanceCents==balance && finance.TransactionCount==ledger && history.UndoCount==undo,"K5 oscillation creates no cost or history");
        yield return capture("01_k5_seleccion_oscilante");
        interaction.ClearSelection();yield return null;yield return null;
        check(envelope.RenderedTargetCount==0,"Deselection removes the envelope without persistent ghosts");
        string barId=bar.InstanceId;var stoolIds=stools.Select(s=>s.InstanceId).ToArray();
        var provider=UnityEngine.Object.FindFirstObjectByType<RestaurantStructureSaveSectionProvider>();var snapshot=new BistroBuilderSaveCaptureContext(1007);
        var routine=provider.CaptureState(snapshot);while(routine.MoveNext())yield return routine.Current;
        check(!snapshot.HasFailed && snapshot.State is RestaurantStructureSaveData,"Native bar and all four stool links capture through ordinary structure persistence");
        string path=folder+"/room-structure.json";File.WriteAllText(path,JsonUtility.ToJson((RestaurantStructureSaveData)snapshot.State));
        var data=JsonUtility.FromJson<RestaurantStructureSaveData>(File.ReadAllText(path));check(provider.ValidateState(data,out var saveError),"Four-seat bar JSON validates: "+saveError);
        var context=new BistroBuilderSaveLoadContext(1007,false,64);
        routine=provider.PrepareForLoad(context);while(routine.MoveNext())yield return routine.Current;
        routine=provider.ApplyState(data,context);while(routine.MoveNext())yield return routine.Current;provider.FinalizeLoad(context);
        check(!context.HasFailed,"Reload reconstructs the real bar and four stools: "+context.ErrorMessage);
        for(int f=0;f<5;f++)yield return null;
        check(registry.TryGetByInstanceId(barId,out var restored) && restored.GetComponent<BistroBuilderBarPlaceableBinding>().Spots.Count==4,"Reload retains the four-seat prefab and original bar identity");
        foreach(string id in stoolIds)check(registry.TryGetByInstanceId(id,out var stool) && stool.GetComponent<BistroBuilderBarSeatBinding>().ValidateRuntimeAssociation(out _),"Reload retains native bar association: "+id);
        check(finance.CurrentBalanceCents==balance && finance.TransactionCount==ledger,"Room reload does not buy or charge the seeded furniture again");
        check(projection.PremisesWallCount==4 && projection.PremisesOpeningCount==5,"Premises shell remains after furniture reload");
    }
}
