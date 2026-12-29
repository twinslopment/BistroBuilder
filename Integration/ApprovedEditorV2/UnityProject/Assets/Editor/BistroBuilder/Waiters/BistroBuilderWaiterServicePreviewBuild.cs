using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Standalone review build of the current Prototype_Restaurant scene, with the installed
/// waiter service, for visual inspection only. Not the approved/shippable build pipeline.</summary>
public static class BistroBuilderWaiterServicePreviewBuild
{
    const string Scene = "Assets/Scenes/Prototype_Restaurant.unity";

    [MenuItem("Bistro Builder/Waiters/Build waiter preview (batch)")]
    public static void Run()
    {
        try
        {
            if (!BistroBuilderWaiterRealPropsInstaller.Validate()) throw new InvalidOperationException("La build de prueba usa piezas provisionales en vez de los modelos reales.");
            BistroBuilderBuildMeshLods.EnableWaiterLods();
            BistroBuilderWaiterMocapInstaller.EnsureForBuild();
            EditorSceneManager.OpenScene(Scene);
            // Ensures the V1 animation engine (service + bootstrap) is instantiated in the scene before
            // building; the waiter service installer authors the recipes/catalog but never did this step,
            // so every certified gesture (Pickup/Serve/etc.) would otherwise fail silently at runtime.
            BistroBuilderAnimationSystemInstaller.Install();
            string repo = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../.."));
            string output = Path.Combine(repo, "Builds/BistroBuilder_Camarero_0.28.60");
            Directory.CreateDirectory(output);

            PlayerSettings.companyName = "BistroBuilder";
            PlayerSettings.productName = "BistroBuilderWaiterPreview";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            // Para medir cpu frente a gpu en la build de prueba (FrameTimingManager).
            PlayerSettings.enableFrameTimingStats = true;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = Path.Combine(output, "BistroBuilderWaiterPreview.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4
            });

            bool success = report.summary.result == BuildResult.Succeeded;
            Debug.Log("WAITER_PREVIEW_BUILD|" + (success ? "PASS" : "FAIL") + "|" + output);
            EditorApplication.Exit(success ? 0 : 1);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }
}
