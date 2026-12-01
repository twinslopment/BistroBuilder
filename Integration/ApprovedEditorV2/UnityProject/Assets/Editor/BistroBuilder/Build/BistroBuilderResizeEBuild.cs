using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BistroBuilderResizeEBuild
{
    public static void Build()
    {
        const string folder = "Builds/Windows/EditorV2_InspectorFunctional_20261016";
        Directory.CreateDirectory(folder);
        var name = PlayerSettings.productName; var mode = PlayerSettings.fullScreenMode;
        bool native = PlayerSettings.defaultIsNativeResolution;
        BuildReport result;
        try
        {
            PlayerSettings.productName = "BistroBuilder Editor V2 SAVIC";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/Scenes/Prototype_Restaurant.unity" },
                locationPathName = folder + "/BistroBuilder_EditorV2_InspectorFunctional.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
        }
        finally { PlayerSettings.productName = name; PlayerSettings.fullScreenMode = mode; PlayerSettings.defaultIsNativeResolution = native; }
        var summary = result.summary;
        string report = "BUILD=" + summary.result + "\nERRORS=" + summary.totalErrors + "\nWARNINGS=" + summary.totalWarnings +
            "\nUNITY=" + Application.unityVersion + "\nUTC=" + DateTime.UtcNow.ToString("O");
        File.WriteAllText(folder + "/BUILD_REPORT.txt", report);
        if (summary.result != BuildResult.Succeeded) throw new InvalidOperationException(report);
        File.WriteAllText(folder + "/ABRIR_PANTALLA_COMPLETA.cmd",
            "@echo off\r\ncd /d \"%~dp0\"\r\nstart \"\" \"%~dp0BistroBuilder_EditorV2_InspectorFunctional.exe\" -bb-editor-v2-fullscreen -screen-fullscreen 1 -window-mode borderless\r\n");
        File.WriteAllText(folder + "/LEEME.txt", "EDITOR V2 · FICHA B FUNCIONAL\nPanel nativo para todos los muebles: fotografía con arco, nombre centrado, dimensiones en dos columnas, materiales y variantes operativos.\nElige una variante o pulsa una muestra de Materiales para cambiar su superficie. La foto, el mueble y su preview flotante se sincronizan. Cambios reversibles y persistentes; Duplicar conserva acabado y tamaño.\nSelecciona una mesa configurable y arrastra sus aros dorados. Solo las mesas admiten redimensionado.\n" +
            "El tablero cambia de tamaño, las patas y los pies conservan su sección, las sillas existentes se recolocan. Ancho, profundidad, plazas y coste se actualizan durante el arrastre. Suelta para confirmar; Esc o clic derecho cancelan.\n" +
            "El local incluye la barra real y cuatro taburetes independientes, paredes del perímetro original, cuatro ventanas y una entrada. K5 muestra la silueta con una envolvente satinada y una microoscilación visual que no modifica el mueble.\n" +
            "Shift: precisión de 1 mm; Ctrl: pasos de 5 cm. Un gesto = un Deshacer. Undo/Redo compensa el coste real.\n" +
            "La ampliación se valora según el volumen adicional relativo al asset publicado y su precio; el factor es configurable por definición editable. Reducir no genera dinero.\n" +
            "Las nuevas plazas necesitan sillas reales para recibir clientes. Si sobran sillas, la reducción restaura el tamaño original y resalta las sillas que debes reubicar o vender. No hay ventas automáticas. Vincular dimensiones modifica solo ancho/profundidad; la altura permanece fija. F11 alterna pantalla completa y ventana.\n\n" + report);
    }
}
