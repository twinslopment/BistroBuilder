#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Native Unity Play Mode probe. Never included in a player build.</summary>
[DefaultExecutionOrder(1000)]
public sealed class BistroBuilderWaiterServicePlayProbe : MonoBehaviour
{
    public BistroBuilderWaiterServiceProfile Profile;
    public BistroBuilderMotionRecipeCatalog Catalog;
    public Camera ReviewCamera;
    public bool RecordFrames = true;
    private BistroBuilderWaiterServicePresentation presenter;
    private Waiter waiter;
    private WaiterMovementView movement;
    private BistroBuilderCharacterAnimationServiceV1 service;
    private RestaurantTable table;
    private GameObject pass;
    private RestaurantOrder order;
    private readonly List<string> checks = new List<string>();
    private int failed;
    private int frame;
    private int serviceFrames;
    private RenderTexture renderTarget;
    private Texture2D pixels;
    private bool recording;
    private float startedAt;
    private bool observeTablet;
    private bool sawTablet;
    private float minIndexError = float.PositiveInfinity;
    private float indexErrorSum;
    private int indexSamples;
    private float writingPalmDot;
    private float maxTabletPenetration, maxTrayPenetration, maxPlatePenetration, maxGlassPenetration;
    private int contactSamples;
    private string tabletDiagnostic;
    private string plateDiagnostic, glassDiagnostic;
    private string trayDiagnostic;
    private float minimumCurl = float.PositiveInfinity, maximumCurl;
    private float footDrift, backwardKnee;
    private float maximumGripGap;
    private int gripSamples;
    private readonly Dictionary<string, Vector3> plantedFeet = new Dictionary<string, Vector3>();
    private readonly HashSet<string> capturedContacts = new HashSet<string>();
    public string Output = "output/WaiterService_20261020";

