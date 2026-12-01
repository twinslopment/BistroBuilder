using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BistroBuilderWorkshopPolishBuild
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        BistroBuilderWorkshopPhotographyAuthoring.BakeAll();
        ValidatePublished();
        const string folder="Builds/Windows/EditorV2_WorkshopPolish_20261019";Directory.CreateDirectory(folder);
        var mode=PlayerSettings.fullScreenMode;bool native=PlayerSettings.defaultIsNativeResolution;BuildReport report;
        try
        {
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;PlayerSettings.defaultIsNativeResolution=true;
            report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Prototype_Restaurant.unity"},locationPathName=folder+"/BistroBuilder_EditorV2.exe",target=BuildTarget.StandaloneWindows64});
        }
        finally{PlayerSettings.fullScreenMode=mode;PlayerSettings.defaultIsNativeResolution=native;}
        File.WriteAllText(folder+"/BUILD_REPORT.txt","BUILD="+report.summary.result+"\nERRORS="+report.summary.totalErrors+"\nWARNINGS="+report.summary.totalWarnings+"\nUTC="+DateTime.UtcNow.ToString("O"));
        if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Workshop polish build failed");
        File.WriteAllText(folder+"/ABRIR_PANTALLA_COMPLETA.cmd","@echo off\r\ncd /d \"%~dp0\"\r\nstart \"\" \"%~dp0BistroBuilder_EditorV2.exe\" -bb-editor-v2-fullscreen -bb-workshop-d-preview -screen-fullscreen 1 -window-mode borderless\r\n");
    }
    public static void ValidatePublished()
    {
        var shader=Resources.Load<Shader>("BistroBuilder/UI/WorkshopControl");
        if(shader==null||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Analytic workshop UI shader is unavailable or invalid");
        const string folder="Assets/Resources/BistroBuilder/Construction/WorkshopD/Photography/";
        int count=0;
        foreach(string path in Directory.GetFiles(folder,"*.png"))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);var platform=importer.GetPlatformTextureSettings("Standalone");
            if(!importer.mipmapEnabled||importer.filterMode!=FilterMode.Trilinear||!platform.overridden||platform.format!=TextureImporterFormat.BC7)throw new InvalidOperationException("Missing vignette quality settings: "+path);
            if(Path.GetFileName(path).StartsWith("tool_",StringComparison.Ordinal))
            {
                var image=new Texture2D(2,2);try
                {
                    image.LoadImage(File.ReadAllBytes(path));
                    if(image.width!=2048||image.height!=1024)throw new InvalidOperationException("Unexpected published size");
                    float backdrop=(image.GetPixel(24,1000).grayscale+image.GetPixel(2024,1000).grayscale)*.5f;
                    if(backdrop<.3f)throw new InvalidOperationException("Dark platform/clear-colour boundary survived: "+path);
                }
                finally{UnityEngine.Object.DestroyImmediate(image);}
            }
            count++;
        }
        if(count!=26)throw new InvalidOperationException("Incomplete workshop photography library");
        Debug.Log("BB_WORKSHOP_POLISH_PUBLICATION=PASS|PHOTOS="+count+"|SOURCE=4096x2048|OUTPUT=2048x1024|BC7_MIPS=TRUE");
    }
}
