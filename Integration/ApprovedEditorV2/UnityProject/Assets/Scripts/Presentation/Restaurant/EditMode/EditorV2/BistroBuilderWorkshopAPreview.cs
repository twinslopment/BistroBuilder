using System;
using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>Opt-in review startup; production commands and persisted data remain unchanged.</summary>
public sealed class BistroBuilderWorkshopAPreview : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
    {if(Environment.GetCommandLineArgs().Contains("-bb-workshop-a-preview"))new GameObject("__WorkshopAPreview").AddComponent<BistroBuilderWorkshopAPreview>();}
    IEnumerator Start()
    {
        for(int i=0;i<150;i++)yield return null;
        var catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        if(catalog!=null)
        {
            catalog.SelectSection(RestaurantEditCatalogSection.Walls);
            catalog.GetComponent<RestaurantArchitectureCatalogPanel>()?.SelectById("wall-interior");
        }
        Destroy(gameObject);
    }
}