    private IEnumerator Start()
    {
        startedAt = Time.realtimeSinceStartup;
        Directory.CreateDirectory(Output + "/Frames");
        Time.captureFramerate = 30;
        service = FindFirstObjectByType<BistroBuilderCharacterAnimationServiceV1>();
        table = FindFirstObjectByType<RestaurantTable>();
        pass = GameObject.Find("ServicePass");
        waiter = FindFirstObjectByType<Waiter>();
        for (int i = 0; i < 3; i++) yield return null;
        Time.timeScale = 1f;
        presenter = waiter.GetComponent<BistroBuilderWaiterServicePresentation>();
        movement = waiter.GetComponent<WaiterMovementView>();
        var group = new GameObject("ProbeCustomerGroup").AddComponent<CustomerGroup>();
        group.Initialize(9001, 2);
        order = new RestaurantOrder(9001, table, group, waiter);
        renderTarget = new RenderTexture(960, 640, 24);
        pixels = new Texture2D(960, 640, TextureFormat.RGB24, false);
        recording = RecordFrames;
        Check(presenter != null && presenter.IsConfigured, "User's Meshy character initializes as a valid humanoid in Play Mode.");
        Check(!presenter.Animator.applyRootMotion, "Navigation remains the sole logical root authority.");
        Check(presenter.Animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y < 0.25f && presenter.Animator.GetBoneTransform(HumanBodyBones.RightFoot).position.y < 0.25f,
            "Standing idle keeps both feet at the floor rather than undefined Mecanim IK goals.");
        observeTablet = true;
        yield return Action(BistroBuilderWaiterGesture.TakeOrder, table.gameObject);
        observeTablet = false;
        Check(sawTablet && minIndexError < 0.025f, "Left tablet is visible and the right index reaches its screen (minimum error " + minIndexError.ToString("F4") + " m).");
        Check(indexSamples > 12 && indexErrorSum / indexSamples < 0.025f, "Right index maintains screen contact during writing (mean error " + (indexErrorSum / Mathf.Max(1, indexSamples)).ToString("F4") + " m).");
        Check(indexSamples > 12 && writingPalmDot / indexSamples < -0.25f, "Writing palm faces towards the screen while allowing the index to point down at a natural angle.");
        Check(maximumCurl > 45f && maximumCurl - minimumCurl > 20f, "Finger joints articulate and ease into the pointing pose rather than remaining at bind rest.");
        yield return Action(BistroBuilderWaiterGesture.Pickup, pass, "test_plate");
        Check(presenter.Props.CarriedCount == 1 && presenter.Props.HasTray, "Plate attaches to the left tray after confirmed pickup.");

        // A second physical item uses the same existing Transfer surface and a distinct line identity.
        BistroBuilderWaiterServiceProps.TryResolveSurface(pass, out var source);
        var drinkObject = Instantiate(Profile.drinkPrefab, source);
        BistroBuilderWaiterServiceProps.PreservePropSize(drinkObject.transform);
        drinkObject.transform.localPosition = source.InverseTransformVector(source.right * 0.20f);
        var drink = drinkObject.AddComponent<BistroBuilderWaiterServiceItemVisual>();
        drink.CanonicalOrderId = order.CanonicalOrderId; drink.LineId = "test_drink"; drink.Order = order; drink.Table = table; drink.IsDrink = true; drink.Source = source;
        yield return Action(BistroBuilderWaiterGesture.Pickup, pass, "test_drink");
        Check(presenter.Props.CarriedCount == 2, "Plate and drink occupy separate tray slots.");
        Check(Vector3.Distance(drinkObject.transform.lossyScale, Vector3.one) < 0.001f, "Carried drink retains its physical dimensions after pickup from nonuniformly scaled furniture.");
        Vector3 before = waiter.transform.position;
        var destination = new GameObject("WalkReviewDestination").transform;
        destination.position = before + new Vector3(1.5f, 0f, -0.15f);
        destination.rotation = Quaternion.LookRotation(Vector3.forward);
        int arrivals = 0;
        movement.DestinationReached += _ => arrivals++;
        yield return movement.MoveToServicePoint(destination);
        Check(movement.HasReachedDestination && arrivals == 1, "Native waiter movement accelerates, turns, stops and emits one arrival.");
        Check(Vector3.Distance(waiter.transform.position, destination.position) < 0.06f, "Walking reaches the requested navigation destination.");
        yield return Action(BistroBuilderWaiterGesture.Serve, table.gameObject, "test_plate");
        yield return Action(BistroBuilderWaiterGesture.Serve, table.gameObject, "test_drink");
        Check(presenter.Props.CarriedCount == 0 && presenter.Props.CountTableItems(table) == 2, "Both items leave the tray and remain on the table.");
        Check(Vector3.Distance(drinkObject.transform.lossyScale, Vector3.one) < 0.001f, "Served drink keeps the same physical dimensions on a differently scaled table.");
        yield return Action(BistroBuilderWaiterGesture.PresentBill, table.gameObject);
        yield return Action(BistroBuilderWaiterGesture.CollectPayment, table.gameObject);
        Check(!presenter.Props.TabletVisible, "Device is stowed after the action.");
        table.SetState(TableState.Dirty);
        yield return Action(BistroBuilderWaiterGesture.ClearTable, table.gameObject);
        yield return Action(BistroBuilderWaiterGesture.ClearTable, table.gameObject);
        Check(presenter.Props.CarriedCount == 2 && presenter.Props.CountTableItems(table) == 0, "Clearing transfers plate and drink back to the tray one by one.");
        var returnPoint = new GameObject("ReturnToConfiguredPass").transform;
        returnPoint.position = before; returnPoint.rotation = Quaternion.identity;
        yield return movement.MoveToServicePoint(returnPoint);
        while (presenter.Props.CarriedCount > 0) yield return Action(BistroBuilderWaiterGesture.Unload, pass);
        presenter.Props.Unload(source);
        yield return null;
        Check(presenter.Props.CarriedCount == 0 && !presenter.Props.HasTray, "Discharge leaves no carried prop or stale tray state.");
        serviceFrames = frame;

        Check(presenter.Props.HandSurfaceSamples > 3000 && contactSamples > 500, "Contacts are checked against evaluated hand skin samples throughout the complete gestures.");
        Check(maxTabletPenetration < .001f, "Both hands stay outside the tablet and payment terminal throughout approach, contact and withdrawal.");
        Check(maxTrayPenetration < .001f, "Both hands stay outside the left tray, including individual unloading.");
        Check(maxPlatePenetration < .001f, "The right hand stays outside dish geometry throughout its complete transfer.");
        Check(maxGlassPenetration < .001f, "The right hand stays outside glass geometry throughout its complete transfer.");
        Check(gripSamples > 30 && maximumGripGap < .005f, "Held dishes and glasses remain within 5 mm of an actual finger surface, rather than floating beside the hand.");
        Check(footDrift < .01f && backwardKnee < .001f, "Service posture plants both feet and bends both knees forwards.");

        var interruptedTransfer = new BistroBuilderWaiterGestureResult();
        int interruptedCommits = 0;
        StartCoroutine(presenter.Play(BistroBuilderWaiterGesture.Pickup, pass, interruptedTransfer, () => { interruptedCommits++; return true; }, order, "cancelled_plate"));
        while (presenter.Props.CurrentItem == null || presenter.Props.GestureProgress < .40f) yield return null;
        var interruptedItem = presenter.Props.CurrentItem;
        presenter.Cancel("Probe cancellation after grasp, before commit.");
        for (int i = 0; i < 8; i++) yield return null;
        Check(interruptedTransfer.Cancelled && interruptedCommits == 0 && interruptedItem != null && interruptedItem.transform.parent == interruptedItem.Source,
            "Cancellation after grasp restores the uncommitted physical item to its original support.");
        Check(!presenter.Props.HasVisualContact && presenter.Props.CurrentItem == null && service.ActiveExecutionCount == 0,
            "Interrupted transfer releases both its visual contact pass and native execution.");
        if (interruptedItem != null) Destroy(interruptedItem.gameObject);
        presenter.Props.Unload(source);

        int cancelledCommits = 0;
        var cancelled = new BistroBuilderWaiterGestureResult();
        StartCoroutine(presenter.Play(BistroBuilderWaiterGesture.TakeOrder, table.gameObject, cancelled, () => { cancelledCommits++; return true; }));
        yield return new WaitForSeconds(0.12f);
        presenter.Cancel("Probe cancellation before contact.");
        for (int i = 0; i < 8; i++) yield return null;
        Check(cancelled.Cancelled && cancelledCommits == 0 && service.ActiveExecutionCount == 0, "Pre-contact cancellation performs no mutation and releases animation execution.");
        var rejected = new BistroBuilderWaiterGestureResult();
        yield return presenter.Play(BistroBuilderWaiterGesture.CollectPayment, table.gameObject, rejected, () => false);
        Check(!rejected.Committed && !rejected.Completed && service.ActiveExecutionCount == 0, "Rejected payment cannot become a successful payment.");

        var paused = new BistroBuilderWaiterGestureResult();
        StartCoroutine(presenter.Play(BistroBuilderWaiterGesture.TakeOrder, table.gameObject, paused));
        yield return new WaitForSeconds(0.10f);
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(0.15f);
        Check(!paused.ContactAttempted, "Pause cannot advance a contact marker while the clip is paused.");
        Time.timeScale = 1f;
        while (presenter.IsBusy) yield return null;
        Check(paused.Succeeded && service.ActiveExecutionCount == 0, "Paused action resumes and completes once.");

        recording = false;
        if (Output.Contains("WaiterHands"))
        {
            File.WriteAllText(Output + "/ContactMetrics.json", JsonUtility.ToJson(new ContactMetrics {
                handSurfaceSamples = presenter.Props.HandSurfaceSamples, observedFrames = contactSamples,
                tabletPenetrationMillimetres = maxTabletPenetration * 1000f, trayPenetrationMillimetres = maxTrayPenetration * 1000f,
                platePenetrationMillimetres = maxPlatePenetration * 1000f, glassPenetrationMillimetres = maxGlassPenetration * 1000f,
                meanIndexErrorMillimetres = indexErrorSum / Mathf.Max(1, indexSamples) * 1000f, maximumGripGapMillimetres = maximumGripGap * 1000f, tabletDetail = tabletDiagnostic, plateDetail = plateDiagnostic, glassDetail = glassDiagnostic, trayDetail = trayDiagnostic }, true));
        }
        Time.captureFramerate = 0;
        File.WriteAllText(Output + "/PlayModeTests.txt", string.Join("\n", checks) + "\nFAILED=" + failed + "\nFRAMES=" + frame + "\nSERVICE_FRAMES=" + serviceFrames);
        Debug.Log("WAITER_SERVICE_PLAY_TESTS|PASS=" + (checks.Count - failed) + "|FAIL=" + failed + "|FRAMES=" + frame);
        SessionState.SetBool("BB.WaiterService.PlayProbe", false);
        if (Application.isBatchMode) EditorApplication.Exit(failed == 0 ? 0 : 1);
        else enabled = false;
    }

