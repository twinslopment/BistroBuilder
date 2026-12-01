using System;
using System.Globalization;
using UnityEngine;

public readonly struct BistroBuilderResizeFeedback
{
    public readonly bool Visible, Active, Valid;
    public readonly int Axis;
    public readonly long CostCents;
    public readonly int Capacity, UsableSeats;
    public readonly string Message;
    public BistroBuilderResizeFeedback(bool visible, bool active, bool valid, int axis, long cost, string message, int capacity = 0, int usableSeats = 0)
    { Visible = visible; Active = active; Valid = valid; Axis = axis; CostCents = cost; Message = message; Capacity = capacity; UsableSeats = usableSeats; }
}

/// <summary>Coordinates a single continuous resize through Placement/BBSIS,
/// Finance and the canonical global history. It never reads mouse input.</summary>
[DisallowMultipleComponent]
public sealed partial class BistroBuilderEditorV2ResizeService : MonoBehaviour
{
    private RestaurantEditModeService mode;
    private RestaurantPlacementTransactionService placement;
    private RestaurantPlacementHistoryService history;
    private RestaurantPlacementValidationService validation;
    private BistroBuilderPlaceableFinanceBridge finance;
    private BistroBuilderEditorV2SelectionCoordinator selection;
    private RestaurantPlacementStateSnapshot before;
    private Vector3 originalScale, originalPosition, originalDimensions, anchorLocal, anchorWorld;
    private Bounds localBounds;
    private BistroBuilderResizeLinkedSeats linkedSeats;
    private bool anchored;
    private float feedbackUntil;
    public bool IsActive { get; private set; }
    public RestaurantPlaceableObject Target { get; private set; }
    public int Axis { get; private set; } = -1;
    public int Side { get; private set; } = 1;
    public bool PreviewValid { get; private set; }
    public long CostCents { get; private set; }
    public string Message { get; private set; } = "";
    public Vector3 OriginalDimensions => originalDimensions;
    public Vector3 OriginalScale => originalScale;
    public Matrix4x4 OriginalWorldMatrix { get; private set; }
    public Vector3 OriginalPosition => originalPosition;
    public Bounds OriginalLocalBounds => localBounds;
    public static int ConsumedFrame { get; set; } = -1;

    private void Awake() => Resolve();
    private void OnEnable()
    {
        Resolve();
        if (history != null) { history.CommandUndone += OnHistoryUndone; history.CommandRedone += OnHistoryRedone; }
    }
    private void OnHistoryUndone(IRestaurantEditHistoryCommand command, RestaurantEditHistoryCommandResult result)
    {
        if (!(command is BistroBuilderResizeHistoryCommand resized)) return;
        Target = resized.Placeable; CostCents = 0; Axis = -1; feedbackUntil = 0;
        Message = "Ampliación deshecha.";
    }
    private void OnHistoryRedone(IRestaurantEditHistoryCommand command, RestaurantEditHistoryCommandResult result)
    {
        if (!(command is BistroBuilderResizeHistoryCommand resized)) return;
        Target = resized.Placeable; CostCents = resized.PaidCents; Axis = -1; PreviewValid = true;
        feedbackUntil = Time.unscaledTime + 2; Message = "Ampliación rehecha · " + Money(CostCents);
    }
    private void Resolve()
    {
        if (mode == null) mode = FindFirstObjectByType<RestaurantEditModeService>();
        if (placement == null) placement = FindFirstObjectByType<RestaurantPlacementTransactionService>();
        if (history == null) history = FindFirstObjectByType<RestaurantPlacementHistoryService>();
        if (validation == null) validation = FindFirstObjectByType<RestaurantPlacementValidationService>();
        if (finance == null) finance = FindFirstObjectByType<BistroBuilderPlaceableFinanceBridge>();
        if (selection == null) selection = FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>();
    }

    public static bool CanResize(RestaurantPlaceableItemDefinition item) => item != null && item.Prefab != null &&
        item.EditableDefinition != null && item.EditableDefinition.CanResize &&
        item.Prefab.GetComponent<RestaurantTable>() != null &&
        item.Prefab.GetComponent<RestaurantTableSeatingConfiguration>()?.ResizeDefinition != null && Positive(item.DimensionsCentimeters);

