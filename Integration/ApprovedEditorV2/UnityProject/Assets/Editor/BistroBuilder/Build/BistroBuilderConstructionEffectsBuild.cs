using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BistroBuilderConstructionEffectsBuild
{
    public static void Run()=>Build("Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019",false);
    public static void RunK2()=>Build("Builds/Windows/EditorV2_K2_Laminar_20261020",true);
    public static void RunK2Short()=>Build("Builds/Windows/EditorV2_K2_Breve_20261020",true);
    static void Build(string folder,bool k2)
    {
        const string configPath="Assets/Resources/BistroBuilder/Construction/CinematicEffects.asset";
        if(AssetDatabase.LoadAssetAtPath<BistroBuilderConstructionEffectsConfiguration>(configPath)==null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<BistroBuilderConstructionEffectsConfiguration>(),configPath);
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        BistroBuilderWorkshopPolishBuild.ValidatePublished();
        foreach(var resource in new[]{"ConstructionEffects","ConstructionEffectsGlass","ConstructionEffectsGlow"})
        {
            var shader=Resources.Load<Shader>("BistroBuilder/Construction/"+resource);
            if(shader==null||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Construction effect shader invalid: "+resource);
        }
        Directory.CreateDirectory(folder);
        var previous=PlayerSettings.fullScreenMode;bool native=PlayerSettings.defaultIsNativeResolution,previousTiming=PlayerSettings.enableFrameTimingStats;BuildReport report;
        try
        {
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;PlayerSettings.defaultIsNativeResolution=true;PlayerSettings.enableFrameTimingStats=true;
            report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Prototype_Restaurant.unity"},locationPathName=folder+"/BistroBuilder_EditorV2.exe",target=BuildTarget.StandaloneWindows64});
        }
        finally{PlayerSettings.fullScreenMode=previous;PlayerSettings.defaultIsNativeResolution=native;PlayerSettings.enableFrameTimingStats=previousTiming;}
        File.WriteAllText(folder+"/BUILD_REPORT.txt","BUILD="+report.summary.result+"\nERRORS="+report.summary.totalErrors+"\nWARNINGS="+report.summary.totalWarnings+"\nUTC="+DateTime.UtcNow.ToString("O"));
        if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Construction effects build failed");
        File.WriteAllText(folder+"/ABRIR_PANTALLA_COMPLETA.cmd","@echo off\r\ncd /d \"%~dp0\"\r\nstart \"\" \"%~dp0BistroBuilder_EditorV2.exe\" -bb-editor-v2-fullscreen -bb-workshop-d-preview -bb-workshop-a-preview -bb-construction-effects "+(k2?"-bb-effects-k2-preview ":"")+"-bb-effects-ultra -screen-fullscreen 1 -window-mode borderless\r\n");
    }
}
