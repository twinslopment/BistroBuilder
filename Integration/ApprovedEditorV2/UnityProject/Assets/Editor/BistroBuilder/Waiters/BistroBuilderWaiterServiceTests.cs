using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BistroBuilderWaiterServiceTests
{
    public const string Output = "output/WaiterService_20261020";
    private static readonly List<string> checks = new List<string>();
    private static int failures;

    [MenuItem("Bistro Builder/Waiters/Run service contract tests")]
    public static void Run()
    {
        Directory.CreateDirectory(Output);
        checks.Clear(); failures = 0;
        var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceInstaller.ProfilePath);
        Check(profile != null && profile.Validate(out _), "Complete service profile resolves every gesture and prop.");
        var catalog = AssetDatabase.LoadAssetAtPath<BistroBuilderMotionRecipeCatalog>("Assets/Data/Animation/V1/BistroBuilderMotionRecipeCatalog.asset");
        foreach (BistroBuilderWaiterGesture gesture in Enum.GetValues(typeof(BistroBuilderWaiterGesture)))
            Check(profile.TryGet(gesture, out var entry) && catalog.TryResolve(entry.motionId, out var recipe) && recipe.Variants[0].Clip.isHumanMotion,
                gesture + " resolves an executable humanoid recipe.");
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(BistroBuilderWaiterServiceInstaller.Root + "/CarryLeft.mask");
        Check(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm) && !mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm) && !mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg),
            "Tray layer controls the left arm while preserving right arm and gait.");
        int commits = 0;
        var ticket = new BistroBuilderWaiterGestureResult();
        ticket.TryCommit(() => { commits++; return true; });
        ticket.TryCommit(() => { commits++; return true; });
        Check(commits == 1 && ticket.Committed, "Repeated contact cannot repeat a domain mutation.");
        var cancelled = new BistroBuilderWaiterGestureResult { Cancelled = true };
        cancelled.TryCommit(() => { commits++; return true; });
        Check(commits == 1 && !cancelled.Committed, "Cancelled execution cannot commit.");
        var rejected = new BistroBuilderWaiterGestureResult();
        rejected.TryCommit(() => false);
        rejected.TryCommit(() => { commits++; return true; });
        Check(commits == 1 && !rejected.Committed, "Rejected confirmation cannot be retried by a repeated marker.");
        var thrown = new BistroBuilderWaiterGestureResult();
        thrown.TryCommit(() => throw new InvalidOperationException("expected rejection"));
        Check(!thrown.Committed && thrown.Error == "expected rejection", "Confirmation exception is recorded without a false success.");
        RunDirtyCustodyTests();

        BistroBuilderAnimationV1SelfTest.Run();
        Check(BistroBuilderAnimationV1SelfTest.LastFailed == 0, "Animation V1 regression: " + BistroBuilderAnimationV1SelfTest.LastPassed + " checks.");
        BistroBuilderInteractionV1SelfTest.Run();
        Check(BistroBuilderInteractionV1SelfTest.LastFailed == 0, "Interaction/Reservation regression: " + BistroBuilderInteractionV1SelfTest.LastPassed + " checks.");
        Check(BistroBuilderAdvancedWaiters13SelfTest.Run(out int waiterPassed, out int waiterFailed, out string waiterReport), "Waiter domain regression: " + waiterPassed + " checks.");
        File.WriteAllText(Output + "/WaiterDomainRegression.txt", waiterReport, Encoding.UTF8);
        BistroBuilderAnimation18SelfTest.Run();
        Check(BistroBuilderAnimation18SelfTest.LastFailed == 0, "Existing interaction presentation regression: " + BistroBuilderAnimation18SelfTest.LastPassed + " checks.");
        File.WriteAllText(Output + "/EditorTests.txt", string.Join("\n", checks) + "\nFAILED=" + failures, Encoding.UTF8);
        Debug.Log("WAITER_SERVICE_EDITOR_TESTS|PASS=" + (checks.Count - failures) + "|FAIL=" + failures);
        if (failures > 0) throw new InvalidOperationException(string.Join("\n", checks.Where(c => c.StartsWith("FAIL"))));
    }

    public static void ReproduceDomainRegression()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        BistroBuilderAdvancedWaiters13SelfTest.Run(out int passed, out int failed, out string report);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/WaiterDomainRegression_Isolated.txt", report, Encoding.UTF8);
        Debug.Log("WAITER_DOMAIN_ISOLATED|PASS=" + passed + "|FAIL=" + failed);
    }

    public static void FinishReview()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var headlessObject = new GameObject("HeadlessCompatibility");
        bool headless = BistroBuilderWaiterServicePresentation.Ensure(headlessObject.AddComponent<Waiter>()) == null;
        UnityEngine.Object.DestroyImmediate(headlessObject);
        File.WriteAllText(Output + "/HeadlessCompatibility.txt", headless ? "PASS Legacy actors without Animation V1 retain their original headless service flows." : "FAIL Headless actor was forced to require animation.");
        // Run the existing deterministic model suite without its interactive DisplayDialog wrapper.
        var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        Type suite = typeof(BistroBuilderSmartDeliveryRunsSelfTest);
        var temporary = new List<GameObject>();
        suite.GetField("passedCount", flags).SetValue(null, 0);
        suite.GetField("failedCount", flags).SetValue(null, 0);
        var messages = (List<string>)suite.GetField("messages", flags).GetValue(null);
        messages.Clear();
        try { suite.GetMethod("ExecuteModelTests", flags).Invoke(null, new object[] { temporary }); }
        finally { foreach (var item in temporary) if (item != null) UnityEngine.Object.DestroyImmediate(item); }
        int passed = (int)suite.GetField("passedCount", flags).GetValue(null);
        int failed = (int)suite.GetField("failedCount", flags).GetValue(null);
        File.WriteAllText(Output + "/DeliveryRunsRegression.txt", string.Join("\n", messages) + "\nPASS=" + passed + "\nFAIL=" + failed, Encoding.UTF8);
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        AssetDatabase.DeleteAsset("Assets/Scenes/__WaiterService_FullFlowTest.unity");
        AssetDatabase.DeleteAsset("Assets/Scenes/__WaiterService_Comparison.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("WAITER_DELIVERY_REGRESSION|PASS=" + passed + "|FAIL=" + failed);
        if (failed != 0 || !headless) throw new InvalidOperationException("Delivery-run or headless compatibility regression failed.");
    }

    private static void Check(bool condition, string message)
    {
        checks.Add((condition ? "PASS " : "FAIL ") + message);
        if (!condition) failures++;
    }

    private static void RunDirtyCustodyTests()
    {
        var root = new GameObject("WaiterServiceCustodyTest") { hideFlags = HideFlags.HideAndDontSave };
        var service = root.AddComponent<BistroBuilderInteractionService>();
        var coordinator = root.AddComponent<BistroBuilderDishCustodyCoordinator>();
        coordinator.ConfigureForEditor(service);
        var tableObject = new GameObject("CustodyTable");
        var table = tableObject.AddComponent<RestaurantTable>();
        var firstObject = new GameObject("FirstWaiter");
        var first = firstObject.AddComponent<Waiter>();
        var secondObject = new GameObject("SecondWaiter");
        var second = secondObject.AddComponent<Waiter>();
        var serialized = new SerializedObject(second); serialized.FindProperty("waiterId").intValue = 2; serialized.ApplyModifiedPropertiesWithoutUndo();
        try
        {
            Check(!coordinator.TryCollectDirtyDish("test_dirty_line", table, first, out _), "A clean table cannot be cleared.");
            table.SetState(TableState.Dirty);
            Check(coordinator.TryCollectDirtyDish("test_dirty_line", table, first, out _), "Vacated dirty table grants native custody to the collecting waiter.");
            Check(!coordinator.TryCollectDirtyDish("test_dirty_line", table, second, out _), "Another waiter cannot collect the same dirty item.");
            Check(coordinator.TryCollectDirtyDish("test_dirty_line_2", table, first, out _), "A second dirty item retains its own native custody identity.");
            var snapshot = service.CaptureCanonicalSnapshot();
            Check(snapshot.grants.Count == 2 && service.ValidateCanonicalSnapshot(snapshot, out _), "Dirty custody uses the existing canonical persistence format.");
            service.ResetTransientRuntimeStateAfterLoad();
            Check(service.TryRestoreCanonicalSnapshot(snapshot, out _) && service.CustodyCount == 2, "Load restores each collected item's single owner.");
            Check(!coordinator.TryDropDirtyDish(second, "test_dirty_line_2", "configured_return"), "A different waiter cannot discharge a carried item.");
            Check(coordinator.TryDropDirtyDish(first, "test_dirty_line", "configured_return") && coordinator.TryDropDirtyDish(first, "test_dirty_line", "configured_return") && service.CustodyCount == 2,
                "Individual discharge is idempotent and keeps the other dirty item in custody.");
            bool otherCarried = false;
            foreach (var grant in service.GetActiveGrantSnapshot()) if (grant.resourceId == BistroBuilderDishCustodyCoordinator.DirtyDishResourcePrefix + "test_dirty_line_2" && grant.holderId == "waiter:1") otherCarried = true;
            Check(otherCarried, "Discharging one item cannot move another item off the waiter.");
            Check(coordinator.TryDropDirtyDishes(first, "configured_return") && service.CaptureCanonicalSnapshot().grants[0].holderId == "dirty-return:configured_return",
                "Discharged items persist at the return station until table cleanup finishes.");
            Check(!coordinator.TryCollectDirtyDish("test_dirty_line", table, second, out _), "A discharged item cannot reappear on the table.");
            coordinator.FinishDirtyTable(table);
            Check(service.CustodyCount == 0 && service.ValidateRuntimeInvariants(out _), "Finished cleanup releases all dirty custody without orphan grants.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(secondObject); UnityEngine.Object.DestroyImmediate(firstObject);
            UnityEngine.Object.DestroyImmediate(tableObject); UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunHandsCustody()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        checks.Clear(); failures = 0;
        RunDirtyCustodyTests();
        File.WriteAllText("output/WaiterHands_20261021/CustodyTests.txt", string.Join("\n", checks) + "\nFAILED=" + failures);
        if (failures != 0) throw new InvalidOperationException("Individual dirty-dish custody regression failed.");
    }

}
