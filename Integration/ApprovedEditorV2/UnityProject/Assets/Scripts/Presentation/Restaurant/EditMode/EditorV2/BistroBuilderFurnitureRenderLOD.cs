using UnityEngine;
using BistroBuilder.FurnitureFinishes;

/// <summary>Presentation only: reuse native Mesh LOD, without extra colliders, subjects or saved data.</summary>
public sealed class BistroBuilderFurnitureRenderLOD : MonoBehaviour
{
    BistroBuilderFurnitureRenderLibrary library;
    RestaurantPlaceableRegistry registry;
    RestaurantPlaceableLifecycleService lifecycle;
    float nextResolve;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Install()=>new GameObject("Furniture render LOD").AddComponent<BistroBuilderFurnitureRenderLOD>();
    void Awake()=>library=Resources.Load<BistroBuilderFurnitureRenderLibrary>("BistroBuilder/Rendering/FurnitureRenderLibrary");
    void Update()
    {
        if(Time.unscaledTime<nextResolve)return;
        nextResolve=Time.unscaledTime+1;
        if(lifecycle==null){lifecycle=FindFirstObjectByType<RestaurantPlaceableLifecycleService>();if(lifecycle!=null)lifecycle.ProvisionalInstanceCreated+=Apply;}
        if(registry!=null)return;
        registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();if(registry==null)return;
        registry.PlaceableRegistered+=Apply;
        foreach(var item in registry.RegisteredPlaceables)Apply(item);
    }
    void Apply(RestaurantPlaceableObject item)
    {
        if(item==null)return;
        BistroBuilderPublishedVisualBindings.RestoreInstance(item);
        if (item.ItemDefinition?.HasFixedOriginalAppearance == true)
        {
            foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>(true))
                renderer.forceMeshLod = 0;
            var profile = item.ItemDefinition.FinishProfile;
            var binding = item.GetComponent<FurnitureFinishRuntimeBinding>() ?? item.gameObject.AddComponent<FurnitureFinishRuntimeBinding>();
            binding.ApplyConfiguration(profile, FurnitureFinishConfiguration.Default(profile), out _);
            return;
        }
        foreach(var filter in item.GetComponentsInChildren<MeshFilter>(true))
        {
            var visual=library!=null?library.Find(filter.sharedMesh):null;if(visual==null)continue;
            // MeshCollider and canonical footprint continue referencing their original geometry.
            filter.sharedMesh=visual;
            var renderer=filter.GetComponent<MeshRenderer>();if(renderer!=null)renderer.forceMeshLod=-1;
        }
    }
    void OnDestroy(){if(registry!=null)registry.PlaceableRegistered-=Apply;if(lifecycle!=null)lifecycle.ProvisionalInstanceCreated-=Apply;}
}
