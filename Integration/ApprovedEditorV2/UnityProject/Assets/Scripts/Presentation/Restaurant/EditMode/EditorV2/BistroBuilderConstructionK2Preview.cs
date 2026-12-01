using System;
using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>Opt-in review entrypoint. Selector replays never change the document or spend money.</summary>
public sealed class BistroBuilderConstructionK2Preview : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(Environment.GetCommandLineArgs().Contains("-bb-effects-k2-preview"))
            new GameObject("__K2NativePreview").AddComponent<BistroBuilderConstructionK2Preview>();
    }
    IEnumerator Start()
    {
        for(int i=0;i<200;i++)yield return null;
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var editing=FindFirstObjectByType<RestaurantEditModeService>();
        var catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        if(editing==null||catalog==null||tool==null)yield break;
        if(!editing.IsEditModeActive&&!editing.TryEnterEditMode(out _,out _))yield break;
        catalog.SelectSection(RestaurantEditCatalogSection.Walls);
        for(int i=0;i<8;i++)yield return null;
        catalog.GetComponent<RestaurantArchitectureCatalogPanel>().SelectById("wall-interior");
        tool.ConstructionEffects.Select(4);
        tool.ConstructionEffects.Replay(false);
        Destroy(gameObject);
    }
}

