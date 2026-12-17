using System;
using System.Collections.Generic;
using BistroBuilder.ConstructionAuthoring;
using UnityEngine;

public sealed partial class BistroBuilderConstructionAuthoringRuntimeTool
{
    GameObject workshopSurfacePreview;
    readonly Dictionary<Renderer,bool> workshopHiddenFinishes=new Dictionary<Renderer,bool>();
    string workshopSurfaceKey;
    string workshopMeasurementKey;
    BistroBuilderSurfaceFinishPatchRecord workshopMeasuredPatch;
    float workshopMeasuredArea;
    public string WorkshopSessionId=>coordinator!=null&&coordinator.HasSession?coordinator.Session.SessionId:string.Empty;
    public bool WorkshopGridEnabled => snapSettings.GridEnabled;
    public float WorkshopGridSize => snapSettings.GridSize;
    public void ConfigureWorkshopGrid(bool enabled,float step)
    { if(!ConstructionGeometry.Finite(step)||step<.05f||step>1)return;snapSettings.GridEnabled=enabled;snapSettings.GridSize=step;hasLastPointerScreen=false; }
    public List<BistroBuilderRoomProjection> WorkshopRooms()
    { CacheDependencies();RefreshQueries();return new List<BistroBuilderRoomProjection>(queries.Rooms); }
    public BistroBuilderWallRecord WorkshopSelectedWall()
    { RefreshQueries();return selection.Kind==EntityKind.Wall?queries.CaptureWall(selection.Id):null; }
    public bool TryConfigureWorkshopWall(float height,float thickness,float length,out string error)
    {
        error=string.Empty;
        if(!ConstructionGeometry.Finite(height)||!ConstructionGeometry.Finite(thickness)||!ConstructionGeometry.Finite(length)||height<1||height>6||thickness<.05f||thickness>.6f||length<.25f||length>30)
        {error="Usa altura de 100–600 cm, grosor de 5–60 cm y longitud de 0,25–30 m.";return false;}
        if(!EnsureSession(out error))return false;
        var wall=WorkshopSelectedWall();
        if(mode==BistroBuilderConstructionRuntimeMode.Select && wall!=null)
        {
            if(Mathf.Approximately(wall.height,height)&&Mathf.Approximately(wall.thickness,thickness)&&Mathf.Approximately(wall.Length,length))return true;
            wall.height=height;wall.thickness=thickness;
            wall.axisEnd=wall.axisStart+(wall.axisEnd-wall.axisStart).normalized*length;
            if(!coordinator.TryExecute(new BistroBuilderUpdateWallCommand(wall),out _,out error))return false;
            RefreshAfterDraftMutation("Pared actualizada en el borrador.");
        }
        else {ConfigureWallFromInterface(height,thickness);if(mode==BistroBuilderConstructionRuntimeMode.WallModule)ConfigureModule(length,moduleAngle);}
        return true;
    }
    public bool TryGetWorkshopSurface(string role,string finishId,out BistroBuilderSurfaceFinishPatchRecord patch,out float area,out long cents,out string error)
    {
        patch=null;area=0;cents=0;error=string.Empty;
        if(!EnsureSession(out error))return false;
        var library=BistroBuilderSurfaceLibrary.Load();var finish=library!=null?library.Find(finishId):null;
        if(finish==null || finish.material==null || !finish.Supports(role)){error="Este acabado no es compatible con el destino.";return false;}
        var zone = role != "exterior" && selection.Kind == EntityKind.Room ? WorkshopRoomZone(selection.Id) : string.Empty;
        if (!finish.SupportsRoom(BistroBuilderRoomUses.FromZone(zone)))
        {
            error = "Este acabado no está disponible para " +
                (string.IsNullOrEmpty(zone) ? "el local" : BistroBuilderRoomUses.Label(zone)) + ".";
            return false;
        }
        string measurementKey=WorkshopSessionId+"|"+DraftRevision+"|"+selection.Kind+"|"+selection.Id.Value+"|"+role+"|"+finishId;
        if(workshopMeasurementKey==measurementKey && workshopMeasuredPatch!=null)
        {patch=workshopMeasuredPatch.DeepClone();area=workshopMeasuredArea;}
        else
        {
        RefreshQueries();BistroBuilderRoomProjection selectedRoom=null;
        foreach(var room in queries.Rooms)if(room.room.roomId==selection.Id && selection.Kind==EntityKind.Room){selectedRoom=room;break;}
        bool premises=role=="exterior" || selectedRoom==null;
        patch=new BistroBuilderSurfaceFinishPatchRecord{
            surfacePatchId=new BistroBuilderEditId(premises?role+"_finish_premises":role=="floor"?"floor_finish_"+selection.Id.Value:role+"_finish_"+selection.Id.Value),
            buildPlaneId=selectedRoom!=null?selectedRoom.room.buildPlaneId:"default",surfaceRole=role,finishDefinitionId=finishId,
            skirtingHeightMeters=role=="skirting"?finish.skirtingHeightMeters:0f};
        if(premises)
        {
            var walls=coordinator.Session.PremisesBoundaryWalls;
            if(walls.Count<3){error="El local no tiene un perímetro disponible.";return false;}
            var first=walls[0];var current=first;int guard=0;
            do{patch.fallbackBoundary.Add(current.axisStart);var end=current.axisEnd;current=null;foreach(var wall in walls)if((wall.axisStart-end).sqrMagnitude<.0001f){current=wall;break;}guard++;}
            while(current!=null && current.wallId!=first.wallId && guard<=walls.Count);
            if(current==null || guard!=walls.Count){error="El perímetro del local no forma un contorno cerrado.";return false;}
        }
        else patch.fallbackBoundary.AddRange(selectedRoom.boundary);
        area=BistroBuilderSurfaceCoverage.Area(WorkshopSurfaceDocument(),patch);
        if(area<=.0001f){error=role=="exterior"?"Esta habitación no tiene caras exteriores disponibles.":"El destino no tiene superficie disponible.";return false;}
        workshopMeasuredPatch=patch.DeepClone();workshopMeasuredArea=area;workshopMeasurementKey=measurementKey;
        }
        var patchId=patch.surfacePatchId;var baseline=coordinator.Session.Baseline.surfaces.Find(p=>p.surfacePatchId==patchId);
        bool exists=baseline!=null;
        var proposal=new BistroBuilderEditEconomicProposal();
        if(baseline==null || baseline.finishDefinitionId!=finishId || baseline.SkirtingHeight!=patch.SkirtingHeight || !SameBoundary(baseline.fallbackBoundary,patch.fallbackBoundary))proposal.lines.Add(new BistroBuilderEditEconomicLine{
            entityId=patch.surfacePatchId,definitionId=finishId,area=area,length=role=="skirting"?area/patch.SkirtingHeight:0,quantity=1,
            kind=exists?BistroBuilderEditEconomicChangeKind.Modified:BistroBuilderEditEconomicChangeKind.Added});
        var gateway=FindFirstObjectByType<BistroBuilderEditFinanceGateway>();
        if(gateway==null){error="La tarifa de reforma no está disponible.";return false;}
        if(!gateway.TryQuoteProposal(proposal,out long credit,out long debit,out error))return false;
        cents=debit-credit;return true;
    }
    public bool TryApplyWorkshopSurface(string role,string finishId,out string error)
    {
        if(!TryGetWorkshopSurface(role,finishId,out var patch,out _,out _,out error))return false;
        var current=coordinator.Session.Draft.surfaces.Find(p=>p.surfacePatchId==patch.surfacePatchId);
        if(current!=null && current.finishDefinitionId==patch.finishDefinitionId && current.SkirtingHeight==patch.SkirtingHeight && SameBoundary(current.fallbackBoundary,patch.fallbackBoundary))return true;
        ClearWorkshopSurfacePreview();
        if(!coordinator.TryExecute(new BistroBuilderApplySurfaceFinishCommand(patch),out _,out error))return false;
        RefreshAfterDraftMutation("Acabado preparado. Aplica los cambios para confirmar el coste.");return true;
    }
    static bool SameBoundary(List<Vector2> a,List<Vector2> b)
    {if(a.Count!=b.Count)return false;for(int i=0;i<a.Count;i++)if(a[i]!=b[i])return false;return true;}
    public bool TryPreviewWorkshopSurface(string role,string finishId,out string error)
    {
        if(!TryGetWorkshopSurface(role,finishId,out var patch,out _,out _,out error)){ClearWorkshopSurfacePreview();return false;}
        string key=WorkshopSessionId+"|"+DraftRevision+"|"+patch.surfacePatchId.Value+"|"+finishId;
        if(workshopSurfaceKey==key && workshopSurfacePreview!=null){TryRefreshSelectedRoomFloorFinishPreview(out _);return true;}
        ClearWorkshopSurfacePreview();
        foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if (renderer.name == "SurfaceFinish_" + patch.surfacePatchId.Value)
                foreach (var surface in renderer.GetComponentsInChildren<MeshRenderer>())
                {
                    workshopHiddenFinishes[surface] = surface.enabled;
                    surface.enabled = false;
                }
        workshopSurfacePreview=new GameObject("WorkshopSurfacePreview");workshopSurfacePreview.transform.SetParent(transform,false);
        var projection=WorkshopSurfaceDocument();projection.surfaces.RemoveAll(p=>p.surfacePatchId==patch.surfacePatchId);projection.surfaces.Add(patch);
        BistroBuilderSurfaceFinishVisuals.Build(workshopSurfacePreview.transform,projection,patch.surfacePatchId);
        workshopSurfaceKey=key;TryRefreshSelectedRoomFloorFinishPreview(out _);return true;
    }
    public void ClearWorkshopSurfacePreview()
    {
        foreach(var pair in workshopHiddenFinishes)if(pair.Key!=null)pair.Key.enabled=pair.Value;workshopHiddenFinishes.Clear();
        if(workshopSurfacePreview!=null)
        {workshopSurfacePreview.SetActive(false);foreach(var filter in workshopSurfacePreview.GetComponentsInChildren<MeshFilter>())if(filter.sharedMesh!=null)Destroy(filter.sharedMesh);Destroy(workshopSurfacePreview);}
        workshopSurfacePreview=null;workshopSurfaceKey=null;
    }
    public bool TryGetWorkshopDraftCost(out long cents,out string error)
    {
        cents=0;error=string.Empty;if(coordinator==null||!coordinator.HasSession)return true;
        var gateway=FindFirstObjectByType<BistroBuilderEditFinanceGateway>();if(gateway==null){error="Presupuesto no disponible.";return false;}
        if(!gateway.TryQuoteProposal(BistroBuilderEditEconomicProposalBuilder.Build(coordinator.Session),out long credit,out long debit,out error))return false;
        cents=debit-credit;
        var renovation=FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>();
        if(renovation!=null && renovation.IsActive && renovation.TryGetSnapshot(out var snapshot,out _))cents=snapshot.totalSignedCostCents;
        return true;
    }
    BistroBuilderEditDocument WorkshopSurfaceDocument()=>BistroBuilderSurfaceCoverage.WithPremises(coordinator.Session.Draft,coordinator.Session.PremisesBoundaryWalls,coordinator.Session.PremisesBoundaryOpenings);
    public float WorkshopPremisesArea()
    {
        if(!EnsureSession(out _))return 0;var boundary=new List<Vector2>();foreach(var wall in coordinator.Session.PremisesBoundaryWalls)boundary.Add(wall.axisStart);return boundary.Count>=3?BistroBuilderSurfaceCoverage.PolygonArea(boundary):0;
    }
    public bool TryQuoteWorkshopPreview(string role,string finishId,out long cents,out string error)
    {
        cents=0;if(!TryGetWorkshopSurface(role,finishId,out var patch,out float area,out _,out error))return false;
        var proposal=BistroBuilderEditEconomicProposalBuilder.Build(coordinator.Session);
        proposal.lines.RemoveAll(line=>line.entityId==patch.surfacePatchId);
        var baseline=coordinator.Session.Baseline.surfaces.Find(s=>s.surfacePatchId==patch.surfacePatchId);
        if(baseline==null || baseline.finishDefinitionId!=finishId || baseline.SkirtingHeight!=patch.SkirtingHeight || !SameBoundary(baseline.fallbackBoundary,patch.fallbackBoundary))
            proposal.lines.Add(new BistroBuilderEditEconomicLine{entityId=patch.surfacePatchId,definitionId=finishId,quantity=1,area=area,length=role=="skirting"?area/patch.SkirtingHeight:0,kind=baseline==null?BistroBuilderEditEconomicChangeKind.Added:BistroBuilderEditEconomicChangeKind.Modified});
        var gateway=FindFirstObjectByType<BistroBuilderEditFinanceGateway>();
        if(gateway==null){error="La pasarela financiera no está disponible.";return false;}
        if(!gateway.TryQuoteProposal(proposal,out long credit,out long debit,out error))return false;
        cents=debit-credit;
        var renovation=FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>();
        if(renovation!=null && renovation.IsActive && renovation.TryGetSnapshot(out var snapshot,out _))cents+=snapshot.placementSignedCostCents;
        return true;
    }
}
