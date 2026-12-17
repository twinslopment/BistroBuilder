using System.Collections.Generic;
using BistroBuilder.ConstructionAuthoring;
using UnityEngine;

public sealed partial class BistroBuilderConstructionAuthoringRuntimeTool
{
    public BistroBuilderConstructionEffects ConstructionEffects{get;private set;}
    readonly List<Renderer> effectTargets=new List<Renderer>(8);
    void EnsureConstructionEffects()
    {
        if (ConstructionEffects != null || editModeService == null || !editModeService.IsEditModeActive ||
            mode == BistroBuilderConstructionRuntimeMode.Furniture)
            return;

        ConstructionEffects = gameObject.AddComponent<BistroBuilderConstructionEffects>();
        ConstructionEffects.Configure(this);
    }
    bool RenderConstructionEffect()
    {
        if(ConstructionEffects==null||!ConstructionEffects.Ready)return false;
        bool compatible=gesture.Kind==ConstructionGestureKind.Wall||gesture.Kind==ConstructionGestureKind.Rectangle;
        if(!ConstructionEffects.EffectsEnabled||!compatible||gesture.State!=ConstructionGestureState.Ready||gesture.PreviewVisibleWalls.Count==0)
        {ConstructionEffects.ClearGhost();return false;}
        ConstructionEffects.Preview(gesture.PreviewVisibleWalls,wallHeight,wallThickness);
        return true;
    }
    void PlayConstructionEffect(WallPose[] poses)
    {
        if(ConstructionEffects==null||!ConstructionEffects.Ready||!ConstructionEffects.EffectsEnabled||poses==null||poses.Length==0)return;
        effectTargets.Clear();
        var draftFinishes = workshopDraftSurfaces != null
            ? workshopDraftSurfaces.GetComponentsInChildren<MeshRenderer>() : System.Array.Empty<MeshRenderer>();
        var draft=coordinator?.Session?.Draft;
        if(draft!=null&&draftWallVisualRoot!=null)foreach(var wall in draft.walls)
        {
            bool matches=false;
            for(int i=0;i<poses.Length;i++)
                if((ConstructionGeometry.Same(wall.axisStart,poses[i].Start)&&ConstructionGeometry.Same(wall.axisEnd,poses[i].End))||
                   (ConstructionGeometry.Same(wall.axisEnd,poses[i].Start)&&ConstructionGeometry.Same(wall.axisStart,poses[i].End))){matches=true;break;}
            if(!matches)continue;
            var visual=draftWallVisualRoot.Find("DraftWall3D_"+wall.wallId.Value);
            if(visual!=null)effectTargets.AddRange(visual.GetComponentsInChildren<Renderer>());
            string suffix = BistroBuilderPerimeterFinishProjection.WallSuffix(wall.wallId);
            foreach (var finish in draftFinishes)
                if (finish.name.EndsWith(suffix, System.StringComparison.Ordinal)) effectTargets.Add(finish);
        }
        ConstructionEffects.Confirm(poses,wallHeight,wallThickness,effectTargets);
    }
}
