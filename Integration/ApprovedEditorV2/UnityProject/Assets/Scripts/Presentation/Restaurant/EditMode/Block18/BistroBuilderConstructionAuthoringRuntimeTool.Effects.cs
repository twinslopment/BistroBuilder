using System.Collections.Generic;
using BistroBuilder.ConstructionAuthoring;
using UnityEngine;

public sealed partial class BistroBuilderConstructionAuthoringRuntimeTool
{
    public BistroBuilderConstructionEffects ConstructionEffects{get;private set;}
    readonly List<Renderer> effectTargets=new List<Renderer>(8);
    void EnsureConstructionEffects()
    {
        if(!BistroBuilderConstructionEffects.Requested||ConstructionEffects!=null)return;
        ConstructionEffects=gameObject.AddComponent<BistroBuilderConstructionEffects>();
        // The UI canvas is populated after this tool awakens; selector creation is deferred.
        StartCoroutine(ConfigureConstructionEffects());
    }
    System.Collections.IEnumerator ConfigureConstructionEffects()
    {
        for(int i=0;i<155;i++)yield return null;
        ConstructionEffects.Configure(this);
    }
    bool RenderConstructionEffect()
    {
        if(ConstructionEffects==null||!ConstructionEffects.Ready)return false;
        bool compatible=gesture.Kind==ConstructionGestureKind.Wall||gesture.Kind==ConstructionGestureKind.Rectangle;
        if(!ConstructionEffects.EffectsEnabled||!compatible||gesture.State!=ConstructionGestureState.Ready||gesture.PreviewWalls.Count==0)
        {ConstructionEffects.ClearGhost();return false;}
        ConstructionEffects.Preview(gesture.PreviewWalls,wallHeight,wallThickness);
        universalPreviewService?.ClearOwner(BistroBuilderUniversalPreviewService.ConstructionOwner);HideUnusedPreviewLines(0);return true;
    }
    void PlayConstructionEffect(WallPose[] poses)
    {
        if(ConstructionEffects==null||!ConstructionEffects.Ready||!ConstructionEffects.EffectsEnabled||poses==null||poses.Length==0)return;
        effectTargets.Clear();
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
        }
        ConstructionEffects.Confirm(poses,wallHeight,wallThickness,effectTargets);
    }
}
