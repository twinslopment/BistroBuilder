#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Reproducible comparison of the previous exported gait and the current runtime gait.</summary>
[DefaultExecutionOrder(1000)]
public sealed class BistroBuilderWaiterComparisonProbe : MonoBehaviour
{
    public GameObject Before;
    public AnimationClip BeforeClip;
    public Waiter After;
    public Camera ReviewCamera;
    private int frame;
    private RenderTexture target;
    private Texture2D pixels;
    private BistroBuilderWaiterServicePresentation presentation;
    private Transform beforeHips;
    private Transform afterHips;
    private bool ready;
    private const string Output = "output/WaiterService_20261020/Comparison";

    private IEnumerator Start()
    {
        Directory.CreateDirectory(Output + "/Before");
        Directory.CreateDirectory(Output + "/After");
        Time.captureFramerate = 30;
        Time.timeScale = 1f;
        yield return null;
        yield return null;
        presentation = After.GetComponent<BistroBuilderWaiterServicePresentation>();
        After.GetComponent<BistroBuilderLocomotionAnimationPresenter>().enabled = false;
        presentation.Animator.SetFloat("Speed", presentation.Profile.walkSpeed);
        presentation.Props.UpdateGesture(BistroBuilderWaiterGesture.TakeTray, 1f);
        var payload = Instantiate(presentation.Profile.platePrefab, presentation.Props.Tray);
        payload.transform.localPosition = new Vector3(-0.08f, 0.02f, 0f);
        payload = Instantiate(presentation.Profile.drinkPrefab, presentation.Props.Tray);
        payload.transform.localPosition = new Vector3(0.09f, 0.025f, 0.02f);
        foreach (var bone in Before.GetComponentsInChildren<Transform>())
            if (bone.name.EndsWith("Hips")) { beforeHips = bone; break; }
        afterHips = presentation.Animator.GetBoneTransform(HumanBodyBones.Hips);
        target = new RenderTexture(640, 640, 24);
        pixels = new Texture2D(640, 640, TextureFormat.RGB24, false);
        ready = true;
    }

    private void LateUpdate()
    {
        if (!ready) return;
        BeforeClip.SampleAnimation(Before, (frame / 30f) % BeforeClip.length);
        Capture(Before, beforeHips, After.gameObject, "Before");
        Capture(After.gameObject, afterHips, Before, "After");
        Before.SetActive(true); After.gameObject.SetActive(true);
        if (++frame < 150) return;
        File.WriteAllText(Output + "/Capture.txt", "150 frames per view; 30 FPS; same Unity camera, lighting and body material.\nBefore: previous procedural FBX.\nAfter: original Mixamo walking clip, left-arm carry mask, corrected finger rig.\nWalking cycle shown in place; no optical interpolation.\nSpeed=" + presentation.Profile.walkSpeed);
        Time.captureFramerate = 0;
        if (Application.isBatchMode) EditorApplication.Exit(0);
        else enabled = false;
    }

    private void Capture(GameObject actor, Transform hips, GameObject other, string name)
    {
        // Hide only renderers: deactivating the actor would reset its Animator and service state.
        foreach (var renderer in other.GetComponentsInChildren<Renderer>()) renderer.forceRenderingOff = true;
        foreach (var renderer in actor.GetComponentsInChildren<Renderer>()) renderer.forceRenderingOff = false;
        Vector3 centre = (hips != null ? hips.position : actor.transform.position + Vector3.up) - Vector3.up * 0.15f;
        ReviewCamera.transform.position = centre + new Vector3(2.6f, 0.85f, 4.1f);
        ReviewCamera.transform.LookAt(centre);
        ReviewCamera.targetTexture = target;
        ReviewCamera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        pixels.ReadPixels(new Rect(0, 0, 640, 640), 0, 0); pixels.Apply();
        File.WriteAllBytes(Output + "/" + name + "/Frame_" + frame.ToString("D5") + ".png", pixels.EncodeToPNG());
        RenderTexture.active = previous;
        ReviewCamera.targetTexture = null;
    }
}
#endif
