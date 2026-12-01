using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public sealed partial class BistroBuilderNeighborhoodWeather : MonoBehaviour
{
    [SerializeField] private Bounds[] roads;
    [SerializeField] private MeshRenderer[] asphalt;
    [SerializeField] private MeshFilter[] leaves;
    [SerializeField] private MeshFilter[] awnings;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
    private static readonly int BumpScale = Shader.PropertyToID("_BumpScale");
    private readonly List<WindMesh> windMeshes = new();
    private MaterialPropertyBlock surfaceProperties;
    private BistroBuilderClimateService climate;
    private Camera worldCamera;
    private bool raining;
    private bool windy;
    private float rain;
    private float wind;
    private float animationTime;
    private float windStep;
    private float previousWetness = -1f;
    private int showerIndex;

    internal float Wetness { get; private set; }
    internal float RainIntensity => rain;
    internal float WindStrength => wind;

    private void OnEnable()
    {
        climate = FindFirstObjectByType<BistroBuilderClimateService>();
        if (climate == null) return;
        climate.WeatherChanged += ApplyWeather;
        if (climate.IsInitialized)
            ApplyWeather(climate.CurrentWeather);
    }

    private void ApplyWeather(BistroBuilderWeatherState state)
    {
        if (state == null) return;
        if (state.isRaining && !raining && Wetness < .04f)
        {
            unchecked
            {
                rainSeed = climate.RuntimeSeed * 397 ^ state.dayIndex * 359 ^ state.hour * 2593 ^ ++showerIndex;
            }
            rebuildPuddles = true;
        }
        raining = state.isRaining;
        windy = state.isWindy;
    }

    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        animationTime += dt;
        rain = Mathf.MoveTowards(rain, raining ? 1f : 0f, dt * (raining ? .86f : 1.45f));
        Wetness = Mathf.MoveTowards(Wetness, raining ? 1f : 0f, dt * (raining ? .24f : .072f));
        float oldWind = wind;
        wind = Mathf.MoveTowards(wind, windy ? 1f : 0f, dt * (windy ? .94f : .52f));
        if (!Mathf.Approximately(previousWetness, Wetness))
            UpdateWetAsphalt();
        if (wind > 0f || oldWind > 0f)
            UpdateWind(dt);

        if (rain <= 0f && Wetness <= 0f && effectsRoot == null)
            return;
        if (worldCamera == null || !worldCamera.isActiveAndEnabled)
            worldCamera = Camera.main;
        if (worldCamera != null)
            UpdateRain(worldCamera, dt);
    }

    private void UpdateWetAsphalt()
    {
        previousWetness = Wetness;
        surfaceProperties ??= new MaterialPropertyBlock();
        foreach (var renderer in asphalt)
        {
            if (renderer == null) continue;
            var material = renderer.sharedMaterial;
            renderer.GetPropertyBlock(surfaceProperties);
            float darkening = Mathf.Lerp(1f, .54f, Wetness);
            Color tint = material.GetColor(BaseColor);
            tint.r *= darkening;
            tint.g *= darkening;
            tint.b *= Mathf.Lerp(1f, .64f, Wetness);
            surfaceProperties.SetColor(BaseColor, tint);
            surfaceProperties.SetFloat(Smoothness, Mathf.Lerp(material.GetFloat(Smoothness), .96f, Wetness));
            surfaceProperties.SetFloat(BumpScale, material.GetFloat(BumpScale) * Mathf.Lerp(1f, .80f, Wetness));
            renderer.SetPropertyBlock(surfaceProperties);
        }
    }

    private void UpdateWind(float dt)
    {
        if (windMeshes.Count == 0)
        {
            foreach (var filter in leaves)
                windMeshes.Add(new WindMesh(filter, false));
            foreach (var filter in awnings)
                windMeshes.Add(new WindMesh(filter, true));
        }
        windStep += dt;
        if (wind > 0f && windStep < 1f / 30f) return;
        windStep = 0f;
        foreach (var mesh in windMeshes)
            mesh.Bend(animationTime, wind);
    }

    private void OnDisable()
    {
        if (climate != null)
            climate.WeatherChanged -= ApplyWeather;
        raining = windy = false;
        rain = wind = Wetness = 0f;
        if (asphalt != null)
            UpdateWetAsphalt();
        foreach (var mesh in windMeshes)
            mesh.Release();
        windMeshes.Clear();
        ReleaseRain();
    }

    private sealed class WindMesh
    {
        private static readonly Vector3 WindHeading = new Vector3(.84f, 0f, .54f);
        private readonly MeshFilter filter;
        private readonly Mesh source;
        private readonly Mesh moving;
        private readonly Vector3[] rest;
        private readonly Vector3[] vertices;
        private readonly Vector2[] flex;
        private readonly Vector3 heading;
        private readonly float phase;

        public WindMesh(MeshFilter filter, bool cloth)
        {
            this.filter = filter;
            source = filter.sharedMesh;
            moving = Instantiate(source);
            moving.name = source.name + " (viento)";
            moving.MarkDynamic();
            rest = source.vertices;
            vertices = (Vector3[])rest.Clone();
            flex = cloth ? source.uv2 : null;
            heading = filter.transform.InverseTransformVector(WindHeading).normalized;
            Vector3 location = filter.transform.position;
            phase = location.x * .41f + location.z * .27f;
            Bounds bounds = source.bounds;
            bounds.Expand(.42f);
            moving.bounds = bounds;
            filter.sharedMesh = moving;
        }

        public void Bend(float time, float strength)
        {
            float gust = .67f + .22f * Mathf.Sin(time * 2.05f + phase) +
                .11f * Mathf.Sin(time * 3.21f + phase * 2.17f);
            if (flex == null)
            {
                // Each foliage card is four vertices. Its root follows the twig,
                // while the leaf tips translate and twist around that attachment.
                for (int i = 0; i < rest.Length; i += 4)
                {
                    Vector3 origin = (rest[i] + rest[i + 1]) * .5f;
                    float offset = origin.x * 2.93f + origin.y * 1.72f + origin.z * 2.38f;
                    float flutter = Mathf.Sin(time * 9.2f + offset);
                    float bend = strength * gust * (.095f + .049f * Mathf.Sin(time * 4.18f + offset * .45f));
                    Vector3 shift = heading * bend + Vector3.up * (strength * .033f * flutter);
                    Vector3 roll = Vector3.up * (flutter * strength * .027f);
                    vertices[i + 2] = rest[i + 2] + shift + roll;
                    vertices[i + 3] = rest[i + 3] + shift - roll;
                }
            }
            else
            {
                // The authored weights pin the attachment and bar, with the
                // hem free to lift and the main fabric free to ripple between.
                for (int i = 0; i < rest.Length; i++)
                {
                    Vector3 point = rest[i];
                    float fold = Mathf.Sin(time * 7.8f + point.x * 7.6f - point.z * 5.4f + phase);
                    float amount = strength * flex[i].x;
                    vertices[i] = point + amount * new Vector3(
                        heading.x * .020f * gust, .058f * gust + .039f * fold, .094f * gust + .039f * fold);
                }
            }
            moving.SetVertices(vertices, 0, vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            if (flex != null)
            {
                moving.RecalculateNormals();
                moving.RecalculateTangents();
            }
        }

        public void Release()
        {
            if (filter != null) filter.sharedMesh = source;
            Destroy(moving);
        }
    }
}