    public static Vector3 Dimensions(RestaurantPlaceableObject target)
    {
        if (target == null || target.ItemDefinition == null || target.ItemDefinition.Prefab == null) return Vector3.zero;
        return Vector3.Scale(target.ItemDefinition.DimensionsCentimeters,
            Divide(target.transform.lossyScale, target.ItemDefinition.Prefab.transform.lossyScale));
    }

    public bool TryBegin(RestaurantPlaceableObject target, int axis, int side = 1, bool anchorOppositeFace = true)
    {
        Resolve();
        if (axis == 1) return Reject("La altura es fija. Ajusta ancho o profundidad.");
        if (IsActive || mode == null || !mode.IsEditModeActive || placement == null || history == null ||
            target == null || !CanResize(target.ItemDefinition) || axis < 0 || axis > 2 ||
            !target.TryGetComponent(out RestaurantEditableObject editable) || !editable.EditingEnabled ||
            !target.TryGetComponent(out RestaurantAreaMember member) ||
            selection == null || selection.SelectionCount != 1 || selection.PrimarySelection.stableId != target.InstanceId)
            return Reject("Selecciona una única mesa configurable.");
        if (!target.GetComponent<RestaurantTable>().IsAvailable) return Reject("La mesa debe estar libre para cambiar sus medidas.");
        if (!placement.TryBeginPlacement(member, RestaurantPlacementTransactionKind.ResizeExisting, out _))
            return Reject("Termina la operación activa antes de cambiar las medidas.");
        ClearSurplusNotice();
        Target = target; Axis = axis; Side = side < 0 ? -1 : 1; anchored = anchorOppositeFace;
        before = RestaurantPlacementStateSnapshot.Capture(member);
        linkedSeats = new BistroBuilderResizeLinkedSeats(target);
        OriginalWorldMatrix = target.transform.localToWorldMatrix;
        originalScale = target.transform.localScale; originalPosition = target.transform.position;
        originalDimensions = Dimensions(target); localBounds = BistroBuilderResizeGeometry.LocalBounds(target);
        anchorLocal = localBounds.center; anchorLocal.y = localBounds.min.y;
        if (axis != 1) anchorLocal[axis] = Side > 0 ? localBounds.min[axis] : localBounds.max[axis];
        anchorWorld = target.transform.TransformPoint(anchorLocal);
        CostCents = 0; PreviewValid = true; IsActive = true; Message = "Arrastra para ajustar · Esc cancela";
        ConsumedFrame = Time.frameCount;
        return true;
    }

