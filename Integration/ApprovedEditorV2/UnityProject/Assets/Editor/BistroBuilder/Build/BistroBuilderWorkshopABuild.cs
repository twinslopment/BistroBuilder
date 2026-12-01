using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BistroBuilderWorkshopABuild
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        BistroBuilderWorkshopAArtworkAuthoring.Publish();BistroBuilderWorkshopPolishBuild.ValidatePublished();
        var shader=Resources.Load<Shader>("BistroBuilder/UI/WorkshopA");if(shader==null||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Approved artwork UI shader is invalid");
        const string folder="Builds/Windows/EditorV2_WorkshopA_20261019";Directory.CreateDirectory(folder);
        var mode=PlayerSettings.fullScreenMode;bool native=PlayerSettings.defaultIsNativeResolution;BuildReport report;
        try
        {
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;PlayerSettings.defaultIsNativeResolution=true;
            report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Prototype_Restaurant.unity"},locationPathName=folder+"/BistroBuilder_EditorV2.exe",target=BuildTarget.StandaloneWindows64});
        }
        finally{PlayerSettings.fullScreenMode=mode;PlayerSettings.defaultIsNativeResolution=native;}
        File.WriteAllText(folder+"/BUILD_REPORT.txt","BUILD="+report.summary.result+"\nERRORS="+report.summary.totalErrors+"\nWARNINGS="+report.summary.totalWarnings+"\nUTC="+DateTime.UtcNow.ToString("O"));
        if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Workshop A build failed");
        File.WriteAllText(folder+"/ABRIR_PANTALLA_COMPLETA.cmd","@echo off\r\ncd /d \"%~dp0\"\r\nstart \"\" \"%~dp0BistroBuilder_EditorV2.exe\" -bb-editor-v2-fullscreen -bb-workshop-d-preview -bb-workshop-a-preview -screen-fullscreen 1 -window-mode borderless\r\n");
    }
}
