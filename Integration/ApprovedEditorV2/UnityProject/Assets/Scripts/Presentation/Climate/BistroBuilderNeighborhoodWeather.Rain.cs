using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class BistroBuilderNeighborhoodWeather
{
    private const int WaterLayer = 4;
    private const int ReflectionWidth = 640;
    private const int MaxDrops = 490;
    private const float ImpactDuration = .62f;
    private static readonly int Amount = Shader.PropertyToID("_Amount");
    private static readonly int RainAmount = Shader.PropertyToID("_Rain");
    private static readonly int EffectTime = Shader.PropertyToID("_EffectTime");
    private static readonly int ReflectionMap = Shader.PropertyToID("_ReflectionMap");
    private static readonly int ReflectionMatrix = Shader.PropertyToID("_ReflectionVP");
    private readonly List<Drop> drops = new(MaxDrops);
    private readonly List<Bounds> visibleRoads = new(4);
    private readonly GeometryBatch streakBatch = new();
    private readonly GeometryBatch puddleBatch = new();
    private readonly UniversalRenderPipeline.SingleCameraRequest reflectionRequest = new();
    private readonly System.Random dropRandom = new(60439);
    private Transform effectsRoot;
    private MeshRenderer puddleRenderer;
    private MeshRenderer streakRenderer;
    private Mesh puddleMesh;
    private Mesh streakMesh;
    private Material puddleMaterial;
    private Material streakMaterial;
    private Camera reflectionCamera;
    private RenderTexture reflection;
    private int rainSeed;
    private bool rebuildPuddles;
    private float spawnDebt;
    private float nextReflection;

    internal int ActiveDrops { get; private set; }
    internal int ActiveImpacts { get; private set; }
    internal int PuddleCount => puddleMesh != null ? puddleMesh.vertexCount / 4 : 0;
    internal int PuddleLayout { get; private set; }
    internal int ReflectionFrames { get; private set; }

    private struct Drop
    {
        public Vector3 Impact;
        public float Speed;
        public float Flight;
        public float Age;
        public float Scale;
    }

    private void UpdateRain(Camera camera, float dt)
    {
        bool visible = rain > .003f || Wetness > .003f || drops.Count > 0;
        if (!visible)
        {
            if (puddleRenderer != null) puddleRenderer.enabled = false;
            if (streakRenderer != null) streakRenderer.enabled = false;
            spawnDebt = 0f;
            return;
        }
        if (roads == null || roads.Length == 0)
            return;
        if (effectsRoot == null)
            CreateRain();
        if (rebuildPuddles)
            BuildPuddles();
        puddleRenderer.enabled = Wetness > .025f;
        puddleMaterial.SetFloat(Amount, Wetness);
        puddleMaterial.SetFloat(RainAmount, rain);
        puddleMaterial.SetFloat(EffectTime, animationTime);

        if (puddleRenderer.enabled && animationTime >= nextReflection)
        {
            nextReflection = animationTime + .085f;
            RenderReflection(camera);
        }
        UpdateDrops(camera, dt);
    }

    private void CreateRain()
    {
        effectsRoot = new GameObject("Lluvia · cámara y superficies").transform;
        effectsRoot.SetParent(transform, false);
        puddleMaterial = new Material(Resources.Load<Shader>("BistroBuilder/Weather/RoadPuddles"));
        streakMaterial = new Material(Resources.Load<Shader>("BistroBuilder/Weather/RoadRain"));
        puddleRenderer = RainMesh("Charcos", puddleMaterial, out puddleMesh);
        streakRenderer = RainMesh("Gotas, salpicaduras y ondas", streakMaterial, out streakMesh);
        streakMesh.MarkDynamic();
        rebuildPuddles = true;
    }

    private MeshRenderer RainMesh(string label, Material material, out Mesh mesh)
    {
        var node = new GameObject(label) { layer = WaterLayer };
        node.transform.SetParent(effectsRoot, false);
        // The effect batches are built in world space for the reflected camera.
        node.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        mesh = new Mesh { name = label };
        node.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = node.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        return renderer;
    }

    private void BuildPuddles()
    {
        rebuildPuddles = false;
        PuddleLayout = rainSeed;
        var random = new System.Random(rainSeed);
        puddleBatch.Clear();
        foreach (Bounds road in roads)
        {
            bool alongZ = road.size.z > road.size.x;
            int count = Mathf.CeilToInt(Mathf.Max(road.size.x, road.size.z) / 5.4f);
            float halfWidth = (alongZ ? road.extents.x : road.extents.z);
            float halfLength = (alongZ ? road.extents.z : road.extents.x);
            for (int i = 0; i < count; i++)
            {
                float fraction = (i + Range(random, .24f, .76f)) / count;
                float length = Mathf.Lerp(-halfLength + 2f, halfLength - 2f, fraction);
                float side = i % 2 == 0 ? -1f : 1f;
                float edgeBias = Range(random, .46f, .70f);
                float cross = halfWidth * side * edgeBias;
                Vector3 local = road.center;
                local.x += alongZ ? cross : length;
                local.z += alongZ ? length : cross;
                Vector3 center = transform.TransformPoint(local) + Vector3.up * .0035f;
                Vector3 across = transform.TransformDirection(alongZ ? Vector3.right : Vector3.forward) *
                    Range(random, .36f, .84f);
                Vector3 along = transform.TransformDirection(alongZ ? Vector3.forward : Vector3.right) *
                    Range(random, .78f, 1.97f);
                across += along * Range(random, -.12f, .12f);
                puddleBatch.Quad(center, across, along, Color.white, new Vector2(Range(random, .05f, .98f), 0f));
            }
        }
        puddleBatch.Upload(puddleMesh);
    }

    private void UpdateDrops(Camera camera, float dt)
    {
        visibleRoads.Clear();
        Vector3 observer = transform.InverseTransformPoint(camera.transform.position);
        var range = new Bounds(new Vector3(observer.x, 0f, observer.z), new Vector3(64f, 4f, 64f));
        float totalArea = 0f;
        foreach (Bounds road in roads)
        {
            Vector3 minimum = Vector3.Max(road.min, range.min);
            Vector3 maximum = Vector3.Min(road.max, range.max);
            if (minimum.x >= maximum.x || minimum.z >= maximum.z) continue;
            var selection = new Bounds();
            selection.SetMinMax(minimum, maximum);
            visibleRoads.Add(selection);
            totalArea += selection.size.x * selection.size.z;
        }

        spawnDebt += Mathf.Min(255f, totalArea * .38f) * rain * dt;
        int available = Mathf.Min(Mathf.FloorToInt(spawnDebt), MaxDrops - drops.Count);
        spawnDebt -= Mathf.Floor(spawnDebt);
        for (int i = 0; i < available; i++)
        {
            float sample = Range(dropRandom, 0f, totalArea);
            Bounds road = visibleRoads[visibleRoads.Count - 1];
            foreach (Bounds candidate in visibleRoads)
            {
                sample -= candidate.size.x * candidate.size.z;
                if (sample > 0f) continue;
                road = candidate;
                break;
            }
            drops.Add(new Drop
            {
                Impact = transform.TransformPoint(new Vector3(Range(dropRandom, road.min.x, road.max.x),
                    road.center.y, Range(dropRandom, road.min.z, road.max.z))),
                Speed = Range(dropRandom, 11f, 16.5f),
                Flight = Range(dropRandom, .53f, .81f),
                Scale = Range(dropRandom, .68f, 1.32f)
            });
        }
        DrawDrops(camera, dt);
    }

    private void DrawDrops(Camera camera, float dt)
    {
        streakBatch.Clear();
        ActiveDrops = ActiveImpacts = 0;
        Vector3 right = camera.transform.right;
        right.y = 0f;
        right.Normalize();
        Vector3 cameraPosition = camera.transform.position;
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            Drop drop = drops[i];
            drop.Age += dt;
            float afterContact = drop.Age - drop.Flight;
            if (afterContact >= ImpactDuration)
            {
                drops[i] = drops[^1];
                drops.RemoveAt(drops.Count - 1);
                continue;
            }
            drops[i] = drop;
            float distance = Vector3.Distance(cameraPosition, drop.Impact);
            if (afterContact < 0f)
            {
                ActiveDrops++;
                float width = Mathf.Clamp(distance * .0015f, .011f, .038f);
                float alpha = Mathf.Lerp(.48f, .17f, Mathf.InverseLerp(7f, 46f, distance));
                streakBatch.Quad(drop.Impact + Vector3.up * (-afterContact * drop.Speed + .19f),
                    right * width, Vector3.up * (.19f * drop.Scale),
                    new Color(.72f, .81f, .89f, alpha), Vector2.zero);
                continue;
            }

            ActiveImpacts++;
            float life = afterContact / ImpactDuration;
            float radius = drop.Scale * Mathf.Lerp(.018f, .255f, life);
            float opacity = Mathf.Lerp(.66f, .30f, Mathf.InverseLerp(9f, 34f, distance)) *
                Mathf.SmoothStep(1f, 0f, life) * Mathf.Lerp(.57f, 1f, Wetness);
            streakBatch.Quad(drop.Impact + Vector3.up * .020f, Vector3.right * radius, Vector3.forward * radius,
                new Color(.70f, .80f, .86f, opacity), Vector2.right);
            if (afterContact < .21f && distance < 25f)
            {
                // Ejected drops follow short ballistic arcs from the actual
                // road contact. Their source and the ring share a position.
                float splashAlpha = opacity * (1f - afterContact / .21f);
                for (int bead = -1; bead <= 1; bead++)
                {
                    Vector3 spread = right * (bead * .48f * afterContact);
                    float height = .022f + afterContact * (1.32f - afterContact * 5.9f);
                    float size = (.012f + Mathf.Abs(bead) * .002f) * drop.Scale;
                    streakBatch.Quad(drop.Impact + spread + Vector3.up * height, right * size,
                        Vector3.up * size, new Color(.77f, .86f, .92f, splashAlpha), new Vector2(2f, 0f));
                }
            }
        }
        streakRenderer.enabled = streakBatch.Count > 0;
        streakBatch.Upload(streakMesh);
    }

    private void RenderReflection(Camera source)
    {
        float floor = transform.TransformPoint(roads[0].center).y;
        if (source.transform.position.y <= floor + .06f) return;
        if (reflectionCamera == null)
        {
            var cameraObject = new GameObject("Reflejo del asfalto");
            cameraObject.transform.SetParent(effectsRoot, false);
            reflectionCamera = cameraObject.AddComponent<Camera>();
            reflectionCamera.enabled = false;
            var data = reflectionCamera.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
        }

        int height = Mathf.Clamp(Mathf.RoundToInt(ReflectionWidth / source.aspect), 256, 512);
        if (reflection == null || height != reflection.height)
        {
            if (reflection != null) Destroy(reflection);
            reflection = new RenderTexture(ReflectionWidth, height, 24, RenderTextureFormat.DefaultHDR)
            {
                name = "Reflejos del Barrio de los Tilos",
                useMipMap = true,
                autoGenerateMips = false,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            reflection.Create();
        }

        var mirror = Matrix4x4.Scale(new Vector3(1f, -1f, 1f));
        mirror.m13 = 2f * floor;
        reflectionCamera.CopyFrom(source);
        reflectionCamera.enabled = false;
        reflectionCamera.cameraType = CameraType.Reflection;
        reflectionCamera.targetTexture = reflection;
        reflectionCamera.rect = new Rect(0f, 0f, 1f, 1f);
        reflectionCamera.cullingMask = source.cullingMask & ~((1 << WaterLayer) | (1 << 5));
        reflectionCamera.useOcclusionCulling = false;
        reflectionCamera.allowMSAA = false;
        Vector3 mirroredPosition = mirror.MultiplyPoint3x4(source.transform.position);
        reflectionCamera.transform.SetPositionAndRotation(mirroredPosition, Quaternion.LookRotation(
            Vector3.Reflect(source.transform.forward, Vector3.up), Vector3.Reflect(source.transform.up, Vector3.up)));
        reflectionCamera.worldToCameraMatrix = source.worldToCameraMatrix * mirror;
        reflectionCamera.projectionMatrix = source.projectionMatrix;
        Vector3 position = reflectionCamera.worldToCameraMatrix.MultiplyPoint(new Vector3(0f, floor + .028f, 0f));
        Vector3 normal = reflectionCamera.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
        reflectionCamera.projectionMatrix = reflectionCamera.CalculateObliqueMatrix(
            new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(position, normal)));
        reflectionCamera.ResetCullingMatrix();
        reflectionRequest.destination = reflection;
        if (!RenderPipeline.SupportsRenderRequest(reflectionCamera, reflectionRequest)) return;

        bool inverted = GL.invertCulling;
        try
        {
            GL.invertCulling = !inverted;
            RenderPipeline.SubmitRenderRequest(reflectionCamera, reflectionRequest);
        }
        finally
        {
            GL.invertCulling = inverted;
        }
        reflection.GenerateMips();
        puddleMaterial.SetTexture(ReflectionMap, reflection);
        puddleMaterial.SetMatrix(ReflectionMatrix,
            GL.GetGPUProjectionMatrix(reflectionCamera.projectionMatrix, true) * reflectionCamera.worldToCameraMatrix);
        ReflectionFrames++;
    }

    private void ReleaseRain()
    {
        drops.Clear();
        ActiveDrops = ActiveImpacts = 0;
        if (reflection != null) Destroy(reflection);
        if (effectsRoot != null) Destroy(effectsRoot.gameObject);
        if (puddleMesh != null) Destroy(puddleMesh);
        if (streakMesh != null) Destroy(streakMesh);
        if (puddleMaterial != null) Destroy(puddleMaterial);
        if (streakMaterial != null) Destroy(streakMaterial);
        effectsRoot = null;
        reflectionCamera = null;
        reflection = null;
    }

    private static float Range(System.Random random, float minimum, float maximum) =>
        Mathf.Lerp(minimum, maximum, (float)random.NextDouble());

    private sealed class GeometryBatch
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector4> uv = new();
        private readonly List<Color> colors = new();
        private readonly List<int> triangles = new();

        public int Count => vertices.Count;

        public void Clear()
        {
            vertices.Clear();
            uv.Clear();
            colors.Clear();
            triangles.Clear();
        }

        public void Quad(Vector3 center, Vector3 right, Vector3 up, Color color, Vector2 data)
        {
            int index = vertices.Count;
            vertices.Add(center - right - up);
            vertices.Add(center + right - up);
            vertices.Add(center + right + up);
            vertices.Add(center - right + up);
            uv.Add(new Vector4(0, 0, data.x, data.y));
            uv.Add(new Vector4(1, 0, data.x, data.y));
            uv.Add(new Vector4(1, 1, data.x, data.y));
            uv.Add(new Vector4(0, 1, data.x, data.y));
            for (int i = 0; i < 4; i++) colors.Add(color);
            triangles.Add(index);
            triangles.Add(index + 1);
            triangles.Add(index + 2);
            triangles.Add(index);
            triangles.Add(index + 2);
            triangles.Add(index + 3);
        }

        public void Upload(Mesh mesh)
        {
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }
    }
}
