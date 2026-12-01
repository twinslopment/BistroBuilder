using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class BistroBuilderConstructionAuthoringRuntimeTool
{
    BistroBuilderEditRuntimeCoordinator workshopEventSource;
    bool workshopProjectionDirty;
    GameObject workshopDraftSurfaces;
    readonly Dictionary<Renderer,bool> workshopHiddenCommittedSurfaces=new Dictionary<Renderer,bool>();
    void EnsureWorkshopSurfaceHooks()
    {
        if(workshopEventSource==coordinator)return;
        if(workshopEventSource!=null){workshopEventSource.SessionChanged-=OnWorkshopDocumentChanged;workshopEventSource.CommandExecuted-=OnWorkshopCommand;workshopEventSource.CommandUndone-=OnWorkshopCommand;workshopEventSource.CommandRedone-=OnWorkshopCommand;}
        workshopEventSource=coordinator;
        if(workshopEventSource!=null){workshopEventSource.SessionChanged+=OnWorkshopDocumentChanged;workshopEventSource.CommandExecuted+=OnWorkshopCommand;workshopEventSource.CommandUndone+=OnWorkshopCommand;workshopEventSource.CommandRedone+=OnWorkshopCommand;}
    }
    void StopWorkshopSurfaceHooks()
    {
        if(workshopEventSource!=null){workshopEventSource.SessionChanged-=OnWorkshopDocumentChanged;workshopEventSource.CommandExecuted-=OnWorkshopCommand;workshopEventSource.CommandUndone-=OnWorkshopCommand;workshopEventSource.CommandRedone-=OnWorkshopCommand;}
        workshopEventSource=null;workshopProjectionDirty=false;ClearWorkshopSurfacePreview();ClearWorkshopDraftSurfaces();
    }
    void OnWorkshopDocumentChanged()=>workshopProjectionDirty=true;
    void OnWorkshopCommand(IBistroBuilderEditCommand command)=>workshopProjectionDirty=true;
    void LateUpdate()
    {
        if(!workshopProjectionDirty)return;workshopProjectionDirty=false;
        if(coordinator!=null && coordinator.HasSession)RefreshAfterDraftMutation(null);
        else{ClearWorkshopSurfacePreview();ClearWorkshopDraftSurfaces();ClearDraftOverlay();}
    }
    void RefreshWorkshopDraftSurfaces()
    {
        workshopProjectionDirty=false;ClearWorkshopSurfacePreview();ClearWorkshopDraftSurfaces();
        if(coordinator==null || !coordinator.HasSession || !coordinator.IsDirty || coordinator.Session.Draft.surfaces.Count==0)return;
        if(architectureMaterializer!=null)
            foreach(var renderer in architectureMaterializer.GetComponentsInChildren<MeshRenderer>())
                if(renderer.name.StartsWith("SurfaceFinish_",StringComparison.Ordinal))
                {workshopHiddenCommittedSurfaces[renderer]=renderer.enabled;renderer.enabled=false;}
        workshopDraftSurfaces=new GameObject("WorkshopDraftSurfaceProjection");workshopDraftSurfaces.transform.SetParent(transform,false);
        BistroBuilderSurfaceFinishVisuals.Build(workshopDraftSurfaces.transform,WorkshopSurfaceDocument());
    }
    void ClearWorkshopDraftSurfaces()
    {
        foreach(var pair in workshopHiddenCommittedSurfaces)if(pair.Key!=null)pair.Key.enabled=pair.Value;workshopHiddenCommittedSurfaces.Clear();
        if(workshopDraftSurfaces==null)return;workshopDraftSurfaces.SetActive(false);
        foreach(var filter in workshopDraftSurfaces.GetComponentsInChildren<MeshFilter>())if(filter.sharedMesh!=null)Destroy(filter.sharedMesh);
        Destroy(workshopDraftSurfaces);workshopDraftSurfaces=null;
    }
}
