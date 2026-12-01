using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Review build with the new "Caliza perla" floor finish. Same scene and setup as the
/// waiter preview build; it also bakes only this finish's catalog photograph.</summary>
public static class BistroBuilderFloorPearlstonePreviewBuild
{
    const string Scene = "Assets/Scenes/Prototype_Restaurant.unity";
    const string FinishId = "finish.floor.pearlstone";
    static readonly string[] AuthoredFloors = { "finish.floor.pearlstone", "finish.floor.oak_whitewashed", "finish.floor.oak_fluted", "finish.floor.oak_strips", "finish.floor.oak_grooved", "finish.floor.oak_rustic" };

    [MenuItem("Bistro Builder/Edit Mode/Build Caliza perla preview (batch)")]
    public static void Run() => Build(false);

    /// <summary>Fast rebuild: recompiles only the code and reuses the 1.9 GB of data from the
    /// last full build (Unity "scripts only"). Needs a previous full development build.</summary>
    public static void RunScriptsOnly() => Build(true);

    static void Build(bool scriptsOnly)
    {
        try
        {
            AssetDatabase.Refresh();
            var library = BistroBuilderSurfaceLibrary.Load();
            var finish = library != null ? library.Find(FinishId) : null;
            if (finish == null || finish.material == null || finish.swatch == null || !finish.Supports("floor"))
                throw new InvalidOperationException("Caliza perla floor finish is not published correctly.");
            var map = finish.material.GetTexture("_BaseMap");
            var bump = finish.material.GetTexture("_BumpMap");
            Debug.Log("FLOOR_PEARLSTONE|LABEL=" + finish.label + "|BASEMAP=" + (map != null ? map.width + "x" + map.height : "null")
                + "|NORMAL=" + (bump != null) + "|TILING=" + finish.material.GetTextureScale("_BaseMap"));
            // Same domain self-test the project already uses (Workshop D): finishes, costs, undo/redo,
            // floor layering and the new wall trim. Any failure stops the build with its label in the log.
            BistroBuilderWorkshopDSelfTest.Run();
            Debug.Log("FLOOR_PEARLSTONE_TESTS|PASS");
            if (!scriptsOnly)
                foreach (string id in AuthoredFloors)
                {
                    var authored = library.Find(id);
                    if (authored == null || authored.material == null || authored.swatch == null || authored.material.GetTexture("_BumpMap") == null)
                        throw new InvalidOperationException("Authored floor finish is not published correctly: " + id);
                    // Bake once: rendering six 2048 px vignettes in the same process as the player
                    // build exhausted memory on 19/11. Existing photographs are reused.
                    string photo = "Assets/Resources/BistroBuilder/Construction/WorkshopD/Photography/" + BistroBuilderWorkshopStage.PublishedKey("wall-interior", "floor", authored) + ".png";
                    if (!File.Exists(photo)) BakePhotograph(authored);
                }

            // Free everything the tests and photographs loaded before the memory-heavy player build.
            EditorUtility.UnloadUnusedAssetsImmediate(true);
            GC.Collect();
            EditorSceneManager.OpenScene(Scene);
            BistroBuilderAnimationSystemInstaller.Install();
            string repo = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../.."));
            string output = Path.Combine(repo, "Builds/BistroBuilder_SueloCalizaPerla_20261118");
            Directory.CreateDirectory(output);
            string marker = Path.Combine(output, "build_completa_desarrollo.txt");
            if (scriptsOnly && !File.Exists(marker))
                throw new InvalidOperationException("La compilacion rapida necesita antes una compilacion completa (COMPILAR_BUILD_SUELO_CALIZA.cmd).");

            PlayerSettings.companyName = "BistroBuilder";
            PlayerSettings.productName = "BistroBuilderSueloCaliza";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = Path.Combine(output, "BistroBuilderSueloCaliza.exe"),
                target = BuildTarget.StandaloneWindows64,
                // Development build so that later "scripts only" rebuilds can reuse its data.
                options = BuildOptions.CompressWithLz4 | BuildOptions.Development | (scriptsOnly ? BuildOptions.BuildScriptsOnly : BuildOptions.None)
            });
            bool success = report.summary.result == BuildResult.Succeeded;
            if (success && !scriptsOnly) File.WriteAllText(marker, DateTime.Now.ToString("s"));
            Debug.Log("FLOOR_PEARLSTONE_BUILD_MODE|" + (scriptsOnly ? "SOLO_CODIGO" : "COMPLETA") + "|" + report.summary.totalTime);
            Debug.Log("FLOOR_PEARLSTONE_BUILD|" + (success ? "PASS" : "FAIL") + "|" + output);
            EditorApplication.Exit(success ? 0 : 1);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static void BakePhotograph(BistroBuilderSurfaceLibrary.Finish finish)
    {
        // Optional: without it the game renders this vignette at runtime instead.
        try
        {
            const string folder = "Assets/Resources/BistroBuilder/Construction/WorkshopD/Photography";
            string path = folder + "/" + BistroBuilderWorkshopStage.PublishedKey("wall-interior", "floor", finish) + ".png";
            var sprite = BistroBuilderWorkshopStage.Bake("wall-interior", "floor", finish, 2.5f, 4);
            try { File.WriteAllBytes(path, sprite.texture.EncodeToPNG()); }
            finally { UnityEngine.Object.DestroyImmediate(sprite.texture); UnityEngine.Object.DestroyImmediate(sprite); }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 2048; importer.mipmapEnabled = true; importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            importer.isReadable = false; importer.sRGBTexture = true; importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.compressionQuality = 100; importer.filterMode = FilterMode.Trilinear; importer.anisoLevel = 2; importer.wrapMode = TextureWrapMode.Clamp;
            var windows = importer.GetPlatformTextureSettings("Standalone"); windows.overridden = true; windows.format = TextureImporterFormat.BC7;
            windows.maxTextureSize = 2048; windows.compressionQuality = 100; importer.SetPlatformTextureSettings(windows);
            importer.SaveAndReimport();
            Debug.Log("FLOOR_PEARLSTONE_PHOTO=PASS|" + path);
        }
        catch (Exception error) { Debug.LogWarning("FLOOR_PEARLSTONE_PHOTO=SKIPPED|" + error.Message); }
    }
}
