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
    static string ApprovedVersion => ReadArgument("--bb-approved-release-version");
    static bool BuildApprovedRelease => ApprovedVersion != null;
    static bool BuildKitchenDeliveries => BuildApprovedRelease ||
        Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-kitchen-deliveries-build") >= 0;
    static bool BuildOakLimeFinishes => Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-oak-lime-finishes-build") >= 0;
    static bool BuildSlateFinishes => Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-slate-finishes-build") >= 0;
    static bool BuildSageFinishes => Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-sage-finishes-build") >= 0;
    static bool BuildReferenceFinishes => Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-reference-finishes-build") >= 0;
    static bool BuildPerimeterJoins => Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-perimeter-joins-build") >= 0;
    static bool BuildDiningTables => Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-dining-tables-build") >= 0;
    static bool BuildDiningCollection => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-dining-collection-build")>=0;
    static bool BuildStress => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-stress-battery-build")>=0;
    static bool BuildLocalization => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-localization-build")>=0;
    static bool BuildManagementPolish => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-management-polish-build")>=0;
    static bool BuildEditorPolish => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-editor-polish-build")>=0;
    static bool BuildNormalHud => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-normal-hud-build")>=0;
    static bool BuildCatalogScroll => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-catalog-scroll-build")>=0;
    static bool BuildCatalogTickets => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-catalog-tickets-build")>=0;
    static bool BuildIvoryFooter => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-ivory-footer-build")>=0;
    static bool BuildCatalog => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-catalog-photo-build")>=0;
    static bool BuildIvory => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-ivory-build")>=0;
    static bool BuildDiningCamera => Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-dining-camera-build")>=0;
    static bool BuildSurfaces => BuildKitchenDeliveries || BuildOakLimeFinishes || BuildSlateFinishes || BuildSageFinishes || BuildReferenceFinishes || BuildPerimeterJoins || BuildNormalHud || BuildCatalogScroll || BuildCatalogTickets || BuildIvoryFooter || BuildCatalog || BuildIvory || BuildDiningCamera || Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-surface-finishes-build")>=0;
    static string ReleaseDirectory => BuildKitchenDeliveries ? "BistroBuilder_EditorV2_CocinaCorregida_20261218" : BuildOakLimeFinishes ? "BistroBuilder_EditorV2_RobleCal_20261217" : BuildSlateFinishes ? "BistroBuilder_EditorV2_MarfilPizarraAjuste_20261217" : BuildSageFinishes ? "BistroBuilder_EditorV2_SalviaTerracota_20261217" : BuildReferenceFinishes ? "BistroBuilder_EditorV2_LadrilloHormigon_20261216" : BuildDiningTables ? "BistroBuilder_Mesas_20261216" : BuildPerimeterJoins ? "BistroBuilder_EditorV2_UnionesEstructurales_20261216" : BuildDiningCollection ? "BistroBuilder_Catalogo_20261215" : BuildStress ? "BistroBuilder_QA_Stress" : BuildNormalHud ? "BistroBuilder_EstacionesGestion_20261211" : BuildCatalogScroll ? "BistroBuilder_EditorV2_ScrollCatalogo_20261210" : BuildCatalogTickets ? "BistroBuilder_EditorV2_FichasCatalogo_20261210" : BuildIvoryFooter ? "BistroBuilder_EditorV2_BarraMarfil_20261210" : BuildCatalog ? "BistroBuilder_EditorV2_Catalogo_20261209" : BuildIvory ? "BistroBuilder_EditorV2_Ivory_20261209" : BuildDiningCamera ? "BistroBuilder_EditorV2_CamaraLateral_20261209" :
        BuildSurfaces ? "BistroBuilder_EditorV2_Iluminacion_20261208" : "BistroBuilder_EditorV2_Efectos_20261201";
    static string ReleaseVersion => BuildApprovedRelease ? ApprovedVersion : BuildKitchenDeliveries ? "0.28.52-editor-v2-cocina-corregida.20261218" : BuildOakLimeFinishes ? "0.28.50-editor-v2-roble-cal.20261217" : BuildSlateFinishes ? "0.28.49-editor-v2-pizarra.20261217" : BuildSageFinishes ? "0.28.47-editor-v2-salvia.20261217" : BuildReferenceFinishes ? "0.28.46-editor-v2-acabados.20261216" : BuildDiningTables ? "0.28.45-mesas.20261216" : BuildPerimeterJoins ? "0.28.44-editor-v2-uniones.20261216" : BuildDiningCollection ? "0.28.41-catalogo.20261215" : BuildStress ? "0.28.40-qa-stress.20261214" : BuildLocalization ? "0.28.37-localizacion.20261212" : BuildManagementPolish ? "0.28.36-ajustes-gestion.20261211" : BuildEditorPolish ? "0.28.35-ajustes-editor-v2.20261211" : BuildNormalHud ? "0.28.34-estaciones-gestion.20261211" : BuildCatalogScroll ? "0.28.33-editor-v2-scroll-catalogo.20261210" : BuildCatalogTickets ? "0.28.32-editor-v2-fichas-catalogo.20261210" : BuildIvoryFooter ? "0.28.31-editor-v2-barra-marfil.20261210" : BuildCatalog ? "0.28.30-editor-v2-catalogo.20261209" : BuildIvory ? "0.28.29-editor-v2-ivory.20261209" : BuildDiningCamera ? "0.28.28-editor-v2-camara-lateral.20261209" :
        BuildSurfaces ? "0.28.26-editor-v2-iluminacion.20261208" : "0.28.24-editor-v2-efectos.20261201";
    static string ApprovedScene=>Array.IndexOf(Environment.GetCommandLineArgs(),"--bb-approved-scene-snapshot")>=0?"Assets/UIReviewSnapshot/Prototype_Restaurant.unity":"Assets/Scenes/Prototype_Restaurant.unity";
    static BistroBuilderApprovedPreviewBuild(){if(SessionState.GetBool(Armed,false))EditorApplication.update+=Ready;}
    public static void Run()
    {
        Directory.SetCurrentDirectory(Path.GetDirectoryName(Application.dataPath));
        RequireApprovedBase();
        if (BuildApprovedRelease)
        {
            string directory = ReadArgument("--bb-approved-release-directory");
            if (string.IsNullOrEmpty(directory) || directory != Path.GetFileName(directory) ||
                !directory.StartsWith(".pending-editor-v2-", StringComparison.Ordinal))
                throw new InvalidOperationException("The approved release requires an isolated staging directory.");
        }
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
        if (BuildApprovedRelease) BistroBuilderWorldTextureQuality.Prepare();
        PlayerSettings.companyName="BistroBuilder";PlayerSettings.productName=BuildStress?"BistroBuilderStressQA":"BistroBuilderEditorEditorialPreview";
        PlayerSettings.bundleVersion=ReleaseVersion;
        PlayerSettings.defaultScreenWidth = BuildApprovedRelease ? 1600 : 1280;
        PlayerSettings.defaultScreenHeight = BuildApprovedRelease ? 900 : 720;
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
        string directory = BuildApprovedRelease ? ReadArgument("--bb-approved-release-directory") : ReleaseDirectory;
        string output = Path.Combine(repo, "Builds", directory);
        Directory.CreateDirectory(output);
        try
        {
            RequireApprovedBase();
            if (BuildPerimeterJoins || BuildApprovedRelease)
                BistroBuilderOpeningAndWallJoinsPlayTest.PremisesGeometry();
            if (BuildKitchenDeliveries) BistroBuilder.Editor.Savic.BistroBuilderKitchenDeliveries.Publish();
            if (BuildApprovedRelease)
            {
                bool kitchenOk = BistroBuilderAdvancedKitchen12SelfTest.Run(out _, out _, out string kitchenReport);
                File.WriteAllText(Path.Combine(output, "kitchen-contracts.txt"), kitchenReport);
                if (!kitchenOk) throw new InvalidOperationException("Kitchen contract regression");
            }
            BistroBuilderPublishMissingCatalogVisuals.Run();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ApprovedScene);
            BistroBuilderNeighborhoodAuthoring.Bake();
            if(BuildSurfaces)
            {
                if (!BuildDiningTables && !BuildDiningCollection && !BuildManagementPolish && !BuildLocalization && !BuildStress) BistroBuilderWorkshopDSelfTest.Run();
                if (BuildSlateFinishes)
                    BistroBuilderWorkshopPhotographyAuthoring.BakeMissingOrRefresh(
                        "finish.floor.anthracite_slate", "finish.wall.warm_ivory_plaster", "finish.skirting.warm_ivory_flat");
                else
                    BistroBuilderWorkshopPhotographyAuthoring.BakeMissing();
            }
            if (!BuildDiningTables && !BuildDiningCollection && !BuildLocalization && !BuildManagementPolish && !BuildEditorPolish && !BuildStress && !BuildPerimeterJoins && !BuildReferenceFinishes && !BuildSageFinishes && !BuildSlateFinishes && !BuildOakLimeFinishes && !BuildKitchenDeliveries)
            {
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
            }
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{ApprovedScene},
                locationPathName=Path.Combine(output,"BistroBuilder.exe"),
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4});
            bool success=report.summary.result==BuildResult.Succeeded&&report.summary.totalErrors==0;
            if(success&&File.Exists(Path.Combine(output,"build-error.txt")))File.Delete(Path.Combine(output,"build-error.txt"));
            File.WriteAllText(Path.Combine(output,"build-report.json"),JsonUtility.ToJson(new Report{
                success=success,version=ReleaseVersion,errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,
                bytes=report.summary.totalSize,scenePath=ApprovedScene,sceneSha256=Hash(Path.Combine(Application.dataPath,"../"+ApprovedScene)),
                source=BuildApprovedRelease?"Approved Editor V2 with structural joins, the full kitchen catalog and equipment-based menu availability.":BuildKitchenDeliveries?"Kitchen catalog integration of the functional workbench and tabletop fryer.":BuildOakLimeFinishes?"Honey oak, cream flutes, light limestone and white lime in the approved surfaces workshop.":BuildSlateFinishes?"Anthracite slate, warm ivory plaster and matching flat skirting in the approved surfaces workshop.":BuildSageFinishes?"Square terracotta, sage plaster and matching low skirting in the approved surfaces workshop.":BuildReferenceFinishes?"Painted white brick and polished concrete in the approved surfaces workshop.":BuildDiningTables?"Seven functional dining tables with eight finish zones.":BuildPerimeterJoins?"The structural wall mesh curves tangentially into the premises perimeter.":BuildDiningCollection?"Fourteen dining, kitchen and bar models with seven independent finish zones.":BuildStress?"Approved player with isolated stress and regression scenarios.":BuildLocalization?"Offline English, French and German across Ivory, Edit mode, catalogues and management.":BuildManagementPolish?"Focused Editor V2 and management corrections: room finishes, native selectors, recruitment, inventory and options.":BuildEditorPolish?"Editor V2 selections, room perimeter and room finishes, native bathroom doors and fixed original catalog materials.":BuildNormalHud?"Original normal header with Estaciones de gestión, editorial restaurant identity and live HUD artwork.":BuildCatalogScroll?"Native virtualized catalog scrolling with a brass rail, visible range and independent edge fades.":BuildCatalogTickets?"Native category tickets and nested auxiliary furniture filters.":BuildIvoryFooter?"Approved graphite header and native ivory footer with hover and a scene fade.":BuildCatalog?"Native Galería Viva with framed, grounded catalogue photos.":BuildIvory?"Approved night Ivory opening with native typography and animated brand.":BuildDiningCamera?"Approved Editor V2 with the fixed side camera and entrance on the left.":
                    BuildSurfaces?"Approved Editor V2 with localized HDR reflection peaks corrected.":"Approved Editor V2 with K2 enabled in the normal construction flow and the Barrio de los Tilos environment.",
                normalStartup="Approved Ivory opening menu. No review/skip-opening flags. Separate preview saves."
            },true));
            EditorApplication.Exit(success?0:1);
        }
        catch(Exception e){Debug.LogException(e);File.WriteAllText(Path.Combine(output,"build-error.txt"),e.ToString());EditorApplication.Exit(1);}
    }
    static string ReadArgument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        if (index < 0) return null;
        if (index + 1 >= args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
            throw new InvalidOperationException("Missing value for " + name);
        return args[index + 1];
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
