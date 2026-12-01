using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class BistroBuilderEditorFluidityBuild
{
    public static void Baseline()=>Build("EditorV2_Fluidity_Baseline_20261017");
    public static void Candidate(){BistroBuilderWorkshopPhotographyAuthoring.BakeAll();Build("EditorV2_Fluidity_20261017");}
    public static void Diagnostic(){BistroBuilderWorkshopPhotographyAuthoring.BakeAll();Build("EditorV2_Fluidity_Diagnostic_20261017",BuildOptions.Development);}
    public static void DiagnosticRebuild()=>Build("EditorV2_Fluidity_Diagnostic_20261017",BuildOptions.Development);
    public static void Rebuild()=>Build("EditorV2_Fluidity_20261017");
    public static void WithLOD(){BistroBuilderFurnitureRenderAuthoring.Publish();Rebuild();}
    public static void VerifiedRebuild(){BistroBuilderFurnitureRenderAuthoring.ValidatePublished();Rebuild();}
    static void Build(string name,BuildOptions options=BuildOptions.None)
    {
        string folder="Builds/Windows/"+name;Directory.CreateDirectory(folder);
        var mode=PlayerSettings.fullScreenMode;bool native=PlayerSettings.defaultIsNativeResolution;BuildReport report;
        try{PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;PlayerSettings.defaultIsNativeResolution=true;report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Prototype_Restaurant.unity"},locationPathName=folder+"/BistroBuilder_EditorV2.exe",target=BuildTarget.StandaloneWindows64,options=options});}
        finally{PlayerSettings.fullScreenMode=mode;PlayerSettings.defaultIsNativeResolution=native;}
        File.WriteAllText(folder+"/BUILD_REPORT.txt","BUILD="+report.summary.result+"\nERRORS="+report.summary.totalErrors+"\nWARNINGS="+report.summary.totalWarnings+"\nUTC="+DateTime.UtcNow.ToString("O"));
        if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Fluidity build failed");
        File.WriteAllText(folder+"/ABRIR_PANTALLA_COMPLETA.cmd","@echo off\r\ncd /d \"%~dp0\"\r\nstart \"\" \"%~dp0BistroBuilder_EditorV2.exe\" -bb-editor-v2-fullscreen -bb-workshop-d-preview -screen-fullscreen 1 -window-mode borderless\r\n");
    }
}
