using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BistroBuilderWorkshopDBuild
{
    public const string Folder="Builds/Windows/EditorV2_WorkshopD_20261017";
    public static void PrepareAndBuild()
    {BistroBuilderWorkshopDInstaller.Install();BistroBuilderWorkshopDSelfTest.Run();Build();}
    public static void Build()
    {
        Directory.CreateDirectory(Folder);var product=PlayerSettings.productName;var mode=PlayerSettings.fullScreenMode;bool native=PlayerSettings.defaultIsNativeResolution;BuildReport report;
        try
        {
            PlayerSettings.productName="BistroBuilder Editor V2 SAVIC";PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;PlayerSettings.defaultIsNativeResolution=true;
            report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Prototype_Restaurant.unity"},locationPathName=Folder+"/BistroBuilder_EditorV2_WorkshopD.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        }
        finally{PlayerSettings.productName=product;PlayerSettings.fullScreenMode=mode;PlayerSettings.defaultIsNativeResolution=native;}
        string result="BUILD="+report.summary.result+"\nERRORS="+report.summary.totalErrors+"\nWARNINGS="+report.summary.totalWarnings+"\nUNITY="+Application.unityVersion+"\nUTC="+DateTime.UtcNow.ToString("O");File.WriteAllText(Folder+"/BUILD_REPORT.txt",result);
        if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException(result);
        File.WriteAllText(Folder+"/ABRIR_PANTALLA_COMPLETA.cmd","@echo off\r\ncd /d \"%~dp0\"\r\nstart \"\" \"%~dp0BistroBuilder_EditorV2_WorkshopD.exe\" -bb-editor-v2-fullscreen -bb-workshop-d-preview -screen-fullscreen 1 -window-mode borderless\r\n");
    }
}