    public bool TryPreview(Vector3 dimensions)
    {
        if (!IsActive || Target == null || !placement.HasActiveTransaction || placement.ActiveMember != Target.GetComponent<RestaurantAreaMember>())
            return Reject("La operación de dimensiones ya no está activa.");
        var item = Target.ItemDefinition;
        if (!HeightUnchanged(originalDimensions, dimensions)) return Reject("La altura es fija. Ajusta ancho o profundidad.");
        if (!Positive(dimensions)) return Reject("Introduce medidas mayores que cero.");
        var construction = item.Prefab.GetComponent<RestaurantTableSeatingConfiguration>().ResizeDefinition;
        if (!construction.ValidateDimensions(dimensions, out string constructionError)) return Reject(constructionError);
        Vector3 relative = Divide(dimensions, item.DimensionsCentimeters);
        var policy = item.EditableDefinition;
        if (Mathf.Min(relative.x, relative.y, relative.z) < policy.MinimumInspectorScale - .00001f ||
            Mathf.Max(relative.x, relative.y, relative.z) > policy.MaximumInspectorScale + .00001f)
            return Reject("Medida fuera de los límites del artículo.");
        if (!TryQuote(Target, originalDimensions, dimensions, out long cents, out string quoteError)) return Reject(quoteError);
        if (PreviewValid && placement.HasEvaluatedPreview && (Dimensions(Target) - dimensions).sqrMagnitude < .0000001f)
            return true;
        Vector3 parentScale = Target.transform.parent != null ? Target.transform.parent.lossyScale : Vector3.one;
        Target.transform.localScale = Divide(Vector3.Scale(item.Prefab.transform.lossyScale, relative), parentScale);
        Target.transform.position = originalPosition;
        if (anchored) Target.transform.position += anchorWorld - Target.transform.TransformPoint(anchorLocal);
        BistroBuilderTableParametricGeometry.Refresh(Target.gameObject);
        CostCents = cents;
        if (!linkedSeats.TryPreview(out string seatingError))
        {
            PreviewValid = false; Message = seatingError;
            // An evaluated but blocked shrink remains visible until release.
            // It must never reach Placement commit or Finance.
            return linkedSeats.SurplusSeats.Count > 0;
        }
        Physics.SyncTransforms();
        bool previewed = placement.TryPreviewPlacement(Target.transform.position, Target.transform.rotation, out var result, out _);
        CostCents = cents; PreviewValid = previewed && result.IsValid;
        string chairError = "";
        if (PreviewValid && !linkedSeats.Validate(validation, out chairError)) PreviewValid = false;
        Message = PreviewValid ? "Suelta para aplicar · Esc cancela" : !string.IsNullOrEmpty(chairError) ? chairError : !string.IsNullOrEmpty(result.UserMessage) ? result.UserMessage : "Sin espacio: ajusta la medida o pulsa Esc";
        return previewed;
    }

    public bool TryCommit()
    {
        if (!IsActive) return false;
        if (linkedSeats != null && linkedSeats.SurplusSeats.Count > 0)
        {
            var affected = new System.Collections.Generic.List<RestaurantSeat>(linkedSeats.SurplusSeats);
            int capacity = Target.GetComponent<RestaurantTable>().Capacity;
            var table = Target;
            Cancel();
            ShowSurplusNotice(table, affected, capacity);
            return false;
        }
        if (Target == null || mode == null || !mode.IsEditModeActive || !PreviewValid || selection == null ||
            selection.SelectionCount != 1 || selection.PrimarySelection.stableId != Target.InstanceId)
        { Cancel("Cambio cancelado: no hay espacio suficiente."); return false; }
        var member = Target.GetComponent<RestaurantAreaMember>();
        if (!before.IsMeaningfullyDifferentFrom(RestaurantPlacementStateSnapshot.Capture(member)))
        { Cancel("Sin cambios."); return true; }
        string financeError = "";
        if (finance == null || !finance.TryAuthorizeResize(Target, CostCents, out financeError))
        { Cancel(finance == null ? "Finanzas no está disponible." : financeError); return false; }
        if (!linkedSeats.Validate(validation, out string chairsError)) { Cancel(chairsError); return false; }
        if (!placement.TryCommitPlacement(out _, out _, out var change))
        { Cancel("Cambio rechazado por la validación espacial."); return false; }
        if (!finance.TryCommitResize(Target, CostCents, out financeError))
        {
            before.Restore(member); linkedSeats?.Restore(); Physics.SyncTransforms();
            IsActive = false; PreviewValid = false; CostCents = 0; Message = financeError; feedbackUntil = Time.unscaledTime + 2;
            return false;
        }
        var command = new BistroBuilderResizeHistoryCommand(Target, change, validation, CostCents, linkedSeats.CaptureCommitted());
        if (!history.TryRecordExecutedCommand(command))
        {
            before.Restore(member); linkedSeats?.Restore(); Physics.SyncTransforms();
            if (!finance.TryRollbackResize(Target, CostCents, out var rollbackError)) Debug.LogError(rollbackError, this);
            IsActive = false; PreviewValid = false; CostCents = 0; Message = "No se pudo registrar el cambio.";
            return false;
        }
        IsActive = false; PreviewValid = true; feedbackUntil = Time.unscaledTime + 2;
        Message = "Dimensiones aplicadas · " + Money(CostCents);
        ConsumedFrame = Time.frameCount;
        return true;
    }

