#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Exercises the real order, delivery, billing and cleaning flows in a disposable copy of the restaurant.</summary>
[DefaultExecutionOrder(1000)]
public sealed class BistroBuilderWaiterServiceFlowProbe : MonoBehaviour
{
    private readonly List<string> checks = new List<string>();
    private int failed;
    private Waiter waiter;
    private RestaurantTable table;
    private CustomerGroup group;
    private OrderSystem orders;
    private BistroBuilderCanonicalOrderService canonical;
    private BistroBuilderOrderLineExecutionService execution;
    private BistroBuilderCustomerDiningService dining;
    private float startTime;
    public string Report = "output/WaiterService_20261020/FullServiceFlowTests.txt";
    private float contactReach;
    private string contactReachDetail;
    private int contactFrames;
    private bool capturedFurniture;
    private float nativePenetration;
    private string nativePenetrationDetail;

    private IEnumerator Start()
    {
        startTime = Time.realtimeSinceStartup;
        for (int i = 0; i < 5; i++) yield return null;
        var disable = new HashSet<string> { "CustomerGroupSpawner", "WaiterTaskCoordinator", "TableAssignmentSystem", "WaiterAssignmentSystem", "FoodDeliveryAssignmentSystem", "BillAssignmentSystem", "TableCleaningAssignmentSystem", "BistroBuilderAdvancedKitchenService" };
        foreach (var component in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (disable.Contains(component.GetType().Name)) component.enabled = false;
        var clock = FindFirstObjectByType<GameClock>();
        if (clock != null) { clock.SetPaused(false); clock.SetSpeedMultiplier(4f); }
        Time.timeScale = 4f;
        waiter = FindFirstObjectByType<Waiter>();
        foreach (var candidate in FindObjectsByType<Waiter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (candidate.WaiterId < waiter.WaiterId) waiter = candidate;
        table = FindFirstObjectByType<RestaurantTable>();
        orders = FindFirstObjectByType<OrderSystem>();
        canonical = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        execution = FindFirstObjectByType<BistroBuilderOrderLineExecutionService>();
        dining = FindFirstObjectByType<BistroBuilderCustomerDiningService>();
        if (!Check(waiter != null && table != null && orders != null && canonical != null && execution != null && dining != null, "Restaurant authorities are present.")) yield break;
        // Prototype also contains detached regression bays. Exercise a table connected to the real pass.
        var navigationFixture = FindFirstObjectByType<BistroBuilderNavigationService>();
        var fixtureKitchen = FindFirstObjectByType<KitchenSystem>();
        if (navigationFixture != null && fixtureKitchen != null)
        {
            var points = new List<Vector3>();
            var candidates = new List<RestaurantTable>(FindObjectsByType<RestaurantTable>(FindObjectsSortMode.None));
            candidates.Sort((a, b) => a.TableId.CompareTo(b.TableId));
            bool connected = false;
            foreach (var candidate in candidates)
            {
                if (candidate.WaiterServicePoint == null) continue;
                Vector3 approach = candidate.WaiterServicePoint.position;
                Vector3 passPoint = fixtureKitchen.PickupPoint.position;
                if (!navigationFixture.TryBuildRoute("waiter:" + waiter.WaiterId, BistroBuilderNavigationAgentMask.Waiter, passPoint, approach, 0.28f, points, out _, out _)) continue;
                if (!navigationFixture.TryBuildRoute("waiter:" + waiter.WaiterId, BistroBuilderNavigationAgentMask.Waiter, approach, passPoint, 0.28f, points, out _, out _)) continue;
                table = candidate; connected = true; break;
            }
            if (!Check(connected, "A configured table is connected to the existing kitchen pass.")) yield break;
            Debug.Log("WAITER_PROBE_FIXTURE_TABLE|" + table.TableId + "|" + table.WaiterServicePoint.position);
        }
        foreach (var actor in FindObjectsByType<Waiter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (actor != waiter) actor.gameObject.SetActive(false);
        waiter.ClearAssignment(); waiter.TrySetStaffServiceEligibility(true);
        var navigationDiagnostics = FindFirstObjectByType<BistroBuilderNavigationService>();
        if (navigationDiagnostics != null) navigationDiagnostics.NavigationTripFinished += result => Debug.Log("WAITER_PROBE_NAV_FINISHED|" + JsonUtility.ToJson(result));
        table.ClearRuntimeStateForLoad();
        group = new GameObject("FullServiceTestCustomers").AddComponent<CustomerGroup>();
        group.Initialize(9901, 2); group.SetState(CustomerGroupState.WaitingForTable);
        if (!Check(group.AssignTable(table), "Two customers receive the existing table.")) yield break;
        group.SetState(CustomerGroupState.WaitingForWaiter); table.SetState(TableState.WaitingForWaiter);
        if (!Check(waiter.AssignTable(table), "Native waiter accepts the comanda task.")) yield break;
        yield return Wait(() => orders.GetActiveOrderForTable(table) != null && waiter.IsAvailable, 35f, "Tablet gesture completes and the real flow sends one canonical order.");
        if (failed > 0) yield break;
        RestaurantOrder order = orders.GetActiveOrderForTable(table);
        if (!Check(canonical.TryGetOrderSnapshot(order.CanonicalOrderId, out var snapshot) && snapshot.Lines.Count > 0, "Real order contains canonical lines.")) yield break;
        var kitchen = FindFirstObjectByType<KitchenSystem>();
        if (navigationDiagnostics != null)
        {
            foreach (var candidate in FindObjectsByType<KitchenSystem>(FindObjectsSortMode.None))
            {
                var route = new List<Vector3>();
                Vector3 destination = candidate.PickupPoint.position;
                bool native = navigationDiagnostics.TryBuildRoute("waiter:" + waiter.WaiterId, BistroBuilderNavigationAgentMask.Waiter, waiter.transform.position, destination, 0.28f, route, out _, out _);
                destination.y = waiter.transform.position.y;
                bool plane = navigationDiagnostics.TryBuildRoute("waiter:" + waiter.WaiterId, BistroBuilderNavigationAgentMask.Waiter, waiter.transform.position, destination, 0.28f, route, out _, out _);
                Debug.Log("WAITER_PROBE_KITCHEN|" + candidate.name + "|ID=" + candidate.KitchenId + "|origin=" + waiter.transform.position + "|pickup=" + candidate.PickupPoint.position + "|native=" + native + "|plane=" + plane);
            }
        }
        string kitchenId = BistroBuilderServiceOrderIdentityUtility.BuildKitchenReference(kitchen.KitchenId);
        var lines = new List<string>();
        foreach (var line in snapshot.Lines) lines.Add(line.LineId);
        kitchen.StopAllCoroutines();
        foreach (string lineId in lines)
        {
            execution.TryGetLineSnapshot(order, lineId, out _, out var line, out string error);
            if (line.State == BistroBuilderCanonicalOrderLineState.Queued)
            {
                if (!Check(execution.TryBeginPreparation(order, lineId, kitchenId, out error), "Preparation consumes the line's existing ingredient reservation. " + error)) yield break;
            }
            execution.TryGetLineSnapshot(order, lineId, out _, out line, out error);
            if (line.State == BistroBuilderCanonicalOrderLineState.Preparing)
                if (!Check(execution.TryCompletePreparation(order, lineId, kitchenId, out _, out error), "Prepared line enters the real kitchen pass. " + error)) yield break;
            if (!Check(execution.TryAssignLineForDelivery(order, lineId, waiter, out error), "Native delivery assignment starts pickup. " + error)) yield break;
            yield return Wait(() => canonical.TryGetOrderAndLineSnapshot(order.CanonicalOrderId, lineId, out _, out var state) &&
                (state.State == BistroBuilderCanonicalOrderLineState.Served || state.State == BistroBuilderCanonicalOrderLineState.Consumed) && waiter.IsAvailable,
                120f, "FoodDeliveryServiceFlow picks up and serves line " + lineId + " through contact confirmations.");
            if (failed > 0) yield break;
        }
        yield return Wait(() => dining.TryValidateBillReady(order, out _), 400f, "Individual customer consumption authorizes the bill.");
        if (failed > 0) yield break;
        int completedEvents = 0;
        orders.OrderCompleted += completed => { if (completed == order) completedEvents++; };
        table.SetState(TableState.WaitingForBill); group.SetState(CustomerGroupState.WaitingForBill);
        if (!Check(waiter.AssignTableForBill(table), "Native waiter accepts the bill task.")) yield break;
        yield return Wait(() => order.IsFinished && waiter.IsAvailable, 40f, "BillServiceFlow confirms payment and stows the device.");
        if (failed > 0) yield break;
        if (!Check(completedEvents == 1, "Real OrderSystem publishes exactly one completed order for payment.")) yield break;
        group.ClearAssignedTable(); table.ReleaseCustomerGroup(group); table.SetState(TableState.Dirty);
        if (!Check(waiter.AssignTableForCleaning(table), "Vacated table accepts native cleanup assignment.")) yield break;
        yield return Wait(() => table.CurrentState == TableState.Free && waiter.IsAvailable, 70f, "TableCleaningServiceFlow collects, returns crockery and frees the table.");
        if (failed > 0) yield break;
        var presentation = waiter.GetComponent<BistroBuilderWaiterServicePresentation>();
        Check(presentation.Props.CarriedCount == 0 && presentation.Props.CountTableItems(table) == 0, "Completed cycle leaves no carried or table props.");
        var nextGroup = new GameObject("NextServiceTestCustomers").AddComponent<CustomerGroup>();
        nextGroup.Initialize(9902, 2); nextGroup.SetState(CustomerGroupState.WaitingForTable);
        bool nextAssigned = nextGroup.AssignTable(table);
        var projection = canonical.GetComponent<BistroBuilderWaiterServiceVisualProjection>();
        projection.ReconcileNow();
        yield return null;
        projection.ReconcileNow();
        yield return null;
        bool noOldDishes = presentation.Props.CountTableItems(table) == 0;
        nextGroup.ClearAssignedTable(); table.ReleaseCustomerGroup(nextGroup); table.SetState(TableState.Free);
        Check(nextAssigned && noOldDishes, "Reusing the same table for another group cannot recreate the previous party's dishes.");
        var interaction = FindFirstObjectByType<BistroBuilderInteractionService>();
        Check(interaction.ValidateRuntimeInvariants(out _), "Interaction invariants remain valid after the complete service.");
        if (Report.Contains("WaiterHands")) Check(contactFrames > 50 && contactReach < .025f, "Real table and kitchen transfers remain within the humanoid arm's physical reach.");
        if (Report.Contains("WaiterHands")) Check(nativePenetration < .001f, "Real restaurant gestures keep both hands outside the tablet, tray, plates and glasses.");
        Finish();
    }

    private IEnumerator Wait(Func<bool> condition, float timeout, string description)
    {
        float deadline = Time.time + timeout;
        while (!condition() && Time.time < deadline) yield return null;
        Check(condition(), description);
    }

    private bool Check(bool success, string description)
    {
        checks.Add((success ? "PASS " : "FAIL ") + description);
        if (!success) failed++;
        Directory.CreateDirectory(Path.GetDirectoryName(Report));
        File.WriteAllText(Report, string.Join("\n", checks) + "\nFAILED=" + failed + "\nWAITER=" + (waiter != null ? waiter.CurrentState.ToString() : "missing") + "\nTABLE=" + (table != null ? table.CurrentState.ToString() : "missing"));
        if (!success && waiter != null)
        {
            var movement = waiter.GetComponent<WaiterMovementView>();
            var navigation = FindFirstObjectByType<BistroBuilderNavigationService>();
            string trace = navigation != null && navigation.TryGetNavigationTrace("waiter:" + waiter.WaiterId, out var value) ? JsonUtility.ToJson(value, true) : "No navigation trace";
            var foodFlow = waiter.GetComponent<FoodDeliveryServiceFlow>();
            File.WriteAllText(Path.ChangeExtension(Report, ".diagnostics.txt"), "Actor=" + waiter.transform.position + "\nActive=" + waiter.gameObject.activeInHierarchy + "\nMovementEnabled=" + movement.enabled + "\nReached=" + movement.HasReachedDestination + "\nMoving=" + movement.IsMoving + "\nFoodFlow=" + (foodFlow != null ? foodFlow.enabled.ToString() : "missing") + "\nDestination=" + (movement.CurrentDestination != null ? movement.CurrentDestination.position.ToString() : "none") + "\n" + trace);
        }
        if (!success) Finish();
        return success;
    }

    private void Finish()
    {
        if (Report.Contains("WaiterHands")) File.WriteAllText(Path.ChangeExtension(Report, ".contacts.txt"), "CONTACT_FRAMES=" + contactFrames + "\nMAX_REACH_ERROR=" + contactReach + "\nDETAIL=" + contactReachDetail + "\nMAX_PENETRATION=" + nativePenetration + "\nPENETRATION_DETAIL=" + nativePenetrationDetail);
        Time.timeScale = 1f;
        Debug.Log("WAITER_SERVICE_FULL_FLOW|PASS=" + (checks.Count - failed) + "|FAIL=" + failed);
        if (Application.isBatchMode) EditorApplication.Exit(failed == 0 ? 0 : 1);
        else enabled = false;
    }

    private void LateUpdate()
    {
        var presentation = waiter != null ? waiter.GetComponent<BistroBuilderWaiterServicePresentation>() : null;
        var props = presentation != null ? presentation.Props : null;
        if (props != null && props.HasVisualContact)
        {
            float depth = Mathf.Max(props.TabletPenetration, props.TrayPenetration, props.ItemPenetration);
            if (depth > nativePenetration)
            {
                nativePenetration = depth;
                nativePenetrationDetail = props.Gesture + ":t=" + props.GestureProgress + ":reach=" + props.ContactReachError + ":goal=" + props.ContactWristGoal + ":" + props.ContactDiagnostic;
                if (depth > .001f && Report.Contains("WaiterHands")) BistroBuilderWaiterContactCapture.Export(Path.GetDirectoryName(Report) + "/NativeContact_Failure.obj");
            }
        }
        if (props == null || props.CurrentItem == null || !props.HasVisualContact || props.GestureProgress < .32f || props.GestureProgress > .64f) return;
        contactFrames++;
        if (Report.Contains("WaiterHands") && !capturedFurniture && props.Gesture == BistroBuilderWaiterGesture.Serve && props.GestureProgress > .40f && props.GestureProgress < .55f)
        {
            capturedFurniture = true;
            BistroBuilderWaiterContactCapture.Export(Path.GetDirectoryName(Report) + "/NativeFurniture_Service.obj");
        }
        if (props.ContactReachError > contactReach)
        {
            contactReach = props.ContactReachError;
            contactReachDetail = props.Gesture + " drink=" + props.CurrentItem.IsDrink + " root=" + waiter.transform.position + " item=" + props.CurrentItem.transform.position + " goal=" + props.ContactWristGoal + " shoulder=" + presentation.Animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position + " t=" + props.GestureProgress;
        }
    }

    private void Update()
    {
        if (startTime > 0f && Time.realtimeSinceStartup - startTime > 210f) Check(false, "Full flow watchdog expired.");
    }
}
#endif
