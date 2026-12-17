using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class BistroBuilderWorkshopDSelfTest
{
    public static void Run()
    {
        int checks=0;var report=new List<string>();
        void Check(bool condition,string label){if(!condition)throw new InvalidOperationException(label);checks++;report.Add(label);}
        var library=BistroBuilderSurfaceLibrary.Load();Check(library!=null&&library.finishes.Count>=37 && library.finishes.Select(f=>f.id).Distinct().Count()==library.finishes.Count,"Published finish IDs are unique and include the expanded collection");
        var document=new BistroBuilderEditDocument();Vector2[] boundary={new Vector2(0,0),new Vector2(4,0),new Vector2(4,3),new Vector2(0,3)};
        for(int i=0;i<4;i++)document.walls.Add(new BistroBuilderWallRecord{wallId=new BistroBuilderEditId("wall-"+i),axisStart=boundary[i],axisEnd=boundary[(i+1)%4],height=2.5f,thickness=.12f,wallDefinitionId="wall.default"});
        document.openings.Add(new BistroBuilderOpeningRecord{openingId=new BistroBuilderEditId("door"),hostWallId=document.walls[0].wallId,axisPosition01=.5f,width=.9f,height=2.1f,bottomElevation=0});
        document.openings.Add(new BistroBuilderOpeningRecord{openingId=new BistroBuilderEditId("window"),hostWallId=document.walls[2].wallId,axisPosition01=.5f,width=1.2f,height=1.2f,bottomElevation=.8f});
        foreach(string role in new[]{"floor","wall","ceiling","skirting","exterior"})
        {
            var finishes=library.ForRole(role).ToArray();Check(finishes.Length>=(role=="floor"?15:role=="wall"?10:4),"Real finishes for "+role);
            var patch=new BistroBuilderSurfaceFinishPatchRecord{surfacePatchId=new BistroBuilderEditId(role),surfaceRole=role,finishDefinitionId=finishes[0].id};patch.fallbackBoundary.AddRange(boundary);
            float expected=role=="floor"||role=="ceiling"?12:role=="skirting"?14*.14f-.9f*.14f:35-.9f*2.1f-1.2f*1.2f;
            Check(Mathf.Abs(BistroBuilderSurfaceCoverage.Area(document,patch)-expected)<.001f,"Correct measured coverage minus union of openings: "+role);
            var reverse=patch.DeepClone();reverse.fallbackBoundary.Reverse();Check(Mathf.Abs(BistroBuilderSurfaceCoverage.Area(document,reverse)-expected)<.001f,"Measurement is independent of boundary winding: "+role);
            var mesh=BistroBuilderSurfaceFinishVisuals.Mesh(document,patch);Check(mesh!=null && mesh.vertexCount>0 && mesh.triangles.All(v=>v>=0&&v<mesh.vertexCount),"Valid finite visual mesh for "+role);UnityEngine.Object.DestroyImmediate(mesh);
            foreach(var finish in finishes)
            {
                Check(finish.material!=null&&finish.swatch!=null&&finish.material.HasProperty("_BaseMap"),"Material and swatch are real and renderable: "+finish.id);
                patch.finishDefinitionId=finish.id;var baseline=document.DeepClone();var session=new BistroBuilderEditSession(baseline);string before=session.Draft.ComputeFingerprint();
                Check(session.TryExecute(new BistroBuilderApplySurfaceFinishCommand(patch),out _,out _),"Canonical surface command executes: "+finish.id);
                string after=session.Draft.ComputeFingerprint();Check(before!=after,"Surface change updates the canonical fingerprint: "+finish.id);
                Check(session.TryUndo(out _)&&session.Draft.ComputeFingerprint()==before,"Undo exactly restores the previous surface document: "+finish.id);
                Check(session.TryRedo(out _)&&session.Draft.ComputeFingerprint()==after,"Redo exactly restores the configured surface document: "+finish.id);
                var proposal=BistroBuilderEditEconomicProposalBuilder.Build(session);var rateTable=Resources.Load<BistroBuilderEditFinanceTariffTable>("BistroBuilder/Finance/BB_EditMode_PlaytestTariffs");var priced=new List<BistroBuilderPricedEditEconomicLine>();
                Check(BistroBuilderEditFinancePricingPolicy.TryPrice(proposal,rateTable.Rates,priced,out long credit,out long debit,out _) && debit>0&&credit==0,"Finance prices the actual surface measure: "+finish.id);
                var roundTrip=JsonUtility.FromJson<BistroBuilderEditDocument>(JsonUtility.ToJson(session.Draft));Check(roundTrip.ComputeFingerprint()==session.Draft.ComputeFingerprint(),"Serialized surface identity round-trips: "+finish.id);
            }
        }
        var invalid=document.DeepClone();var bad=new BistroBuilderSurfaceFinishPatchRecord{surfacePatchId=new BistroBuilderEditId("bad"),surfaceRole="floor",finishDefinitionId="missing"};bad.fallbackBoundary.AddRange(boundary);invalid.surfaces.Add(bad);
        Check(!library.ValidateDocument(invalid,out _),"Unknown published finish IDs are rejected before load");bad.finishDefinitionId="finish.floor.default";bad.fallbackBoundary[0]=new Vector2(float.NaN,0);Check(!library.ValidateDocument(invalid,out _),"Non-finite saved surface geometry is rejected");
        var context=BistroBuilderSurfaceCoverage.WithPremises(new BistroBuilderEditDocument(),document.walls,document.openings);var vertical=new BistroBuilderSurfaceFinishPatchRecord{surfacePatchId=new BistroBuilderEditId("premises"),surfaceRole="wall",finishDefinitionId="finish.wall.default"};vertical.fallbackBoundary.AddRange(boundary);
        Check(Mathf.Abs(BistroBuilderSurfaceCoverage.Area(context,vertical)-(35-.9f*2.1f-1.2f*1.2f))<.001f,"Immutable premises use the same wall/opening geometry for appearance and cost");
        var overlap=document.DeepClone();overlap.openings.Add(new BistroBuilderOpeningRecord{openingId=new BistroBuilderEditId("overlap"),hostWallId=document.walls[0].wallId,axisPosition01=.5f,width=.5f,height=1,bottomElevation=0});
        Check(Mathf.Abs(BistroBuilderSurfaceCoverage.Area(overlap,vertical)-(35-.9f*2.1f-1.2f*1.2f))<.001f,"Overlapping opening rectangles are subtracted as a union, not billed twice");
        var baseFloor=vertical.DeepClone();baseFloor.surfaceRole="floor";baseFloor.surfacePatchId=new BistroBuilderEditId("floor_finish_premises");var localFloor=baseFloor.DeepClone();localFloor.surfacePatchId=new BistroBuilderEditId("floor_finish_room");
        var baseMesh=BistroBuilderSurfaceFinishVisuals.Mesh(document,baseFloor);var localMesh=BistroBuilderSurfaceFinishVisuals.Mesh(document,localFloor);
        Check(baseMesh.bounds.max.y<localMesh.bounds.min.y,"Room floor finishes override the premises base without coplanar flickering");UnityEngine.Object.DestroyImmediate(baseMesh);UnityEngine.Object.DestroyImmediate(localMesh);
        var outer=localFloor.DeepClone();outer.surfacePatchId=new BistroBuilderEditId("outer-floor");outer.finishDefinitionId="finish.floor.default";var inner=outer.DeepClone();inner.surfacePatchId=new BistroBuilderEditId("inner-floor");inner.finishDefinitionId="finish.floor.oak";inner.fallbackBoundary.Clear();inner.fallbackBoundary.AddRange(new[]{new Vector2(1,1),new Vector2(2,1),new Vector2(2,2),new Vector2(1,2)});
        var layered=document.DeepClone();layered.surfaces.Add(outer);layered.surfaces.Add(inner);var outerMesh=BistroBuilderSurfaceFinishVisuals.Mesh(layered,outer);var innerMesh=BistroBuilderSurfaceFinishVisuals.Mesh(layered,inner);
        Check(innerMesh.bounds.min.y>outerMesh.bounds.max.y,"A nested room finish has deterministic priority over its containing room without coplanar flicker");
        var target=new GameObject("SurfaceLayerTest");BistroBuilderSurfaceFinishVisuals.Build(target.transform,layered,inner.surfacePatchId);
        Check(target.transform.childCount==1 && Mathf.Abs(target.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.min.y-innerMesh.bounds.min.y)<.00001f,"A candidate preview renders only its target while preserving its committed layering context");
        // Regression (19/11): GameSystems, which holds the generated architecture, is at (0.5, 0.35, 0.5).
        // Finishes must render at their world coordinates whatever their parent's transform is.
        var movedParent=new GameObject("SurfaceMovedParentTest");movedParent.transform.position=new Vector3(.5f,.35f,.5f);movedParent.transform.rotation=Quaternion.Euler(0,30,0);
        BistroBuilderSurfaceFinishVisuals.Build(movedParent.transform,layered,inner.surfacePatchId);
        var placed=movedParent.GetComponentInChildren<MeshFilter>();
        Vector3 placedMin=Vector3.positiveInfinity,placedMax=Vector3.negativeInfinity;
        foreach(var v in placed.sharedMesh.vertices){var w=placed.transform.TransformPoint(v);placedMin=Vector3.Min(placedMin,w);placedMax=Vector3.Max(placedMax,w);}
        Check(Vector3.Distance(placedMin,innerMesh.bounds.min)<.001f&&Vector3.Distance(placedMax,innerMesh.bounds.max)<.001f,"Finishes stay at their world position when their parent is moved and rotated");
        UnityEngine.Object.DestroyImmediate(placed.sharedMesh);UnityEngine.Object.DestroyImmediate(movedParent);
        foreach(var filter in target.GetComponentsInChildren<MeshFilter>())UnityEngine.Object.DestroyImmediate(filter.sharedMesh);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(outerMesh);UnityEngine.Object.DestroyImmediate(innerMesh);
        // Wall trim: the coat also covers the wall top and the opening reveals (visual only, not priced).
        var trimPatch=vertical.DeepClone();trimPatch.surfacePatchId=new BistroBuilderEditId("wall_finish_premises");
        var coatOnly=BistroBuilderSurfaceCoverage.Faces(context,trimPatch);var withTrim=BistroBuilderSurfaceCoverage.Faces(context,trimPatch,0,true);
        // 4 caps + door (2 jambs + head) + window (2 jambs + head + sill) = 11 extra faces
        Check(withTrim.Count-coatOnly.Count==11,"Wall finish adds wall-top caps and opening reveals ("+(withTrim.Count-coatOnly.Count)+" trim faces)");
        Check(Mathf.Abs(BistroBuilderSurfaceCoverage.Area(context,trimPatch)-(35-.9f*2.1f-1.2f*1.2f))<.001f,"Trim faces are not billed");
        int up=0,down=0;foreach(var f in withTrim.Skip(0)){var n=Vector3.Cross(f.b-f.a,f.c-f.a).normalized;if(n.y>.99f)up++;if(n.y<-.99f)down++;}
        Check(up==5&&down==2,"Caps and sill face up, heads face down (up="+up+", down="+down+")");
        var trimMesh=BistroBuilderSurfaceFinishVisuals.Mesh(context,trimPatch);
        Check(trimMesh!=null&&trimMesh.bounds.max.y>2.5f&&trimMesh.bounds.max.y<2.51f,"Wall-top cap sits on top of the wall");
        trimMesh.RecalculateTangents();Check(trimMesh.tangents.Length==trimMesh.vertexCount,"Finish meshes carry tangents for normal-mapped lighting");UnityEngine.Object.DestroyImmediate(trimMesh);
        trimPatch.finishDefinitionId="finish.wall.green_glaze";
        var continuous=BistroBuilderSurfaceFinishVisuals.Mesh(context,trimPatch);
        var positions=continuous.vertices;var coordinates=continuous.uv;
        Check(coatOnly.Any(face=>face.a.y>.1f),"The test exercises the wall surface above an opening");
        foreach(var face in coatOnly)
        {
            int vertex=4*withTrim.FindIndex(f=>f.a==face.a && f.b==face.b && f.c==face.c && f.d==face.d);
            Check(vertex>=0 && Mathf.Abs(coordinates[vertex].y-positions[vertex].y)<.00001f,
                "Wall texture keeps floor-relative height across opening subdivisions");
        }
        UnityEngine.Object.DestroyImmediate(continuous);
        var lowFloor=BistroBuilderSurfaceFinishVisuals.Mesh(document,baseFloor);Check(lowFloor.bounds.max.y<=.0031f&&lowFloor.bounds.min.y>0,"Premises floor finish sits 3 mm above the base floor");UnityEngine.Object.DestroyImmediate(lowFloor);
        Directory.CreateDirectory("Logs/WorkshopD20261017");File.WriteAllText("Logs/WorkshopD20261017/domain.txt","PASS\n"+string.Join("\n",report)+"\nCHECKS="+checks);Debug.Log("WORKSHOP_D_DOMAIN=PASS|CHECKS="+checks);
    }
}
