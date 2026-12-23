using System;
using System.Collections.Generic;
using BistroBuilder.ConstructionAuthoring;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public enum BistroBuilderConstructionRuntimeMode
{
    Furniture = 0,
    Select = 1,
    Wall = 2,
    Room = 3,
    Door = 4,
    Window = 5,
    WallModule = 6
}

[DisallowMultipleComponent]
[AddComponentMenu("Bistro Builder/Restaurant/Edit Mode/18N Construction Authoring Runtime Tool")]
public sealed partial class BistroBuilderConstructionAuthoringRuntimeTool : MonoBehaviour
{
    [SerializeField] private BistroBuilderEditRuntimeCoordinator coordinator;
    [SerializeField] private RestaurantEditModeService editModeService;
    [SerializeField] private RestaurantEditInteractionController furnitureController;
    [SerializeField] private Camera interactionCamera;
    [SerializeField] private BistroBuilderArchitectureRuntimeMaterializer architectureMaterializer;
    [SerializeField] private RestaurantPlaceableCatalogPanel catalogPanel;
    [SerializeField] private BistroBuilderUniversalPreviewService universalPreviewService;

    [Header("Construction V1")]
    [SerializeField, Min(0.05f)] private float wallThickness = 0.12f;
    [SerializeField, Min(1f)] private float wallHeight = 2.5f;
    [SerializeField, Min(0.25f)] private float minimumRoomSide = 1f;
    private string doorAssetId = "door";
    public string DoorAssetId => doorAssetId;

    public bool SelectDoorAsset(string definitionId)
    {
        if (string.IsNullOrEmpty(definitionId)) definitionId = "door";
        var kit = BistroBuilderConstructionAssetKit.Load();
        if (definitionId != "door" && (kit == null || !kit.TryResolveOpening("door", definitionId, out _, out _)))
            return false;
        doorAssetId = definitionId;
        SetMode(BistroBuilderConstructionRuntimeMode.Door);
        hasLastPointerScreen = false;
        return mode == BistroBuilderConstructionRuntimeMode.Door;
    }
    [SerializeField, Min(0.05f)] private float selectionRadius = 0.22f;
    [SerializeField, Min(0.05f)] private float handleRadius = 0.28f;
    [SerializeField] private bool showPlaytestPanel = true;

    private readonly ArchitectureQueryCache queries = new ArchitectureQueryCache();
    private readonly ArchitectureSnapService snapService = new ArchitectureSnapService();
    private readonly SnapSettings snapSettings = new SnapSettings();
    private readonly ArchitectureSelection selection = new ArchitectureSelection();
    private ConstructionGesture gesture = new ConstructionGesture();
    private ConstructionDefinitionCatalog definitions;
    private BistroBuilderConstructionRuntimeMode mode = BistroBuilderConstructionRuntimeMode.Furniture;
    private string zoneDefinitionId = "zone.dining";
    private string status = "Modo mobiliario activo.";
    private Vector2 gestureAnchor;
    private bool twoClickGesture;
    private bool dragGesture;
    private bool furnitureControllerWasEnabled;
    private bool furnitureInputSuspended;
    private bool observedEditModeActive;
    private SnapKind lastSnapKind;
    private Rect panelRect;
    private Vector2 lastPointerScreen;
    private bool hasLastPointerScreen;
    private bool lastShiftState;
    private bool lastAltState;
    private float nextDependencyRefreshAt;
    private const float PointerScreenEpsilonSqr = 0.25f;
    private GameObject visualRoot;
    private Transform draftWallVisualRoot;
    private readonly List<BistroBuilderEditId> hiddenCommittedWallIds = new List<BistroBuilderEditId>(16);
    private readonly List<BistroBuilderOpeningRecord> draftHostedOpenings = new List<BistroBuilderOpeningRecord>(8);
    private LineRenderer[] previewLines = Array.Empty<LineRenderer>();
    private LineRenderer[] draftLines = Array.Empty<LineRenderer>();
    private LineRenderer selectionLine;
    private LineRenderer snapMarker;
    private LineRenderer snapPulseLine;
    private LineRenderer[] placementFeedbackLines = Array.Empty<LineRenderer>();
    private LineRenderer[] moveGhostLines = Array.Empty<LineRenderer>();
    private readonly List<Vector3> universalPreviewSegments = new List<Vector3>(32);
    private readonly List<Vector3> universalGhostSegments = new List<Vector3>(32);
    private readonly List<BistroBuilderPreviewBox> universalPreviewVolumes =
        new List<BistroBuilderPreviewBox>(8);
    private string lastSurfacePreviewKey = string.Empty;
    private WallPose[] placementFeedbackWalls = Array.Empty<WallPose>();
    private PlacementFeedbackKind placementFeedbackKind;
    private Color placementFeedbackColor;
    private Vector2 placementFeedbackCenter;
    private Vector2 placementOpeningA;
    private Vector2 placementOpeningB;
    private float placementFeedbackStartedAt = -1f;
    private float placementFeedbackDuration;
    private SnapKind observedSnapKind = SnapKind.None;
    private Vector2 observedSnapPoint;
    private Vector2 snapPulsePoint;
    private float snapPulseStartedAt = -1f;
    private float invalidShakeStartedAt = -1f;
    private Vector2 lastGestureRenderPoint;
    private bool hasLastGestureRenderPoint;
    private ConstructionGestureState lastGestureVisualState = ConstructionGestureState.Idle;

    private enum PlacementFeedbackKind { None, Wall, Room, Opening, Move }
    private const float SnapPulseDuration = 0.20f;
    private const float InvalidShakeDuration = 0.16f;
    private Material lineMaterial;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle statusStyle;
    private GUIStyle panelStyle;
    private GUIStyle smallLabelStyle;

    private static readonly Color ValidColor = new Color(0.2f, 0.9f, 0.35f, 0.95f);
    private static readonly Color InvalidColor = new Color(0.95f, 0.25f, 0.2f, 0.95f);
    private static readonly Color SelectionColor = new Color(1f, 0.78f, 0.15f, 1f);
    private static readonly Color SnapColor = new Color(0.2f, 0.8f, 1f, 1f);

    public BistroBuilderConstructionRuntimeMode Mode => mode;
    public string StatusMessage => status;
    public EntityKind SelectedKind => selection.Kind;
    public BistroBuilderEditId SelectedId => selection.Id;
    public long DraftRevision =>
        coordinator != null && coordinator.HasSession
            ? coordinator.Session.DraftRevision
            : -1L;

    public bool ClearArchitectureSelection()
    {
        if (selection.Kind == EntityKind.None)
            return false;

        selection.Clear();
        RefreshVisuals();
        return true;
    }

    public bool TrySelectArchitecture(
        EntityKind kind,
        BistroBuilderEditId id,
        out string error)
    {
        error = string.Empty;
        if (kind == EntityKind.None || !id.IsValid)
        {
            error = "La identidad arquitectónica no es válida.";
            return false;
        }

        if (!EnsureSession(out error))
            return false;

        RefreshQueries();
        if (!queries.Contains(kind, id))
        {
            error = "El elemento arquitectónico ya no existe en el Draft actual.";
            return false;
        }

        if (!selection.Select(
                queries,
                new ArchitectureHit(kind, id, Vector2.zero, 0f)))
        {
            error = "No se pudo establecer la selección arquitectónica.";
            return false;
        }

        RefreshVisuals();
        return true;
    }

    public bool HasActiveGesture => IsGestureActive();
    public bool IsPreviewBlocked { get; private set; }
    public bool HasDraftSession => coordinator != null && coordinator.HasSession;
    public bool HasDraftChanges => coordinator != null && coordinator.IsDirty;
    private BistroBuilderEditorV2GlobalHistory globalHistory;
    private BistroBuilderEditorV2GlobalHistory GlobalHistory
    {
        get
        {
            if (globalHistory == null) globalHistory = FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();
            return globalHistory;
        }
    }

    public bool CanUndo => GlobalHistory?.CanUndo ?? (coordinator != null && coordinator.CanUndo);
    public bool CanRedo => GlobalHistory?.CanRedo ?? (coordinator != null && coordinator.CanRedo);
    public Camera InteractionCamera => interactionCamera;
    public float WallThickness => wallThickness;
    public float WallHeight => wallHeight;
    public static int InputConsumedFrame { get; private set; } = -1;

    public bool TrySetInteractionCamera(
        Camera camera)
    {
        if (camera == null)
            return false;

        interactionCamera =
            camera;

        hasLastPointerScreen =
            false;

        return true;
    }

    private void Awake()
    {
        CacheDependencies();
        ResolveDefinitions();
        EnsureVisuals();
    }
    private void OnEnable()
    {
        CacheDependencies();
        EnsureWorkshopSurfaceHooks();
        ResolveDefinitions();
        EnsureVisuals();
        SetVisualsVisible(true);
    }

    private void OnDisable()
    {
        ConstructionEffects?.StopAll();
        StopWorkshopSurfaceHooks();
        ClearWorkshopSurfacePreview();
        CancelGesture(string.Empty);
        ClearDraftOverlay();
        RestoreFurnitureInput();
        SetVisualsVisible(false);
    }

    private void Update()
    {
        EnsureConstructionEffects();
        TickMicroFeedback();
        if ((coordinator == null || editModeService == null || interactionCamera == null) &&
            Time.unscaledTime >= nextDependencyRefreshAt)
        {
            nextDependencyRefreshAt = Time.unscaledTime + 1f;
            CacheDependencies();
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f8Key.wasPressedThisFrame)
            showPlaytestPanel = !showPlaytestPanel;

        if (editModeService == null || !editModeService.IsEditModeActive)
        {
            if (observedEditModeActive && coordinator != null && coordinator.HasSession)
                TryCancelDraft(out _);
            observedEditModeActive = false;
            hasLastPointerScreen = false;
            if (mode != BistroBuilderConstructionRuntimeMode.Furniture)
                SetMode(BistroBuilderConstructionRuntimeMode.Furniture);
            return;
        }
        observedEditModeActive = true;
        if (IsRoomPurposePending)
        {
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                InputConsumedFrame = Time.frameCount;
                CancelRoomPurpose();
            }
            return;
        }

