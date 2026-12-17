using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Renderizador único de guías de preview. Mantiene pools de líneas y no instancia
/// materiales ni GameObjects por movimiento del cursor.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bistro Builder/Restaurant/Edit Mode/Universal Preview Renderer")]
public sealed class BistroBuilderUniversalPreviewRenderer : MonoBehaviour
{
    [SerializeField] private BistroBuilderUniversalPreviewService previewService;
    [SerializeField, Min(0.004f)] private float candidateWidth = 0.035f;
    [SerializeField, Min(0.004f)] private float ghostWidth = 0.012f;
    [SerializeField, Min(0.004f)] private float conflictWidth = 0.032f;

    [SerializeField] private Color neutralColor = new Color(0.90f, 0.89f, 0.84f, 0.70f);
    [SerializeField] private Color validColor = new Color(0.36f, 0.72f, 0.64f, 0.92f);
    [SerializeField] private Color invalidColor = new Color(0.97f, 0.54f, 0.23f, 0.96f);
    [SerializeField] private Color ghostColor = new Color(0.66f, 0.73f, 0.79f, 0.22f);
    [SerializeField] private Color conflictColor = new Color(0.94f, 0.48f, 0.36f, 0.86f);
    [SerializeField] private Color snapColor = new Color(0.46f, 0.69f, 0.90f, 0.90f);

    private readonly List<LineRenderer> candidateLines = new List<LineRenderer>(16);
    private readonly List<LineRenderer> ghostLines = new List<LineRenderer>(16);
    private readonly List<LineRenderer> conflictLines = new List<LineRenderer>(8);
    private readonly List<MeshRenderer> volumeRenderers = new List<MeshRenderer>(8);
    private Transform visualRoot;
    private Material lineMaterial;
    private Material volumeMaterial;
    private Mesh volumeMesh;

    private static readonly int ColorPropertyId =
        Shader.PropertyToID("_Color");

    private static readonly int BaseColorPropertyId =
        Shader.PropertyToID("_BaseColor");

    private MaterialPropertyBlock volumePropertyBlock;
    private LineRenderer snapLine;
    private float snapPulseStartedAt = -1f;
    private bool hadSnapPoint;
    private Vector3 lastSnapPoint;

    private void Awake()
    {
        ResolveService();
        EnsureVisualRoot();
        volumePropertyBlock = new MaterialPropertyBlock();

        if (lineMaterial == null ||
            volumeMaterial == null)
        {
            Debug.LogError(
                "BB Universal Preview necesita el shader " +
                "'Sprites/Default' para representar sus guías.",
                this
            );
        }
    }

    private void OnEnable()
    {
        ResolveService();
        Subscribe();
        EnsureVisualRoot();
        if (previewService != null)
            Render(previewService.Current);
    }

    private void OnDisable()
    {
        Unsubscribe();
        HideAll();
    }

    private void OnDestroy()
    {
        Unsubscribe();
        if (lineMaterial != null)
        {
            if (Application.isPlaying) Destroy(lineMaterial);
            else DestroyImmediate(lineMaterial);
        }

        if (volumeMaterial != null)
        {
            if (Application.isPlaying) Destroy(volumeMaterial);
            else DestroyImmediate(volumeMaterial);
        }

        if (volumeMesh != null)
        {
            if (Application.isPlaying) Destroy(volumeMesh);
            else DestroyImmediate(volumeMesh);
        }
    }

    private void Update()
    {
        TickSnapPulse();
    }

    private void ResolveService()
    {
        if (previewService == null)
            previewService = GetComponent<BistroBuilderUniversalPreviewService>();
        if (previewService == null)
            previewService = FindFirstObjectByType<BistroBuilderUniversalPreviewService>();
    }

    private void Subscribe()
    {
        if (previewService == null) return;
        previewService.PreviewChanged -= HandlePreviewChanged;
        previewService.PreviewChanged += HandlePreviewChanged;
    }

    private void Unsubscribe()
    {
        if (previewService == null) return;
        previewService.PreviewChanged -= HandlePreviewChanged;
    }

    private void HandlePreviewChanged(BistroBuilderUniversalPreviewState state)
    {
        Render(state);
    }

