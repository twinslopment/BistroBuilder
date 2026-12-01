using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using BistroBuilder.CameraSystem;
using TMPro;
using UnityEngine;

/// <summary>Opt-in acceptance on the actual published tables and chairs through
/// canonical creation, placement, seating, finance, history and persistence.</summary>
public static class BistroBuilderTableResizeAcceptance
{
    public static IEnumerator Run(Action<bool,string> check, Func<string,IEnumerator> capture, string folder)
    {
        var catalog = UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableCatalogService>();
        var interaction = UnityEngine.Object.FindFirstObjectByType<RestaurantEditInteractionController>();
        var creation = UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableCreationService>();
        var registry = UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var seatRegistry = UnityEngine.Object.FindFirstObjectByType<RestaurantSeatRegistry>();
        var topology = UnityEngine.Object.FindFirstObjectByType<RestaurantSeatingTopologyService>();
        var placement = UnityEngine.Object.FindFirstObjectByType<RestaurantPlacementTransactionService>();
        var resize = UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditorV2ResizeService>();
        var history = UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();
        var finance = UnityEngine.Object.FindFirstObjectByType<BistroBuilderFinanceService>();
        var items = catalog.AvailableItems.Where(i => BistroBuilderEditorV2ResizeService.CanResize(i)).OrderBy(i => i.DimensionsCentimeters.x).ToArray();
        check(items.Length == 3, "All three published tables have authored construction profiles");
        foreach (var item in catalog.AvailableItems.Where(i => i.Prefab.GetComponent<RestaurantTable>() == null))
            check(!BistroBuilderEditorV2ResizeService.CanResize(item) && !interaction.CanConfigureInspectorDimensions(item) && !item.EditableDefinition.CanResize,
                "Non-table resize is blocked in content, inspector and API: " + item.ItemId);
        var blocked = registry.RegisteredPlaceables.First(o=>o!=null && o.TryGetComponent<RestaurantSeat>(out _));
        var blockedScale = blocked.transform.localScale;
        check(interaction.TrySelectPlaceable(blocked), "Select an actual chair to test the disabled controls");
        for(int f=0;f<8;f++)yield return null;
        var disabledPanel=GameObject.Find("BB_EditorV2_SelectionInspector").transform.Find("ReferenceDetails");
        check(!disabledPanel.Find("Width").GetComponent<TMP_InputField>().interactable && !UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditorV2ResizeGizmo>().IsVisible,
            "A selected chair shows read-only dimensions and no resize rings");
        check(!resize.TrySetDimensions(blocked,blocked.ItemDefinition.DimensionsCentimeters*1.2f) && (blocked.transform.localScale-blockedScale).sqrMagnitude<1e-8f,
            "The world resize command also rejects a real chair without changing its geometry");
        // The original room/input/round-trip was tested first. Use its canonical
        // removal lifecycle to make room for full-capacity fixtures, without
        // enlarging areas or weakening BBSIS/access requirements.
        interaction.ClearSelection();
        var resetContext=new BistroBuilderSaveLoadContext(993,false,64);
        var reset=UnityEngine.Object.FindFirstObjectByType<RestaurantStructureSaveSectionProvider>().PrepareForLoad(resetContext);
        while(reset.MoveNext())yield return reset.Current;
        check(!resetContext.HasFailed && registry.RegisteredPlaceables.Count==0,"The full-capacity fixtures use the actual dining area after canonical test-world cleanup");
        var chairItem = catalog.AvailableItems.Where(i => i.Prefab.GetComponent<RestaurantSeat>() != null).OrderBy(i => i.DimensionsCentimeters.x).First();
        var observed = new List<RestaurantPlaceableObject>();
        var sourceHashes = new List<float>();
        for (int model = 0; model < items.Length; model++)
        {
            var item = items[model]; var profile = item.Prefab.GetComponent<RestaurantTableSeatingConfiguration>().ResizeDefinition;
            check(profile.ValidateDimensions(item.DimensionsCentimeters,out _), "Original dimensions are legal: " + item.ItemId);
            check(!profile.ValidateDimensions(profile.MaximumCentimeters + Vector3.one, out _), "Construction rejects excessive dimensions: " + item.ItemId);
            foreach (Vector3 requested in new[] { profile.MinimumCentimeters, profile.MaximumCentimeters })
            {
                var ratio = Divide(requested, item.DimensionsCentimeters);
                for (int x=-1; x<=1; x++) for (int y=0; y<=4; y++) for (int z=-1; z<=1; z++)
                {
                    Vector3 point = profile.ReferenceBounds.min + Vector3.Scale(profile.ReferenceBounds.size, new Vector3((x+1)*.5f,y*.25f,(z+1)*.5f));
                    profile.DeformWithJacobian(point,ratio,out Vector3 diagonal,out _);
                    check(diagonal.x > .01f && diagonal.y > .01f && diagonal.z > .01f, "Legal deformation cannot fold or invert its mesh " + model + ":" + x+y+z);
                }
                var filter=item.Prefab.GetComponentInChildren<MeshFilter>();
                var matrix=item.Prefab.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var extent=new Bounds();bool firstVertex=true;
                foreach(var vertex in filter.sharedMesh.vertices)
                {var point=profile.Deform(matrix.MultiplyPoint3x4(vertex),ratio);if(firstVertex){extent=new Bounds(point,Vector3.zero);firstVertex=false;}else extent.Encapsulate(point);}
                check(Vector3.Distance(extent.size*100f,requested)<.3f,"Actual mesh dimensions agree with displayed legal dimensions within 3 mm: "+model+" requested="+requested+" actual="+(extent.size*100f));
            }
            check(creation.TryBeginCreation(item,Vector3.zero,Quaternion.identity,null,out var table,out _), "Canonical table fixture starts: " + model);
            bool found=false; var initialScale=table.transform.localScale;
            table.transform.localScale=Vector3.Scale(initialScale,new Vector3(profile.MaximumCentimeters.x/item.DimensionsCentimeters.x,1,profile.MaximumCentimeters.z/item.DimensionsCentimeters.z));
            var scene=registry.RegisteredPlaceables.Where(p=>p!=null && p!=table).SelectMany(p=>p.GetComponentsInChildren<MeshRenderer>()).Where(r=>r.enabled).ToArray();
            for(int x=-12;x<=12 && !found;x++)for(int z=-12;z<=12 && !found;z++)
            {
                if(scene.Any(r=>r.bounds.min.x<x+2.6f && r.bounds.max.x>x-2.6f && r.bounds.min.z<z+2.6f && r.bounds.max.z>z-2.6f))continue;
                placement.TryPreviewPlacement(new Vector3(x,0,z),Quaternion.identity,out var result,out _);found=result.IsValid;
                if(found)
                {
                    float mx=profile.MaximumCentimeters.x*.01f+1.1f,mz=profile.MaximumCentimeters.z*.01f+1.1f;
                    foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
                        if(result.CandidateArea==null || !result.CandidateArea.ContainsPosition(new Vector3(x+sx*mx,0,z+sz*mz)))found=false;
                }
            }
            table.transform.localScale=initialScale; BistroBuilderTableParametricGeometry.Refresh(table.gameObject);
            check(found && creation.TryCommitActiveCreation(out _), "Real table fixture has BBSIS room for enlargement and chairs: " + model);
            observed.Add(table);
            var configuration=table.GetComponent<RestaurantTableSeatingConfiguration>(); var operational=table.GetComponent<RestaurantTable>();
            var slots=new List<RestaurantTableSeatSlot>(); configuration.WriteCurrentSlots(slots);
            int originalCapacity=slots.Count;
            var chairs=new List<RestaurantPlaceableObject>();
            foreach(var slot in slots)
            {
                check(creation.TryBeginCreation(chairItem,slot.AssociationPosition,Quaternion.identity,null,out var chair,out _), "Chair uses canonical creation: " + model+":"+slot.SlotIndex);
                var seat=chair.GetComponent<RestaurantSeat>(); var rotation=seat.CalculateRootRotationForFacingDirection(slot.FacingDirection);
                Vector3 pos=slot.AssociationPosition-seat.CalculateAssociationPositionAtPose(Vector3.zero,rotation);pos.y=0;
                placement.TryPreviewPlacement(pos,rotation,out var result,out _);
                check(result.IsValid && creation.TryCommitActiveCreation(out _), "Chair is spatially valid at its real table slot: " + model+":"+slot.SlotIndex);
                chairs.Add(chair); yield return null; topology.RebuildImmediately();
            }
            check(configuration.UsableSeats==originalCapacity && operational.CanSeatGroup(originalCapacity), "Real chairs enable the original capacity: " + model);
            check(interaction.TrySelectPlaceable(table), "Select real table fixture: " + model);
            UnityEngine.Object.FindFirstObjectByType<BistroBuilderCameraInspectionService>().TryInspect(table.gameObject,false,true);
            for(int f=0;f<20;f++)yield return null;
            yield return capture("table_"+model+"_original");
            Vector3 baseline=BistroBuilderEditorV2ResizeService.Dimensions(table), position=table.transform.position;
            Vector3 taller=baseline;taller.y=profile.MaximumCentimeters.y;
            check(!resize.TryBegin(table,1) && !resize.IsActive && !placement.HasActiveTransaction,
                "Height gesture is blocked before a transaction: "+model);
            check(!resize.TrySetDimensions(table,taller) && !interaction.TrySetInspectorDimensions(item,table,taller) &&
                BistroBuilderEditorV2ResizeService.Dimensions(table)==baseline && configuration.UsableSeats==originalCapacity,
                "World APIs preserve height, geometry and real chairs: "+model);
            check(resize.TryBegin(table,0) && !resize.TryPreview(taller) && BistroBuilderEditorV2ResizeService.Dimensions(table)==baseline,
                "An active width transaction cannot smuggle in a height change: "+model);
            resize.Cancel();
            var chairPositions=chairs.Select(c=>c.transform.position).ToArray();
            var meshFilter=table.GetComponentInChildren<MeshFilter>(); var source=item.Prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            var originalVerts=source.vertices; float originalChecksum=Checksum(originalVerts); sourceHashes.Add(originalChecksum);
            var bindMatrix=table.transform.worldToLocalMatrix*meshFilter.transform.localToWorldMatrix;
            long balance=finance.CurrentBalanceCents;int undo=history.UndoCount, ledger=finance.TransactionCount;
            check(resize.TryBegin(table,0), "Table width gesture begins: " + model);
            Vector3 wider=baseline;wider.x=profile.MaximumCentimeters.x;
            check(resize.TryPreview(wider) && resize.PreviewValid, "Enlargement including linked chairs passes BBSIS: " + model+" "+resize.Message);
            check(operational.Capacity>originalCapacity && configuration.MaximumCustomers==operational.Capacity, "Wider tabletop updates the operative diner capacity: "+model);
            check(configuration.UsableSeats==originalCapacity && !operational.CanSeatGroup(operational.Capacity), "Empty new slots cannot seat imaginary diners: "+model);
            configuration.WriteCurrentSlots(slots);
            check(slots.Count==operational.Capacity && slots.Select(s=>s.SlotIndex).Distinct().Count()==slots.Count, "Slot geometry and capacity share one authority: "+model);
            check(chairs.All(c=>c.GetComponent<RestaurantSeat>().AssociatedTable==configuration), "Existing chairs follow the table and remain associated: "+model);
            check(chairs.All(c=>(c.transform.localScale-chairItem.Prefab.transform.localScale).sqrMagnitude<1e-8f), "Chairs retain their original proportions: "+model);
            var current=meshFilter.sharedMesh.vertices; var rootFromMesh=table.transform.worldToLocalMatrix*meshFilter.transform.localToWorldMatrix;
            int rigid=0;Vector3 rigidDelta=Vector3.zero;bool first=true;float maxError=0, minimumY=float.PositiveInfinity, maximumY=float.NegativeInfinity;
            for(int i=0;i<originalVerts.Length;i++)
            {
                Vector3 p=bindMatrix.MultiplyPoint3x4(originalVerts[i]);
                Vector3 q=Vector3.Scale(rootFromMesh.MultiplyPoint3x4(current[i]),table.transform.lossyScale);
                if(p.y<profile.ReferenceBounds.min.y+.075f && (profile.SupportLayout==RestaurantTableSupportLayout.CentralPedestal || p.x>profile.ReferenceBounds.extents.x*.45f))
                { Vector3 delta=q-p; if(first){rigidDelta=delta;first=false;}maxError=Mathf.Max(maxError,Vector3.Distance(delta,rigidDelta));rigid++; }
                if(p.y>profile.ReferenceBounds.max.y-.025f){minimumY=Mathf.Min(minimumY,q.y);maximumY=Mathf.Max(maximumY,q.y);}
            }
            check(rigid>20 && maxError<.0002f, "Measured base/foot shape remains rigid rather than stretched: "+model+" points="+rigid+" maxError="+maxError);
            check(maximumY-minimumY<=.0252f, "Real tabletop retains its thickness: "+model);
            check(Checksum(source.vertices)==originalChecksum && meshFilter.sharedMesh!=source, "Only the per-instance visual mesh changes; source mesh is intact: "+model);
            int builds=table.GetComponent<BistroBuilderTableParametricGeometry>().RebuildCount;
            for(int f=0;f<5;f++)yield return null;
            check(table.GetComponent<BistroBuilderTableParametricGeometry>().RebuildCount==builds, "Idle selected table performs no mesh rebuilds: "+model);
            var panel=GameObject.Find("BB_EditorV2_SelectionInspector").transform.Find("ReferenceDetails");
            check(panel.Find("TableCapacity").GetComponent<TMP_Text>().text.StartsWith(operational.Capacity+" plazas"), "Right inspector reports the live diner capacity: "+model);
            yield return capture("table_"+model+"_enlarging");
            long paid=resize.CostCents;check(resize.TryCommit(), "Atomic resize commits table and chairs: "+model);
            check(history.UndoCount==undo+1 && finance.CurrentBalanceCents==balance-paid && finance.TransactionCount==ledger+1, "One gesture, one history entry and one exact charge: "+model);
            var scaled=table.transform.localScale; var enlargedChairPositions=chairs.Select(c=>c.transform.position).ToArray();
            for(int repeat=0;repeat<2;repeat++)
            {
                check(history.TryUndo(out _) && Vector3.Distance(table.transform.position,position)<.0001f && operational.Capacity==originalCapacity && finance.CurrentBalanceCents==balance,
                    "Undo restores table dimensions, capacity and exact money: "+model+":"+repeat);
                check(chairs.Select((c,i)=>Vector3.Distance(c.transform.position,chairPositions[i])<.0001f).All(v=>v), "Undo restores every linked chair pose: "+model+":"+repeat);
                check(history.TryRedo(out _) && (table.transform.localScale-scaled).sqrMagnitude<1e-8f && finance.CurrentBalanceCents==balance-paid,
                    "Redo restores parametric dimensions and exact charge: "+model+":"+repeat);
                check(chairs.Select((c,i)=>Vector3.Distance(c.transform.position,enlargedChairPositions[i])<.0001f).All(v=>v), "Redo restores every linked chair pose: "+model+":"+repeat);
            }
            UnityEngine.Object.FindFirstObjectByType<BistroBuilderCameraInspectionService>().TryInspect(table.gameObject,false,true);
            for(int f=0;f<20;f++)yield return null;
            yield return capture("table_"+model+"_compensated");
            check(history.TryUndo(out _), "Return to baseline before depth acceptance: "+model);
            Vector3 deeper=baseline;deeper.z=profile.MaximumCentimeters.z;
            check(resize.TryBegin(table,2) && resize.TryPreview(deeper) && resize.PreviewValid && operational.Capacity>originalCapacity,
                "Depth changes the true diner capacity too: "+model+" "+resize.Message+" status="+placement.LastValidationResult.Status+" reason="+placement.LastValidationResult.TechnicalMessage+" conflict="+placement.LastValidationResult.ConflictingFootprint+" capacity="+operational.Capacity+" original="+originalCapacity);
            check(resize.Cancel() && operational.Capacity==originalCapacity && configuration.UsableSeats==originalCapacity,
                "Cancel restores dimensions, capacity and associated chairs: "+model);
            if(originalCapacity>=4)
            {
                Vector3 smaller=baseline;smaller.x=profile.MinimumCentimeters.x;
                check(resize.TryBegin(table,0) && resize.TryPreview(smaller) && !resize.PreviewValid && resize.HighlightedSeats.Count>0,
                    "Shrinking below the existing chair count is rejected instead of deleting chairs: "+model);
                check(!resize.TryCommit() && operational.Capacity==originalCapacity && configuration.UsableSeats==originalCapacity && finance.CurrentBalanceCents==balance,
                    "Rejected shrink restores the whole group and charges nothing: "+model);
            }
            check(!resize.TrySetDimensions(table,profile.MaximumCentimeters+Vector3.one) && (BistroBuilderEditorV2ResizeService.Dimensions(table)-baseline).sqrMagnitude<.001f,
                "Numeric input cannot bypass realistic construction limits: "+model);
            check(resize.TrySetDimensions(table,wider), "Leave a genuinely resized table for file round-trip: "+model);
            configuration.WriteCurrentSlots(slots);
            var occupied=new HashSet<int>(seatRegistry.RegisteredSeats.Where(s=>s!=null && s.AssociatedTable==configuration).Select(s=>s.AssociatedSlotIndex));
            foreach(var slot in slots.Where(s=>!occupied.Contains(s.SlotIndex)))
            {
                check(creation.TryBeginCreation(chairItem,slot.AssociationPosition,Quaternion.identity,null,out var extraChair,out _),"A new real chair is created for the enlarged table: "+model+":"+slot.SlotIndex);
                var seat=extraChair.GetComponent<RestaurantSeat>();var rotation=seat.CalculateRootRotationForFacingDirection(slot.FacingDirection);
                Vector3 point=slot.AssociationPosition-seat.CalculateAssociationPositionAtPose(Vector3.zero,rotation);point.y=0;
                placement.TryPreviewPlacement(point,rotation,out var result,out _);
                check(result.IsValid && creation.TryCommitActiveCreation(out _),"The added chair passes real seating and access validation: "+model+":"+slot.SlotIndex+" "+result.TechnicalMessage);
                yield return null;topology.RebuildImmediately();
            }
            check(operational.UsableCapacity==operational.Capacity && operational.CanSeatGroup(operational.Capacity),"Newly furnished places really support a larger customer group: "+model);
            UnityEngine.Object.FindFirstObjectByType<BistroBuilderCameraInspectionService>().TryInspect(table.gameObject,false,true);
            for(int f=0;f<20;f++)yield return null;
            yield return capture("table_"+model+"_full_capacity");
            // Occupied enlargement -> original capacity: no chair may disappear,
            // change ownership or incur a financial operation on a blocked release.
            int completeCapacity=operational.Capacity;
            var allSeats=seatRegistry.RegisteredSeats.Where(s=>s!=null && s.AssociatedTable==configuration).ToArray();
            var poses=allSeats.Select(s=>s.transform.position).ToArray();
            long beforeReduction=finance.CurrentBalanceCents;int ledgerBefore=finance.TransactionCount, historyBefore=history.UndoCount;
            check(resize.TryBegin(table,0) && resize.TryPreview(baseline) && !resize.PreviewValid,
                "Occupied reduction remains previewable but cannot commit: "+model);
            var highlighted=resize.HighlightedSeats.ToArray();
            check(highlighted.Length==completeCapacity-originalCapacity && highlighted.Distinct().Count()==highlighted.Length,
                "All surplus chairs are identified exactly once across every affected side: "+model);
            yield return capture("table_"+model+"_shrink_preview");
            check(!resize.TryCommit() && resize.SurplusNoticeVisible && resize.RequestedCapacity==originalCapacity,
                "Release restores the table and opens the actionable reduction notice: "+model);
            for(int f=0;f<3;f++)yield return null;
            var guidance=UnityEngine.Object.FindFirstObjectByType<BistroBuilderResizeSurplusView>();
            check(guidance.IsNoticeVisible && guidance.HighlightedSeatCount==highlighted.Length,
                "Native guidance visibly outlines the exact surplus chairs: "+model);
            check(resize.HighlightedSeats.SequenceEqual(highlighted) && operational.Capacity==completeCapacity && operational.UsableCapacity==completeCapacity,
                "Surplus highlights persist after the original capacity is restored: "+model);
            check(allSeats.Select((s,i)=>Vector3.Distance(s.transform.position,poses[i])<.0001f).All(v=>v) &&
                finance.CurrentBalanceCents==beforeReduction && finance.TransactionCount==ledgerBefore && history.UndoCount==historyBefore,
                "Blocked release moves or sells no chair, charges nothing and creates no history: "+model);
            yield return capture("table_"+model+"_shrink_notice");
            check(interaction.TrySelectPlaceable(highlighted[0].GetComponent<RestaurantPlaceableObject>()),
                "The player can select a highlighted chair for ordinary relocation: "+model);
            for(int f=0;f<3;f++)yield return null;
            check(resize.HighlightedSeats.Count==highlighted.Length && !UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditorV2ResizeGizmo>().IsVisible,
                "Chair selection preserves guidance without displaying table resize controls: "+model);
            resize.DismissSurplusNotice();yield return null;
            check(!guidance.IsNoticeVisible && guidance.HighlightedSeatCount==highlighted.Length,
                "Acknowledging the notice keeps the affected chairs outlined: "+model);
            var movingMember=highlighted[0].GetComponent<RestaurantAreaMember>();
            check(placement.TryBeginPlacement(movingMember,out _),"A highlighted chair still uses ordinary Placement: "+model);
            var chairBefore=RestaurantPlacementStateSnapshot.Capture(movingMember);
            Vector3 shifted=highlighted[0].transform.position+Vector3.right*.03f;
            placement.TryPreviewPlacement(shifted,highlighted[0].transform.rotation,out _,out _);
            yield return null;
            check(resize.HighlightedSeats.Count==highlighted.Length,"A reversible chair movement preview keeps the highlight: "+model);
            placement.CancelPlacement();yield return null;
            check(resize.HighlightedSeats.Count==highlighted.Length && Vector3.Distance(movingMember.transform.position,poses[System.Array.IndexOf(allSeats,highlighted[0])])<.0001f,
                "Canceling relocation keeps the unresolved chair marked at its original position: "+model);
            resize.ClearSurplusNotice();interaction.TrySelectPlaceable(table);
        }
        // Capture every enlarged table and linked chair in the ordinary structure section.
        var ids=observed.Select(o=>o.InstanceId).ToArray();var capacities=observed.Select(o=>o.GetComponent<RestaurantTable>().Capacity).ToArray();
        var usable=observed.Select(o=>o.GetComponent<RestaurantTable>().UsableCapacity).ToArray();
        var scales=observed.Select(o=>o.transform.localScale).ToArray();
        interaction.ClearSelection();
        var provider=UnityEngine.Object.FindFirstObjectByType<RestaurantStructureSaveSectionProvider>();var snapshot=new BistroBuilderSaveCaptureContext(992);
        var routine=provider.CaptureState(snapshot);while(routine.MoveNext())yield return routine.Current;
        check(!snapshot.HasFailed && snapshot.State is RestaurantStructureSaveData,"All parametric tables and chairs capture through canonical persistence");
        string json=JsonUtility.ToJson((RestaurantStructureSaveData)snapshot.State);
        File.WriteAllText(folder+"/table-structure.json",json);
        var data=JsonUtility.FromJson<RestaurantStructureSaveData>(File.ReadAllText(folder+"/table-structure.json"));
        check(provider.ValidateState(data,out _),"Adaptive table structure JSON validates");
        long finalBalance=finance.CurrentBalanceCents;int finalLedger=finance.TransactionCount;
        var context=new BistroBuilderSaveLoadContext(992,false,64);
        routine=provider.PrepareForLoad(context);while(routine.MoveNext())yield return routine.Current;
        routine=provider.ApplyState(data,context);while(routine.MoveNext())yield return routine.Current;provider.FinalizeLoad(context);
        check(!context.HasFailed,"Canonical reload restores all adaptive table seat links: "+context.ErrorMessage);
        for(int f=0;f<3;f++)yield return null;
        for(int i=0;i<ids.Length;i++)
        {
            check(registry.TryGetByInstanceId(ids[i],out var restored) && (restored.transform.localScale-scales[i]).sqrMagnitude<1e-8f,
                "Reload restores the exact persisted size and identity: "+i);
            check(restored.GetComponent<RestaurantTable>().Capacity==capacities[i] && restored.GetComponent<RestaurantTable>().UsableCapacity==usable[i],
                "Reload preserves adaptive capacity and real usable chairs: "+i);
            var source=restored.ItemDefinition.Prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            check(restored.GetComponentInChildren<MeshFilter>().sharedMesh!=source && Checksum(source.vertices)==sourceHashes[i],
                "Reload reconstructs the compensated instance without mutating the shared original: "+i);
        }
        check(finance.CurrentBalanceCents==finalBalance && finance.TransactionCount==finalLedger,"Reload adds no resize charges or ledger duplicates");
    }
    private static Vector3 Divide(Vector3 a,Vector3 b)=>new Vector3(a.x/b.x,a.y/b.y,a.z/b.z);
    private static float Checksum(Vector3[] vertices){float sum=0;for(int i=0;i<vertices.Length;i+=97)sum+=vertices[i].x+vertices[i].y*3+vertices[i].z*7;return sum;}
}