        if (mode != BistroBuilderConstructionRuntimeMode.Furniture && HandleHistoryShortcuts())
        {
            InputConsumedFrame = Time.frameCount;
            return;
        }
        if (HandleEscapeOrDelete()) return;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame && !IsTextInputFocused() && CanRotateArchitecture)
        {
            InputConsumedFrame = Time.frameCount;
            TryRotateArchitecture(out _);
            return;
        }

        Mouse mouse = Mouse.current;
        if (mode == BistroBuilderConstructionRuntimeMode.Furniture || mouse == null)
        {
            hasLastPointerScreen = false;
            return;
        }
        if (!EnsureSession(out string sessionError))
        {
            SetStatus(sessionError);
            return;
        }
        if (!queries.Matches(coordinator.Session)) RefreshQueries();

        Vector2 pointerScreen = mouse.position.ReadValue();
        bool pressed = mouse.leftButton.wasPressedThisFrame;
        bool released = mouse.leftButton.wasReleasedThisFrame;
        bool shift = ShiftPressed();
        bool alt = AltPressed();
        bool pointerChanged = !hasLastPointerScreen ||
            (pointerScreen - lastPointerScreen).sqrMagnitude > PointerScreenEpsilonSqr ||
            shift != lastShiftState || alt != lastAltState || pressed || released || dragGesture;

        lastPointerScreen = pointerScreen;
        hasLastPointerScreen = true;
        lastShiftState = shift;
        lastAltState = alt;
        if (!pointerChanged) return;
        if (!TryGetPlanPoint(pointerScreen, out Vector2 rawPoint)) return;

        if (pressed && PointerHitsUi(pointerScreen))
        {
            HideSnapMarker();
            return;
        }

        if (pressed && mode == BistroBuilderConstructionRuntimeMode.Select && !IsGestureActive() &&
            catalogPanel != null && catalogPanel.CurrentSection == RestaurantEditCatalogSection.Surfaces &&
            TryOpenRoomAtSurface(interactionCamera.ScreenPointToRay(pointerScreen))) return;
        UpdateHoverOrGesture(rawPoint);
        if (pressed) HandlePointerPressed(rawPoint);
        if (released && dragGesture) FinishDragGesture();
        if (released) constructionPointerDown=false;
    }

    private bool HandleEscapeOrDelete()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return false;
        if (kb.escapeKey.wasPressedThisFrame)
        {
            InputConsumedFrame = Time.frameCount;
            if (IsGestureActive()) CancelGesture("Operación cancelada. La herramienta sigue activa.");
            else if (selection.Kind != EntityKind.None) { selection.Clear(); RefreshVisuals(); }
            else SetMode(BistroBuilderConstructionRuntimeMode.Furniture);
            return true;
        }
        if ((kb.deleteKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) &&
            selection.Kind != EntityKind.None)
        {
            TryDeleteSelection(out _);
            return true;
        }
        return false;
    }

    private bool HandleHistoryShortcuts()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || coordinator == null || !coordinator.HasSession) return false;
        bool control = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
        bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
        if (control && (kb.yKey.wasPressedThisFrame || (shift && kb.zKey.wasPressedThisFrame)))
        {
            if (!TryRedo(out string error) && !string.IsNullOrWhiteSpace(error)) SetStatus(error);
            return true;
        }
        if (control && kb.zKey.wasPressedThisFrame)
        {
            if (!TryUndo(out string error) && !string.IsNullOrWhiteSpace(error)) SetStatus(error);
            return true;
        }
        return false;
    }
    public void SetMode(BistroBuilderConstructionRuntimeMode next)
    {
        if(next!=mode){ConstructionEffects?.StopAll();ClearWorkshopSurfacePreview();}
        CacheDependencies();
        if (next != BistroBuilderConstructionRuntimeMode.Furniture &&
            (editModeService == null || !editModeService.IsEditModeActive))
        {
            SetStatus("Activa el modo edición antes de construir.");
            return;
        }
        if (mode == next && !IsGestureActive()) return;
        CancelGesture(string.Empty);
        mode = next;
        hasLastPointerScreen = false;
        selection.Clear();
        if (mode == BistroBuilderConstructionRuntimeMode.Furniture)
        {
            RestoreFurnitureInput();
            SetStatus("Modo mobiliario activo.");
        }
        else
        {
            SuspendFurnitureInput();
            SetStatus(ModeHelp(next));
        }
        RefreshVisuals();
    }

    public void SetRoomZone(string definitionId)
    {
        if (definitions == null || !definitions.ContainsZone(definitionId))
        {
            SetStatus("La zona " + definitionId + " no está publicada para construcción.");
            return;
        }
        zoneDefinitionId = definitionId;
        SetMode(BistroBuilderConstructionRuntimeMode.Room);
        SetStatus("Habitación " + ZoneLabel(definitionId) + ": marca dos esquinas opuestas.");
    }

    public bool TryPreviewRoomAtPlanPoints(
        Vector2 firstCorner,
        Vector2 oppositeCorner,
        string definitionId,
        out string error)
    {
        error = string.Empty;

        CacheDependencies();
        ResolveDefinitions();

        if (editModeService == null ||
            !editModeService.IsEditModeActive)
        {
            error =
                "Activa el modo edición antes de previsualizar una habitación.";

            SetStatus(error);
            return false;
        }

        if (definitions == null ||
            !definitions.ContainsZone(definitionId))
        {
            error =
                "La zona " +
                definitionId +
                " no está publicada para construcción.";

            SetStatus(error);
            return false;
        }

        if (!EnsureSession(out error))
        {
            SetStatus(error);
            return false;
        }

        if (!queries.Matches(coordinator.Session))
            RefreshQueries();

        zoneDefinitionId =
            definitionId;

        SetMode(
            BistroBuilderConstructionRuntimeMode.Room);

        if (mode !=
            BistroBuilderConstructionRuntimeMode.Room)
        {
            error =
                "No se pudo activar la herramienta de habitación.";

            SetStatus(error);
            return false;
        }

        gesture =
            new ConstructionGesture();

        if (!gesture.BeginRectangle(
                coordinator.Session,
                queries,
                firstCorner,
                CreateWallTemplate(),
                definitions,
                zoneDefinitionId,
                minimumRoomSide,
                out error))
        {
            SetStatus(error);
            return false;
        }

        gestureAnchor =
            firstCorner;

        twoClickGesture =
            true;

        dragGesture =
            false;

        lastGestureVisualState =
            ConstructionGestureState.Previewing;

        hasLastGestureRenderPoint =
            false;

        invalidShakeStartedAt =
            -1f;

        bool updated =
            gesture.Update(
                oppositeCorner);

        lastGestureRenderPoint =
            oppositeCorner;

        hasLastGestureRenderPoint =
            true;

        RenderGesture(
            oppositeCorner);

        if (!updated ||
            gesture.State !=
                ConstructionGestureState.Ready)
        {
            error =
                TranslateDiagnostic(
                    gesture.Diagnostic);

            SetStatus(error);
            return false;
        }

        SetStatus(
            "Habitación lista para confirmar.");

        return true;
    }

    public bool TryUndo(out string error)
    {
        error = string.Empty;
        var history = GlobalHistory;
        bool undone = history != null ? history.TryUndo(out error) :
            coordinator != null && coordinator.HasSession && coordinator.TryUndo(out error);
        if (!undone) return false;
        RefreshAfterDraftMutation("Cambio deshecho.");
        return true;
    }

    public bool TryRedo(out string error)
    {
        error = string.Empty;
        var history = GlobalHistory;
        bool redone = history != null ? history.TryRedo(out error) :
            coordinator != null && coordinator.HasSession && coordinator.TryRedo(out error);
        if (!redone) return false;
        RefreshAfterDraftMutation("Cambio rehecho.");
        return true;
    }

    public bool TryCommitDraft(out string error)
    {
        ClearWorkshopSurfacePreview();
        error = string.Empty;
        CancelGesture(string.Empty);
        BistroBuilderEditorV2RenovationSession renovation =
            FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>(
                FindObjectsInactive.Include);
        if (renovation != null && renovation.IsActive)
        {
            if (!renovation.TryApplyChanges(out error))
            {
                SetStatus(error);
                return false;
            }
            selection.Clear();
            ClearDraftOverlay();
            SetStatus("Reforma aplicada y publicada.");
            RefreshVisuals();
            return true;
        }
        if (coordinator == null || !coordinator.HasSession) return true;
        if (!coordinator.IsDirty)
        {
            coordinator.CancelSession();
            SetStatus("No había cambios de construcción pendientes.");
            return true;
        }
        if (!coordinator.TryReview(out var diagnostics))
        {
            error = DiagnosticSummary(diagnostics); SetStatus(error); return false;
        }
        if (!coordinator.TryCommit(out _, out diagnostics, out error))
        {
            if (string.IsNullOrWhiteSpace(error)) error = DiagnosticSummary(diagnostics);
            SetStatus(error); return false;
        }
        selection.Clear();
        ClearDraftOverlay();
        SetStatus("Construcción aplicada y publicada.");
        RefreshVisuals();
        return true;
    }
    public bool TryCancelDraft(out string error)
    {
        ClearWorkshopSurfacePreview();
        error = string.Empty;
        CancelGesture(string.Empty);
        BistroBuilderEditorV2RenovationSession renovation =
            FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>(
                FindObjectsInactive.Include);
        if (renovation != null && renovation.IsActive)
        {
            if (!renovation.TryDiscardChanges(out error))
            {
                SetStatus(error);
                return false;
            }
            selection.Clear();
            ClearDraftOverlay();
            SetStatus("Reforma pendiente descartada.");
            RefreshVisuals();
            return true;
        }
        if (coordinator == null || !coordinator.HasSession) return true;
        if (!coordinator.CancelSession())
        {
            error = "No se pudo descartar la construcción.";
            SetStatus(error);
            return false;
        }
        selection.Clear();
        ClearDraftOverlay();
        SetStatus("Construcción pendiente descartada.");
        RefreshVisuals();
        return true;
    }

    public bool TryDeleteSelection(out string error)
    {
        error = string.Empty;
        if (selection.Kind == EntityKind.None || !EnsureSession(out error)) return false;
        IBistroBuilderEditCommand command = selection.Kind == EntityKind.Wall
            ? new BistroBuilderDeleteWallCommand(selection.Id)
            : selection.Kind == EntityKind.Opening
                ? new BistroBuilderDeleteOpeningCommand(selection.Id)
                : null;
        if (command == null)
        {
            error = "Selecciona una pared, puerta o ventana para eliminarla.";
            SetStatus(error); return false;
        }
        if (!coordinator.TryExecute(command, out _, out error))
        {
            SetStatus(error); return false;
        }
        selection.Clear();
        RefreshAfterDraftMutation("Elemento eliminado.");
        return true;
    }
    private bool EnsureSession(out string error)
    {
        error = string.Empty;
        EnsureWorkshopSurfaceHooks();
        if (coordinator == null) { error = "Falta el coordinador de construcción."; return false; }
        if (coordinator.HasSession) return true;
        if (!coordinator.TryBeginSession(out error)) return false;
        RefreshQueries();
        RefreshDraftOverlay();
        return true;
    }

    private void RefreshQueries()
    {
        if (coordinator == null || coordinator.Session == null) return;
        if (queries.Refresh(coordinator.Session)) selection.Reconcile(queries);
    }

    private void UpdateHoverOrGesture(Vector2 rawPoint)
    {
        if (IsGestureActive()) UpdateGesture(rawPoint);
        else UpdateHover(rawPoint);
    }

    private void HandlePointerPressed(Vector2 rawPoint)
    {
        if (IsGestureActive() && twoClickGesture) { ConfirmTwoClick(rawPoint); return; }
        switch (mode)
        {
            case BistroBuilderConstructionRuntimeMode.Select: BeginSelectionOrDrag(rawPoint); break;
            case BistroBuilderConstructionRuntimeMode.Wall: BeginWall(rawPoint); break;
            case BistroBuilderConstructionRuntimeMode.Room: BeginRoom(rawPoint); break;
            case BistroBuilderConstructionRuntimeMode.WallModule: PlaceModule(rawPoint); break;
            case BistroBuilderConstructionRuntimeMode.Door:
            case BistroBuilderConstructionRuntimeMode.Window: PlaceOpening(rawPoint); break;
        }
    }
    private void BeginWall(Vector2 rawPoint)
    {
        constructionPointerDown=true;constructionPress=Mouse.current!=null?Mouse.current.position.ReadValue():Vector2.zero;
        Vector2 start = ResolvePoint(rawPoint, null, default, null);
        gesture = new ConstructionGesture();
        if (!gesture.BeginWall(coordinator.Session, queries, start, CreateWallTemplate(), out string error))
        { SetStatus(error); return; }
        gestureAnchor = start;
        twoClickGesture = true;
        dragGesture = false;
        lastGestureVisualState = ConstructionGestureState.Previewing;
        hasLastGestureRenderPoint = false;
        invalidShakeStartedAt = -1f;
        SetStatus("Pared: mueve el ratón y haz clic para confirmar. Escape cancela.");
    }

    private void BeginRoom(Vector2 rawPoint)
    {
        constructionPointerDown=true;constructionPress=Mouse.current!=null?Mouse.current.position.ReadValue():Vector2.zero;
        Vector2 start = ResolvePoint(rawPoint, null, default, null);
        gesture = new ConstructionGesture();
        if (!gesture.BeginRectangle(coordinator.Session, queries, start, CreateWallTemplate(),
            definitions, zoneDefinitionId, minimumRoomSide, out string error))
        { SetStatus(error); return; }
        gestureAnchor = start;
        twoClickGesture = true;
        dragGesture = false;
        lastGestureVisualState = ConstructionGestureState.Previewing;
        hasLastGestureRenderPoint = false;
        invalidShakeStartedAt = -1f;
        SetStatus("Habitación: mueve el ratón y haz clic en la esquina opuesta.");
    }

    private BistroBuilderWallRecord CreateWallTemplate()
    {
        return new BistroBuilderWallRecord
        {
            wallId = BistroBuilderEditId.NewId(), buildPlaneId = "default",
            axisStart = Vector2.zero, axisEnd = Vector2.right,
            baseElevation = 0f, height = wallHeight, thickness = wallThickness,
            wallDefinitionId = "wall.default"
        };
    }
    private void ConfirmTwoClick(Vector2 rawPoint)
    {
        UpdateGesture(rawPoint);
        if (gesture.State != ConstructionGestureState.Ready)
        { SetStatus(TranslateDiagnostic(gesture.Diagnostic)); return; }
        Vector2 confirmedPoint = lastGestureRenderPoint;
        ConstructionGestureKind kind = gesture.Kind;
        WallPose[] feedbackWalls = CopyPreviewWalls();
        bool Apply(IReadOnlyList<BistroBuilderFunctionalZoneRecord> zones, out string error) =>
            ConfirmTwoClickConstruction(confirmedPoint, kind, feedbackWalls, zones, out error);
        if (gesture.TryBuildCommand(Array.Empty<BistroBuilderFunctionalZoneRecord>(), out var trial, out _) &&
            AskRoomPurpose(trial, kind == ConstructionGestureKind.Rectangle ? zoneDefinitionId : null, Apply)) return;
        if (!Apply(null, out string error)) SetStatus(string.IsNullOrWhiteSpace(error) ? "No se pudo confirmar." : error);
    }

    private bool ConfirmTwoClickConstruction(Vector2 confirmedPoint, ConstructionGestureKind kind, WallPose[] feedbackWalls,
        IReadOnlyList<BistroBuilderFunctionalZoneRecord> zones, out string error)
    {
        if (!gesture.Confirm(coordinator.TryExecute, out error, zones)) return false;
        StartPlacementFeedback(kind == ConstructionGestureKind.Wall
            ? PlacementFeedbackKind.Wall : PlacementFeedbackKind.Room, feedbackWalls, ValidColor,
            kind == ConstructionGestureKind.Wall ? 0.20f : 0.28f);
        RefreshAfterDraftMutation(kind == ConstructionGestureKind.Wall ? "Pared creada." : "Habitación creada.");
        PlayConstructionEffect(feedbackWalls);
        if (kind == ConstructionGestureKind.Wall)
        {
            RefreshQueries();
            gesture = new ConstructionGesture();
            if (gesture.BeginWall(coordinator.Session, queries, confirmedPoint, CreateWallTemplate(), out error))
            {
                gestureAnchor = confirmedPoint;
                twoClickGesture = true;
                dragGesture = false;
                lastGestureVisualState = ConstructionGestureState.Previewing;
                hasLastGestureRenderPoint = false;
                invalidShakeStartedAt = -1f;
                SetStatus("Pared creada. Continúa desde el último punto o pulsa Escape.");
                return true;
            }
        }
        ResetGestureState();
        return true;
    }

    private void UpdateGesture(Vector2 rawPoint)
    {
        if (!IsGestureActive()) return;
        if(constructionPointerDown && twoClickGesture && Mouse.current!=null && Mouse.current.leftButton.isPressed &&
            (gesture.Kind==ConstructionGestureKind.Wall || gesture.Kind==ConstructionGestureKind.Rectangle) &&
            (Mouse.current.position.ReadValue()-constructionPress).sqrMagnitude>=64f)
        {dragGesture=true;twoClickGesture=false;}
        BistroBuilderEditId excluded = gesture.Kind == ConstructionGestureKind.MoveWall ? selection.Id : default;
        Vector2? excludedPoint = gesture.Kind == ConstructionGestureKind.MoveJunction ? gestureAnchor : (Vector2?)null;
        Vector2 point = ResolvePoint(rawPoint, gestureAnchor, excluded, excludedPoint);
        if (gesture.Kind == ConstructionGestureKind.Wall)
        {
            point = LockOrthogonal(gestureAnchor, point);
            ShowSnapMarker(point, lastSnapKind);
        }
        gesture.Update(point);
        lastGestureRenderPoint = point;
        hasLastGestureRenderPoint = true;
        if (gesture.State == ConstructionGestureState.Invalid &&
            lastGestureVisualState != ConstructionGestureState.Invalid && gesture.Diagnostic != "NO_CHANGE")
            invalidShakeStartedAt = Time.unscaledTime;
        else if (gesture.State != ConstructionGestureState.Invalid)
            invalidShakeStartedAt = -1f;
        lastGestureVisualState = gesture.State;
        RenderGesture(point);
        if (gesture.State == ConstructionGestureState.Invalid && gesture.Diagnostic != "NO_CHANGE")
            SetStatus(TranslateDiagnostic(gesture.Diagnostic));
    }
    private void BeginSelectionOrDrag(Vector2 point)
    {
        ArchitectureHit hit = queries.Pick(point, selectionRadius, "default");
        if (!hit.IsValid)
        {
            selection.Clear(); RefreshVisuals(); SetStatus("Nada seleccionado."); return;
        }
        selection.Select(queries, hit);
        RefreshVisuals();
        if (hit.Kind != EntityKind.Wall)
        {
            SetStatus(hit.Kind == EntityKind.Room ? "Habitación seleccionada." : "Puerta/ventana seleccionada.");
            return;
        }

        BistroBuilderWallRecord wall = queries.CaptureWall(hit.Id);
        if (wall == null) return;
        bool nearStart = Vector2.Distance(point, wall.axisStart) <= handleRadius;
        bool nearEnd = Vector2.Distance(point, wall.axisEnd) <= handleRadius;
        Vector2? ghostJunction = nearStart ? wall.axisStart : nearEnd ? wall.axisEnd : (Vector2?)null;
        ShowMoveGhost(wall, ghostJunction);
        gesture = new ConstructionGesture();
        string error;
        bool began;
        if (nearStart || nearEnd)
        {
            Vector2 endpoint = ghostJunction.Value;
            began = gesture.BeginJunction(coordinator.Session, queries, endpoint, wall.buildPlaneId, out error);
            gestureAnchor = endpoint;
        }
        else
        {
            began = gesture.BeginMoveWall(coordinator.Session, queries, hit.Id, point, out error);
            gestureAnchor = point;
        }
        if (!began) { SetStatus(error); ResetGestureState(); return; }
        dragGesture = true;
        twoClickGesture = false;
        lastGestureVisualState = ConstructionGestureState.Previewing;
        hasLastGestureRenderPoint = false;
        invalidShakeStartedAt = -1f;
        SetStatus(nearStart || nearEnd ? "Arrastra la esquina/unión." : "Arrastra la pared perpendicularmente.");
    }
    private void FinishDragGesture()
    {
        if (!dragGesture) return;
        if (gesture.State == ConstructionGestureState.Ready)
        {
            WallPose[] feedbackWalls = CopyPreviewWalls();
            var kind = gesture.Kind;
            bool Apply(IReadOnlyList<BistroBuilderFunctionalZoneRecord> zones, out string error)
            {
                if (!gesture.Confirm(coordinator.TryExecute, out error, zones)) return false;
                StartPlacementFeedback(kind == ConstructionGestureKind.Wall ? PlacementFeedbackKind.Wall :
                    kind == ConstructionGestureKind.Rectangle ? PlacementFeedbackKind.Room : PlacementFeedbackKind.Move,
                    feedbackWalls, ValidColor, .18f);
                RefreshAfterDraftMutation(kind == ConstructionGestureKind.Wall ? "Pared creada por arrastre." :
                    kind == ConstructionGestureKind.Rectangle ? "Habitación creada por arrastre." : "Movimiento aplicado al borrador.");
                if (kind == ConstructionGestureKind.Wall || kind == ConstructionGestureKind.Rectangle) PlayConstructionEffect(feedbackWalls);
                ResetGestureState();
                RefreshVisuals();
                return true;
            }
            if ((kind == ConstructionGestureKind.Wall || kind == ConstructionGestureKind.Rectangle) &&
                gesture.TryBuildCommand(Array.Empty<BistroBuilderFunctionalZoneRecord>(), out var trial, out _) &&
                AskRoomPurpose(trial, kind == ConstructionGestureKind.Rectangle ? zoneDefinitionId : null, Apply)) return;
            if (Apply(null, out string error)) return;
            SetStatus(error);
        }
        else if (gesture.State == ConstructionGestureState.Invalid && gesture.Diagnostic != "NO_CHANGE")
            SetStatus(TranslateDiagnostic(gesture.Diagnostic));
        ResetGestureState();
        RefreshVisuals();
    }

    private void PlaceOpening(Vector2 point)
    {
        BistroBuilderOpeningRecord template = CreateOpeningTemplate(mode);
        ArchitectureHit wallHit = queries.PickOpeningHost(
            point,
            selectionRadius * 2f,
            template.width,
            template.bottomElevation,
            template.height,
            "default");
        if (!wallHit.IsValid) { SetStatus("Acerca el cursor a una pared compatible con el hueco."); return; }
        BistroBuilderWallRecord host = queries.CaptureWall(wallHit.Id);
        if (host == null) { SetStatus("La pared seleccionada ya no esta disponible."); return; }
        gesture = new ConstructionGesture();
        if (!gesture.BeginOpening(coordinator.Session, queries, wallHit.Id, template, out string error))
        { SetStatus(error); ResetGestureState(); return; }
        if (!gesture.Update(point) || gesture.State != ConstructionGestureState.Ready)
        { SetStatus(TranslateDiagnostic(gesture.Diagnostic)); ResetGestureState(); return; }
        Vector2 openingCenter = gesture.OpeningCenter;
        Vector2 openingDirection = (host.axisEnd - host.axisStart).normalized;
        Vector2 openingHalf = openingDirection * (template.width * 0.5f);
        bool windowFeedback = mode == BistroBuilderConstructionRuntimeMode.Window;
        if (!gesture.Confirm(coordinator.TryExecute, out error))
        { SetStatus(error); ResetGestureState(); return; }
        StartOpeningFeedback(openingCenter - openingHalf, openingCenter + openingHalf,
            windowFeedback ? SnapColor : SelectionColor);
        RefreshAfterDraftMutation(mode == BistroBuilderConstructionRuntimeMode.Door ? "Puerta colocada." : "Ventana colocada.");
        ResetGestureState();
    }
    private BistroBuilderOpeningRecord CreateOpeningTemplate(BistroBuilderConstructionRuntimeMode openingMode)
    {
        bool window = openingMode == BistroBuilderConstructionRuntimeMode.Window;
        string openingType = window ? "window" : "door";
        string assetId = window ? openingType : doorAssetId;
        Vector3 size = window ? new Vector3(1.2f, 1.2f, .12f) : new Vector3(.9f, 2.1f, .12f);
        var kit = BistroBuilderConstructionAssetKit.Load();
        if (kit != null && kit.TryResolveOpening(openingType, assetId, out _, out var nominalSize))
            size = nominalSize;
        return new BistroBuilderOpeningRecord
        {
            openingId = BistroBuilderEditId.NewId(),
            openingType = openingType,
            fillDefinitionId = assetId,
            width = size.x,
            bottomElevation = window ? 1f : 0f,
            height = size.y,
            flipped = false
        };
    }

    private void UpdateHover(Vector2 point)
    {
        IsPreviewBlocked = false;
        HasHoverTarget = false;
        if (mode == BistroBuilderConstructionRuntimeMode.Select) { RenderSelectionHover(point); return; }
        if (mode == BistroBuilderConstructionRuntimeMode.WallModule) { RenderModule(point); return; }
        if (mode == BistroBuilderConstructionRuntimeMode.Door || mode == BistroBuilderConstructionRuntimeMode.Window)
        {
            RenderOpeningHover(point); return;
        }
        HideSnapMarker();
    }

    private void RenderOpeningHover(Vector2 point)
    {
        BistroBuilderOpeningRecord template = CreateOpeningTemplate(mode);
        ArchitectureHit wallHit = queries.PickOpeningHost(
            point,
            selectionRadius * 2f,
            template.width,
            template.bottomElevation,
            template.height,
            "default");
        IsPreviewBlocked = !wallHit.IsValid;
        var target = wallHit.IsValid ? wallHit : queries.PickWall(point, selectionRadius * 2f);
        var host = target.IsValid ? queries.Wall(target.Id) : null;
        Vector2 center = target.IsValid ? target.Position : point;
        const string blockedMessage = "Acerca el cursor a una pared compatible con el hueco.";

        if (universalPreviewService != null)
        {
            universalPreviewSegments.Clear();
            Vector3 marker = host != null
                ? AddOpeningOutline(host, template, center)
                : new Vector3(center.x, 0.075f, center.y);
            if (host == null)
            {
                var radius = Vector2.one * 0.13f;
                AddUniversalRectangle(center - radius, center + radius, universalPreviewSegments, marker.y);
            }

            universalPreviewService.PublishConstruction(
                BistroBuilderPreviewDomain.Opening,
                wallHit.IsValid ? BistroBuilderPreviewValidity.Valid : BistroBuilderPreviewValidity.Invalid,
                wallHit.IsValid ? BistroBuilderPreviewPhase.Snapped : BistroBuilderPreviewPhase.Previewing,
                universalPreviewSegments,
                null,
                null,
                wallHit.IsValid,
                marker,
                wallHit.IsValid ? string.Empty : blockedMessage);

            HideUnusedPreviewLines(0);
        }
        else if (host != null)
        {
            Vector2 half = (host.axisEnd - host.axisStart).normalized * (template.width * 0.5f);
            EnsurePreviewLineCount(1);
            SetLine(previewLines[0], center - half, center + half, wallHit.IsValid ? ValidColor : InvalidColor, 0.075f);
            HideUnusedPreviewLines(1);
            if (wallHit.IsValid) ShowSnapMarker(center, SnapKind.Wall);
            else HideSnapMarker();
        }
        else
        {
            ClearPreviewLines();
            HideSnapMarker();
        }
    }

    private Vector3 AddOpeningOutline(BistroBuilderWallRecord host, BistroBuilderOpeningRecord opening, Vector2 center)
    {
        Vector2 direction = (host.axisEnd - host.axisStart).normalized;
        Vector2 face = new Vector2(-direction.y, direction.x);
        Vector3 eye = interactionCamera.transform.position;
        if (Vector2.Dot(face, new Vector2(eye.x, eye.z) - center) < 0f) face = -face;
        center += face * (host.thickness * 0.5f + 0.025f);
        Vector2 half = direction * (opening.width * 0.5f);
        Vector2 left = center - half, right = center + half;
        float bottom = host.baseElevation + opening.bottomElevation + 0.035f;
        float top = host.baseElevation + opening.bottomElevation + opening.height;
        AddUniversalSegment(left, right, universalPreviewSegments, bottom);
        AddUniversalSegment(left, right, universalPreviewSegments, top);
        universalPreviewSegments.Add(new Vector3(left.x, bottom, left.y));
        universalPreviewSegments.Add(new Vector3(left.x, top, left.y));
        universalPreviewSegments.Add(new Vector3(right.x, bottom, right.y));
        universalPreviewSegments.Add(new Vector3(right.x, top, right.y));
        return new Vector3(center.x, bottom, center.y);
    }

    private Vector2 ResolvePoint(Vector2 raw, Vector2? anchor, BistroBuilderEditId excludedWall, Vector2? excludedPoint)
    {
        bool alt = AltPressed();
        bool oldGrid = snapSettings.GridEnabled;
        bool oldAxis = snapSettings.AxisEnabled;
        if (alt) { snapSettings.GridEnabled = false; snapSettings.AxisEnabled = false; }
        bool building = mode == BistroBuilderConstructionRuntimeMode.Wall || mode == BistroBuilderConstructionRuntimeMode.Room;
        SnapResult result = snapService.Resolve(queries, raw, snapSettings, anchor, "default", excludedWall, excludedPoint,
            building ? coordinator.Session.PremisesBoundaryWalls : null, mode == BistroBuilderConstructionRuntimeMode.Wall);
        snapSettings.GridEnabled = oldGrid;
        snapSettings.AxisEnabled = oldAxis;
        lastSnapKind = result.Kind;
        Vector2 point = result.IsSnapped ? result.Point : raw;
        ShowSnapMarker(point, result.Kind);
        return point;
    }

    private static Vector2 LockOrthogonal(Vector2 anchor, Vector2 point)
    {
        Vector2 delta = point - anchor;
        return Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
            ? new Vector2(point.x, anchor.y) : new Vector2(anchor.x, point.y);
    }
    private void RenderGesture(Vector2 currentPoint)
    {
        IsPreviewBlocked = gesture.State != ConstructionGestureState.Ready;
        Color color = gesture.State == ConstructionGestureState.Ready ? ValidColor : InvalidColor;
        Vector2 shake = CurrentInvalidShakeOffset();
        var visibleWalls = gesture.PreviewVisibleWalls;
        int count = visibleWalls.Count;
        bool hasConstructionEffect = RenderConstructionEffect();

        if (universalPreviewService != null)
        {
            universalPreviewSegments.Clear();
            universalPreviewVolumes.Clear();

            if (count > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector2 start = visibleWalls[i].Start + shake;
                    Vector2 end = visibleWalls[i].End + shake;

                    AddUniversalSegment(
                        start,
                        end,
                        universalPreviewSegments,
                        0.065f);

                    if (!hasConstructionEffect)
                        AddUniversalWallVolume(start, end, universalPreviewVolumes);
                }
            }
            else if (gesture.Kind == ConstructionGestureKind.Wall)
            {
                Vector2 start = gestureAnchor + shake;
                Vector2 end = currentPoint + shake;

                AddUniversalSegment(
                    start,
                    end,
                    universalPreviewSegments,
                    0.065f);

                AddUniversalWallVolume(
                    start,
                    end,
                    universalPreviewVolumes);
            }
            else if (gesture.Kind == ConstructionGestureKind.Rectangle)
            {
                Vector2 a = gestureAnchor + shake;
                Vector2 b = currentPoint + shake;

                AddUniversalRectangle(
                    a,
                    b,
                    universalPreviewSegments,
                    0.065f);

                AddUniversalRectangleVolumes(
                    a,
                    b,
                    universalPreviewVolumes);
            }

            BistroBuilderPreviewDomain domain =
                gesture.Kind == ConstructionGestureKind.Rectangle
                    ? BistroBuilderPreviewDomain.Room
                    : BistroBuilderPreviewDomain.Wall;

            BistroBuilderPreviewValidity validity =
                gesture.State == ConstructionGestureState.Ready
                    ? BistroBuilderPreviewValidity.Valid
                    : BistroBuilderPreviewValidity.Invalid;

            bool hasUniversalSnap =
                observedSnapKind != SnapKind.None;

            BistroBuilderPreviewPhase phase =
                gesture.State == ConstructionGestureState.Ready
                    ? (hasUniversalSnap
                        ? BistroBuilderPreviewPhase.Snapped
                        : BistroBuilderPreviewPhase.Ready)
                    : BistroBuilderPreviewPhase.Previewing;

            universalPreviewService.PublishConstruction(
                domain,
                validity,
                phase,
                universalPreviewSegments,
                universalGhostSegments,
                universalPreviewVolumes,
                hasUniversalSnap,
                new Vector3(
                    observedSnapPoint.x,
                    0.07f,
                    observedSnapPoint.y),
                status);

            HideUnusedPreviewLines(0);
            return;
        }

        if (hasConstructionEffect)
        {
            HideUnusedPreviewLines(0);
            return;
        }
        if (count > 0)
        {
            EnsurePreviewLineCount(count);
            for (int i = 0; i < count; i++)
                SetLine(previewLines[i], visibleWalls[i].Start + shake, visibleWalls[i].End + shake, color, 0.055f);
            HideUnusedPreviewLines(count);
            return;
        }
        if (gesture.Kind == ConstructionGestureKind.Wall)
        {
            EnsurePreviewLineCount(1);
            SetLine(previewLines[0], gestureAnchor + shake, currentPoint + shake, InvalidColor, 0.055f);
            HideUnusedPreviewLines(1);
        }
        else if (gesture.Kind == ConstructionGestureKind.Rectangle)
            RenderRectangleFallback(gestureAnchor + shake, currentPoint + shake, color);
        else
            ClearPreviewLines();
    }

    private static void AddUniversalSegment(
        Vector2 a,
        Vector2 b,
        List<Vector3> destination,
        float y)
    {
        destination.Add(new Vector3(a.x, y, a.y));
        destination.Add(new Vector3(b.x, y, b.y));
    }

    private static void AddUniversalRectangle(
        Vector2 a,
        Vector2 b,
        List<Vector3> destination,
        float y)
    {
        Vector2 min = Vector2.Min(a, b);
        Vector2 max = Vector2.Max(a, b);
        Vector2 p0 = min;
        Vector2 p1 = new Vector2(max.x, min.y);
        Vector2 p2 = max;
        Vector2 p3 = new Vector2(min.x, max.y);
        AddUniversalSegment(p0, p1, destination, y);
        AddUniversalSegment(p1, p2, destination, y);
        AddUniversalSegment(p2, p3, destination, y);
        AddUniversalSegment(p3, p0, destination, y);
    }

    private void AddUniversalWallVolume(
        Vector2 a,
        Vector2 b,
        List<BistroBuilderPreviewBox> destination)
    {
        Vector2 delta = b - a;
        float length = delta.magnitude;

        if (length <= 0.001f)
        {
            return;
        }

        Vector2 midpoint = (a + b) * 0.5f;
        Vector3 direction = new Vector3(delta.x, 0f, delta.y).normalized;
        Quaternion rotation = Quaternion.FromToRotation(Vector3.right, direction);

        destination.Add(
            new BistroBuilderPreviewBox(
                new Vector3(midpoint.x, wallHeight * 0.5f, midpoint.y),
                rotation,
                new Vector3(length, wallHeight, wallThickness)));
    }

    private void AddUniversalRectangleVolumes(
        Vector2 a,
        Vector2 b,
        List<BistroBuilderPreviewBox> destination)
    {
        Vector2 min = Vector2.Min(a, b);
        Vector2 max = Vector2.Max(a, b);
        Vector2 p0 = min;
        Vector2 p1 = new Vector2(max.x, min.y);
        Vector2 p2 = max;
        Vector2 p3 = new Vector2(min.x, max.y);

        AddUniversalWallVolume(p0, p1, destination);
        AddUniversalWallVolume(p1, p2, destination);
        AddUniversalWallVolume(p2, p3, destination);
        AddUniversalWallVolume(p3, p0, destination);
    }

    private void RenderRectangleFallback(Vector2 a, Vector2 b, Color color)
    {
        Vector2 min = Vector2.Min(a, b), max = Vector2.Max(a, b);
        Vector2 p0 = min, p1 = new Vector2(max.x, min.y), p2 = max, p3 = new Vector2(min.x, max.y);
        EnsurePreviewLineCount(4);
        SetLine(previewLines[0], p0, p1, color, 0.055f);
        SetLine(previewLines[1], p1, p2, color, 0.055f);
        SetLine(previewLines[2], p2, p3, color, 0.055f);
        SetLine(previewLines[3], p3, p0, color, 0.055f);
        HideUnusedPreviewLines(4);
    }
    private void RefreshVisuals()
    {
        EnsureVisuals();
        if (selection.Kind == EntityKind.None)
        { selectionLine.enabled = false; return; }

        if (selection.Kind == EntityKind.Wall)
        {
            BistroBuilderWallRecord wall = queries.CaptureWall(selection.Id);
            if (wall == null) { selectionLine.enabled = false; return; }
            SetLine(selectionLine, wall.axisStart, wall.axisEnd, SelectionColor, 0.075f);
            return;
        }
        if (selection.Kind == EntityKind.Opening)
        {
            BistroBuilderOpeningRecord opening = FindOpening(selection.Id);
            BistroBuilderWallRecord host = opening != null ? queries.CaptureWall(opening.hostWallId) : null;
            if (opening == null || host == null) { selectionLine.enabled = false; return; }
            Vector2 center = Vector2.Lerp(host.axisStart, host.axisEnd, opening.axisPosition01);
            Vector2 half = (host.axisEnd - host.axisStart).normalized * (opening.width * 0.5f);
            SetLine(selectionLine, center - half, center + half, SelectionColor, 0.09f);
            return;
        }
        foreach (BistroBuilderRoomProjection room in queries.Rooms)
        {
            if (room.room.roomId != selection.Id || room.boundary.Count < 3) continue;
            Vector2[] points = new Vector2[room.boundary.Count];
            room.boundary.CopyTo(points, 0);
            SetPolyline(selectionLine, points, SelectionColor, 0.055f, true);
            return;
        }
        selectionLine.enabled = false;
    }
    private BistroBuilderOpeningRecord FindOpening(BistroBuilderEditId id)
    {
        foreach (BistroBuilderOpeningRecord opening in queries.Openings)
            if (opening != null && opening.openingId == id) return opening.DeepClone();
        return null;
    }

    private void EnsureVisuals()
    {
        if (visualRoot != null) return;
        visualRoot = new GameObject("BB18N_ConstructionAuthoringVisuals");
        visualRoot.transform.SetParent(transform, false);
        var draft3d = new GameObject("DraftWallModules3D");
        draft3d.transform.SetParent(visualRoot.transform, false);
        draftWallVisualRoot = draft3d.transform;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader != null)
            lineMaterial = new Material(shader)
            { name = "BB18N_RuntimeLineMaterial", hideFlags = HideFlags.HideAndDontSave };
        selectionLine = CreateLine("Selection");
        if (universalPreviewService == null)
        {
            snapMarker = CreateLine("Snap");
            snapPulseLine = CreateLine("SnapPulse");
        }
        previewLines = Array.Empty<LineRenderer>();
    }

    private LineRenderer CreateLine(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(visualRoot.transform, false);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.material = lineMaterial;
        line.numCapVertices = 2;
        line.enabled = false;
        return line;
    }

    private void EnsureDraftLineCount(int count)
    {
        if (draftLines.Length >= count) return;
        int old = draftLines.Length;
        Array.Resize(ref draftLines, count);
        for (int i=old;i<count;i++) draftLines[i]=CreateLine("Draft_"+i.ToString("D2"));
    }

    private void ClearDraftOverlay()
    {
        for (int i=0;i<draftLines.Length;i++)
            if (draftLines[i] != null) draftLines[i].enabled=false;
        ClearDraftWallVisuals();
        RestoreCommittedWallVisuals();
    }

    private void EnsurePreviewLineCount(int count)
    {
        if (previewLines.Length >= count) return;
        int old = previewLines.Length;
        Array.Resize(ref previewLines, count);
        for (int i = old; i < count; i++)
            previewLines[i] = CreateLine("Preview_" + i.ToString("D2"));
    }

    private void SetLine(LineRenderer line, Vector2 a, Vector2 b, Color color, float width)
    {
        if (line == null) return;
        line.enabled = true;
        line.loop = false;
        line.positionCount = 2;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
        line.SetPosition(0, new Vector3(a.x, 0.06f, a.y));
        line.SetPosition(1, new Vector3(b.x, 0.06f, b.y));
    }

    private void SetPolyline(LineRenderer line, Vector2[] points, Color color, float width, bool loop)
    {
        if (line == null || points == null || points.Length < 2) return;
        line.enabled = true;
        line.loop = loop;
        line.positionCount = points.Length;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
        for (int i = 0; i < points.Length; i++)
            line.SetPosition(i, new Vector3(points[i].x, 0.06f, points[i].y));
    }
    private void HideUnusedPreviewLines(int used)
    {
        for (int i = used; i < previewLines.Length; i++) previewLines[i].enabled = false;
    }

    private void ClearPreviewLines()
    {
        ConstructionEffects?.ClearGhost();
        universalPreviewService?.ClearOwner(
            BistroBuilderUniversalPreviewService.ConstructionOwner);
        for (int i = 0; i < previewLines.Length; i++) previewLines[i].enabled = false;
    }

    private void ShowSnapMarker(Vector2 point, SnapKind kind)
    {
        if (universalPreviewService != null)
        {
            observedSnapKind = kind;
            observedSnapPoint = point;
            return;
        }

        EnsureVisuals();
        float r = 0.11f;
        snapMarker.enabled = true;
        snapMarker.loop = false;
        snapMarker.positionCount = 4;
        snapMarker.startWidth = snapMarker.endWidth = 0.035f;
        snapMarker.startColor = snapMarker.endColor = kind == SnapKind.None
            ? new Color(0.7f, 0.7f, 0.7f, 0.8f) : SnapColor;
        snapMarker.SetPosition(0, new Vector3(point.x-r, 0.07f, point.y-r));
        snapMarker.SetPosition(1, new Vector3(point.x+r, 0.07f, point.y+r));
        snapMarker.SetPosition(2, new Vector3(point.x-r, 0.07f, point.y+r));
        snapMarker.SetPosition(3, new Vector3(point.x+r, 0.07f, point.y-r));
        if (kind != SnapKind.None &&
            (observedSnapKind == SnapKind.None || observedSnapKind != kind ||
             ((kind == SnapKind.Endpoint || kind == SnapKind.Intersection) &&
              Vector2.Distance(observedSnapPoint, point) > 0.02f)))
        {
            snapPulsePoint = point;
            snapPulseStartedAt = Time.unscaledTime;
        }
        observedSnapKind = kind;
        observedSnapPoint = point;
    }

    private void HideSnapMarker()
    {
        if (snapMarker != null) snapMarker.enabled = false;
        observedSnapKind = SnapKind.None;
        observedSnapPoint = default;
    }
    private void TickMicroFeedback()
    {
        TickSnapPulse();
        TickPlacementFeedback();
        if (invalidShakeStartedAt >= 0f && hasLastGestureRenderPoint && IsGestureActive())
        {
            float elapsed = Time.unscaledTime - invalidShakeStartedAt;
            RenderGesture(lastGestureRenderPoint);
            if (elapsed >= InvalidShakeDuration)
            {
                invalidShakeStartedAt = -1f;
                RenderGesture(lastGestureRenderPoint);
            }
        }
    }

    private void TickSnapPulse()
    {
        if (snapPulseLine == null || snapPulseStartedAt < 0f) return;
        float t = Mathf.Clamp01((Time.unscaledTime - snapPulseStartedAt) / SnapPulseDuration);
        if (t >= 1f)
        {
            snapPulseLine.enabled = false;
            snapPulseStartedAt = -1f;
            return;
        }
        float eased = 1f - Mathf.Pow(1f - t, 3f);
        float r = Mathf.Lerp(0.08f, 0.24f, eased);
        Color color = SnapColor;
        color.a = (1f - t) * 0.78f;
        snapPulseLine.enabled = true;
        snapPulseLine.loop = true;
        snapPulseLine.positionCount = 4;
        snapPulseLine.startWidth = snapPulseLine.endWidth = Mathf.Lerp(0.045f, 0.015f, t);
        snapPulseLine.startColor = snapPulseLine.endColor = color;
        snapPulseLine.SetPosition(0, new Vector3(snapPulsePoint.x-r, 0.075f, snapPulsePoint.y));
        snapPulseLine.SetPosition(1, new Vector3(snapPulsePoint.x, 0.075f, snapPulsePoint.y+r));
        snapPulseLine.SetPosition(2, new Vector3(snapPulsePoint.x+r, 0.075f, snapPulsePoint.y));
        snapPulseLine.SetPosition(3, new Vector3(snapPulsePoint.x, 0.075f, snapPulsePoint.y-r));
    }

    private WallPose[] CopyPreviewWalls()
    {
        var poses = gesture.PreviewVisibleWalls;
        var copy = new WallPose[poses.Count];
        for (int i = 0; i < poses.Count; i++) copy[i] = poses[i];
        return copy;
    }

    private void StartPlacementFeedback(PlacementFeedbackKind kind, WallPose[] walls, Color color, float duration)
    {
        placementFeedbackKind = kind;
        placementFeedbackWalls = walls ?? Array.Empty<WallPose>();
        placementFeedbackColor = color;
        placementFeedbackDuration = Mathf.Max(0.08f, duration);
        placementFeedbackStartedAt = Time.unscaledTime;
        if (kind == PlacementFeedbackKind.Room && placementFeedbackWalls.Length > 0)
        {
            Vector2 min = placementFeedbackWalls[0].Start;
            Vector2 max = min;
            for (int i = 0; i < placementFeedbackWalls.Length; i++)
            {
                min = Vector2.Min(min, Vector2.Min(placementFeedbackWalls[i].Start, placementFeedbackWalls[i].End));
                max = Vector2.Max(max, Vector2.Max(placementFeedbackWalls[i].Start, placementFeedbackWalls[i].End));
            }
            placementFeedbackCenter = (min + max) * 0.5f;
        }
        EnsurePlacementFeedbackLineCount(Mathf.Max(1, placementFeedbackWalls.Length));
    }

    private void StartOpeningFeedback(Vector2 a, Vector2 b, Color color)
    {
        placementOpeningA = a;
        placementOpeningB = b;
        placementFeedbackColor = color;
        placementFeedbackKind = PlacementFeedbackKind.Opening;
        placementFeedbackDuration = 0.22f;
        placementFeedbackStartedAt = Time.unscaledTime;
        EnsurePlacementFeedbackLineCount(1);
    }

    private void TickPlacementFeedback()
    {
        if (placementFeedbackKind == PlacementFeedbackKind.None || placementFeedbackStartedAt < 0f) return;
        float t = Mathf.Clamp01((Time.unscaledTime - placementFeedbackStartedAt) / placementFeedbackDuration);
        if (t >= 1f)
        {
            StopPlacementFeedback();
            return;
        }
        float eased = 1f - Mathf.Pow(1f - t, 3f);
        Color color = placementFeedbackColor;
        color.a *= 1f - t;
        if (placementFeedbackKind == PlacementFeedbackKind.Opening)
        {
            Vector2 center = (placementOpeningA + placementOpeningB) * 0.5f;
            float scale = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.62f));
            Vector2 a = Vector2.Lerp(center, placementOpeningA, scale);
            Vector2 b = Vector2.Lerp(center, placementOpeningB, scale);
            color.a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((t - 0.45f) / 0.55f));
            SetLineAtY(placementFeedbackLines[0], a, b, color,
                Mathf.Lerp(0.12f, 0.045f, eased), Mathf.Lerp(0.13f, 0.065f, eased));
            HideUnusedPlacementFeedbackLines(1);
            return;
        }

        int count = placementFeedbackWalls.Length;
        EnsurePlacementFeedbackLineCount(count);
        for (int i = 0; i < count; i++)
        {
            Vector2 a = placementFeedbackWalls[i].Start;
            Vector2 b = placementFeedbackWalls[i].End;
            if (placementFeedbackKind == PlacementFeedbackKind.Room)
            {
                float scale = Mathf.Lerp(0.72f, 1f, eased);
                a = placementFeedbackCenter + (a - placementFeedbackCenter) * scale;
                b = placementFeedbackCenter + (b - placementFeedbackCenter) * scale;
            }
            float y = placementFeedbackKind == PlacementFeedbackKind.Room
                ? Mathf.Lerp(0.12f, 0.066f, eased)
                : Mathf.Lerp(0.17f, 0.066f, eased);
            float width = placementFeedbackKind == PlacementFeedbackKind.Room
                ? Mathf.Lerp(0.08f, 0.028f, eased)
                : Mathf.Lerp(0.10f, 0.035f, eased);
            SetLineAtY(placementFeedbackLines[i], a, b, color, width, y);
        }
        HideUnusedPlacementFeedbackLines(count);
    }

    private void StopPlacementFeedback()
    {
        placementFeedbackKind = PlacementFeedbackKind.None;
        placementFeedbackStartedAt = -1f;
        for (int i = 0; i < placementFeedbackLines.Length; i++)
            if (placementFeedbackLines[i] != null) placementFeedbackLines[i].enabled = false;
    }

    private void EnsurePlacementFeedbackLineCount(int count)
    {
        if (placementFeedbackLines.Length >= count) return;
        int old = placementFeedbackLines.Length;
        Array.Resize(ref placementFeedbackLines, count);
        for (int i = old; i < count; i++)
            placementFeedbackLines[i] = CreateLine("Feedback_" + i.ToString("D2"));
    }

    private void HideUnusedPlacementFeedbackLines(int used)
    {
        for (int i = used; i < placementFeedbackLines.Length; i++)
            if (placementFeedbackLines[i] != null) placementFeedbackLines[i].enabled = false;
    }

    private void EnsureMoveGhostLineCount(int count)
    {
        if (moveGhostLines.Length >= count) return;
        int old = moveGhostLines.Length;
        Array.Resize(ref moveGhostLines, count);
        for (int i = old; i < count; i++)
            moveGhostLines[i] = CreateLine("MoveGhost_" + i.ToString("D2"));
    }

    private void ShowMoveGhost(BistroBuilderWallRecord selectedWall, Vector2? junction)
    {
        EnsureVisuals();
        Color ghost = new Color(0.72f, 0.82f, 0.92f, 0.32f);
        int count = 0;
        universalGhostSegments.Clear();
        if (junction.HasValue)
        {
            for (int i = 0; i < queries.Walls.Count; i++)
            {
                BistroBuilderWallRecord wall = queries.Walls[i];
                if (wall == null) continue;
                bool incident = Vector2.Distance(wall.axisStart, junction.Value) <= 0.015f ||
                                Vector2.Distance(wall.axisEnd, junction.Value) <= 0.015f;
                if (!incident) continue;
                if (universalPreviewService != null)
                {
                    AddUniversalSegment(
                        wall.axisStart,
                        wall.axisEnd,
                        universalGhostSegments,
                        0.045f);
                    count++;
                }
                else
                {
                    EnsureMoveGhostLineCount(count + 1);
                    SetLine(moveGhostLines[count++], wall.axisStart, wall.axisEnd, ghost, 0.035f);
                }
            }
        }
        else if (selectedWall != null)
        {
            if (universalPreviewService != null)
            {
                AddUniversalSegment(
                    selectedWall.axisStart,
                    selectedWall.axisEnd,
                    universalGhostSegments,
                    0.045f);
                count++;
            }
            else
            {
                EnsureMoveGhostLineCount(1);
                SetLine(moveGhostLines[count++], selectedWall.axisStart, selectedWall.axisEnd, ghost, 0.035f);
            }
        }

        if (universalPreviewService != null)
        {
            for (int i = 0; i < moveGhostLines.Length; i++)
                if (moveGhostLines[i] != null) moveGhostLines[i].enabled = false;
            return;
        }

        for (int i = count; i < moveGhostLines.Length; i++)
            if (moveGhostLines[i] != null) moveGhostLines[i].enabled = false;
    }

    private void ClearMoveGhost()
    {
        universalGhostSegments.Clear();

        for (int i = 0; i < moveGhostLines.Length; i++)
            if (moveGhostLines[i] != null) moveGhostLines[i].enabled = false;
    }

    private void SetLineAtY(LineRenderer line, Vector2 a, Vector2 b, Color color, float width, float y)
    {
        if (line == null) return;
        line.enabled = true;
        line.loop = false;
        line.positionCount = 2;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
        line.SetPosition(0, new Vector3(a.x, y, a.y));
        line.SetPosition(1, new Vector3(b.x, y, b.y));
    }

    private Vector2 CurrentInvalidShakeOffset()
    {
        if (invalidShakeStartedAt < 0f || gesture == null ||
            gesture.State != ConstructionGestureState.Invalid) return Vector2.zero;
        float t = Mathf.Clamp01((Time.unscaledTime - invalidShakeStartedAt) / InvalidShakeDuration);
        if (t >= 1f) return Vector2.zero;
        Vector2 axis = lastGestureRenderPoint - gestureAnchor;
        Vector2 perpendicular = axis.sqrMagnitude > 0.0001f
            ? new Vector2(-axis.y, axis.x).normalized
            : Vector2.right;
        float amplitude = 0.045f * (1f - t);
        return perpendicular * (Mathf.Sin(t * Mathf.PI * 8f) * amplitude);
    }

    private bool TryGetPlanPoint(Vector2 pointer, out Vector2 point)
    {
        point = default;
        if (interactionCamera == null) return false;
        Ray ray = interactionCamera.ScreenPointToRay(pointer);
        bool wallFace=mode==BistroBuilderConstructionRuntimeMode.Door || mode==BistroBuilderConstructionRuntimeMode.Window ||
            mode==BistroBuilderConstructionRuntimeMode.Select && catalogPanel!=null && catalogPanel.CurrentSection==RestaurantEditCatalogSection.Walls;
        if(wallFace && TryPickWallSurface(ray,out point,out _))return ConstructionGeometry.Finite(point);
        var plane = new Plane(Vector3.up, Vector3.zero);
        if (!plane.Raycast(ray, out float distance)) return false;
        Vector3 world = ray.GetPoint(distance);
        point = new Vector2(world.x, world.z);
        if ((mode == BistroBuilderConstructionRuntimeMode.Wall || mode == BistroBuilderConstructionRuntimeMode.Room) &&
            TryPickWallSurface(ray, out Vector2 facadePoint, out _, out _, out var facade, true, premisesOnly: true))
        {
            Vector2 tangent = facade.axisEnd - facade.axisStart;
            // A facade face projects onto the exterior ground in the plan ray.
            // Keep the ground target when the pointer is over the actual interior.
            if (Vector2.Dot(point - facade.axisStart, new Vector2(-tangent.y, tangent.x)) < 0f)
                point = facadePoint;
        }
        return ConstructionGeometry.Finite(point);
    }

    private bool PointerHitsUi(Vector2 pointer)
    {
        Vector2 guiPoint = new Vector2(pointer.x, Screen.height - pointer.y);
        if (showPlaytestPanel && panelRect.Contains(guiPoint)) return true;
        if (BistroBuilderRuntimePointerUiGuard.IsPointerBlocked(pointer)) return true;
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private static bool ShiftPressed()
    {
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
    }

    private static bool AltPressed()
    {
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.leftAltKey.isPressed || kb.rightAltKey.isPressed);
    }
    private bool IsGestureActive()
    {
        return gesture != null &&
            (gesture.State == ConstructionGestureState.Previewing ||
             gesture.State == ConstructionGestureState.Ready ||
             gesture.State == ConstructionGestureState.Invalid);
    }

    private void CancelGesture(string message)
    {
        enclosure = null;
        if (gesture != null && IsGestureActive()) gesture.Cancel();
        ResetGestureState();
        if (!string.IsNullOrWhiteSpace(message)) SetStatus(message);
        RefreshVisuals();
    }

    private void ResetGestureState()
    {
        IsPreviewBlocked = false;
        constructionPointerDown = false;
        gesture = new ConstructionGesture();
        twoClickGesture = false;
        dragGesture = false;
        snapService.Reset();
        ClearPreviewLines();
        HideSnapMarker();
        ClearMoveGhost();
        invalidShakeStartedAt = -1f;
        hasLastGestureRenderPoint = false;
        lastGestureVisualState = ConstructionGestureState.Idle;
    }

    private void RefreshAfterDraftMutation(string message)
    {
        RefreshQueries();
        RefreshDraftOverlay();
        RefreshWorkshopDraftSurfaces();
        if (!string.IsNullOrWhiteSpace(message)) SetStatus(message);
        RefreshVisuals();
    }
    private void RefreshDraftOverlay()
    {
        EnsureVisuals();
        if (coordinator == null || coordinator.Session == null)
        {
            ClearDraftOverlay();
            return;
        }
        int count = queries.Walls.Count + queries.Openings.Count;
        EnsureDraftLineCount(count);
        int index = 0;
        Color wallColor = new Color(0.2f, 0.82f, 0.95f, 0.65f);
        foreach (BistroBuilderWallRecord wall in queries.Walls)
            SetLine(draftLines[index++], wall.axisStart, wall.axisEnd, wallColor, 0.035f);
        foreach (BistroBuilderOpeningRecord opening in queries.Openings)
        {
            BistroBuilderWallRecord host = queries.CaptureWall(opening.hostWallId);
            if (host == null) continue;
            Vector2 center = Vector2.Lerp(host.axisStart, host.axisEnd, opening.axisPosition01);
            Vector2 half = (host.axisEnd-host.axisStart).normalized * (opening.width*0.5f);
            SetLine(draftLines[index++], center-half, center+half, SelectionColor, 0.065f);
        }
        for (int i=index;i<draftLines.Length;i++) draftLines[i].enabled=false;
        RefreshDraftWallVisuals();
    }

    private void RefreshDraftWallVisuals()
    {
        ConstructionEffects?.EndConfirmation();
        CacheDependencies();
        RestoreCommittedWallVisuals();
        ClearDraftWallVisuals();
        if (draftWallVisualRoot == null || architectureMaterializer == null || coordinator == null || coordinator.Session == null) return;
        BistroBuilderEditDocument baseline = coordinator.Session.Baseline;
        BistroBuilderEditDocument draft = coordinator.Session.Draft;
        if (baseline == null || draft == null) return;
        for (int i = 0; i < baseline.walls.Count; i++)
        {
            BistroBuilderWallRecord oldWall = baseline.walls[i];
            if (oldWall == null || FindWall(draft, oldWall.wallId) != null) continue;
            if (architectureMaterializer.SetWallVisualVisibility(oldWall.wallId, false)) hiddenCommittedWallIds.Add(oldWall.wallId);
        }
        for (int i = 0; i < draft.walls.Count; i++)
        {
            BistroBuilderWallRecord wall = draft.walls[i];
            if (wall == null || !wall.wallId.IsValid || wall.Length <= 0.0001f) continue;
            BistroBuilderWallRecord oldWall = FindWall(baseline, wall.wallId);
            // Rebuild neighbouring end cuts too: a new junction changes unchanged wall geometry.
            if (oldWall != null && architectureMaterializer.SetWallVisualVisibility(wall.wallId, false)) hiddenCommittedWallIds.Add(wall.wallId);
            CreateDraftWallVisual(wall, draft);
        }
    }

    private void CreateDraftWallVisual(BistroBuilderWallRecord wall, BistroBuilderEditDocument draft)
    {
        var host = new GameObject("DraftWall3D_" + wall.wallId.Value);
        host.transform.SetParent(draftWallVisualRoot, false);
        Vector2 axis = wall.axisEnd - wall.axisStart;
        Vector3 direction = new Vector3(axis.x, 0f, axis.y).normalized;
        host.transform.position = new Vector3(wall.axisStart.x, wall.baseElevation, wall.axisStart.y);
        host.transform.rotation = Quaternion.FromToRotation(Vector3.right, direction);
        draftHostedOpenings.Clear();
        for (int i = 0; i < draft.openings.Count; i++)
        {
            BistroBuilderOpeningRecord opening = draft.openings[i];
            if (opening != null && opening.hostWallId == wall.wallId) draftHostedOpenings.Add(opening);
        }
        if (!architectureMaterializer.TryCreateWallVisualPreview(host.transform, wall, draftHostedOpenings, draft.walls))
        {
            host.SetActive(false);
            Destroy(host);
        }
    }

    private void ClearDraftWallVisuals()
    {
        ConstructionEffects?.EndConfirmation();
        if (draftWallVisualRoot == null) return;
        for (int i = draftWallVisualRoot.childCount - 1; i >= 0; i--)
        {
            GameObject go = draftWallVisualRoot.GetChild(i).gameObject;
            foreach(var filter in go.GetComponentsInChildren<MeshFilter>())
                if(filter.sharedMesh != null && filter.sharedMesh.name.StartsWith("BB_WallMesh_"))
                { if(Application.isPlaying) Destroy(filter.sharedMesh); else DestroyImmediate(filter.sharedMesh); }
            go.SetActive(false);
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }
    }

    private void RestoreCommittedWallVisuals()
    {
        if (architectureMaterializer == null) { hiddenCommittedWallIds.Clear(); return; }
        for (int i = 0; i < hiddenCommittedWallIds.Count; i++)
            architectureMaterializer.SetWallVisualVisibility(hiddenCommittedWallIds[i], true);
        hiddenCommittedWallIds.Clear();
    }

    private static BistroBuilderWallRecord FindWall(BistroBuilderEditDocument document, BistroBuilderEditId id)
    {
        if (document == null) return null;
        for (int i = 0; i < document.walls.Count; i++)
            if (document.walls[i] != null && document.walls[i].wallId == id) return document.walls[i];
        return null;
    }

    private static bool WallRequiresDraftVisual(
        BistroBuilderWallRecord draftWall, BistroBuilderWallRecord baselineWall,
        BistroBuilderEditDocument baseline, BistroBuilderEditDocument draft)
    {
        if (baselineWall == null) return true;
        if (!WallEquivalent(draftWall, baselineWall)) return true;
        return !HostedOpeningsEqual(draftWall.wallId, baseline, draft);
    }

    private static bool WallEquivalent(BistroBuilderWallRecord a, BistroBuilderWallRecord b)
    {
        if (a == null || b == null) return false;
        return (a.axisStart - b.axisStart).sqrMagnitude <= 0.000001f &&
               (a.axisEnd - b.axisEnd).sqrMagnitude <= 0.000001f &&
               Mathf.Abs(a.baseElevation - b.baseElevation) <= 0.0001f &&
               Mathf.Abs(a.height - b.height) <= 0.0001f &&
               Mathf.Abs(a.thickness - b.thickness) <= 0.0001f &&
               string.Equals(a.wallDefinitionId, b.wallDefinitionId, System.StringComparison.Ordinal);
    }

    private static bool HostedOpeningsEqual(BistroBuilderEditId wallId, BistroBuilderEditDocument a, BistroBuilderEditDocument b)
    {
        int aCount = 0, bCount = 0;
        for (int i = 0; i < a.openings.Count; i++) if (a.openings[i] != null && a.openings[i].hostWallId == wallId) aCount++;
        for (int i = 0; i < b.openings.Count; i++) if (b.openings[i] != null && b.openings[i].hostWallId == wallId) bCount++;
        if (aCount != bCount) return false;
        for (int i = 0; i < a.openings.Count; i++)
        {
            BistroBuilderOpeningRecord left = a.openings[i];
            if (left == null || left.hostWallId != wallId) continue;
            BistroBuilderOpeningRecord right = null;
            for (int j = 0; j < b.openings.Count; j++)
                if (b.openings[j] != null && b.openings[j].openingId == left.openingId) { right = b.openings[j]; break; }
            if (!OpeningEquivalent(left, right)) return false;
        }
        return true;
    }

    private static bool OpeningEquivalent(BistroBuilderOpeningRecord a, BistroBuilderOpeningRecord b)
    {
        if (a == null || b == null) return false;
        return a.hostWallId == b.hostWallId &&
               Mathf.Abs(a.axisPosition01 - b.axisPosition01) <= 0.0001f &&
               Mathf.Abs(a.width - b.width) <= 0.0001f &&
               Mathf.Abs(a.bottomElevation - b.bottomElevation) <= 0.0001f &&
               Mathf.Abs(a.height - b.height) <= 0.0001f &&
               a.flipped == b.flipped &&
               string.Equals(a.openingType, b.openingType, System.StringComparison.Ordinal) &&
               string.Equals(a.fillDefinitionId, b.fillDefinitionId, System.StringComparison.Ordinal);
    }

    private void SetStatus(string message)
    {
        status = string.IsNullOrWhiteSpace(message) ? string.Empty : message.Trim();
    }

    private void SetVisualsVisible(bool visible)
    {
        if (visualRoot != null) visualRoot.SetActive(visible);
    }

    private void SuspendFurnitureInput()
    {
        if (furnitureInputSuspended) return;
        CacheDependencies();
        if (furnitureController == null) return;
        furnitureControllerWasEnabled = furnitureController.enabled;
        furnitureInputSuspended = true;
        if (furnitureControllerWasEnabled) furnitureController.enabled = false;
    }

    private void RestoreFurnitureInput()
    {
        if (!furnitureInputSuspended) return;
        CacheDependencies();
        if (furnitureController != null && furnitureControllerWasEnabled)
            furnitureController.enabled = true;
        furnitureControllerWasEnabled = false;
        furnitureInputSuspended = false;
    }

    private void ResolveDefinitions()
    {
        try
        {
            BistroBuilderEditFinanceTariffTable table = Resources.Load<BistroBuilderEditFinanceTariffTable>(
                "BistroBuilder/Finance/BB_EditMode_PlaytestTariffs");
            if (table != null) definitions = ConstructionCatalogAdapter.FromTariffs(table);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Construction catalog unavailable: " + exception.Message, this);
        }
        if (definitions == null)
            definitions = new ConstructionDefinitionCatalog(Array.Empty<BistroBuilderEditCatalogDefinition>());
        if (!definitions.ContainsZone(zoneDefinitionId) && definitions.ZoneIds.Count > 0)
            zoneDefinitionId = definitions.ZoneIds[0];
    }

    private void CacheDependencies()
    {
        if (coordinator == null) coordinator = FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        if (editModeService == null) editModeService = FindFirstObjectByType<RestaurantEditModeService>();
        if (furnitureController == null) furnitureController = FindFirstObjectByType<RestaurantEditInteractionController>();
        if (architectureMaterializer == null) architectureMaterializer = FindFirstObjectByType<BistroBuilderArchitectureRuntimeMaterializer>();
        if (catalogPanel == null) catalogPanel = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        if (universalPreviewService == null)
            universalPreviewService = BistroBuilderUniversalPreviewService.GetOrCreate();
        if (interactionCamera == null)
            interactionCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
    }

    private static string DiagnosticSummary(System.Collections.Generic.IReadOnlyList<BistroBuilderEditDiagnostic> diagnostics)
    {
        if (diagnostics == null || diagnostics.Count == 0) return "La construcción no pudo validarse.";
        for (int i = 0; i < diagnostics.Count; i++)
        {
            BistroBuilderEditDiagnostic d = diagnostics[i];
            if (d != null && d.severity == BistroBuilderEditDiagnosticSeverity.Blocking)
                return string.IsNullOrWhiteSpace(d.message) ? d.code : d.message;
        }
        return diagnostics[0] != null ? diagnostics[0].message : "La construcción necesita revisión.";
    }
    private static string TranslateDiagnostic(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return string.Empty;
        switch (code)
        {
            case BistroBuilderWallCrossingPolicy.Code: return BistroBuilderWallCrossingPolicy.Message;
            case "WALL_TOO_SHORT_OR_NONFINITE": return "La pared es demasiado corta.";
            case "RECTANGLE_TOO_SMALL": return "La habitación es demasiado pequeña.";
            case ConstructionGesture.WallAlreadyCovered: return "Ese tramo ya está cubierto por una pared.";
            case ConstructionGesture.RoomOutsidePremises: return "La habitación debe quedar dentro del local.";
            case "NO_CHANGE": return "Sin cambios.";
            case "MOVE_WOULD_DETACH_HOSTED_ENDPOINT": return "Ese movimiento rompería una unión existente.";
            case "MOVE_WOULD_LOSE_CROSSING": return "Ese movimiento rompería una intersección.";
            case "CONNECTED_WALL_TOO_SHORT": return "Una pared conectada quedaría demasiado corta.";
            case "INTERIOR_JUNCTION_MUST_STAY_ON_STRAIGHT_HOST": return "La unión debe mantenerse sobre su pared principal.";
            case "OPENING_DOES_NOT_FIT_HOST": return "La puerta o ventana no cabe en esa pared.";
            case "OPENING_INVALID_DIMENSIONS": return "La puerta o ventana no es válida para esa pared.";
            case "GESTURE_STALE_OR_NONFINITE": return "La construcción cambió; vuelve a intentarlo.";
            default: return code.Replace('_', ' ');
        }
    }

    private static string ModeHelp(BistroBuilderConstructionRuntimeMode value)
    {
        switch (value)
        {
            case BistroBuilderConstructionRuntimeMode.Wall: return "Pared: arrastra o marca dos extremos. Escape cancela.";
            case BistroBuilderConstructionRuntimeMode.Room: return "Espacio: clic en dos esquinas opuestas.";
            case BistroBuilderConstructionRuntimeMode.Door: return "Puerta: haz clic sobre una pared.";
            case BistroBuilderConstructionRuntimeMode.Window: return "Ventana: haz clic sobre una pared.";
            default: return "Modo mobiliario activo.";
        }
    }
    private static string ZoneLabel(string id)
    {
        string label = BistroBuilderRoomUses.Label(id);
        if (!string.IsNullOrEmpty(label)) return label;
        return id ?? string.Empty;
    }

    private Rect CalculateDockRect()
    {
        float left = Mathf.Clamp(Screen.width * 0.155f, 188f, 260f);
        float height = editModeService != null && editModeService.IsEditModeActive ? 126f : 112f;

        if (catalogPanel != null &&
            catalogPanel.TryGetGuiRect(out Rect catalogRect) &&
            catalogRect.height > catalogRect.width)
        {
            left = Mathf.Clamp(catalogRect.xMax + 12f, 188f, Screen.width * 0.45f);
        }

        float width = Mathf.Max(360f, Screen.width - left - 16f);
        float y = Mathf.Max(76f, Screen.height - height - 18f);
        return new Rect(left, y, width, height);
    }

    public bool IsPlaytestPanelVisible => Application.isPlaying && showPlaytestPanel &&
        FindFirstObjectByType<BistroBuilderUiShell>() == null && !BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking;

    private void OnGUI()
    {
        if (!IsPlaytestPanelVisible) return;

        // El HUD definitivo ya ofrece una entrada explícita a Normal/Edición.
        // Este panel IMGUI queda solo como fallback de desarrollo cuando el shell no existe.
        if (FindFirstObjectByType<BistroBuilderUiShell>(FindObjectsInactive.Include) != null)
            return;

        EnsureGuiStyles();
        CacheDependencies();
        panelRect = CalculateDockRect();
        BistroBuilderRuntimePointerUiGuard.PublishBlockedGuiRect(panelRect);
        GUI.Box(panelRect, BistroBuilderInterfaceLanguage.Content(GUIContent.none), panelStyle);
        GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 7f, panelRect.width - 24f, panelRect.height - 14f));
        GUILayout.BeginHorizontal();
        GUILayout.Label(BistroBuilderInterfaceLanguage.Content("CONSTRUCCIÓN"), titleStyle, GUILayout.Width(128f));
        GUILayout.Label(BistroBuilderInterfaceLanguage.Content(status), statusStyle, GUILayout.ExpandWidth(true));
        GUILayout.Label("F8", smallLabelStyle, GUILayout.Width(26f));
        GUILayout.EndHorizontal();
        if (editModeService == null || !editModeService.IsEditModeActive) DrawEnterEditMode();
        else DrawConstructionPanel();
        GUILayout.EndArea();
    }

    private void DrawEnterEditMode()
    {
        GUILayout.Label(BistroBuilderInterfaceLanguage.Content("Activa el modo edición para construir y editar el local."), labelStyle);
        GUILayout.Space(8f);
        if (GUILayout.Button(BistroBuilderInterfaceLanguage.Content("ENTRAR EN MODO EDICIÓN"), GUILayout.Height(38f)))
        {
            CacheDependencies();
            bool entered = furnitureController != null && furnitureController.TryEnterEditMode();
            if (!entered && editModeService != null)
                entered = editModeService.TryEnterEditMode(out _, out _);
            SetStatus(entered ? "Modo edición activado." : "No se pudo activar el modo edición.");
        }
        GUILayout.Label(BistroBuilderInterfaceLanguage.Content(status + " · F8 oculta/muestra este panel."), statusStyle);
    }

    private void DrawConstructionPanel()
    {
        GUILayout.BeginHorizontal();
        ToolButton("Mobiliario", BistroBuilderConstructionRuntimeMode.Furniture);
        ToolButton("Pared", BistroBuilderConstructionRuntimeMode.Wall);
        ToolButton("Espacio", BistroBuilderConstructionRuntimeMode.Room);
        ToolButton("Puerta", BistroBuilderConstructionRuntimeMode.Door);
        ToolButton("Ventana", BistroBuilderConstructionRuntimeMode.Window);
        GUILayout.FlexibleSpace();
        GUI.enabled = CanUndo;
        if (GUILayout.Button(BistroBuilderInterfaceLanguage.Content("Deshacer"), GUILayout.Width(86f), GUILayout.Height(28f))) TryUndo(out _);
        GUI.enabled = CanRedo;
        if (GUILayout.Button(BistroBuilderInterfaceLanguage.Content("Rehacer"), GUILayout.Width(86f), GUILayout.Height(28f))) TryRedo(out _);
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (mode == BistroBuilderConstructionRuntimeMode.Room)
        {
            GUILayout.Label(BistroBuilderInterfaceLanguage.Content("Zona"), smallLabelStyle, GUILayout.Width(38f));
            if (definitions != null) foreach (string zoneId in definitions.ZoneIds) ZoneButton(ZoneLabel(zoneId), zoneId);
        }
        else
        {
            GUILayout.Label(BistroBuilderInterfaceLanguage.Content(BuildDimensionText()), labelStyle, GUILayout.ExpandWidth(true));
            GUILayout.Label(BistroBuilderInterfaceLanguage.Content("Snap: " + SnapLabel(lastSnapKind)), smallLabelStyle, GUILayout.Width(105f));
        }
        GUILayout.FlexibleSpace();
        Color previous = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.62f, 0.42f, 0.22f, 1f);
        if (GUILayout.Button(BistroBuilderInterfaceLanguage.Content("Cancelar"), GUILayout.Width(102f), GUILayout.Height(27f))) TryCancelDraft(out _);
        GUI.backgroundColor = new Color(0.25f, 0.58f, 0.34f, 1f);
        if (GUILayout.Button(BistroBuilderInterfaceLanguage.Content("APLICAR"), GUILayout.Width(112f), GUILayout.Height(27f))) TryCommitDraft(out _);
        GUI.backgroundColor = previous;
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        string selected = selection.Kind == EntityKind.None ? "Sin selección" : SelectionLabel(selection.Kind);
        GUILayout.Label(BistroBuilderInterfaceLanguage.Content(selected), smallLabelStyle, GUILayout.Width(130f));
        GUILayout.Label(BistroBuilderInterfaceLanguage.Content(ModeHelp(mode)), smallLabelStyle, GUILayout.ExpandWidth(true));
        GUILayout.EndHorizontal();
    }

    private void ToolButton(string label, BistroBuilderConstructionRuntimeMode target)
    {
        bool active = mode == target;
        Color previous = GUI.backgroundColor;
        if (active) GUI.backgroundColor = new Color(0.22f, 0.62f, 0.78f, 1f);
        bool pressed = GUILayout.Toggle(active, BistroBuilderInterfaceLanguage.Content(label), GUI.skin.button, GUILayout.Width(96f), GUILayout.Height(28f));
        GUI.backgroundColor = previous;
        if (pressed && !active) SetMode(target);
    }

    private void ZoneButton(string label, string id)
    {
        if (definitions == null || !definitions.ContainsZone(id)) return;
        bool active = zoneDefinitionId == id;
        Color previous = GUI.backgroundColor;
        if (active) GUI.backgroundColor = new Color(0.22f, 0.62f, 0.78f, 1f);
        bool pressed = GUILayout.Toggle(active, BistroBuilderInterfaceLanguage.Content(label), GUI.skin.button, GUILayout.Width(72f), GUILayout.Height(24f));
        GUI.backgroundColor = previous;
        if (pressed && !active) SetRoomZone(id);
    }

    private static string SnapLabel(SnapKind kind)
    {
        switch (kind)
        {
            case SnapKind.Endpoint: return "Extremo";
            case SnapKind.Intersection: return "Cruce";
            case SnapKind.Wall: return "Pared";
            case SnapKind.Horizontal: return "Horizontal";
            case SnapKind.Vertical: return "Vertical";
            case SnapKind.Grid: return "Rejilla";
            default: return "Libre";
        }
    }

    private static string SelectionLabel(EntityKind kind)
    {
        switch (kind)
        {
            case EntityKind.Wall: return "Pared seleccionada";
            case EntityKind.Room: return "Espacio seleccionado";
            case EntityKind.Opening: return "Abertura seleccionada";
            default: return "Sin selección";
        }
    }

    private string BuildDimensionText()
    {
        if (!IsGestureActive()) return "Escala 0,25 m · Horizontal / vertical · R girar 90°";
        ConstructionDimensions d = gesture.Dimensions;
        if (gesture.Kind == ConstructionGestureKind.Rectangle)
            return "Ancho " + d.Width.ToString("0.00") + " m · Fondo " + d.Depth.ToString("0.00") +
                   " m · Área " + d.Area.ToString("0.00") + " m²";
        if (gesture.Kind == ConstructionGestureKind.Opening)
            return "Hueco " + d.Width.ToString("0.00") + " × " + d.Depth.ToString("0.00") + " m";
        return "Longitud " + d.Length.ToString("0.00") + " m · Ángulo " +
               d.AngleDegrees.ToString("0") + "°";
    }

    private void EnsureGuiStyles()
    {
        if (titleStyle != null) return;
        panelStyle = new GUIStyle(GUI.skin.box)
        {
            padding = new RectOffset(8, 8, 6, 6),
            margin = new RectOffset(0, 0, 0, 0)
        };
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft
        };
        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12, alignment = TextAnchor.MiddleLeft
        };
        smallLabelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10, alignment = TextAnchor.MiddleLeft, wordWrap = false
        };
        statusStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip
        };
    }

    private void OnDestroy()
    {
        if (lineMaterial == null) return;
        if (Application.isPlaying) Destroy(lineMaterial);
        else DestroyImmediate(lineMaterial);
        lineMaterial = null;
    }
}