    public bool Cancel(string message = "Cambio cancelado. Tamaño original restaurado.")
    {
        if (!IsActive) return false;
        if (placement != null && placement.HasActiveTransaction && placement.ActiveMember == (Target != null ? Target.GetComponent<RestaurantAreaMember>() : null))
            placement.CancelPlacement();
        linkedSeats?.Restore();
        BistroBuilderTableParametricGeometry.Refresh(Target != null ? Target.gameObject : null);
        IsActive = false; PreviewValid = false; CostCents = 0; Message = message; feedbackUntil = Time.unscaledTime + 2;
        ConsumedFrame = Time.frameCount; Physics.SyncTransforms(); return true;
    }

    public bool TrySetDimensions(RestaurantPlaceableObject target, Vector3 dimensions)
    {
        if (target != null && !HeightUnchanged(Dimensions(target), dimensions))
            return Reject("La altura es fija. Ajusta ancho o profundidad.");
        if (IsActive) return Reject("Termina el arrastre antes de escribir otra medida.");
        if (!TryBegin(target, 0, 1, false)) return false;
        if (!TryPreview(dimensions)) { Cancel(Message); return false; }
        return TryCommit();
    }

    public BistroBuilderResizeFeedback FeedbackFor(RestaurantPlaceableObject target) =>
        new BistroBuilderResizeFeedback(target != null && Target == target && (IsActive || Time.unscaledTime < feedbackUntil),
            target != null && Target == target && IsActive, PreviewValid, Axis, CostCents, Message,
            target != null ? target.GetComponent<RestaurantTable>()?.Capacity ?? 0 : 0,
            target != null ? target.GetComponent<RestaurantTableSeatingConfiguration>()?.UsableSeats ?? 0 : 0);

    private void Update()
    {
        RefreshSurplusNotice();
        if (IsActive && (Target == null || mode == null || !mode.IsEditModeActive || selection == null ||
            selection.SelectionCount != 1 || selection.PrimarySelection.stableId != Target.InstanceId ||
            !placement.HasActiveTransaction)) Cancel();
    }
    private void OnDisable()
    {
        Cancel(); ClearSurplusNotice();
        if (history != null) { history.CommandUndone -= OnHistoryUndone; history.CommandRedone -= OnHistoryRedone; }
    }
    private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
    private void OnApplicationPause(bool paused) { if (paused) Cancel(); }
    private bool Reject(string message) { Message = message; PreviewValid = false; return false; }
    public static bool TryQuote(RestaurantPlaceableObject item, Vector3 oldDimensions, Vector3 newDimensions, out long cents, out string error)
        => TryQuote(item != null ? item.ItemDefinition : null, oldDimensions, newDimensions, out cents, out error);

    public static bool TryQuote(RestaurantPlaceableItemDefinition item, Vector3 oldDimensions, Vector3 newDimensions, out long cents, out string error)
    {
        cents = 0; error = "Faltan las dimensiones del artículo.";
        if (!CanResize(item) || !Positive(oldDimensions) || !Positive(newDimensions)) return false;
        var baseDims = item.DimensionsCentimeters;
        var a = Divide(oldDimensions, baseDims); var b = Divide(newDimensions, baseDims);
        return BistroBuilderResizeFinancePolicy.TryQuote(item.PurchasePriceCents,
            (double)a.x * a.y * a.z, (double)b.x * b.y * b.z,
            item.EditableDefinition.ResizeExpansionCostFactor, out cents, out error);
    }
    public static string Money(long cents) => (cents > 0 ? "+" : "") +
        (cents / 100m).ToString(cents % 100 == 0 ? "N0" : "N2", CultureInfo.GetCultureInfo("es-ES")) + " €";
    public static bool HeightUnchanged(Vector3 current, Vector3 requested) =>
        !float.IsNaN(requested.y) && !float.IsInfinity(requested.y) && Mathf.Abs(current.y - requested.y) < .0001f;
    private static Vector3 Divide(Vector3 a, Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);
    private static bool Positive(Vector3 v) => v.x > .001f && v.y > .001f && v.z > .001f &&
        !float.IsNaN(v.x + v.y + v.z) && !float.IsInfinity(v.x + v.y + v.z);
}
