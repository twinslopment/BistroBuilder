using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Keeps the display and overlay UI at native output while budgeting the 3D render.</summary>
public sealed class BistroBuilderRenderResolution : MonoBehaviour
{
    private const float Step = .05f;
    private const int PixelBudget = 2560 * 1440;
    private readonly FrameTiming[] timing = new FrameTiming[1];
    private UniversalRenderPipelineAsset runtimePipeline;
    private RenderPipelineAsset originalOverride;
    private UniversalRenderPipelineAsset lastActivePipeline;
    private int qualityLevel;
    private int width, height;
    private float ceiling = 1f, scale = 1f;
    private double nextWindow;
    private double gpuTotal;
    private ulong lastFrame;
    private int samples, slowWindows, fastWindows;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (Application.platform != RuntimePlatform.WindowsPlayer || Application.isBatchMode) return;
        var source = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        if (source == null) return;

        var host = new GameObject("BB_RenderResolution");
        DontDestroyOnLoad(host);
        host.AddComponent<BistroBuilderRenderResolution>().Configure(source);
    }

    internal static void ConfigureGeometryAntialiasing(Camera camera, UniversalAdditionalCameraData data,
        UniversalRenderPipelineAsset pipeline)
    {
        bool usesMultisampling = camera.allowMSAA && pipeline != null && pipeline.msaaSampleCount > 1;
        data.antialiasing = usesMultisampling ? AntialiasingMode.None : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
    }

    private void Configure(UniversalRenderPipelineAsset source)
    {
        qualityLevel = QualitySettings.GetQualityLevel();
        originalOverride = QualitySettings.renderPipeline;
        runtimePipeline = Instantiate(source);
        runtimePipeline.name = "Bistro Builder · resolución 3D";
        runtimePipeline.hideFlags = HideFlags.DontSave;
        // Gráficas integradas: las sombras a 96 m en 4 cascadas redibujan media ciudad varias veces por fotograma (medido el
        // 23/12: 25-55 ms). Dentro del restaurante no se aprecia la diferencia; con gráfica dedicada no cambia nada.
        if (SystemInfo.graphicsDeviceVendorID == 0x8086)
        {
            runtimePipeline.shadowDistance = Mathf.Min(runtimePipeline.shadowDistance, 45f);
            runtimePipeline.shadowCascadeCount = Mathf.Min(runtimePipeline.shadowCascadeCount, 2);
            QualitySettings.meshLodThreshold = Mathf.Max(QualitySettings.meshLodThreshold, 1.5f);
        }
        QualitySettings.renderPipeline = runtimePipeline;
    }

    private void Update()
    {
        var active = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        if (active == null || (active != runtimePipeline && active != BistroBuilderEditDisplayQuality.ActiveEditorPipeline))
            return;

        double now = Time.unscaledTimeAsDouble;
        if (width != Screen.width || height != Screen.height)
        {
            width = Screen.width;
            height = Screen.height;
            ceiling = CalculateCeiling(width, height);
            scale = ceiling;
            Apply(active);
            ResetSamples(now);
        }
        else if (active != lastActivePipeline)
        {
            Apply(active);
            ResetSamples(now);
        }
        lastActivePipeline = active;

        if (!Application.isFocused || !FrameTimingManager.IsFeatureEnabled())
        {
            ResetSamples(now);
            return;
        }

        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, timing) != 0 && timing[0].frameStartTimestamp != lastFrame)
        {
            lastFrame = timing[0].frameStartTimestamp;
            double gpuTime = timing[0].gpuFrameTime;
            if (gpuTime > 0 && gpuTime < 100)
            {
                gpuTotal += gpuTime;
                samples++;
            }
        }

        if (now < nextWindow) return;
        if (samples >= 8) AdjustScale(active, gpuTotal / samples, FrameBudgetMilliseconds());
        nextWindow = now + 1d;
        gpuTotal = 0;
        samples = 0;
    }

    internal static float CalculateCeiling(int outputWidth, int outputHeight)
    {
        float pixels = Mathf.Max(1f, (float)outputWidth * outputHeight);
        return Mathf.Clamp(Mathf.Sqrt(PixelBudget / pixels), .5f, 1f);
    }

    private void AdjustScale(UniversalRenderPipelineAsset active, double gpuMs, double budget)
    {
        slowWindows = gpuMs > budget * .98 ? slowWindows + 1 : 0;
        fastWindows = gpuMs < budget * .73 ? fastWindows + 1 : 0;
        float minimum = Mathf.Max(.5f, ceiling * .8f);
        float next = scale;
        if (slowWindows >= 2) next = Mathf.Max(minimum, scale - Step);
        if (fastWindows >= 5) next = Mathf.Min(ceiling, scale + Step);
        if (Mathf.Approximately(next, scale)) return;
        scale = next;
        Apply(active);
        ResetSamples(Time.unscaledTimeAsDouble);
    }

    private static double FrameBudgetMilliseconds()
    {
        int sync = QualitySettings.vSyncCount;
        double refresh = Screen.mainWindowDisplayInfo.refreshRate.value;
        double fps = sync > 0 && refresh > 0 ? refresh / sync : Application.targetFrameRate;
        return 1000d / Math.Clamp(fps > 0 ? fps : 60d, 24d, 240d);
    }

    private void Apply(UniversalRenderPipelineAsset active)
    {
        SetScale(runtimePipeline);
        if (active != runtimePipeline) SetScale(active);
        Debug.Log($"BB_RENDER_RESOLUTION|OUTPUT={width}x{height}|SCALE={scale:F2}");
    }

    private void SetScale(UniversalRenderPipelineAsset pipeline)
    {
        pipeline.renderScale = scale;
        pipeline.upscalingFilter = scale < .995f ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto;
        pipeline.fsrOverrideSharpness = true;
        pipeline.fsrSharpness = .25f;
    }

    private void ResetSamples(double now)
    {
        nextWindow = now + 1d;
        gpuTotal = 0;
        samples = 0;
        slowWindows = 0;
        fastWindows = 0;
    }

    private void OnDestroy()
    {
        if (runtimePipeline == null) return;
        if (QualitySettings.GetQualityLevel() == qualityLevel && QualitySettings.renderPipeline == runtimePipeline)
            QualitySettings.renderPipeline = originalOverride;
        Destroy(runtimePipeline);
    }
}
