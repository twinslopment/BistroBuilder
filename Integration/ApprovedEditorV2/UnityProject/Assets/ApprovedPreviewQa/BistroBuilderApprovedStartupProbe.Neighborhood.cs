using System;
using System.Collections;
using System.Linq;
using BistroBuilder.CameraSystem;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckEditorNeighborhood()
    {
        report.phase = "previewing the neighborhood at night from Editor V2";
        var neighborhood = FindFirstObjectByType<BistroBuilderNeighborhood>();
        var clock = FindFirstObjectByType<GameClock>();
        if (!ManagementCheck(neighborhood != null && clock != null, "The approved restaurant instantiates the neighborhood"))
            yield break;
        var lamps = neighborhood.GetComponentsInChildren<Light>();
        int hour = clock.Hour, minute = clock.Minute;
        if (!PressInterface("EditDay"))
            yield break;
        yield return new WaitForEndOfFrame();
        if (!PressInterface("LightPreset2"))
            yield break;
        yield return null;
        if (!ManagementCheck(lamps.Length > 20 && lamps.All(lamp => lamp.enabled && lamp.intensity > 0) &&
            clock.Hour == hour && clock.Minute == minute, "Editor V2 night preview lights every streetlamp without changing the game clock"))
            yield break;
        if (!PressInterface("EditDay"))
            yield break;
        yield return new WaitForEndOfFrame();
        if (!PressInterface("LightPreset0"))
            yield break;
        yield return null;
        ManagementCheck(lamps.All(lamp => !lamp.enabled), "Editor V2 day preview turns off the streetlights");
    }

    private IEnumerator CheckNeighborhood()
    {
        report.phase = "checking the neighborhood and clock-driven streetlights in normal play";
        var neighborhood = FindFirstObjectByType<BistroBuilderNeighborhood>();
        var camera = FindFirstObjectByType<BistroBuilderProfessionalCameraController>();
        var clock = FindFirstObjectByType<GameClock>();
        var climate = FindFirstObjectByType<BistroBuilderClimateService>();
        if (!ManagementCheck(neighborhood != null && camera != null && clock != null, "Normal play includes the neighborhood, camera and canonical clock"))
            yield break;

        int dwellings = neighborhood.transform.Cast<Transform>()
            .Count(obj => obj.name.StartsWith("Vivienda", StringComparison.Ordinal));
        var lamps = neighborhood.GetComponentsInChildren<Light>();
        if (!ManagementCheck(neighborhood.name == "Barrio de los Tilos" && dwellings == 13 && lamps.Length == 32 &&
            neighborhood.GetComponentsInChildren<Collider>(true).Length == 0,
            "The original 13-residence Tilos layout and 32 streetlights are active"))
            yield break;
        var surfaces = neighborhood.GetComponentsInChildren<MeshRenderer>()
            .Select(renderer => renderer.sharedMaterial)
            .Where(material => material != null && !material.shader.name.StartsWith("Bistro Builder/Weather/", StringComparison.Ordinal))
            .Distinct().ToArray();
        if (!ManagementCheck(surfaces.Length >= 35 && surfaces.All(material => material != null &&
            material.GetTexture("_BaseMap") is Texture2D color && Mathf.Max(color.width,color.height)>=1024 &&
            material.GetTexture("_BumpMap") != null && material.GetTexture("_OcclusionMap") != null) &&
            surfaces.Count(material => material.IsKeywordEnabled("_ALPHATEST_ON")) == 2 &&
            RenderSettings.customReflectionTexture is Cubemap,
            "The assembled neighborhood uses the photographic color, normal and AO maps, leaf alpha and HDR reflections"))
            yield break;

        var oldCamera = camera.CurrentState;
        var view = new BistroBuilderCameraNavigationState(new Vector3(0,1.7f,1.55f), -23f, 55f, 68f);
        camera.SetTargetState(view, true);
        if (!ManagementCheck(Mathf.Abs(camera.CurrentState.Distance - view.Distance) < .1f,
            "The regular camera can zoom out far enough to frame the whole neighborhood"))
            yield break;
        var worldCamera = camera.ControlledCamera;
        if (!ManagementCheck(worldCamera.TryGetComponent<UniversalAdditionalCameraData>(out var cameraData) &&
            cameraData.antialiasing == AntialiasingMode.SubpixelMorphologicalAntiAliasing,
            "The normal world camera antialiases the building edges at its original output resolution"))
            yield break;

        int originalHour = clock.Hour, originalMinute = clock.Minute;
        bool paused = clock.IsPaused;
        float remainder = clock.AccumulatedMinutes;
        float speed = clock.SpeedMultiplier;
        Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.8f);
        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Where(canvas => canvas.enabled && canvas.renderMode != RenderMode.WorldSpace)
            .ToArray();
        Rect oldRect = worldCamera.rect;
        float oldFieldOfView = worldCamera.fieldOfView;
        try
        {
            if (!ManagementCheck(climate != null && climate.IsInitialized, "The canonical climate is ready in the normal game"))
                yield break;
            climate.SetDebugOverride(BistroBuilderWeatherDebugPreset.Clear);
            clock.TryRestoreState(11, 0, speed, true, 0);
            yield return new WaitForSecondsRealtime(.3f);
            if (!ManagementCheck(lamps.All(lamp => !lamp.enabled), "Streetlights are off during daylight in normal play"))
                yield break;
            yield return Capture("tilos-en-juego.png");
            if (finished) yield break;

            foreach (Canvas canvas in canvases)
                canvas.enabled = false;
            worldCamera.rect = new Rect(0,0,1,1);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Capture("tilos-general.png");
            if (finished) yield break;

            camera.enabled = false;
            worldCamera.fieldOfView = 56f;
            var streetPosition = new Vector3(12.55f,3.35f,14.1f);
            var streetRotation = Quaternion.LookRotation(new Vector3(-.15f,3.18f,24.55f)-streetPosition);
            worldCamera.transform.SetPositionAndRotation(streetPosition,streetRotation);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Capture("tilos-calle.png");
            if (finished) yield break;

            var plazaPosition = new Vector3(-8.8f,4.58f,-16f);
            worldCamera.transform.SetPositionAndRotation(plazaPosition,
                Quaternion.LookRotation(new Vector3(1.35f,2.23f,-25.9f)-plazaPosition));
            yield return new WaitForSecondsRealtime(.35f);
            yield return Capture("tilos-plaza.png");
            if (finished) yield break;

            var detailPosition = new Vector3(7.31f,2.50f,20.29f);
            worldCamera.transform.SetPositionAndRotation(detailPosition,
                Quaternion.LookRotation(new Vector3(1.06f,2.26f,24.0f)-detailPosition));
            yield return new WaitForSecondsRealtime(.35f);
            yield return Capture("tilos-detalle-materiales.png");
            if (finished) yield break;

            yield return CheckRoadWeather(neighborhood, climate, worldCamera, streetPosition, streetRotation,
                detailPosition, worldCamera.transform.rotation);
            if (finished) yield break;

            clock.TryRestoreState(20, 7, speed, true, 0);
            yield return null;
            yield return null;
            if (!ManagementCheck(lamps.All(lamp => lamp.enabled && lamp.intensity > 0f && lamp.intensity < 15f),
                "Streetlights turn on gradually at dusk"))
                yield break;
            clock.TryRestoreState(22, 15, speed, true, 0, publishEvents: false);
            yield return new WaitForSecondsRealtime(.3f);
            if (!ManagementCheck(lamps.All(lamp => lamp.enabled && Mathf.Approximately(lamp.intensity, 15f)),
                "A silently restored nighttime clock lights every streetlight at full brightness"))
                yield break;
            worldCamera.transform.SetPositionAndRotation(streetPosition,streetRotation);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Capture("tilos-noche.png");
            if (finished) yield break;
            worldCamera.fieldOfView = oldFieldOfView;
            camera.enabled = true;
            camera.SetTargetState(view,true);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Capture("tilos-general-noche.png");
            if (finished) yield break;

            clock.TryRestoreState(7, 15, speed, true, 0);
            yield return null;
            yield return null;
            ManagementCheck(lamps.All(lamp => !lamp.enabled), "At dawn all streetlights turn off again");
        }
        finally
        {
            if (climate != null) climate.ClearDebugOverride();
            foreach (Canvas canvas in canvases)
                if (canvas != null)
                    canvas.enabled = true;
            worldCamera.rect = oldRect;
            worldCamera.fieldOfView = oldFieldOfView;
            camera.enabled = true;
            camera.SetTargetState(oldCamera, true);
            clock.TryRestoreState(originalHour, originalMinute, speed, paused, remainder);
        }
    }

    private IEnumerator CheckRoadWeather(BistroBuilderNeighborhood neighborhood, BistroBuilderClimateService climate,
        Camera camera, Vector3 streetPosition, Quaternion streetRotation, Vector3 detailPosition, Quaternion detailRotation)
    {
        report.phase = "verifying road spray, puddles and real wind deformation from the climate service";
        var effects = neighborhood.GetComponent<BistroBuilderNeighborhoodWeather>();
        if (!ManagementCheck(effects != null, "The Tilos prefab contains the road and wind effects"))
            yield break;
        camera.transform.SetPositionAndRotation(streetPosition, streetRotation);
        float readyBy = Time.realtimeSinceStartup + 30f;
        while (effects.Wetness > .035f && Time.realtimeSinceStartup < readyBy)
            yield return null;
        climate.SetDebugOverride(BistroBuilderWeatherDebugPreset.Rain);
        readyBy = Time.realtimeSinceStartup + 22f;
        int previousReflections = effects.ReflectionFrames;
        while (effects.Wetness < .92f && Time.realtimeSinceStartup < readyBy)
            yield return null;
        if (!ManagementCheck(effects.Wetness >= .92f && effects.ActiveDrops > 0 && effects.ActiveImpacts > 0 &&
            effects.PuddleCount >= 60 && effects.ReflectionFrames > previousReflections,
            "Rain strikes road height and generates splash rings, seeded puddles and planar reflection frames"))
            yield break;
        int layout = effects.PuddleLayout;
        yield return Capture("tilos-lluvia.png");
        if (finished) yield break;
        var close = new Vector3(10.1f,1.52f,15.45f);
        camera.transform.SetPositionAndRotation(close, Quaternion.LookRotation(new Vector3(4.4f,.63f,19.45f)-close));
        yield return new WaitForSecondsRealtime(.45f);
        yield return Capture("tilos-charcos.png");
        if (finished) yield break;

        climate.SetDebugOverride(BistroBuilderWeatherDebugPreset.Clear);
        yield return new WaitForSecondsRealtime(2.0f);
        if (!ManagementCheck(effects.RainIntensity < .01f && effects.Wetness > .4f && effects.Wetness < .93f &&
            effects.ActiveDrops == 0 && effects.PuddleLayout == layout,
            "The falling rain stops while its existing puddles persist and start drying"))
            yield break;
        readyBy = Time.realtimeSinceStartup + 30f;
        while (effects.Wetness > .01f && Time.realtimeSinceStartup < readyBy)
            yield return null;
        if (!ManagementCheck(effects.Wetness <= .01f, "The dry road clears the weather surface"))
            yield break;
        climate.SetDebugOverride(BistroBuilderWeatherDebugPreset.Rain);
        yield return new WaitForSecondsRealtime(.9f);
        if (!ManagementCheck(effects.PuddleLayout != layout && effects.PuddleCount >= 60,
            "A later shower creates a different stable puddle layout"))
            yield break;
        climate.SetDebugOverride(BistroBuilderWeatherDebugPreset.Clear);
        yield return new WaitForSecondsRealtime(3.6f);

        camera.transform.SetPositionAndRotation(detailPosition, detailRotation);
        var geometry = neighborhood.GetComponentsInChildren<MeshFilter>();
        var leaves = geometry.First(filter => filter.name.StartsWith("Tilo · hojas", StringComparison.Ordinal));
        var cloth = geometry.First(filter => filter.name.StartsWith("Toldo ·", StringComparison.Ordinal));
        Vector3[] leafRest = leaves.sharedMesh.vertices;
        Vector3[] clothRest = cloth.sharedMesh.vertices;
        climate.SetDebugOverride(BistroBuilderWeatherDebugPreset.Wind);
        yield return new WaitForSecondsRealtime(1.75f);
        Vector3[] leafMoved = leaves.sharedMesh.vertices;
        Vector3[] clothMoved = cloth.sharedMesh.vertices;
        int looseCloth = Array.FindIndex(cloth.sharedMesh.uv2, flex => flex.x > .99f);
        if (!ManagementCheck(effects.WindStrength > .85f && looseCloth >= 0 &&
            Vector3.Distance(leafRest[0], leafMoved[0]) < .0001f &&
            Vector3.Distance(leafRest[2], leafMoved[2]) > .016f &&
            Vector3.Distance(clothRest[0], clothMoved[0]) < .0001f &&
            Vector3.Distance(clothRest[looseCloth], clothMoved[looseCloth]) > .014f,
            "Wind bends real leaf and cloth vertices while their attachments remain pinned"))
            yield break;
        yield return Capture("tilos-viento.png");
        if (finished) yield break;
        for (int frame = 0; frame < 18; frame++)
        {
            yield return new WaitForSecondsRealtime(.09f);
            yield return Capture($"viento-{frame:00}.png");
            if (finished) yield break;
        }
        climate.SetDebugOverride(BistroBuilderWeatherDebugPreset.Clear);
        yield return new WaitForSecondsRealtime(2.4f);
        if (!ManagementCheck(effects.WindStrength < .01f &&
            Vector3.Distance(leafRest[2], leaves.sharedMesh.vertices[2]) < .001f &&
            Vector3.Distance(clothRest[looseCloth], cloth.sharedMesh.vertices[looseCloth]) < .001f,
            "Leaves and awnings return to their resting shape when the gust ends"))
            yield break;
    }
}
