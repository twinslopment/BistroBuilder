using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class BistroBuilderNeighborhood : MonoBehaviour
{
    public const string ResourcePath = "BistroBuilder/Neighborhood/Barrio de los Tilos";

    [SerializeField] private Light[] streetlights;
    [SerializeField] private Renderer[] lanternGlass;
    [SerializeField] private Renderer[] apartmentGlass;
    [SerializeField] private Material daylightSkybox;
    [SerializeField] private Texture daylightReflection;

    private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    private static readonly Color LanternEmission = new Color(4f, 2.1f, .65f);
    private static readonly Color WindowEmission = new Color(1.32f, .57f, .17f);
    private GameClock clock;
    private Light sun;
    private Color daySunColor;
    private float daySunIntensity;
    private AmbientMode dayAmbientMode;
    private Color dayAmbientLight;
    private Material daySky;
    private Material nightSky;
    private BistroBuilderNeighborhoodWeather weather;
    private float dayReflectionIntensity;
    private float previewDarkness;
    private float appliedWetness = -1f;
    private static readonly int Exposure = Shader.PropertyToID("_Exposure");
    private static readonly int SkyTint = Shader.PropertyToID("_Tint");
    private MaterialPropertyBlock properties;
    private int appliedMinute = -1;
    private bool previewing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= InstallInScene;
        SceneManager.sceneLoaded += InstallInScene;
        InstallInScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void InstallInScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Prototype_Restaurant" || !scene.isLoaded)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.TryGetComponent<BistroBuilderNeighborhood>(out _))
                return;

        var prefab = Resources.Load<GameObject>(ResourcePath);
        if (prefab == null)
            return;

        var neighborhood = Instantiate(prefab);
        neighborhood.name = prefab.name;
        SceneManager.MoveGameObjectToScene(neighborhood, scene);
    }

    private void Start()
    {
        weather = GetComponent<BistroBuilderNeighborhoodWeather>();
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            if (clock == null)
                clock = root.GetComponentInChildren<GameClock>();
            if (sun == null && root.TryGetComponent<Light>(out var light) && light.type == LightType.Directional)
                sun = light;
        }

        if (RenderSettings.sun != null && RenderSettings.sun.gameObject.scene == gameObject.scene)
            sun = RenderSettings.sun;
        if (sun != null)
        {
            daySunColor = sun.color;
            daySunIntensity = sun.intensity;
        }
        dayAmbientMode = RenderSettings.ambientMode;
        dayAmbientLight = RenderSettings.ambientLight;
        daySky = RenderSettings.skybox;
        dayReflectionIntensity = RenderSettings.reflectionIntensity;
        if (daylightReflection != null)
        {
            daySky = daylightSkybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = daylightReflection;
            if (sun != null)
                sun.shadowStrength = .81f;
        }
        else if (daylightSkybox != null)
        {
            daySky = daylightSkybox;
            daySunIntensity *= .76f;
            dayAmbientMode = AmbientMode.Flat;
            dayAmbientLight = new Color(.65f,.65f,.65f);
            if (sun != null)
                sun.shadowStrength = .34f;
        }
        var worldCamera = Camera.main;
        if (worldCamera != null && worldCamera.TryGetComponent<UniversalAdditionalCameraData>(out var cameraData))
        {
            BistroBuilderRenderResolution.ConfigureGeometryAntialiasing(worldCamera, cameraData,
                UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset);
        }
        properties = new MaterialPropertyBlock();
    }

    private void OnDestroy()
    {
        if (nightSky == null)
            return;
        if (RenderSettings.skybox == nightSky)
            RenderSettings.skybox = daySky;
        Destroy(nightSky);
    }

    private void LateUpdate()
    {
        bool weatherChanged = Mathf.Abs((weather != null ? weather.Wetness : 0f) - appliedWetness) > .006f;
        if (previewing)
        {
            if (weatherChanged) ApplyLighting(previewDarkness);
            return;
        }
        if (clock == null)
            return;

        // SaveGame can restore the clock silently before publishing the loaded session.
        int minute = clock.Hour * 60 + clock.Minute;
        if (minute == appliedMinute && !weatherChanged)
            return;

        appliedMinute = minute;
        ApplyLighting(NightFraction(minute));
    }

    private void ApplyLighting(float darkness)
    {
        float wetness = weather != null ? weather.Wetness : 0f;
        appliedWetness = wetness;
        ApplyStreetlights(darkness);
        if (sun != null)
        {
            Color dusk = Color.Lerp(daySunColor,new Color(1f,.72f,.48f),Mathf.Sin(Mathf.PI*darkness)*.43f);
            sun.color = Color.Lerp(dusk, new Color(.36f, .53f, .84f), darkness);
            sun.intensity = daySunIntensity * Mathf.Lerp(1f, .15f, darkness) * Mathf.Lerp(1f, .58f, wetness);
        }
        RenderSettings.ambientMode = darkness > 0f ? AmbientMode.Flat : dayAmbientMode;
        RenderSettings.ambientLight = Color.Lerp(dayAmbientLight, new Color(.25f, .33f, .49f), darkness);
        if (daylightReflection != null)
            RenderSettings.reflectionIntensity = dayReflectionIntensity * Mathf.Lerp(1f,.17f,darkness);
        if (daySky == null || !daySky.HasProperty(Exposure))
            return;
        if (darkness <= 0f && wetness <= .006f)
        {
            RenderSettings.skybox = daySky;
            return;
        }
        if (nightSky == null)
            nightSky = new Material(daySky);
        nightSky.SetFloat(Exposure, daySky.GetFloat(Exposure) * Mathf.Lerp(1f, .12f, darkness) *
            Mathf.Lerp(1f, .77f, wetness));
        if (daySky.HasProperty(SkyTint))
            nightSky.SetColor(SkyTint, Color.Lerp(daySky.GetColor(SkyTint), new Color(.46f, .50f, .54f), wetness));
        RenderSettings.skybox = nightSky;
    }

    public void PreviewLighting(int preset)
    {
        previewing = true;
        previewDarkness = preset == 0 ? 0f : preset == 1 ? .48f : 1f;
        ApplyLighting(previewDarkness);
    }

    public void RestoreClockLighting()
    {
        previewing = false;
        appliedMinute = -1;
    }

    public static float NightFraction(int minute)
    {
        const int dawn = 6 * 60;
        const int dusk = 19 * 60 + 30;
        const int transition = 75;
        float morning = 1f - Mathf.InverseLerp(dawn, dawn + transition, minute);
        float evening = Mathf.InverseLerp(dusk, dusk + transition, minute);
        return Mathf.SmoothStep(0f, 1f, Mathf.Max(morning, evening));
    }

    private void ApplyStreetlights(float darkness)
    {
        float glow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .65f, darkness));
        foreach (Light lamp in streetlights)
        {
            lamp.enabled = glow > .01f;
            lamp.intensity = 15f * glow;
        }
        SetEmission(lanternGlass, LanternEmission * glow);
        SetEmission(apartmentGlass, WindowEmission * glow);
    }

    private void SetEmission(Renderer[] renderers, Color emission)
    {
        properties ??= new MaterialPropertyBlock();
        properties.SetColor(Emission, emission);
        foreach (Renderer renderer in renderers)
            renderer.SetPropertyBlock(properties);
    }
}
