using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>SOLO BUILD DE PRUEBA, con "-medir": apaga una cosa cada vez durante unos segundos y anota cuánto cuesta cada una.</summary>
public sealed class BistroBuilderWaiterPreviewMeasure : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-medir") < 0) return;
        var go = new GameObject("BB_Medir"); DontDestroyOnLoad(go); go.AddComponent<BistroBuilderWaiterPreviewMeasure>();
    }

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(45f);
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        for (int round = 0; round < 2; round++)
        {
            yield return Measure("todo encendido");
            float shadow = urp != null ? urp.shadowDistance : 0f, scale = urp != null ? urp.renderScale : 1f; int msaa = urp != null ? urp.msaaSampleCount : 1;
            if (urp != null)
            {
                Debug.Log("[MEDIR] sombras a " + shadow + " m, escala " + scale + ", msaa " + msaa);
                urp.shadowDistance = 0f; yield return Measure("sin sombras"); urp.shadowDistance = shadow;
                urp.renderScale = scale * .6f; yield return Measure("resolucion 60%"); urp.renderScale = scale;
                urp.msaaSampleCount = 1; yield return Measure("sin msaa"); urp.msaaSampleCount = msaa;
            }
            var off = new List<Behaviour>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.enabled) { c.enabled = false; off.Add(c); }
            yield return Measure("sin interfaz"); foreach (var c in off) if (c != null) c.enabled = true;
            off.Clear(); foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.enabled) { v.enabled = false; off.Add(v); }
            yield return Measure("sin postproceso"); foreach (var v in off) if (v != null) v.enabled = true;
            var hidden = new List<Renderer>();
            foreach (var r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) if (r.enabled) { r.enabled = false; hidden.Add(r); }
            yield return Measure("sin camareros (" + hidden.Count + ")"); foreach (var r in hidden) if (r != null) r.enabled = true;
            hidden.Clear(); foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.enabled) { r.enabled = false; hidden.Add(r); }
            yield return Measure("sin escenario (" + hidden.Count + ")"); foreach (var r in hidden) if (r != null) r.enabled = true;
        }
        Debug.Log("[MEDIR] fin");
    }

    private IEnumerator Measure(string label)
    {
        yield return new WaitForSecondsRealtime(.6f);
        int frames = 0; float from = Time.realtimeSinceStartup; double gpu = 0, cpu = 0; int valid = 0; var t = new FrameTiming[1];
        while (Time.realtimeSinceStartup - from < 5f)
        {
            yield return null; frames++;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, t) == 1 && t[0].gpuFrameTime > 0 && t[0].gpuFrameTime < 1000) { gpu += t[0].gpuFrameTime; cpu += t[0].cpuMainThreadFrameTime; valid++; }
        }
        float ms = (Time.realtimeSinceStartup - from) / Mathf.Max(1, frames) * 1000f;
        Debug.Log("[MEDIR] " + label + ": " + (1000f / ms).ToString("0.0") + " fps (" + ms.ToString("0") + " ms) | gpu " + (gpu / Mathf.Max(1, valid)).ToString("0") + " | cpu " + (cpu / Mathf.Max(1, valid)).ToString("0"));
    }
}