    private IEnumerator Action(BistroBuilderWaiterGesture gesture, GameObject target, string line = null)
    {
        var result = new BistroBuilderWaiterGestureResult();
        int commits = 0;
        Vector3 root = waiter.transform.position;
        yield return presenter.Play(gesture, target, result, () => { commits++; return true; }, order, line);
        Check(result.Succeeded && commits == 1, gesture + " executes a real Motion Recipe and confirms exactly once. " + result.Error);
        Check(Vector3.Distance(waiter.transform.position, root) < 0.0001f, gesture + " preserves the authoritative root.");
        Check(service.ActiveExecutionCount == 0, gesture + " releases its execution.");
        for (int i = 0; i < 5; i++) yield return null;
    }

    private void Check(bool condition, string description)
    {
        checks.Add((condition ? "PASS " : "FAIL ") + description);
        if (!condition) failed++;
    }

    private void LateUpdate()
    {
        if (presenter != null && presenter.Props.HasVisualContact)
        {
            var props = presenter.Props;
            if (props.GestureProgress >= 0f && props.GestureProgress <= 1f)
            {
                if (Output.Contains("WaiterHands") && RecordFrames && (props.Gesture == BistroBuilderWaiterGesture.CollectPayment || props.Gesture == BistroBuilderWaiterGesture.PresentBill) && props.GestureProgress > .44f && props.GestureProgress < .50f && capturedContacts.Add(props.Gesture + "_Device"))
                    BistroBuilderWaiterContactCapture.Export(Output + "/Contact_" + props.Gesture + "_Device.obj");
                contactSamples++;
                if (props.TabletPenetration > maxTabletPenetration) { maxTabletPenetration = props.TabletPenetration; tabletDiagnostic = props.ContactDiagnostic + ":" + props.Gesture; }
                if (props.TrayPenetration > maxTrayPenetration)
                {
                    maxTrayPenetration = props.TrayPenetration; trayDiagnostic = props.ContactDiagnostic + ":" + props.Gesture + ":t=" + props.GestureProgress;
                    if (!RecordFrames && Output.Contains("WaiterHands") && props.TrayPenetration > .002f && capturedContacts.Add("TrayFailure"))
                        BistroBuilderWaiterContactCapture.Export(Output + "/Contact_TrayFailure.obj");
                }
                if (props.CurrentItem != null)
                {
                    if (props.GestureProgress > .32f && props.GestureProgress < .64f)
                    {
                        maximumGripGap = Mathf.Max(maximumGripGap, props.GripSurfaceGap); gripSamples++;
                        foreach (bool rightSide in new[] { false, true })
                        {
                            var foot = presenter.Animator.GetBoneTransform(rightSide ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
                            var hip = presenter.Animator.GetBoneTransform(rightSide ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg);
                            var knee = presenter.Animator.GetBoneTransform(rightSide ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg);
                            string key = props.Gesture + ":" + props.CurrentItem.LineId + ":" + rightSide;
                            if (!plantedFeet.TryGetValue(key, out var anchor)) plantedFeet[key] = foot.position;
                            else footDrift = Mathf.Max(footDrift, Vector3.Distance(anchor, foot.position));
                            Vector3 line = Vector3.Project(knee.position - hip.position, foot.position - hip.position);
                            backwardKnee = Mathf.Max(backwardKnee, -Vector3.Dot(knee.position - hip.position - line, presenter.Animator.transform.forward));
                        }
                    }
                    if (Output.Contains("WaiterHands") && RecordFrames && props.GestureProgress > .44f && props.GestureProgress < .50f)
                    {
                        string id = props.Gesture + "_" + (props.CurrentItem.IsDrink ? "Glass" : "Plate");
                        if (capturedContacts.Add(id)) BistroBuilderWaiterContactCapture.Export(Output + "/Contact_" + id + ".obj");
                    }
                    string detail = props.Gesture + ":t=" + props.GestureProgress + ":reach=" + props.ContactReachError;
                    if (props.CurrentItem.IsDrink) { if (props.ItemPenetration > maxGlassPenetration) { maxGlassPenetration = props.ItemPenetration; glassDiagnostic = detail; } }
                    else if (props.ItemPenetration > maxPlatePenetration) { maxPlatePenetration = props.ItemPenetration; plateDiagnostic = detail; }
                }
            }
        }
        if (observeTablet && presenter != null)
        {
            var joint = presenter.Animator.GetBoneTransform(HumanBodyBones.RightMiddleIntermediate);
            foreach (var rest in Profile.fingerRest)
                if (rest.bone == HumanBodyBones.RightMiddleIntermediate)
                {
                    float angle = Quaternion.Angle(rest.localRotation, joint.localRotation);
                    minimumCurl = Mathf.Min(minimumCurl, angle); maximumCurl = Mathf.Max(maximumCurl, angle);
                    break;
                }
        }
        if (observeTablet && presenter != null && presenter.Props.TabletVisible)
        {
            sawTablet = true;
            minIndexError = Mathf.Min(minIndexError, presenter.Props.LastIndexContactError);
            if (presenter.Props.IndexContactWeight > 0.99f)
            {
                indexErrorSum += presenter.Props.LastIndexContactError; indexSamples++;
                Transform hand = presenter.Animator.GetBoneTransform(HumanBodyBones.RightHand);
                Vector3 a = presenter.Animator.GetBoneTransform(HumanBodyBones.RightIndexProximal).position - hand.position;
                Vector3 b = presenter.Animator.GetBoneTransform(HumanBodyBones.RightLittleProximal).position - hand.position;
                writingPalmDot += Vector3.Dot(-Vector3.Cross(a, b).normalized, presenter.Props.Tablet.up);
            }
        }
        if (!recording || ReviewCamera == null || waiter == null || renderTarget == null) return;
        Vector3 center = waiter.transform.position + Vector3.up * 1.0f;
        if (observeTablet)
        {
            center = waiter.transform.position + Vector3.up * 1.30f + waiter.transform.forward * 0.20f;
            ReviewCamera.orthographicSize = 0.55f;
            ReviewCamera.transform.position = center + new Vector3(1.0f, 1.6f, 0.8f);
        }
        else
        {
            ReviewCamera.orthographicSize = 1.45f;
            ReviewCamera.transform.position = center + new Vector3(2.7f, 1.3f, 4.0f);
        }
        ReviewCamera.transform.LookAt(center);
        ReviewCamera.targetTexture = renderTarget;
        ReviewCamera.Render();
        if (frame == 60 && presenter.Props.Tablet != null)
            Debug.Log("WAITER_TABLET_DIAGNOSTIC|active=" + presenter.Props.TabletVisible + "|position=" + presenter.Props.Tablet.position + "|scale=" + presenter.Props.Tablet.lossyScale + "|rotation=" + presenter.Props.Tablet.eulerAngles);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = renderTarget;
        pixels.ReadPixels(new Rect(0f, 0f, 960f, 640f), 0, 0); pixels.Apply();
        File.WriteAllBytes(Output + "/Frames/Frame_" + (++frame).ToString("D5") + ".png", pixels.EncodeToPNG());
        if (Output.Contains("WaiterHands") && (frame == 60 || frame == 220 || frame == 290 || frame == 470))
            BistroBuilderWaiterContactCapture.Export(Output + "/Pose_" + frame.ToString("D5") + ".obj");
        RenderTexture.active = previous; ReviewCamera.targetTexture = null;
    }

    [Serializable] private sealed class ContactMetrics
    {
        public int handSurfaceSamples, observedFrames;
        public float tabletPenetrationMillimetres, trayPenetrationMillimetres, platePenetrationMillimetres, glassPenetrationMillimetres, meanIndexErrorMillimetres;
        public float maximumGripGapMillimetres;
        public string tabletDetail;
        public string plateDetail, glassDetail;
        public string trayDetail;
    }

    private void Update()
    {
        if (startedAt > 0f && Time.realtimeSinceStartup - startedAt > 180f)
        {
            recording = false;
            File.WriteAllText(Output + "/PlayModeTests.txt", string.Join("\n", checks) + "\nFAIL Probe watchdog expired.\nFAILED=" + (failed + 1));
            SessionState.SetBool("BB.WaiterService.PlayProbe", false);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else enabled = false;
        }
    }
}
#endif
