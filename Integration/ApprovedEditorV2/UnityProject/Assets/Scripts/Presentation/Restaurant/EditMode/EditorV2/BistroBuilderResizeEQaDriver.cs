using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BistroBuilder.CameraSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Opt-in real-scene and player acceptance, including synthetic native
/// Input System mouse events through production hit-testing and release logic.</summary>
public sealed class BistroBuilderResizeEQaDriver : MonoBehaviour
{
    private readonly List<string> checks = new List<string>();
    private string folder;
    private Mouse mouse;
    private Keyboard keyboard;
    private bool player;
    private readonly List<string> unexpectedLogs = new List<string>();
    private void OnEnable() { Application.logMessageReceived += OnLog; }
    private void OnDisable() { Application.logMessageReceived -= OnLog; }
    private void OnLog(string message,string trace,LogType type)
    { if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert) unexpectedLogs.Add(message+"\n"+trace); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("-bb-resize-e-qa")) return;
        Application.runInBackground = true; Application.targetFrameRate = 60;
        new GameObject("__ResizeE_QA").AddComponent<BistroBuilderResizeEQaDriver>();
    }
    private void Check(bool condition, string name)
    { if (!condition) throw new InvalidOperationException(name); checks.Add(name); if(folder != null) File.AppendAllText(folder+"/progress.txt",name+"\n"); }
    private IEnumerator Start()
    {
        player = !Application.isEditor;
        folder = player ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ResizeEQA")) : "Logs/ResizeE20261015";
        Directory.CreateDirectory(folder); File.WriteAllText(folder + "/functional.txt", "RUNNING\n");
        var stack = new Stack<IEnumerator>(); stack.Push(Verify()); Exception failure = null;
        while (true)
        {
            bool more = false; object step = null;
            try { more = stack.Peek().MoveNext(); if (more) step = stack.Peek().Current; }
            catch (Exception error) { failure = error; }
            if (failure != null) break;
            if (!more) { stack.Pop(); if(stack.Count==0) break; continue; }
            if (step is IEnumerator nested) { stack.Push(nested); continue; }
            yield return step;
        }
        if (mouse != null) InputSystem.RemoveDevice(mouse);
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        var service = FindFirstObjectByType<BistroBuilderEditorV2ResizeService>(); service?.Cancel();
        if (failure == null && unexpectedLogs.Count > 0) failure = new InvalidOperationException("Unexpected runtime console output:\n"+string.Join("\n",unexpectedLogs));
        if (failure == null) Check(true,"Runtime console contains no unexpected Error, Exception or Assert");
        string report = (failure == null ? "PASS\n" : "FAIL\n") + string.Join("\n", checks) +
            "\nCHECKS=" + checks.Count + (failure != null ? "\n" + failure : "");
        File.WriteAllText(folder + "/functional.txt", report);
        if (failure == null) Debug.Log("[Resize E] " + report); else Debug.LogError("[Resize E] " + report);
#if UNITY_EDITOR
        if (Application.isEditor)
        { UnityEditor.SessionState.SetBool("BB.ResizeE.QA.Passed", failure == null); UnityEditor.EditorApplication.ExitPlaymode(); yield break; }
#endif
        Application.Quit(failure == null ? 0 : 1);
    }

    private IEnumerator Verify()
    {
        for (int frame = 0; frame < 125; frame++) yield return null;
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var mode = FindFirstObjectByType<RestaurantEditModeService>();
        Check(mode != null && (mode.IsEditModeActive || mode.TryEnterEditMode(out _, out _)), "Edit mode is entered through its canonical service");
        FindFirstObjectByType<RestaurantPlaceableCatalogPanel>().SelectSection(RestaurantEditCatalogSection.Build);
        Check(FindFirstObjectByType<BistroBuilderEditorV2Coordinator>().TryActivateTool(
            BistroBuilderEditorV2ToolFamily.Furniture,"select",out _), "Furniture selection tool is active through the coordinator");
        for (int frame = 0; frame < 10; frame++) yield return null;
        var resize = FindFirstObjectByType<BistroBuilderEditorV2ResizeService>();
        var gizmo = FindFirstObjectByType<BistroBuilderEditorV2ResizeGizmo>();
        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        var registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var placement = FindFirstObjectByType<RestaurantPlacementTransactionService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var bridge = FindFirstObjectByType<BistroBuilderPlaceableFinanceBridge>();
        var history = FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();
        var selection = FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>();
        Check(resize != null && gizmo != null && finance != null && bridge != null && bridge.IsBound, "One native resize service and a bound Finance authority exist");
        Check(FindObjectsByType<BistroBuilderEditorV2ResizeService>(FindObjectsSortMode.None).Length == 1 &&
            FindObjectsByType<BistroBuilderEditorV2ResizeGizmo>(FindObjectsSortMode.None).Length == 1, "Bootstrap is idempotent; no duplicate control layers");
        Check(BistroBuilderResizeFinancePolicy.TryQuote(12000,1,1.2,1,out long quote,out _) && quote == 2400, "Expansion price derives from published price and added relative volume");
        Check(BistroBuilderResizeFinancePolicy.TryQuote(12000,1,.8,1,out quote,out _) && quote == 0, "Shrinking never creates a refund");
        Check(BistroBuilderResizeFinancePolicy.TryQuote(12000,1,1.2,0,out quote,out _) && quote == 0, "Authored zero tariff is supported");
        Check(!BistroBuilderResizeFinancePolicy.TryQuote(12000,double.NaN,1.2,1,out _,out _) &&
            !BistroBuilderResizeFinancePolicy.TryQuote(long.MaxValue,1,1e20,10,out _,out _), "NaN and overflowing quotes are rejected");

        yield return BistroBuilderEditorialInspectorAcceptance.Run(Check, Capture);
        yield return BistroBuilderInspectorFinishAcceptance.Run(Check, Capture, folder);
        yield return BistroBuilderRoomK5Acceptance.Run(Check, Capture, folder);
        interaction.SetWorldInputSuppressed(false); interaction.ClearSelection();
        var catalog = FindFirstObjectByType<RestaurantPlaceableCatalogService>();
        var item = catalog.AvailableItems.Where(x => BistroBuilderEditorV2ResizeService.CanResize(x) && x.Prefab.TryGetComponent<RestaurantTable>(out _))
            .OrderByDescending(x => x.DimensionsCentimeters.x * x.DimensionsCentimeters.z).First();
        var creation = FindFirstObjectByType<RestaurantPlaceableCreationService>();
        Check(creation.TryBeginCreation(item, Vector3.zero, Quaternion.identity, null, out var target, out _), "A real published table is created provisionally through the existing lifecycle");
        bool found = false;
        // Choose a roomy interior position; test a larger footprint before committing.
        var initialScale = target.transform.localScale;
        target.transform.localScale = initialScale * 1.5f;
        var sceneRenderers=registry.RegisteredPlaceables.Where(x=>x!=null&&x!=target)
            .SelectMany(x=>x.GetComponentsInChildren<MeshRenderer>()).Where(x=>x.enabled).ToArray();
        for (int x = -12; x <= 12 && !found; x++)
            for (int z = -12; z <= 12 && !found; z++)
            {
                float halfWidth=item.DimensionsCentimeters.x*.0075f+.3f, halfDepth=item.DimensionsCentimeters.z*.0075f+.3f;
                if(sceneRenderers.Any(r=>r.bounds.min.x<x+halfWidth && r.bounds.max.x>x-halfWidth && r.bounds.min.z<z+halfDepth && r.bounds.max.z>z-halfDepth)) continue;
                placement.TryPreviewPlacement(new Vector3(x,0,z),Quaternion.identity,out var candidate,out _);
                found = candidate.IsValid;
            }
        target.transform.localScale = Vector3.Scale(initialScale, new Vector3(1.1f,1,1)); Physics.SyncTransforms();
        long beforeConfiguredPurchase = finance.CurrentBalanceCents;
        Check(BistroBuilderEditorV2ResizeService.TryQuote(target, item.DimensionsCentimeters,
            BistroBuilderEditorV2ResizeService.Dimensions(target), out long configuredExpansion, out _) && configuredExpansion > 0,
            "A table configured before placement has a real Finance expansion quote");
        Check(found && creation.TryCommitActiveCreation(out _), "Table is committed in a BBSIS-validated empty area with room to expand");
        long configuredPurchase = item.PurchasePriceCents + configuredExpansion;
        string configuredInstanceId = target.InstanceId;
        Check(beforeConfiguredPurchase-finance.CurrentBalanceCents == configuredPurchase,
            "Configured creation charges the base table and the exact expansion shown in its inspector");
        Check(history.TryUndo(out _) && finance.CurrentBalanceCents == beforeConfiguredPurchase,
            "Undo of configured creation refunds its exact complete purchase");
        Check(history.TryRedo(out _) && finance.CurrentBalanceCents == beforeConfiguredPurchase-configuredPurchase,
            "Redo of configured creation restores the same exact complete purchase");
        Check(registry.TryGetByInstanceId(configuredInstanceId, out target) && target != null,
            "Configured purchase history preserves the table identity");
        yield return null;
        Check(interaction.TrySelectPlaceable(target), "The actual world table is singly selected");
        FindFirstObjectByType<RestaurantPlaceableCatalogPanel>().GetComponent<BistroBuilderGalleryViva>().SetCollapsed(true);
        var camera = FindFirstObjectByType<BistroBuilderCameraInspectionService>();
        Check(camera != null && camera.TryInspect(target.gameObject,false,true), "Camera framing uses the existing inspection authority");
        for (int frame = 0; frame < 15; frame++) yield return null;
        Check(gizmo.IsVisible, "Graphite/gold controls appear on the configurable selected asset");
        Vector3 original = BistroBuilderEditorV2ResizeService.Dimensions(target), position = target.transform.position, scale = target.transform.localScale;
        long balance = finance.CurrentBalanceCents; int count = history.UndoCount, transactions = finance.TransactionCount;
        var bounds = BistroBuilderResizeGeometry.LocalBounds(target);
        for (int axis = 0; axis < 3; axis++)
        {
            if (axis == 1) continue;
            Check(resize.TryBegin(target,axis), "Begin dimension axis " + axis);
            Vector3 anchor = bounds.center; anchor.y = bounds.min.y;
            if (axis != 1) anchor[axis] = bounds.min[axis];
            Vector3 fixedPoint = target.transform.TransformPoint(anchor);
            for (int sample = 0; sample < 12; sample++)
            {
                Vector3 next = original; next[axis] *= 1.02f + sample * .004f;
                Check(resize.TryPreview(next), "Live preview follows axis " + axis + " sample " + sample);
            }
            Check(Vector3.Distance(fixedPoint,target.transform.TransformPoint(anchor)) < .0001f, "Opposite face/floor remains anchored for axis " + axis);
            Check(history.UndoCount == count && finance.CurrentBalanceCents == balance && finance.TransactionCount == transactions,
                "Continuous previews create no history and charge no money for axis " + axis);
            yield return null; yield return null;
            Check(resize.IsActive, "Preview survives frames: message=" + resize.Message + " selections=" + selection.SelectionCount +
                " primary=" + selection.PrimarySelection.stableId + " target=" + target.InstanceId + " transaction=" + placement.HasActiveTransaction);
            var panel = GameObject.Find("BB_EditorV2_SelectionInspector").transform.Find("ReferenceDetails");
            string field = axis == 0 ? "Width" : axis == 1 ? "Height" : "Depth";
            Check(Mathf.Abs(float.Parse(panel.Find(field).GetComponent<TMP_InputField>().text) - BistroBuilderEditorV2ResizeService.Dimensions(target)[axis]) < .11f,
                "Right inspector follows the real live geometry for axis " + axis + " field=" + panel.Find(field).GetComponent<TMP_InputField>().text +
                " real=" + BistroBuilderEditorV2ResizeService.Dimensions(target)[axis]);
            Check(resize.Cancel() && (target.transform.localScale-scale).sqrMagnitude < .000001f &&
                (target.transform.position-position).sqrMagnitude < .000001f, "Cancel restores exact scale and position for axis " + axis);
        }
        Check(resize.TryBegin(target,0) && !resize.TryPreview(new Vector3(float.NaN,75,100)), "Invalid dimensions cannot enter the transform");
        resize.Cancel();
        Check(!bridge.TryAuthorizeResize(target,long.MaxValue,out _), "Finance refuses an unaffordable expansion");
        Check(resize.TryBegin(target,0), "Spatial rejection gesture starts");
        target.transform.position += Vector3.right * 10000; Physics.SyncTransforms();
        Check(!resize.TryCommit() && (target.transform.position-position).sqrMagnitude < .000001f &&
            finance.CurrentBalanceCents == balance && history.UndoCount == count, "Invalid spatial commit rolls back without charge or history");

        // Run the genuine Input System press/drag/release path, not just the service API.
        mouse = InputSystem.AddDevice<Mouse>("ResizeEAcceptanceMouse");
        keyboard = InputSystem.AddDevice<Keyboard>("ResizeEAcceptanceKeyboard");
        interaction.SetWorldInputSuppressed(false);
        for (int frame=0;frame<5;frame++) yield return null;
        yield return Capture("01_seleccion");
        Vector2 start = gizmo.HandleScreenPosition(0);
        InputSystem.QueueStateEvent(mouse,new MouseState { position=start, buttons=1 });
        yield return null; yield return null;
        Check(resize.IsActive, "Native mouse press hit-tests and captures the visible width ring: " + gizmo.PointerDiagnostics +
            " currentMouse=" + (Mouse.current == mouse) + " held=" + mouse.leftButton.isPressed + " service=" + resize.Message);
        var input = BistroBuilderProfessionalCameraInput.Read();
        Check(input.PointerOverUi && input.RawScroll == 0 && input.Pan == Vector2.zero,
            "Resizing captures camera navigation without moving the camera directly");
        Vector3 worldAxis = target.transform.TransformDirection(Vector3.right) * gizmo.HandleSide(0);
        Vector2 direction = ((Vector2)gizmo.InteractionCamera.WorldToScreenPoint(target.transform.position + worldAxis) -
            (Vector2)gizmo.InteractionCamera.WorldToScreenPoint(target.transform.position)).normalized;
        for(int step=1;step<=12;step++)
        { InputSystem.QueueStateEvent(mouse,new MouseState { position=start+direction*(step*3), buttons=1 }); yield return null; }
        yield return Capture("02_arrastre_diagnostico");
        Check(BistroBuilderEditorV2ResizeService.Dimensions(target).x > original.x && resize.CostCents > 0,
            "Mouse drag grows the real asset and updates a positive authoritative quote: before="+original+
            " now="+BistroBuilderEditorV2ResizeService.Dimensions(target)+" cost="+resize.CostCents+" active="+resize.IsActive+
            " mouse="+mouse.position.ReadValue()+" current="+(Mouse.current==mouse)+" service="+resize.Message+" "+gizmo.PointerDiagnostics);
        Check(resize.PreviewValid, "Dragged enlarged table remains valid through BBSIS");
        Check(!gizmo.ActiveLabelObscuresHandle,"Graphite price label preserves a clear clickable ring beside the inspector");
        Check(FindFirstObjectByType<BistroBuilderResizeGraphic>().VertexCount<12000,"Vector controls remain within a bounded UGUI geometry budget");
        long paid = resize.CostCents;
        Check(finance.CurrentBalanceCents == balance && history.UndoCount == count, "Mouse hold remains an uncharged preview");
        yield return Capture("02_arrastre_ancho");
        InputSystem.QueueStateEvent(mouse,new MouseState { position=start+direction*36, buttons=0 });
        yield return null; yield return null;
        Check(!resize.IsActive && history.UndoCount == count+1, "Mouse release commits exactly ONE global history entry");
        Check(finance.CurrentBalanceCents == balance-paid, "Mouse release charges precisely the displayed expansion cost");
        Vector3 appliedScale = target.transform.localScale, appliedPosition = target.transform.position;
        yield return Capture("03_aplicado");
        for(int repetition=0;repetition<2;repetition++)
        {
            Check(history.TryUndo(out _) && (target.transform.localScale-scale).sqrMagnitude < .000001f &&
                (target.transform.position-position).sqrMagnitude < .000001f && finance.CurrentBalanceCents == balance,
                "Global Undo restores exact geometry and exact paid cents " + repetition);
            Check(history.TryRedo(out _) && (target.transform.localScale-appliedScale).sqrMagnitude < .000001f &&
                (target.transform.position-appliedPosition).sqrMagnitude < .000001f && finance.CurrentBalanceCents == balance-paid,
                "Global Redo reapplies exact geometry and exact cost " + repetition);
        }
        // Actual Escape while the mouse holds a second resizing gesture.
        for(int frame=0;frame<4;frame++) yield return null;
        start=gizmo.HandleScreenPosition(2);
        InputSystem.QueueStateEvent(mouse,new MouseState {position=start,buttons=1});
        yield return null; yield return null;
        Check(resize.IsActive, "Depth ring receives real pointer input");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
        yield return null; yield return null;
        Check(!resize.IsActive && (target.transform.localScale-appliedScale).sqrMagnitude < .000001f &&
            history.UndoCount == count+1 && finance.CurrentBalanceCents == balance-paid, "Escape cancels the live gesture without exiting edit mode, history or charge");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        InputSystem.QueueStateEvent(mouse,new MouseState {position=start,buttons=0});
        yield return null;
        interaction.SetWorldInputSuppressed(false);
        Check(!resize.TryBegin(target,1) && !gizmo.IsHandleVisible(1), "Height axis has no ring and cannot start a transaction");
        Check(GameObject.Find("BB_EditorV2_SelectionInspector").transform.Find("ReferenceDetails/Height") == null,
            "The right inspector contains no editable height field");
        Vector3 taller=BistroBuilderEditorV2ResizeService.Dimensions(target);taller.y*=1.1f;
        Check(!resize.TrySetDimensions(target,taller) && !resize.IsActive, "World API rejects a height change before starting placement");
        Check(resize.TryBegin(target,0), "Width control begins for focus cancellation");
        var focusPreview=BistroBuilderEditorV2ResizeService.Dimensions(target);focusPreview.x*=1.02f;
        Check(resize.TryPreview(focusPreview), "Width preview updates geometry before focus cancellation");
        yield return null; yield return Capture("04_altura_bloqueada");
        resize.SendMessage("OnApplicationFocus",false);
        Check(!resize.IsActive && (target.transform.localScale-appliedScale).sqrMagnitude < .000001f,
            "Losing application focus restores the original gesture snapshot");

        // Canonical structure file round-trip; Finance is already persisted by finance.runtime.
        string id=target.InstanceId;
        interaction.ClearSelection();
        var provider=FindFirstObjectByType<RestaurantStructureSaveSectionProvider>();
        var capture=new BistroBuilderSaveCaptureContext(991);
        var routine=provider.CaptureState(capture);while(routine.MoveNext())yield return routine.Current;
        Check(!capture.HasFailed && capture.State is RestaurantStructureSaveData,"Canonical persistence captures the resized world");
        string json=JsonUtility.ToJson((RestaurantStructureSaveData)capture.State);
        File.WriteAllText(folder+"/structure.json",json);
        var loaded=JsonUtility.FromJson<RestaurantStructureSaveData>(File.ReadAllText(folder+"/structure.json"));
        Check(provider.ValidateState(loaded,out _),"Actual JSON file validates through the canonical structure provider");
        var financeSnapshot=finance.CreateSnapshot();
        File.WriteAllText(folder+"/finance.json",JsonUtility.ToJson(financeSnapshot));
        int ledgerCount=finance.TransactionCount;
        var context=new BistroBuilderSaveLoadContext(991,false,64);
        routine=provider.PrepareForLoad(context);while(routine.MoveNext())yield return routine.Current;
        routine=provider.ApplyState(loaded,context);while(routine.MoveNext())yield return routine.Current;
        provider.FinalizeLoad(context);
        Check(!context.HasFailed && registry.TryGetByInstanceId(id,out target) &&
            (target.transform.localScale-appliedScale).sqrMagnitude < .000001f &&
            (target.transform.position-appliedPosition).sqrMagnitude < .000001f,"Canonical reload restores exact resized scale, anchor position and identity");
        Check(finance.CurrentBalanceCents==balance-paid && finance.TransactionCount==ledgerCount,
            "Reload creates no extra resize charges or duplicated finance entries");
        Check(registry.RegisteredPlaceables.Select(x=>x.InstanceId).Distinct().Count()==registry.RegisteredPlaceables.Count,
            "Reload duplicates no asset identities");
        yield return BistroBuilderTableResizeAcceptance.Run(Check, Capture, folder);
    }

    private IEnumerator Capture(string name)
    {
        if(!player) yield break;
        yield return new WaitForEndOfFrame();
        var texture=ScreenCapture.CaptureScreenshotAsTexture();
        var pixels=texture.GetPixels32(); int visible=0, samples=0;
        for(int i=0;i<pixels.Length;i+=4096) { samples++; if(pixels[i].r+pixels[i].g+pixels[i].b>45) visible++; }
        File.WriteAllBytes(folder+"/"+name+".png",texture.EncodeToPNG()); Destroy(texture);
        Check(visible>samples/8,"GPU capture contains visible rendered content: "+name);
        Check(Screen.width>=1280 && Screen.height>=720,"Native GPU capture "+name+" at "+Screen.width+"×"+Screen.height);
    }
}
