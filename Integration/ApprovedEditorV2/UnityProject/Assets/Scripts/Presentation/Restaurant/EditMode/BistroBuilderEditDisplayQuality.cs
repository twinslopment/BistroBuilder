using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering;
using System.Collections.Generic;

/// <summary>Sharper geometry during editing; restores the camera's previous settings on exit.</summary>
public sealed class BistroBuilderEditDisplayQuality : MonoBehaviour
{
    RestaurantEditModeService service;
    UniversalAdditionalCameraData data;
    AntialiasingMode previousMode;
    AntialiasingQuality previousQuality;
    bool applied;
    UniversalRenderPipelineAsset editorPipeline;RenderPipelineAsset previousPipeline;int qualityLevel;
    sealed class LightState{public Light light;public LightShadows shadows;public UnityEngine.Rendering.LightShadowResolution resolution;public int customResolution;public UniversalAdditionalLightData additional;public SoftShadowQuality filtering;}
    readonly List<LightState> lightStates=new();
    internal static UniversalRenderPipelineAsset ActiveEditorPipeline { get; private set; }
    public int ShadowResolution=>editorPipeline!=null?editorPipeline.mainLightShadowmapResolution:0;
    public bool SoftShadowsActive{get{foreach(var state in lightStates)if(state.light!=null&&state.light.shadows!=LightShadows.Soft)return false;return lightStates.Count>0;}}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        var mode=FindFirstObjectByType<RestaurantEditModeService>();
        if(mode!=null&&mode.GetComponent<BistroBuilderEditDisplayQuality>()==null)mode.gameObject.AddComponent<BistroBuilderEditDisplayQuality>();
    }
    void OnEnable()
    {
        service=GetComponent<RestaurantEditModeService>();
        if(service==null)return;
        service.EditModeEntered+=Apply;service.EditModeExited+=Restore;
        if(service.IsEditModeActive)Apply();
    }
    void OnDisable()
    {
        if(service!=null){service.EditModeEntered-=Apply;service.EditModeExited-=Restore;}
        Restore();
    }
    void Apply()
    {
        var camera = Camera.main;
        if (applied || camera == null) return;
        data = camera.GetUniversalAdditionalCameraData();
        var source=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(source!=null&&!source.supportsSoftShadows)source=GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if(source!=null)
        {
            qualityLevel=QualitySettings.GetQualityLevel();previousPipeline=QualitySettings.renderPipeline;
            editorPipeline=Instantiate(source);editorPipeline.name="Modo Edición · sombras nítidas";editorPipeline.hideFlags=HideFlags.DontSave;
            // The editor concentrates the authored atlas over a shorter distance.
            editorPipeline.mainLightShadowmapResolution = Mathf.Min(source.mainLightShadowmapResolution, 4096);
            editorPipeline.shadowCascadeCount = source.shadowCascadeCount;
            editorPipeline.shadowDistance = Mathf.Clamp(source.shadowDistance, 35, 45);
            editorPipeline.shadowDepthBias = .5f;
            editorPipeline.shadowNormalBias = .35f;
            ActiveEditorPipeline = editorPipeline;
            QualitySettings.renderPipeline = editorPipeline;
        }
        foreach(var light in FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional&&light.shadows!=LightShadows.None)
        {
            var additional=light.GetComponent<UniversalAdditionalLightData>();lightStates.Add(new LightState{light=light,shadows=light.shadows,resolution=light.shadowResolution,customResolution=light.shadowCustomResolution,additional=additional,filtering=additional!=null?additional.softShadowQuality:SoftShadowQuality.UsePipelineSettings});
            light.shadows=LightShadows.Soft;light.shadowResolution=UnityEngine.Rendering.LightShadowResolution.VeryHigh;light.shadowCustomResolution=4096;if(additional!=null)additional.softShadowQuality=SoftShadowQuality.High;
        }
        previousMode=data.antialiasing;previousQuality=data.antialiasingQuality;
        BistroBuilderRenderResolution.ConfigureGeometryAntialiasing(camera, data, editorPipeline != null ? editorPipeline : source);
        applied = true;
    }
    void Restore()
    {
        if(applied&&data!=null){data.antialiasing=previousMode;data.antialiasingQuality=previousQuality;}
        foreach(var state in lightStates)if(state.light!=null){state.light.shadows=state.shadows;state.light.shadowResolution=state.resolution;state.light.shadowCustomResolution=state.customResolution;if(state.additional!=null)state.additional.softShadowQuality=state.filtering;}lightStates.Clear();
        if (editorPipeline != null)
        {
            if (QualitySettings.GetQualityLevel() == qualityLevel && QualitySettings.renderPipeline == editorPipeline)
                QualitySettings.renderPipeline = previousPipeline;
            if (ActiveEditorPipeline == editorPipeline) ActiveEditorPipeline = null;
            Destroy(editorPipeline);
            editorPipeline = null;
        }
        applied=false;
    }
}