    private void Render(BistroBuilderUniversalPreviewState state)
    {
        EnsureVisualRoot();
        if (state == null || !state.IsVisible)
        {
            HideAll();
            return;
        }

        bool showSnap = state.HasSnapPoint && state.Validity != BistroBuilderPreviewValidity.Invalid;
        Color candidateColor = showSnap && state.Validity == BistroBuilderPreviewValidity.Valid
            ? snapColor
            : ResolveCandidateColor(state.Validity);
        RenderSegments(state.CandidateSegments, candidateLines, candidateColor, candidateWidth, "Candidate");
        RenderSegments(state.GhostSegments, ghostLines, ghostColor, ghostWidth, "Ghost");
        RenderSegments(state.ConflictSegments, conflictLines, conflictColor, conflictWidth, "Conflict");
        RenderVolumes(state.Volumes, state.Validity);

        if (showSnap)
        {
            bool snapChanged =
                !hadSnapPoint ||
                (state.SnapPoint - lastSnapPoint).sqrMagnitude >
                    0.0004f;

            EnsureSnapLine();
            DrawSnapDiamond(
                state.SnapPoint,
                0.11f,
                snapColor,
                0.026f);

            if (snapChanged)
                snapPulseStartedAt = Time.unscaledTime;

            hadSnapPoint = true;
            lastSnapPoint = state.SnapPoint;
        }
        else
        {
            if (snapLine != null)
                snapLine.enabled = false;

            snapPulseStartedAt = -1f;
            hadSnapPoint = false;
            lastSnapPoint = default;
        }
    }

    private Color ResolveCandidateColor(BistroBuilderPreviewValidity validity)
    {
        switch (validity)
        {
            case BistroBuilderPreviewValidity.Valid: return validColor;
            case BistroBuilderPreviewValidity.Invalid: return invalidColor;
            default: return neutralColor;
        }
    }

    private void RenderSegments(
        IReadOnlyList<Vector3> segments,
        List<LineRenderer> pool,
        Color color,
        float width,
        string prefix)
    {
        int segmentCount = segments != null ? segments.Count / 2 : 0;
        EnsureLinePool(pool, segmentCount, prefix);
        for (int i = 0; i < segmentCount; i++)
        {
            LineRenderer line = pool[i];
            line.enabled = true;
            line.loop = false;
            line.positionCount = 2;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.SetPosition(0, segments[i * 2]);
            line.SetPosition(1, segments[i * 2 + 1]);
        }
        for (int i = segmentCount; i < pool.Count; i++)
            pool[i].enabled = false;
    }

    private void EnsureLinePool(List<LineRenderer> pool, int count, string prefix)
    {
        EnsureVisualRoot();
        while (pool.Count < count)
            pool.Add(CreateLine(prefix + "_" + pool.Count.ToString("D2")));
    }

    private void EnsureVisualRoot()
    {
        if (visualRoot != null) return;
        GameObject root = new GameObject("BB_UniversalPreviewVisuals");
        root.transform.SetParent(transform, false);
        root.layer = 2;
        visualRoot = root.transform;

        lineMaterial =
            CreateRuntimeMaterial(
                "BB_UniversalPreview_Line");

        volumeMaterial =
            CreateRuntimeMaterial(
                "BB_UniversalPreview_Volume");
    }

    private void RenderVolumes(
        IReadOnlyList<BistroBuilderPreviewBox> volumes,
        BistroBuilderPreviewValidity validity)
    {
        int count = volumes != null ? volumes.Count : 0;

        if (volumeMaterial == null)
        {
            for (int i = 0; i < volumeRenderers.Count; i++)
                if (volumeRenderers[i] != null)
                    volumeRenderers[i].enabled = false;

            return;
        }

        EnsureVolumePool(count);

        Color color = ResolveVolumeColor(validity);

        for (int i = 0; i < count; i++)
        {
            BistroBuilderPreviewBox box = volumes[i];
            MeshRenderer renderer = volumeRenderers[i];
            renderer.enabled = true;
            renderer.transform.SetPositionAndRotation(box.Center, box.Rotation);
            renderer.transform.localScale = box.Size;

            if (volumePropertyBlock == null)
                volumePropertyBlock = new MaterialPropertyBlock();

            volumePropertyBlock.Clear();
            volumePropertyBlock.SetColor(
                ColorPropertyId,
                color);
            volumePropertyBlock.SetColor(
                BaseColorPropertyId,
                color);
            renderer.SetPropertyBlock(volumePropertyBlock);
        }

        for (int i = count; i < volumeRenderers.Count; i++)
            if (volumeRenderers[i] != null)
                volumeRenderers[i].enabled = false;
    }

    private Color ResolveVolumeColor(BistroBuilderPreviewValidity validity)
    {
        Color baseColor = ResolveCandidateColor(validity);
        baseColor.a =
            validity == BistroBuilderPreviewValidity.Invalid
                ? 0.09f
                : 0.11f;
        return baseColor;
    }

    private void EnsureVolumePool(int count)
    {
        EnsureVisualRoot();

        while (volumeRenderers.Count < count)
        {
            GameObject go =
                new GameObject(
                    "Volume_" +
                    volumeRenderers.Count.ToString("D2"));

            go.transform.SetParent(
                visualRoot,
                false);

            go.layer = 2;

            MeshFilter filter =
                go.AddComponent<MeshFilter>();

            filter.sharedMesh =
                GetOrCreateVolumeMesh();

            MeshRenderer renderer =
                go.AddComponent<MeshRenderer>();

            renderer.shadowCastingMode =
                ShadowCastingMode.Off;

            renderer.receiveShadows =
                false;

            renderer.lightProbeUsage =
                LightProbeUsage.Off;

            renderer.reflectionProbeUsage =
                ReflectionProbeUsage.Off;

            if (volumeMaterial != null)
                renderer.sharedMaterial =
                    volumeMaterial;

            renderer.enabled =
                false;

            volumeRenderers.Add(
                renderer);
        }
    }

