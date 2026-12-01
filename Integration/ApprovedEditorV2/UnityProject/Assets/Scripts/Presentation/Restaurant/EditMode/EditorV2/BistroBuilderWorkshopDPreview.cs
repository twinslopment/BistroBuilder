using System;
using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>Opt-in entry for the review launcher; normal game startup is unchanged.</summary>
public sealed class BistroBuilderWorkshopDPreview : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(Environment.GetCommandLineArgs().Contains("-bb-workshop-d-preview"))new GameObject("__WorkshopDPreview").AddComponent<BistroBuilderWorkshopDPreview>();}
    IEnumerator Start()
    {
        for(int i=0;i<30;i++)yield return null;
        var editing=FindFirstObjectByType<RestaurantEditModeService>();var catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        if(editing==null||catalog==null)yield break;
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        if(editing.IsEditModeActive||editing.TryEnterEditMode(out _,out _))catalog.SelectSection(RestaurantEditCatalogSection.Walls);
        Destroy(gameObject);
    }
}
