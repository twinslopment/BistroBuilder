using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>The waiter service installer builds the profile, the 9 authored "waiter.service.*" Motion
/// Recipes and registers them in the shared catalog, but never instantiates the V1 animation engine
/// itself (BistroBuilderCharacterAnimationServiceV1 / BistroBuilderAnimationRuntimeBootstrapV1) anywhere
/// in the scene. Without that orchestrator every certified gesture (Pickup/Serve/etc.) silently fails
/// with "Animation V1 service is missing." This installer adds the missing piece, reusing the catalog
/// and recipes the other installer already authored. Idempotent: safe to run again.</summary>
public static class BistroBuilderAnimationSystemInstaller
{
    private const string Prototype = "Assets/Scenes/Prototype_Restaurant.unity";
    private const string CatalogPath = "Assets/Data/Animation/V1/BistroBuilderMotionRecipeCatalog.asset";

    [MenuItem("Bistro Builder/Waiters/Install animation V1 engine in scene")]
    public static void Install()
    {
        var scene = EditorSceneManager.OpenScene(Prototype);
        var catalog = AssetDatabase.LoadAssetAtPath<BistroBuilderMotionRecipeCatalog>(CatalogPath);
        if (catalog == null)
        {
            Debug.LogError("ANIMATION_V1_INSTALL|FAIL|Motion Recipe Catalog not found at " + CatalogPath);
            EditorApplication.Exit(1);
            return;
        }
        if (!catalog.ValidateConfiguration(out string catalogError))
        {
            Debug.LogError("ANIMATION_V1_INSTALL|FAIL|Catalog invalid: " + catalogError);
            EditorApplication.Exit(1);
            return;
        }

        var existingService = Object.FindFirstObjectByType<BistroBuilderCharacterAnimationServiceV1>();
        var host = existingService != null ? existingService.gameObject : new GameObject("BB_AnimationSystemV1");

        var service = host.GetComponent<BistroBuilderCharacterAnimationServiceV1>();
        if (service == null) service = host.AddComponent<BistroBuilderCharacterAnimationServiceV1>();
        service.ConfigureForEditor(catalog, null);
        EditorUtility.SetDirty(service);

        var bootstrap = host.GetComponent<BistroBuilderAnimationRuntimeBootstrapV1>();
        if (bootstrap == null) bootstrap = host.AddComponent<BistroBuilderAnimationRuntimeBootstrapV1>();
        bootstrap.ConfigureForEditor(service, 0.5f);
        EditorUtility.SetDirty(bootstrap);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ANIMATION_V1_INSTALL|PASS|host=" + host.name + "|recipes=" + catalog.Recipes.Count);
    }
}
