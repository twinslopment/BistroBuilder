using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class BistroBuilderWaiterServicePlayTests
{
    public static void RunHandsBefore() { SessionState.SetString("BB.WaiterHands.Output", "output/WaiterHands_20261021/Baseline"); Run(); }
    public static void RunHandsAfter() { SessionState.SetString("BB.WaiterHands.Output", "output/WaiterHands_20261021/After"); Run(); }
    public static void RunHandsValidation() { SessionState.SetString("BB.WaiterHands.Output", "output/WaiterHands_20261021/FinalValidation"); Run(); }
    private const string ProbeScene = "Assets/Scenes/WaiterService_Review.unity";
    static BistroBuilderWaiterServicePlayTests()
    {
        EditorApplication.update += () =>
        {
            if (EditorApplication.isPlaying && (UnityEngine.Object.FindFirstObjectByType<BistroBuilderWaiterServicePlayProbe>() != null || UnityEngine.Object.FindFirstObjectByType<BistroBuilderWaiterServiceFlowProbe>() != null || UnityEngine.Object.FindFirstObjectByType<BistroBuilderWaiterComparisonProbe>() != null))
            {
                if (EditorApplication.isPaused) EditorApplication.isPaused = false;
                EditorApplication.QueuePlayerLoopUpdate();
            }
        };
    }

    [MenuItem("Bistro Builder/Waiters/Run real Play Mode service tests")]
    public static void Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceInstaller.ProfilePath);
        var catalog = AssetDatabase.LoadAssetAtPath<BistroBuilderMotionRecipeCatalog>("Assets/Data/Animation/V1/BistroBuilderMotionRecipeCatalog.asset");
        var systems = new GameObject("ServiceRuntime");
        var service = systems.AddComponent<BistroBuilderCharacterAnimationServiceV1>();
        service.ConfigureForEditor(catalog, null);
        var actor = new GameObject("Waiter");
        actor.AddComponent<Waiter>();
        actor.AddComponent<WaiterMovementView>();
        var presenter = actor.AddComponent<BistroBuilderWaiterServicePresentation>();
        var serialized = new SerializedObject(presenter);
        serialized.FindProperty("profile").objectReferenceValue = profile;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var tableObject = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Restaurant/Furniture/Table_Basic.prefab"));
        tableObject.transform.position = new Vector3(1.5f, 0.55f, 0.50f);
        tableObject.transform.localScale = new Vector3(0.6f, 1.1f, 0.6f);
        var stateView = tableObject.GetComponent<TableStateView>(); if (stateView != null) stateView.enabled = false;
        var tableMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.25f, 0.15f, 0.075f) };
        tableObject.GetComponent<Renderer>().sharedMaterial = tableMaterial;
        BistroBuilderWaiterServiceInstaller.EnsureTransferDescriptor(tableObject, tableObject.GetComponent<RestaurantTable>().WaiterServicePoint);
        var pass = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pass.name = "ServicePass"; pass.transform.position = new Vector3(0f, 0.55f, 0.55f); pass.transform.localScale = new Vector3(0.44f, 1.1f, 0.3f);
        var approach = new GameObject("ConfiguredPassApproach").transform;
        approach.SetParent(pass.transform); approach.position = new Vector3(-0.6f, 0f, 0.1f);
        BistroBuilderWaiterServiceInstaller.EnsureTransferDescriptor(pass, approach);
        var light = new GameObject("KeyLight").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.7f; light.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.position = Vector3.down * 0.025f;
        floor.transform.localScale = Vector3.one * 0.6f;
        var floorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.19f, 0.20f, 0.22f) };
        floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
        RenderSettings.ambientLight = Color.gray;
        var camera = new GameObject("ReviewCamera").AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 1.45f;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.12f, 0.14f, 0.17f);
        var probe = new GameObject("ServiceProbe").AddComponent<BistroBuilderWaiterServicePlayProbe>();
        probe.Profile = profile; probe.Catalog = catalog; probe.ReviewCamera = camera;
        string handsOutput = SessionState.GetString("BB.WaiterHands.Output", string.Empty);
        if (!string.IsNullOrEmpty(handsOutput))
        {
            probe.Output = handsOutput;
            if (handsOutput.EndsWith("FinalValidation", StringComparison.Ordinal)) probe.RecordFrames = false;
            // Catalog furniture, identical for the two captures, with its original authored mesh and materials.
            var chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Restaurant/Generated/Furniture/SillaBistroDeMadera.prefab");
            if (chairPrefab != null)
            {
                var chair = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
                chair.transform.SetPositionAndRotation(new Vector3(1.55f, 0f, 1.2f), Quaternion.Euler(0f, 180f, 0f));
            }
            SessionState.EraseString("BB.WaiterHands.Output");
        }
        EditorSceneManager.SaveScene(scene, ProbeScene);
        SessionState.SetBool("BB.WaiterService.PlayProbe", true);
        EditorApplication.EnterPlaymode();
    }

    public static void RunFullFlow()
    {
        SessionState.SetBool("BB.WaiterService.FullFlowProbe", true);
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        new GameObject("FullServiceFlowProbe").AddComponent<BistroBuilderWaiterServiceFlowProbe>();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/__WaiterService_FullFlowTest.unity", true);
        EditorSceneManager.OpenScene("Assets/Scenes/__WaiterService_FullFlowTest.unity");
        EditorApplication.EnterPlaymode();
    }

    public static void RunHandsFullFlow()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        var probe = new GameObject("FullServiceFlowProbe").AddComponent<BistroBuilderWaiterServiceFlowProbe>();
        probe.Report = "output/WaiterHands_20261021/FullServiceFlowTests.txt";
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/__WaiterService_FullFlowTest.unity", true);
        EditorSceneManager.OpenScene("Assets/Scenes/__WaiterService_FullFlowTest.unity");
        EditorApplication.EnterPlaymode();
    }

    public static void RunComparison()
    {
        const string beforePath = "Assets/Art/Characters/MeshyWaiter/Waiter_Before.fbx";
        AssetDatabase.ImportAsset(beforePath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (ModelImporter)AssetImporter.GetAtPath(beforePath);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = true;
        importer.SaveAndReimport();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var before = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(beforePath));
        before.transform.position = Vector3.zero;
        var beforeAnimator = before.GetComponent<Animator>(); if (beforeAnimator != null) beforeAnimator.enabled = false;
        var material = AssetDatabase.LoadAssetAtPath<Material>(BistroBuilderWaiterServiceInstaller.Root + "/MeshyWaiter.mat");
        foreach (var renderer in before.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.sharedMaterial = material;
        AnimationClip beforeClip = null;
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(beforePath))
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) { beforeClip = clip; break; }
        if (beforeClip == null) throw new InvalidOperationException("Previous gait clip is missing.");
        var afterObject = new GameObject("After");
        var after = afterObject.AddComponent<Waiter>();
        afterObject.AddComponent<WaiterMovementView>();
        var presenter = afterObject.AddComponent<BistroBuilderWaiterServicePresentation>();
        var serialized = new SerializedObject(presenter);
        serialized.FindProperty("profile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceInstaller.ProfilePath);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var camera = new GameObject("ComparisonCamera").AddComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 1.12f;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.13f, 0.15f, 0.18f);
        var light = new GameObject("Light").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.7f;
        light.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
        RenderSettings.ambientLight = Color.gray;
        var probe = new GameObject("ComparisonProbe").AddComponent<BistroBuilderWaiterComparisonProbe>();
        probe.Before = before; probe.BeforeClip = beforeClip; probe.After = after; probe.ReviewCamera = camera;
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/__WaiterService_Comparison.unity");
        EditorApplication.EnterPlaymode();
    }
}
