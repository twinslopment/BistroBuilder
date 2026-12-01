using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;

/// <summary>Batch-mode visual snapshot of the installed waiter service actor: orbiting camera, walk clip playing,
/// on an isolated stage far from restaurant furniture. Review only; the scene is never saved.</summary>
public static class BistroBuilderWaiterServiceSnapshot
{
    const string Prototype = "Assets/Scenes/Prototype_Restaurant.unity";
    const string WalkClipPath = "Assets/Art/Characters/MeshyWaiter/MixamoWalk.fbx";
    const string Output = "CaptureOutput/WaiterWalkDemo";
    const int Width = 640, Height = 640, TotalFrames = 72;
    static readonly Vector3 Stage = new Vector3(400f, 0f, 400f);

    [MenuItem("Bistro Builder/Waiters/Capture walk demo (batch)")]
    public static void Capture()
    {
        GameObject floor = null, light = null, camGo = null;
        try
        {
            EditorSceneManager.OpenScene(Prototype);
            var waiter = UnityEngine.Object.FindFirstObjectByType<Waiter>(FindObjectsInactive.Include);
            if (waiter == null) throw new Exception("No Waiter found in Prototype_Restaurant scene.");
            var presenter = waiter.GetComponent<BistroBuilderWaiterServicePresentation>();
            if (presenter == null) throw new Exception("Waiter has no BistroBuilderWaiterServicePresentation. Run the installer first.");
            if (presenter.Profile == null) throw new Exception("Presenter has no profile assigned.");

            presenter.Configure(presenter.Profile);
            Animator animator = presenter.Animator;
            if (animator == null) throw new Exception("Presenter did not build an animator (no character visual).");

            // Move the whole waiter to an isolated stage, far from tables/chairs, so nothing occludes the camera.
            Vector3 originalPosition = waiter.transform.position;
            Quaternion originalRotation = waiter.transform.rotation;
            waiter.transform.position = Stage;
            waiter.transform.rotation = Quaternion.identity;

            floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "BB_SnapshotFloor";
            floor.transform.position = Stage + Vector3.down * 0.001f;
            floor.transform.localScale = new Vector3(2f, 1f, 2f);

            light = new GameObject("BB_SnapshotLight");
            var lightComp = light.AddComponent<Light>();
            lightComp.type = LightType.Directional;
            lightComp.intensity = 1.2f;
            light.transform.position = Stage + Vector3.up * 5f;
            light.transform.rotation = Quaternion.Euler(45f, 35f, 0f);

            AnimationClip walkClip = null;
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(WalkClipPath))
                if (sub is AnimationClip c && !c.name.StartsWith("__")) { walkClip = c; break; }
            if (walkClip == null) throw new Exception("Walk clip not found at " + WalkClipPath);

            camGo = new GameObject("BB_SnapshotCamera");
            Camera camera = camGo.AddComponent<Camera>();
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;

            Vector3 focus = animator.transform.position + Vector3.up * 0.95f;

            var graph = PlayableGraph.Create("BB_SnapshotWalk");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "walk", animator);
            var playable = AnimationClipPlayable.Create(graph, walkClip);
            playable.SetApplyFootIK(false);
            playable.SetTime(0);
            output.SetSourcePlayable(playable);
            graph.Play();

            var rt = new RenderTexture(Width, Height, 24);
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var previousActive = RenderTexture.active;
            Directory.CreateDirectory(Output);
            float dt = 1f / 30f;
            try
            {
                camera.targetTexture = rt;
                for (int frame = 0; frame < TotalFrames; frame++)
                {
                    if (frame > 0) graph.Evaluate(dt);
                    float t = frame / (float)TotalFrames;
                    float angle = 20f + t * 140f;
                    camera.transform.position = focus + Quaternion.Euler(0, angle, 0) * (Vector3.back * 3.6f + Vector3.up * 1.0f);
                    camera.transform.LookAt(focus);
                    camera.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(Output, "frame_" + frame.ToString("D3") + ".png"), tex.EncodeToPNG());
                }
            }
            finally
            {
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                graph.Destroy();
                waiter.transform.position = originalPosition;
                waiter.transform.rotation = originalRotation;
            }

            Debug.Log("WAITER_SNAPSHOT|PASS|frames=" + TotalFrames + "|folder=" + Output);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else throw;
        }
        finally
        {
            if (camGo != null) UnityEngine.Object.DestroyImmediate(camGo);
            if (floor != null) UnityEngine.Object.DestroyImmediate(floor);
            if (light != null) UnityEngine.Object.DestroyImmediate(light);
        }
    }
}
