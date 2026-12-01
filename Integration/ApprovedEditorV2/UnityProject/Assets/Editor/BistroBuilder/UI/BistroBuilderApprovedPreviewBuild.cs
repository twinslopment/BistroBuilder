using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.UI;

// This builder deliberately refuses the old project's scene, even though it has
// the same filename. Verify contents and the approved opening flow before build.
[InitializeOnLoad]
public static class BistroBuilderApprovedPreviewBuild
{
    const string Armed="BB.ApprovedBase.Build";
    const string SceneHash="6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4";
    const string ReleaseDirectory = "BistroBuilder_TilosClima_20261130";
    const string ReleaseVersion = "0.28.23-tilos-clima.20261130";
    static string ApprovedScene=>Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-approved-scene-snapshot")>=0?"Assets/UIReviewSnapshot/Prototype_Restaurant.unity":"Assets/Scenes/Prototype_Restaurant.unity";
    static BistroBuilderApprovedPreviewBuild(){if(SessionState.GetBool(Armed,false))EditorApplication.update+=Ready;}
    public static void Run()
    {
        Directory.SetCurrentDirectory(Path.GetDirectoryName(Application.dataPath));
        RequireApprovedBase();
        // These thin SVG strokes must not be compressed, mipmapped or resampled
        // from a glow-baked atlas. Native variants render at one texel per pixel.
        foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/BistroBuilder/UI/TopbarV21"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid);
            if(!(AssetImporter.GetAtPath(path) is TextureImporter texture))continue;
            bool native=path.Contains("/Native/");
            var filter=native?FilterMode.Point:FilterMode.Bilinear;
            if(texture.textureCompression==TextureImporterCompression.Uncompressed&&!texture.mipmapEnabled&&texture.filterMode==filter)continue;
            texture.textureCompression=TextureImporterCompression.Uncompressed;texture.mipmapEnabled=false;
            texture.filterMode=filter;texture.npotScale=TextureImporterNPOTScale.None;
            texture.textureType=TextureImporterType.Sprite;texture.spriteImportMode=SpriteImportMode.Single;
            texture.alphaIsTransparency=true;texture.SaveAndReimport();
        }
        foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/BistroBuilder/UI/AnimatedHud","Assets/Resources/BistroBuilder/UI/Economia","Assets/Resources/BistroBuilder/UI/Marketing","Assets/Resources/BistroBuilder/UI/Reputacion","Assets/Resources/BistroBuilder/UI/Opciones","Assets/Resources/BistroBuilder/UI/Management","Assets/Resources/BistroBuilder/UI/EditorEditorial"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid);
            if(!(AssetImporter.GetAtPath(path) is TextureImporter texture))continue;
            if(path.Contains("/Native/"))continue;
            var desiredWrap=path.Contains("/EditorEditorial/")?(path.EndsWith("/PaperGrain.png")?TextureWrapMode.Repeat:TextureWrapMode.Clamp):texture.wrapMode;
            bool desiredSrgb=!path.Contains("/EditorEditorial/Glyphs/");
            if(texture.textureType==TextureImporterType.Default&&texture.textureCompression==TextureImporterCompression.Uncompressed&&!texture.mipmapEnabled&&texture.filterMode==FilterMode.Bilinear&&texture.npotScale==TextureImporterNPOTScale.None&&texture.alphaIsTransparency&&texture.maxTextureSize==2048&&texture.wrapMode==desiredWrap&&texture.sRGBTexture==desiredSrgb)continue;
            texture.textureType=TextureImporterType.Default;texture.textureCompression=TextureImporterCompression.Uncompressed;
            texture.mipmapEnabled=false;texture.filterMode=FilterMode.Bilinear;texture.npotScale=TextureImporterNPOTScale.None;
            texture.alphaIsTransparency=true;texture.maxTextureSize=2048;
            texture.sRGBTexture=desiredSrgb;
            if(path.Contains("/EditorEditorial/"))texture.wrapMode=path.EndsWith("/PaperGrain.png")?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            texture.SaveAndReimport();
        }
        BistroBuilderHudNativeArtBaker.Bake();
        PlayerSettings.companyName="BistroBuilder";PlayerSettings.productName="BistroBuilderEditorEditorialPreview";
        PlayerSettings.bundleVersion=ReleaseVersion;
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        SessionState.SetBool(Armed,true);
        EditorApplication.update-=Ready;EditorApplication.update+=Ready;
    }
    static void Ready()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying)return;
        EditorApplication.update-=Ready;SessionState.SetBool(Armed,false);
        string repo=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../.."));
        string output=Path.Combine(repo,"Builds",ReleaseDirectory);Directory.CreateDirectory(output);
        try
        {
            RequireApprovedBase();
            BistroBuilderPublishMissingCatalogVisuals.Run();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ApprovedScene);
            BistroBuilderNeighborhoodAuthoring.Bake();
            bool climateOk = BistroBuilderClimateEditorTools.RunSelfTest(out _, out _, out var climateReport);
            File.WriteAllText(Path.Combine(output,"climate-contracts.txt"),climateReport);
            if (!climateOk) throw new Exception("Climate contract regression");
            BistroBuilderApprovedSystemsContracts.Run(output);
            bool financeOk=BistroBuilderFinance3JSelfTest.Run(out int fp,out int ff,out var financeReport);
            File.WriteAllText(Path.Combine(output,"finance-3j-contracts.txt"),financeReport);
            bool debtOk=BistroBuilderFinance3ISelfTest.Run(out int dp,out int df,out var debtReport);
            File.WriteAllText(Path.Combine(output,"finance-3i-contracts.txt"),debtReport);
            if(!financeOk||!debtOk)throw new Exception("Finance contract regression");
            bool marketingOk=BistroBuilderMarketing7ASelfTest.Run(out int mp,out int mf,out var marketingReport);
            File.WriteAllText(Path.Combine(output,"marketing-contracts.txt"),marketingReport);
            bool marketingUiOk=BistroBuilderMarketingPlayerUiSelfTest.Run(out int up,out int uf,out var marketingUiReport);
            File.WriteAllText(Path.Combine(output,"marketing-ui-contracts.txt"),marketingUiReport);
            if(!marketingOk||!marketingUiOk)throw new Exception("Marketing contract regression");
            bool reputationOk=BistroBuilderReputationBlock8SelfTest.Run(out int rp,out int rf,out var reputationReport);
            File.WriteAllText(Path.Combine(output,"reputation-contracts.txt"),reputationReport);
            if(!reputationOk)throw new Exception("Reputation contract regression");
            var contracts=BistroBuilderMenuPortfolio21HISelfTest.Run();
            File.WriteAllText(Path.Combine(output,"menu-contracts-report.txt"),contracts.BuildReport());
            if(contracts.Failed>0)throw new Exception("Menu portfolio contract regression");
            bool activityOk=BistroBuilderActivityApprovedSelfTest.Run(out var activityReport);
            File.WriteAllText(Path.Combine(output,"activity-contracts.txt"),activityReport);
            if(!activityOk)throw new Exception("Approved Activity contract regression");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{ApprovedScene},
                locationPathName=Path.Combine(output,"BistroBuilder.exe"),
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4});
            bool success=report.summary.result==BuildResult.Succeeded&&report.summary.totalErrors==0;
            if(success&&File.Exists(Path.Combine(output,"build-error.txt")))File.Delete(Path.Combine(output,"build-error.txt"));
            File.WriteAllText(Path.Combine(output,"build-report.json"),JsonUtility.ToJson(new Report{
                success=success,version=ReleaseVersion,errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,
                bytes=report.summary.totalSize,scenePath=ApprovedScene,sceneSha256=Hash(Path.Combine(Application.dataPath,"../"+ApprovedScene)),
                source="Approved Editor V2 with road rain, seeded puddles, planar reflections and wind-deformed leaves and awnings in Barrio de los Tilos.",
                normalStartup="Approved Ivory opening menu. No review/skip-opening flags. Separate preview saves."
            },true));
            EditorApplication.Exit(success?0:1);
        }
        catch(Exception e){Debug.LogException(e);File.WriteAllText(Path.Combine(output,"build-error.txt"),e.ToString());EditorApplication.Exit(1);}
    }
    static void RequireApprovedBase()
    {
        string location=Application.dataPath.Replace('\\','/');
        if(!location.EndsWith("/Integration/ApprovedEditorV2/UnityProject/Assets",StringComparison.OrdinalIgnoreCase)&&
            !location.EndsWith("/Temp/ApprovedEditorV2Integration/UnityProject/Assets",StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("This build requires the complete isolated approved base.");
        if(Hash(Path.Combine(Application.dataPath,"../"+ApprovedScene))!=SceneHash)
            throw new InvalidOperationException("Scene contents differ from the approved source; refusing a misleading build.");
        foreach(string relative in new[]{"Scripts/Presentation/Opening/BistroBuilderNewGameOpeningPlayerScreen.Ivory.cs",
            "Scripts/Presentation/UI/BistroBuilderUiShell.EditModeChromeV2.cs",
            "Scripts/Presentation/Restaurant/EditMode/EditorV2/BistroBuilderConstructionEffects.Laminar.cs"})
            if(!File.Exists(Path.Combine(Application.dataPath,relative)))throw new InvalidOperationException("Incomplete approved base: "+relative);
    }
    static string Hash(string file){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file))).Replace("-","").ToLowerInvariant();}
    [Serializable]sealed class Report{public bool success;public int errors,warnings;public ulong bytes;public string version,scenePath,sceneSha256,source,normalStartup;}
}