    private Mesh GetOrCreateVolumeMesh()
    {
        if (volumeMesh != null)
            return volumeMesh;

        volumeMesh =
            new Mesh
            {
                name =
                    "BB_UniversalPreview_UnitCube",
                hideFlags =
                    HideFlags.HideAndDontSave
            };

        volumeMesh.vertices =
            new[]
            {
                new Vector3(-0.5f, -0.5f, -0.5f),
                new Vector3( 0.5f, -0.5f, -0.5f),
                new Vector3( 0.5f, -0.5f,  0.5f),
                new Vector3(-0.5f, -0.5f,  0.5f),
                new Vector3(-0.5f,  0.5f, -0.5f),
                new Vector3( 0.5f,  0.5f, -0.5f),
                new Vector3( 0.5f,  0.5f,  0.5f),
                new Vector3(-0.5f,  0.5f,  0.5f)
            };

        volumeMesh.triangles =
            new[]
            {
                // Bottom (-Y)
                0, 1, 2, 0, 2, 3,

                // Top (+Y)
                4, 6, 5, 4, 7, 6,

                // Front (-Z)
                0, 4, 5, 0, 5, 1,

                // Right (+X)
                1, 5, 6, 1, 6, 2,

                // Back (+Z)
                2, 6, 7, 2, 7, 3,

                // Left (-X)
                3, 7, 4, 3, 4, 0
            };

        volumeMesh.RecalculateNormals();
        volumeMesh.RecalculateBounds();

        return volumeMesh;
    }

    private static Material CreateRuntimeMaterial(
        string name)
    {
        Shader shader =
            Shader.Find("Sprites/Default");

        if (shader == null)
            return null;

        Material material =
            new Material(shader)
            {
                name = name,
                hideFlags =
                    HideFlags.HideAndDontSave,
                renderQueue =
                    (int)RenderQueue.Transparent
            };

        material.SetColor(
            ColorPropertyId,
            Color.white);

        return material;
    }

    private LineRenderer CreateLine(string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(visualRoot, false);
        go.layer = 2;
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.numCapVertices = 2;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.lightProbeUsage = LightProbeUsage.Off;
        line.reflectionProbeUsage = ReflectionProbeUsage.Off;
        if (lineMaterial != null) line.sharedMaterial = lineMaterial;
        line.enabled = false;
        return line;
    }

    private void EnsureSnapLine()
    {
        if (snapLine == null)
            snapLine = CreateLine("Snap");
    }

    private void DrawSnapDiamond(Vector3 center, float radius, Color color, float width)
    {
        center.y += 0.045f;
        snapLine.enabled = true;
        snapLine.loop = true;
        snapLine.positionCount = 4;
        snapLine.startWidth = snapLine.endWidth = width;
        snapLine.startColor = snapLine.endColor = color;
        snapLine.SetPosition(0, center + new Vector3(-radius, 0f, 0f));
        snapLine.SetPosition(1, center + new Vector3(0f, 0f, radius));
        snapLine.SetPosition(2, center + new Vector3(radius, 0f, 0f));
        snapLine.SetPosition(3, center + new Vector3(0f, 0f, -radius));
    }

    private void TickSnapPulse()
    {
        if (snapLine == null || !snapLine.enabled || snapPulseStartedAt < 0f)
            return;

        const float duration = 0.28f;
        float t = Mathf.Clamp01((Time.unscaledTime - snapPulseStartedAt) / duration);
        if (t >= 1f)
        {
            snapPulseStartedAt = -1f;
            return;
        }

        Color pulse = snapColor;
        pulse.a *= 0.55f + (1f - t) * 0.45f;
        float width = Mathf.Lerp(0.052f, 0.026f, t);
        snapLine.startWidth = snapLine.endWidth = width;
        snapLine.startColor = snapLine.endColor = pulse;
    }

    private void HideAll()
    {
        HidePool(candidateLines);
        HidePool(ghostLines);
        HidePool(conflictLines);

        for (int i = 0; i < volumeRenderers.Count; i++)
            if (volumeRenderers[i] != null)
                volumeRenderers[i].enabled = false;

        if (snapLine != null) snapLine.enabled = false;
        snapPulseStartedAt = -1f;
        hadSnapPoint = false;
        lastSnapPoint = default;
    }

    private static void HidePool(List<LineRenderer> pool)
    {
        for (int i = 0; i < pool.Count; i++)
            if (pool[i] != null) pool[i].enabled = false;
    }
}
