using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    /// <summary>Renders a single still at 2x in each axis, then resolves it at the output size.</summary>
    private void SaveDetailedCloseUp(Camera shot, Camera source, int width, int height, string filename)
    {
        var previousTarget = RenderTexture.active;
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        float previousScale = pipeline != null ? pipeline.renderScale : 1f;
        var supersampled = RenderTexture.GetTemporary(width * 2, height * 2, 24, RenderTextureFormat.ARGB32);
        var resolved = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);

        try
        {
            var sourceSettings = source.GetUniversalAdditionalCameraData();
            var shotSettings = shot.GetUniversalAdditionalCameraData();
            shotSettings.renderPostProcessing = sourceSettings.renderPostProcessing;
            shotSettings.renderShadows = sourceSettings.renderShadows;
            shotSettings.volumeLayerMask = sourceSettings.volumeLayerMask;
            shotSettings.volumeTrigger = sourceSettings.volumeTrigger;
            shotSettings.antialiasing = AntialiasingMode.None;
            shot.allowDynamicResolution = false;
            if (pipeline != null) pipeline.renderScale = 1f;
            supersampled.filterMode = FilterMode.Bilinear;
            shot.targetTexture = supersampled;
            shot.Render();
            // The centers of the output pixels average the four high-resolution samples.
            Graphics.Blit(supersampled, resolved);
            RenderTexture.active = resolved;
            pixels.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            pixels.Apply(false, false);
            File.WriteAllBytes(Path.Combine(output, filename), pixels.EncodeToPNG());
            report.frames.Add(filename);
        }
        finally
        {
            shot.targetTexture = null;
            if (pipeline != null) pipeline.renderScale = previousScale;
            RenderTexture.active = previousTarget;
            RenderTexture.ReleaseTemporary(supersampled);
            RenderTexture.ReleaseTemporary(resolved);
            Destroy(pixels);
        }
    }
}
