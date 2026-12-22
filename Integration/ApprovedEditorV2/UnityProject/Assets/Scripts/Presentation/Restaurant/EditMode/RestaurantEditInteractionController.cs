using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Controla la interacción del jugador durante el modo edición.
///
/// Responsabilidades:
/// - Leer teclado y ratón mediante el nuevo Input System.
/// - Activar y cerrar el modo edición.
/// - Seleccionar exclusivamente objetos autorizados.
/// - Aplicar las reglas de su definición editable.
/// - Mover y rotar el objeto seleccionado.
/// - Solicitar la validación de cada pose candidata.
/// - Confirmar o cancelar la colocación.
///
/// Las reglas espaciales y transaccionales permanecen en los
/// servicios de aplicación.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu(
    "Bistro Builder/Restaurant/Edit Interaction Controller"
)]
public sealed partial class RestaurantEditInteractionController :
    MonoBehaviour
{
    [Header("Dependencias")]

    [Tooltip(
        "Servicio que controla la entrada y salida del modo edición."
    )]
    [SerializeField]
    private RestaurantEditModeService editModeService;

    [Tooltip(
        "Servicio que controla las transacciones de colocación."
    )]
    [SerializeField]
    private RestaurantPlacementTransactionService
        transactionService;

    [Tooltip(
        "Servicio que conserva las colocaciones confirmadas para " +
        "deshacerlas y rehacerlas."
    )]
    [SerializeField]
    private RestaurantPlacementHistoryService
        historyService;

    [Tooltip("Editor V2 B4: historial cronológico común. Opcional; si no existe se conserva el historial Placement legado.")]
    [SerializeField]
    private BistroBuilderEditorV2GlobalHistory globalHistory;

    [Tooltip(
        "Editor V2 B8: selección común y multiselección explícita.")]
    [SerializeField]
    private BistroBuilderEditorV2SelectionCoordinator
        editorV2SelectionCoordinator;

    [Tooltip(
        "Servicio que coordina la creación definitiva de artículos."
    )]
    [SerializeField]
    private RestaurantPlaceableCreationService
        creationService;

    [Tooltip(
        "Servicio universal que ajusta artículos a destinos " +
        "funcionales como plazas, paredes o módulos."
    )]
    [SerializeField]
    private RestaurantPlacementSnapService
        placementSnapService;

    [Tooltip(
        "Servicio universal que mueve y rota relaciones confirmadas " +
        "como una única unidad atómica."
    )]
    [SerializeField]
    private RestaurantPlacementLinkedGroupService
        linkedGroupService;

    [Tooltip(
        "Cámara utilizada para seleccionar y colocar objetos."
    )]
    [SerializeField]
    private Camera interactionCamera;

    [Header("Capas")]

    [Tooltip(
        "Capas que pueden intervenir en la selección."
    )]
    [SerializeField]
    private LayerMask selectableLayerMask = ~0;

    [Tooltip(
        "Capas que pueden actuar como superficie de colocación."
    )]
    [SerializeField]
    private LayerMask placementSurfaceLayerMask = ~0;

    [Header("Raycast")]

    [Tooltip(
        "Distancia máxima de selección y colocación."
    )]
    [SerializeField]
    [Min(1f)]
    private float maximumRayDistance = 500f;

    [Header("Movimiento predeterminado")]

    [Tooltip(
        "Ajusta la posición del objeto a una cuadrícula."
    )]
    [SerializeField]
    private bool useGridSnapping = true;

    [Tooltip(
        "Tamaño predeterminado de la cuadrícula. Una definición " +
        "editable puede sustituir este valor."
    )]
    [SerializeField]
    [Min(0.01f)]
    private float gridSize = 0.25f;

    [Tooltip(
        "Mantiene la altura mundial original del objeto."
    )]
    [SerializeField]
    private bool preserveOriginalWorldHeight = true;

    [Header("Rotación predeterminada")]

    [Tooltip(
        "Ángulo predeterminado aplicado en cada rotación. Una " +
        "definición editable puede sustituir este valor."
    )]
    [SerializeField]
    [Range(1f, 180f)]
    private float rotationStepDegrees = 90f;

    [Header("Controles")]

    [Tooltip(
        "Tecla para activar o cerrar el modo edición."
    )]
    [SerializeField]
    private Key toggleEditModeKey = Key.F2;

    [Tooltip(
        "Tecla para rotar el objeto seleccionado."
    )]
    [SerializeField]
    private Key rotateClockwiseKey = Key.R;

    [Tooltip(
        "Tecla para cancelar una colocación o cerrar el modo."
    )]
    [SerializeField]
    private Key cancelKey = Key.Escape;

    [Tooltip(
        "Tecla utilizada junto a Control para deshacer."
    )]
    [SerializeField]
    private Key undoKey = Key.Z;

    [Tooltip(
        "Tecla utilizada junto a Control para rehacer."
    )]
    [SerializeField]
    private Key redoKey = Key.Y;

    [Tooltip(
        "Botón principal. 0: izquierdo, 1: derecho, 2: central."
    )]
    [SerializeField]
    [Range(0, 2)]
    private int primaryMouseButton = 0;

    [Tooltip(
        "Botón de cancelación. 0: izquierdo, 1: derecho, " +
        "2: central."
    )]
    [SerializeField]
    [Range(0, 2)]
    private int cancelMouseButton = 1;

    [Header("Depuración")]

    [Tooltip(
        "Escribe las acciones principales en la Console."
    )]
    [SerializeField]
    private bool logInteractionEvents = true;

#if UNITY_EDITOR
    [Header("Diagnóstico de creación en Editor")]

    [Tooltip(
        "Definición utilizada únicamente por la herramienta de " +
        "diagnóstico del Inspector. No forma parte del build."
    )]
    [SerializeField]
    private RestaurantPlaceableItemDefinition
        editorCreationTestDefinition;
#endif

    private const int RaycastBufferSize = 32;

    private readonly RaycastHit[] selectionHitBuffer =
        new RaycastHit[RaycastBufferSize];

    private readonly RaycastHit[] surfaceHitBuffer =
        new RaycastHit[RaycastBufferSize];

    private RestaurantAreaMember activeMember;

    private RestaurantEditableObject activeEditableObject;

    /*
     * La selección permanece aunque no exista una transacción de
     * movimiento. Esto permite que la interfaz contextual ofrezca
     * acciones explícitas como Mover o Eliminar sin que un simple
     * clic arrastre inmediatamente el objeto.
     */
    private RestaurantAreaMember selectedMember;

    private RestaurantEditableObject selectedEditableObject;

    private Vector3 selectedWorldPoint;

    private Vector3 grabOffset;

    private Vector3 candidatePosition;

    private Quaternion candidateRotation =
        Quaternion.identity;

    private float originalWorldHeight;

    private float effectiveGridSize = 0.25f;

    private float effectiveRotationStepDegrees = 90f;

    private bool hasCandidatePose;
    private BistroBuilderRoomUsePlacementRule roomPlacementRule;

    private BistroBuilderRoomUsePlacementRule RoomPlacementRule =>
        roomPlacementRule != null ? roomPlacementRule :
            roomPlacementRule = FindFirstObjectByType<BistroBuilderRoomUsePlacementRule>();

    private RestaurantPlaceableItemDefinition ActiveWallFixture =>
        activeMember != null && activeMember.TryGetComponent(out RestaurantPlaceableObject item) &&
        item.ItemDefinition != null && item.ItemDefinition.RequiresWallSupport ? item.ItemDefinition : null;

    private bool hasPublishedPreviewPose;

    private Vector3 lastPublishedPosition;

    private Quaternion lastPublishedRotation =
        Quaternion.identity;

    private RestaurantPlacementValidationResult
        lastValidationResult;

    /*
     * Bloquea únicamente la lectura automática de teclado/ratón.
     * La transacción y las APIs públicas siguen activas para que
     * una UI, una herramienta o una validación determinista puedan
     * conducir la colocación sin competir con el dispositivo físico.
     */
    private bool worldInputSuppressed;

    /// <summary>
    /// Se ejecuta cuando cambia el miembro espacial editado.
    /// </summary>
    public event Action<RestaurantAreaMember>
        ActiveMemberChanged;

    /// <summary>
    /// Se ejecuta cuando cambia el objeto editable activo.
    /// </summary>
    public event Action<RestaurantEditableObject>
        ActiveEditableObjectChanged;

    /// <summary>
    /// Se ejecuta cuando cambia el miembro seleccionado por el
    /// jugador, aunque todavía no se esté moviendo.
    /// </summary>
    public event Action<RestaurantAreaMember>
        SelectedMemberChanged;

    /// <summary>
    /// Se ejecuta cuando cambia el objeto seleccionado por el
    /// jugador.
    /// </summary>
    public event Action<RestaurantEditableObject>
        SelectedEditableObjectChanged;

    /// <summary>
    /// Se ejecuta cuando cambia el resultado de validación.
    /// </summary>
    public event Action<
        RestaurantPlacementValidationResult
    > PlacementValidationChanged;

    /// <summary>
    /// Se ejecuta cuando cambia el mensaje informativo.
    /// </summary>
    public event Action<string>
        InteractionMessageChanged;

    public RestaurantAreaMember ActiveMember
    {
        get
        {
            return activeMember;
        }
    }

    public RestaurantEditableObject ActiveEditableObject
    {
        get
        {
            return activeEditableObject;
        }
    }

    public RestaurantAreaMember SelectedMember
    {
        get
        {
            return selectedMember;
        }
    }

    public RestaurantEditableObject SelectedEditableObject
    {
        get
        {
            return selectedEditableObject;
        }
    }

    public bool HasSelection
    {
        get
        {
            return selectedMember != null &&
                   selectedEditableObject != null;
        }
    }

    public float LastRotationFeedbackTime { get; private set; } = -1f;

    public bool HasActivePlacement
    {
        get
        {
            return transactionService != null &&
                   transactionService.HasActiveTransaction;
        }
    }

    public RestaurantPlacementValidationResult
        LastValidationResult
    {
        get
        {
            return lastValidationResult;
        }
    }

    public bool CanChooseCatalogItem => !HasActivePlacement || creationService?.HasActiveCreation == true;

    public bool IsPlacingCatalogItem(RestaurantPlaceableItemDefinition item) =>
        item != null && creationService?.ActiveProvisionalPlaceable?.ItemDefinition == item;

    public RestaurantPlacementSnapService PlacementSnapService =>
        placementSnapService;

    public RestaurantPlacementTransactionService PlacementTransactionService =>
        transactionService;

    public RestaurantPlacementLinkedGroupService
        PlacementLinkedGroupService =>
            linkedGroupService;

    public bool IsWorldInputSuppressed =>
        worldInputSuppressed;

    public void SetWorldInputSuppressed(
        bool suppressed)
    {
        worldInputSuppressed =
            suppressed;
    }

    private void Awake()
    {
        CacheDependenciesIfNeeded();
        ValidateDependencies();
    }

    private void OnEnable()
    {
        CacheDependenciesIfNeeded();
    }

    private void OnDisable()
    {
        FindFirstObjectByType<BistroBuilderEditorV2ResizeService>()?.Cancel();
        worldInputSuppressed = false;
        CancelActivePlacementIfNeeded();
        ClearLocalPlacementState();
        ClearSelection();
    }

    private void Update()
    {
        if (BistroBuilderEditorV2ResizeService.ConsumedFrame == Time.frameCount ||
            BistroBuilderEditorV2ResizeGizmo.CapturesPointer) return;
        if (BistroBuilderConstructionAuthoringRuntimeTool.InputConsumedFrame == Time.frameCount ||
            (BistroBuilderConstructionPlayerPanel.Instance != null && BistroBuilderConstructionPlayerPanel.Instance.BlocksWorldInput)) return;
        if (!DependenciesAreAvailable())
        {
            return;
        }

        /*
         * Mantiene sincronizado el estado local de presentación con
         * la transacción real. Esto evita que el controlador quede
         * bloqueado si otra acción cancela o restaura la colocación.
         */
        SynchronizeLocalPlacementState();

        /*
         * Un consumidor externo puede conducir la colocación mediante
         * las APIs públicas sin que el ratón o teclado físicos compitan
         * con esa operación. El estado transaccional sigue sincronizado.
         */
        if (worldInputSuppressed)
        {
            return;
        }

        /*
         * Los comandos modificados con Control tienen prioridad sobre
         * cualquier tecla simple del editor. Así Ctrl+Z y Ctrl+Y no
         * pueden interpretarse accidentalmente como una orden para
         * activar o cerrar el modo edición, aunque exista una
         * configuración de teclas incompatible en el Inspector.
         */
        if (editModeService.IsEditModeActive &&
            HandleHistoryShortcuts())
        {
            return;
        }

        HandleEditModeToggle();

        if (!editModeService.IsEditModeActive)
        {
            return;
        }

        if (transactionService.HasActiveTransaction)
        {
            HandleActivePlacement();
        }
        else
        {
            HandleEditModeWithoutPlacement();
        }
    }

    /// <summary>
    /// Activa el modo edición.
    /// </summary>
    public bool TryEnterEditMode()
    {
        if (editModeService == null)
        {
            PublishMessage(
                "El servicio de modo edición no está disponible."
            );

            return false;
        }

        RestaurantEditModeFailureReason failureReason;
        string rejectionMessage;

        bool entered =
            editModeService.TryEnterEditMode(
                out failureReason,
                out rejectionMessage
            );

        if (!entered)
        {
            string message;

            if (string.IsNullOrWhiteSpace(rejectionMessage))
            {
                message =
                    "No se pudo activar el modo edición. Motivo: " +
                    failureReason +
                    ".";
            }
            else
            {
                message =
                    rejectionMessage;
            }

            PublishMessage(message);
            LogEvent(message);

            return false;
        }

        PublishMessage(
            "Modo edición activado."
        );

        LogEvent(
            "Modo edición activado."
        );

        return true;
    }

    /// <summary>
    /// Solicita la creación real de un artículo de catálogo.
    ///
    /// Esta es la API que utilizará la UI definitiva del catálogo.
    /// </summary>
    public bool TryBeginPlaceableCreation(
        RestaurantPlaceableItemDefinition definition
    )
    {
        if (creationService == null)
        {
            const string message =
                "El servicio de creación de artículos no está disponible.";

            PublishMessage(
                message
            );

            LogEvent(
                message
            );

            return false;
        }

        if (!editModeService.IsEditModeActive)
        {
            const string message =
                "Activa el modo edición antes de añadir artículos.";

            PublishMessage(
                message
            );

            LogEvent(
                message
            );

            return false;
        }

        if (transactionService.HasActiveTransaction)
        {
            const string message =
                "Confirma o cancela la colocación actual antes de " +
                "crear otro artículo.";

            PublishMessage(
                message
            );

            LogEvent(
                message
            );

            return false;
        }

        if (definition == null)
        {
            const string message =
                "No se ha seleccionado ningún artículo del catálogo.";

            PublishMessage(
                message
            );

            LogEvent(
                message
            );

            return false;
        }

        ClearSelection();

        if (!TryGetInitialCreationSurfacePoint(
                out Vector3 initialPosition
            ))
        {
            const string message =
                "No se encontró una superficie válida para iniciar " +
                "la creación.";

            PublishMessage(
                message
            );

            LogEvent(
                message
            );

            return false;
        }

        Quaternion initialRotation = Quaternion.identity;
        if (definition.RequiresWallSupport)
        {
            if (RoomPlacementRule == null || !RoomPlacementRule.TryFindWallFixturePose(definition, initialPosition, false, out var mount))
            {
                PublishMessage(BistroBuilderRoomUsePlacementRule.WallSupportHint(definition));
                return false;
            }
            initialPosition = mount.position;
            initialRotation = mount.rotation;
        }
        else if (useGridSnapping)
        {
            initialPosition.x =
                SnapValue(
                    initialPosition.x,
                    gridSize
                );

            initialPosition.z =
                SnapValue(
                    initialPosition.z,
                    gridSize
                );
        }

        bool began =
            creationService.TryBeginCreation(
                definition,
                initialPosition,
                initialRotation,
                null,
                out RestaurantPlaceableObject placeable,
                out RestaurantPlaceableCreationResult result
            );

        if (!began ||
            placeable == null)
        {
            string message =
                string.IsNullOrWhiteSpace(
                    result.Message
                )
                    ? "No se pudo iniciar la creación del artículo."
                    : result.Message;

            PublishMessage(
                message
            );

            LogEvent(
                message
            );

            return false;
        }

        if (!placeable.TryGetComponent(
                out RestaurantEditableObject editableObject
            ) ||
            !placeable.TryGetComponent(
                out RestaurantAreaMember member
            ))
        {
            creationService.TryCancelActiveCreation(
                out _
            );

            const string message =
                "El prefab creado no contiene los componentes " +
                "editables necesarios.";

            PublishMessage(
                message
            );

            LogEvent(
                message
            );

            return false;
        }

        ApplyPreparedInspectorTransform(definition, placeable);
        if (definition.RequiresWallSupport)
            placeable.transform.SetPositionAndRotation(initialPosition, initialRotation);
        InitializeActivePlacementState(
            editableObject,
            member,
            member.transform.position,
            false
        );

        PublishMessage(
            "Colocando " +
            editableObject.DisplayName +
            "."
        );

        LogEvent(
            "Creación iniciada para " +
            editableObject.DisplayName +
            ". ItemId: " +
            definition.ItemId +
            "."
        );

        return true;
    }

    /// <summary>
    /// Inicia el movimiento del artículo seleccionado.
    ///
    /// La selección y la colocación son estados distintos: seleccionar
    /// no modifica la escena; mover abre una transacción explícita.
    /// </summary>
    /// <summary>
    /// Selecciona programáticamente un colocable mediante su identidad real,
    /// sin abrir todavía una transacción de movimiento.
    /// </summary>
    public bool TrySelectPlaceable(RestaurantPlaceableObject placeable)
    {
        return TrySelectPlaceable(
            placeable,
            false,
            false);
    }

    /// <summary>
    /// Selecciona un colocable añadiéndolo o retirándolo del conjunto B8.
    /// </summary>
    public bool TrySelectPlaceable(
        RestaurantPlaceableObject placeable,
        bool additive,
        bool toggle)
    {
        if (placeable == null ||
            editModeService == null ||
            !editModeService.IsEditModeActive)
        {
            return false;
        }

        if (transactionService != null &&
            transactionService.HasActiveTransaction)
        {
            return false;
        }

        if (!placeable.TryGetComponent(
                out RestaurantEditableObject editableObject) ||
            !placeable.TryGetComponent(
                out RestaurantAreaMember member) ||
            !editableObject.EditingEnabled ||
            !editableObject.HasValidDefinition)
        {
            return false;
        }

        SelectEditableObject(
            editableObject,
            member,
            placeable.transform.position);

        return SyncEditorV2Selection(
            additive,
            toggle);
    }

    public bool TryBeginMoveSelected()
    {
        if (!editModeService.IsEditModeActive)
        {
            const string message =
                "Activa el modo edición antes de mover artículos.";

            PublishMessage(message);
            LogEvent(message);

            return false;
        }

        if (transactionService.HasActiveTransaction)
        {
            const string message =
                "Confirma o cancela la colocación actual antes de " +
                "mover otro artículo.";

            PublishMessage(message);
            LogEvent(message);

            return false;
        }

        if (selectedEditableObject == null ||
            selectedMember == null)
        {
            const string message =
                "Selecciona un artículo antes de moverlo.";

            PublishMessage(message);
            LogEvent(message);

            return false;
        }

        Vector3 movementOrigin =
            selectedMember.transform.position;

        return BeginPlacement(
            selectedEditableObject,
            selectedMember,
            movementOrigin,
            false
        );
    }

    /// <summary>
    /// Limpia la selección contextual sin afectar a ninguna
    /// transacción o artículo colocado.
    /// </summary>
    public bool ClearSelection()
    {
        if (selectedEditableObject == null &&
            selectedMember == null)
        {
            selectedWorldPoint =
                Vector3.zero;

            return editorV2SelectionCoordinator?.ClearSelectionSet() == true;
        }

        selectedEditableObject =
            null;

        selectedMember =
            null;

        selectedWorldPoint =
            Vector3.zero;

        SelectedEditableObjectChanged?.Invoke(
            null
        );

        SelectedMemberChanged?.Invoke(
            null
        );

        editorV2SelectionCoordinator?.ClearSelectionSet();

        return true;
    }

    /// <summary>
    /// Cierra el modo edición.
    /// </summary>
    public bool TryExitEditMode(
        bool cancelActivePlacement
    )
    {
        if (BistroBuilderConstructionPlayerPanel.InterceptExit()) return false;
        if (editModeService == null)
        {
            PublishMessage(
                "El servicio de modo edición no está disponible."
            );

            return false;
        }

        RestaurantEditModeFailureReason failureReason;

        bool exited =
            editModeService.TryExitEditMode(
                cancelActivePlacement,
                out failureReason
            );

        if (!exited)
        {
            string message =
                "No se pudo cerrar el modo edición. Motivo: " +
                failureReason +
                ".";

            PublishMessage(message);
            LogEvent(message);

            return false;
        }

        ClearLocalPlacementState();
        ClearSelection();

        PublishMessage(
            "Modo edición cerrado."
        );

        LogEvent(
            "Modo edición cerrado."
        );

        return true;
    }

    /// <summary>
    /// Cancela la colocación activa y restaura el objeto.
    /// </summary>
    public bool CancelActivePlacement()
    {
        var resize = FindFirstObjectByType<BistroBuilderEditorV2ResizeService>();
        if (resize != null && resize.IsActive) return resize.Cancel();
        if (transactionService == null ||
            !transactionService.HasActiveTransaction)
        {
            return false;
        }

        RestaurantAreaMember cancelledMember =
            activeMember;

        bool cancelled;

        if (creationService != null &&
            creationService.HasActiveCreation)
        {
            cancelled =
                creationService.TryCancelActiveCreation(
                    out _
                );
        }
        else
        {
            cancelled =
                transactionService.CancelPlacement();
        }

        if (!cancelled)
        {
            PublishMessage(
                "No se pudo cancelar la colocación."
            );

            return false;
        }

        ClearLocalPlacementState();

        PublishMessage(
            "Colocación cancelada."
        );

        if (cancelledMember != null)
        {
            LogEvent(
                "Colocación cancelada para " +
                cancelledMember.name +
                "."
            );
        }

        return true;
    }

    /// <summary>
    /// Deshace la última colocación confirmada.
    /// </summary>
    public bool TryUndoLastPlacement()
    {
        CacheDependenciesIfNeeded();
        if (globalHistory != null)
        {
            bool globalUndone = globalHistory.TryUndo(out string globalError);
            PublishMessage(globalUndone ? "Último cambio deshecho." : globalError);
            LogEvent(globalUndone ? "Undo global Editor V2 completado." : globalError);
            if (globalUndone) ClearSelectionIfUnavailable();
            return globalUndone;
        }

        if (historyService == null)
        {
            const string unavailableMessage =
                "El historial de colocaciones no está disponible.";

            PublishMessage(
                unavailableMessage
            );

            LogEvent(
                unavailableMessage
            );

            return false;
        }

        RestaurantAreaMember affectedMember;

        RestaurantPlacementHistoryFailureReason
            failureReason;

        RestaurantPlacementValidationResult
            validationResult;

        bool undone =
            historyService.TryUndo(
                out affectedMember,
                out failureReason,
                out validationResult
            );

        if (!undone)
        {
            string rejectionMessage =
                BuildHistoryRejectionMessage(
                    false,
                    failureReason,
                    validationResult
                );

            PublishMessage(
                rejectionMessage
            );

            LogEvent(
                rejectionMessage
            );

            return false;
        }

        ClearSelectionIfUnavailable();

        string memberName =
            affectedMember != null
                ? affectedMember.name
                : "Objeto";

        string message =
            memberName +
            ": último cambio deshecho.";

        PublishMessage(
            message
        );

        LogEvent(
            message
        );

        return true;
    }

    /// <summary>
    /// Rehace la última colocación deshecha.
    /// </summary>
    public bool TryRedoLastPlacement()
    {
        CacheDependenciesIfNeeded();
        if (globalHistory != null)
        {
            bool globalRedone = globalHistory.TryRedo(out string globalError);
            PublishMessage(globalRedone ? "Último cambio rehecho." : globalError);
            LogEvent(globalRedone ? "Redo global Editor V2 completado." : globalError);
            if (globalRedone) ClearSelectionIfUnavailable();
            return globalRedone;
        }

        if (historyService == null)
        {
            const string unavailableMessage =
                "El historial de colocaciones no está disponible.";

            PublishMessage(
                unavailableMessage
            );

            LogEvent(
                unavailableMessage
            );

            return false;
        }

        RestaurantAreaMember affectedMember;

        RestaurantPlacementHistoryFailureReason
            failureReason;

        RestaurantPlacementValidationResult
            validationResult;

        bool redone =
            historyService.TryRedo(
                out affectedMember,
                out failureReason,
                out validationResult
            );

        if (!redone)
        {
            string rejectionMessage =
                BuildHistoryRejectionMessage(
                    true,
                    failureReason,
                    validationResult
                );

            PublishMessage(
                rejectionMessage
            );

            LogEvent(
                rejectionMessage
            );

            return false;
        }

        ClearSelectionIfUnavailable();

        string memberName =
            affectedMember != null
                ? affectedMember.name
                : "Objeto";

        string message =
            memberName +
            ": último cambio rehecho.";

        PublishMessage(
            message
        );

        LogEvent(
            message
        );

        return true;
    }

    /// <summary>
    /// Procesa Ctrl+Z y Ctrl+Y únicamente durante el modo edición.
    ///
    /// El historial no puede ejecutarse mientras existe una
    /// colocación provisional.
    /// </summary>
    private bool HandleHistoryShortcuts()
    {
        if (!IsControlModifierPressed())
        {
            return false;
        }

        if (WasKeyPressedThisFrame(
                undoKey
            ))
        {
            /*
             * Durante una colocación provisional, Ctrl+Z actúa como
             * cancelación de esa operación. La primera pulsación
             * restaura el objeto y libera completamente el
             * controlador. Una segunda pulsación podrá deshacer la
             * última colocación que sí fue confirmada.
             */
            if (transactionService.HasActiveTransaction)
            {
                bool cancelled =
                    CancelActivePlacement();

                if (!cancelled)
                {
                    const string failureMessage =
                        "No se pudo restaurar la colocación actual.";

                    PublishMessage(
                        failureMessage
                    );

                    LogEvent(
                        failureMessage
                    );
                }

                return true;
            }

            TryUndoLastPlacement();

            return true;
        }

        if (WasKeyPressedThisFrame(
                redoKey
            ))
        {
            if (transactionService.HasActiveTransaction)
            {
                const string message =
                    "Confirma o cancela la colocación actual antes " +
                    "de rehacer.";

                PublishMessage(
                    message
                );

                LogEvent(
                    message
                );

                return true;
            }

            TryRedoLastPlacement();

            return true;
        }

        return false;
    }

    /// <summary>
    /// Repara cualquier divergencia entre la transacción de
    /// colocación y el estado local del controlador.
    ///
    /// Puede ocurrir cuando otra regla o servicio restaura una
    /// colocación sin pasar por la interacción del ratón.
    /// </summary>
    private void SynchronizeLocalPlacementState()
    {
        if (transactionService == null)
        {
            return;
        }

        bool transactionIsActive =
            transactionService.HasActiveTransaction;

        bool controllerHasPlacementState =
            activeMember != null ||
            activeEditableObject != null ||
            hasCandidatePose ||
            hasPublishedPreviewPose;

        if (!transactionIsActive)
        {
            if (controllerHasPlacementState)
            {
                ClearLocalPlacementState();
            }

            return;
        }

        /*
         * Una transacción sin miembro local no puede continuar de
         * forma segura. Se restaura y se libera inmediatamente.
         */
        if (activeMember != null)
        {
            return;
        }

        if (creationService != null &&
            creationService.HasActiveCreation)
        {
            creationService.TryCancelActiveCreation(
                out _
            );
        }
        else
        {
            transactionService.CancelPlacement();
        }

        ClearLocalPlacementState();

        const string message =
            "Se ha restaurado una colocación provisional que había " +
            "quedado desincronizada.";

        PublishMessage(
            message
        );

        LogEvent(
            message
        );
    }

    private void HandleEditModeToggle()
    {
        /*
         * La entrada o salida del modo edición es una acción de tecla
         * simple. Nunca debe ejecutarse como parte de Ctrl+Z, Ctrl+Y,
         * Alt+tecla o Shift+tecla.
         */
        if (IsAnyKeyboardModifierPressed())
        {
            return;
        }

        if (!WasKeyPressedThisFrame(
                toggleEditModeKey
            ))
        {
            return;
        }

        if (!editModeService.IsEditModeActive)
        {
            TryEnterEditMode();
            return;
        }

        TryExitEditMode(
            true
        );
    }

    private void HandleEditModeWithoutPlacement()
    {
        if (WasMouseButtonPressedThisFrame(cancelMouseButton) && !IsPointerOverUserInterface())
        {
            if (ClearSelection()) PublishMessage("Selección cancelada.");
            return;
        }

        if (WasKeyPressedThisFrame(cancelKey))
        {
            /*
             * Escape elimina primero la selección contextual.
             * Una segunda pulsación, sin selección, cierra el modo.
             */
            if (ClearSelection())
            {
                const string selectionClearedMessage =
                    "Selección cancelada.";

                PublishMessage(
                    selectionClearedMessage
                );

                LogEvent(
                    selectionClearedMessage
                );

                return;
            }

            var catalog = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
            if (catalog != null && catalog.CloseRoomContext()) return;
            TryExitEditMode(
                false
            );

            return;
        }

        if (IsPointerOverUserInterface())
        {
            return;
        }

        if (!WasMouseButtonPressedThisFrame(
                primaryMouseButton
            ))
        {
            return;
        }

        RestaurantEditableObject editableObject;
        RestaurantAreaMember member;
        Vector3 hitWorldPoint;
        string rejectionReason;

        bool foundMember =
            TryFindSelectableMemberUnderPointer(
                out editableObject,
                out member,
                out hitWorldPoint,
                out rejectionReason
            );

        if (TryBuildPointerRay(out var roomRay))
        {
            var roomTool = FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
            float nearestObject = foundMember ? Vector3.Distance(roomRay.origin, hitWorldPoint) : float.PositiveInfinity;
            if (roomTool != null && roomTool.Mode == BistroBuilderConstructionRuntimeMode.Furniture &&
                roomTool.TryOpenRoomAtSurface(roomRay, nearestObject)) return;
        }
        if (!foundMember)
        {
            ClearSelection();

            if (string.IsNullOrWhiteSpace(rejectionReason))
            {
                rejectionReason =
                    "No hay ningún objeto editable bajo el cursor.";
            }

            PublishMessage(
                rejectionReason
            );

            LogEvent(
                rejectionReason
            );

            return;
        }

        SelectEditableObject(
            editableObject,
            member,
            hitWorldPoint
        );

        bool additiveSelection = IsShiftModifierPressed();
        SyncEditorV2Selection(
            additiveSelection,
            additiveSelection);
    }

    private void HandleActivePlacement()
    {
        bool keyboardCancellation =
            WasKeyPressedThisFrame(cancelKey);

        bool mouseCancellation =
            WasMouseButtonPressedThisFrame(
                cancelMouseButton
            );

        if (keyboardCancellation ||
            mouseCancellation)
        {
            CancelActivePlacement();
            return;
        }

        if (WasKeyPressedThisFrame(
                rotateClockwiseKey
            ))
        {
            RotateCandidateClockwise();
        }

        if (IsPointerOverUserInterface())
        {
            return;
        }

        UpdateCandidatePositionFromPointer();
        if (!hasCandidatePose) return;
        PublishPreviewIfChanged();

        if (WasMouseButtonPressedThisFrame(
                primaryMouseButton
            ))
        {
            CommitActivePlacement();
        }
    }

    /// <summary>
    /// Establece una selección contextual sin iniciar movimiento.
    /// </summary>
    private void SelectEditableObject(
        RestaurantEditableObject editableObject,
        RestaurantAreaMember member,
        Vector3 hitWorldPoint
    )
    {
        if (editableObject == null ||
            member == null)
        {
            ClearSelection();
            return;
        }

        bool selectionChanged =
            !ReferenceEquals(
                selectedEditableObject,
                editableObject
            ) ||
            !ReferenceEquals(
                selectedMember,
                member
            );

        selectedEditableObject =
            editableObject;

        selectedMember =
            member;

        selectedWorldPoint =
            hitWorldPoint;

        if (selectionChanged)
        {
            SelectedEditableObjectChanged?.Invoke(
                selectedEditableObject
            );

            SelectedMemberChanged?.Invoke(
                selectedMember
            );
        }

        string message =
            editableObject.DisplayName +
            " seleccionado.";

        PublishMessage(
            message
        );

        LogEvent(
            message
        );
    }

    private bool SyncEditorV2Selection(
        bool additive,
        bool toggle)
    {
        CacheDependenciesIfNeeded();

        // Compatibilidad: el controlador de Placement puede seguir
        // funcionando en una escena que todavía no instale Editor V2.
        if (editorV2SelectionCoordinator == null)
            return true;

        editorV2SelectionCoordinator.RefreshSelection();

        BistroBuilderEditorV2Selection clicked =
            editorV2SelectionCoordinator.Current;

        if (!clicked.IsValid)
            return false;

        if (!editorV2SelectionCoordinator.AdoptCurrentSelection(
                additive,
                toggle,
                out _))
        {
            return false;
        }

        if (!additive ||
            !toggle ||
            editorV2SelectionCoordinator.ContainsSelection(clicked))
        {
            return true;
        }

        // Shift+clic sobre un miembro ya incluido lo retira. La autoridad
        // local vuelve a apuntar al primario restante para que una orden de
        // mover nunca se inicie desde un objeto que ya no pertenece al set.
        BistroBuilderEditorV2Selection primary =
            editorV2SelectionCoordinator.PrimarySelection;

        if (!primary.IsValid)
        {
            ClearSelection();
            return true;
        }

        RestaurantPlaceableRegistry registry =
            FindFirstObjectByType<RestaurantPlaceableRegistry>(
                FindObjectsInactive.Include);

        if (registry == null ||
            !registry.TryGetByInstanceId(
                primary.stableId,
                out RestaurantPlaceableObject primaryPlaceable) ||
            primaryPlaceable == null ||
            !primaryPlaceable.TryGetComponent(
                out RestaurantEditableObject primaryEditable) ||
            !primaryPlaceable.TryGetComponent(
                out RestaurantAreaMember primaryMember))
        {
            ClearSelection();
            return false;
        }

        SelectEditableObject(
            primaryEditable,
            primaryMember,
            primaryPlaceable.transform.position);

        editorV2SelectionCoordinator.RefreshSelection();
        return true;
    }

    /// <summary>
    /// Inicia una colocación respetando la definición editable.
    /// </summary>
    private bool BeginPlacement(
        RestaurantEditableObject editableObject,
        RestaurantAreaMember member,
        Vector3 selectedWorldPoint,
        bool preserveGrabOffset
    )
    {
        if (editableObject == null ||
            member == null)
        {
            return false;
        }

        string rejectionReason;

        if (!editableObject.CanBeginEditing(
                out rejectionReason
            ))
        {
            PublishMessage(
                rejectionReason
            );

            LogEvent(
                rejectionReason
            );

            return false;
        }

        RestaurantPlacementTransactionFailureReason
            failureReason;

        bool began =
            transactionService.TryBeginPlacement(
                member,
                out failureReason
            );

        if (!began)
        {
            string message =
                "No se pudo iniciar la colocación. Motivo: " +
                failureReason +
                ".";

            PublishMessage(message);
            LogEvent(message);

            return false;
        }

        InitializeActivePlacementState(
            editableObject,
            member,
            selectedWorldPoint,
            preserveGrabOffset
        );

        PublishMessage(
            "Moviendo " +
            editableObject.DisplayName +
            "."
        );

        LogEvent(
            "Colocación iniciada para " +
            member.name +
            ". Definición: " +
            editableObject.Definition.DefinitionId +
            "."
        );

        return true;
    }

    /// <summary>
    /// Inicializa el estado local de una colocación existente o nueva.
    /// </summary>
    private void InitializeActivePlacementState(
        RestaurantEditableObject editableObject,
        RestaurantAreaMember member,
        Vector3 selectedWorldPoint,
        bool preserveGrabOffset
    )
    {
        activeEditableObject =
            editableObject;

        activeMember =
            member;

        effectiveGridSize =
            editableObject.ResolveGridSize(
                gridSize
            );

        effectiveRotationStepDegrees =
            editableObject.ResolveRotationStepDegrees(
                rotationStepDegrees
            );

        Vector3 memberPosition =
            member.transform.position;

        grabOffset =
            preserveGrabOffset
                ? memberPosition -
                  selectedWorldPoint
                : Vector3.zero;

        grabOffset.y = 0f;

        originalWorldHeight =
            memberPosition.y;

        candidatePosition =
            memberPosition;

        candidateRotation =
            member.transform.rotation;

        hasCandidatePose = true;
        hasPublishedPreviewPose = false;

        placementSnapService?.BeginSession(member);
        linkedGroupService?.BeginSession(member);

        lastValidationResult =
            transactionService.LastValidationResult;

        ActiveEditableObjectChanged?.Invoke(
            editableObject
        );

        ActiveMemberChanged?.Invoke(
            member
        );

        PlacementValidationChanged?.Invoke(
            lastValidationResult
        );
    }

    public void RotateActiveCandidateFromInterface()
    {
        RotateCandidateClockwise();
    }

    /// <summary>
    /// Rota el objeto cuando su definición lo permite.
    /// </summary>
    private void RotateCandidateClockwise()
    {
        if (!hasCandidatePose ||
            activeMember == null ||
            activeEditableObject == null)
        {
            return;
        }

        if (!activeEditableObject.CanRotate)
        {
            string message =
                activeEditableObject.DisplayName +
                " no permite rotación.";

            PublishMessage(message);
            LogEvent(message);

            return;
        }

        Quaternion yawRotation =
            Quaternion.AngleAxis(
                effectiveRotationStepDegrees,
                Vector3.up
            );

        candidateRotation =
            yawRotation *
            candidateRotation;

        LastRotationFeedbackTime = Time.unscaledTime;

        placementSnapService?.ReleaseCurrentCapture();
        hasPublishedPreviewPose = false;
    }

    private void UpdateCandidatePositionFromPointer()
    {
        var fixture = ActiveWallFixture;
        if (fixture != null)
        {
            if (TryBuildPointerRay(out var ray) && RoomPlacementRule != null &&
                RoomPlacementRule.TryPickWallFixture(fixture, ray, maximumRayDistance, out var mount))
            {
                candidatePosition = mount.position;
                candidateRotation = mount.rotation;
                hasCandidatePose = true;
            }
            else if (fixture.WallMountFromCenteredRoot && TryGetPlacementSurfacePoint(out var floorPoint) &&
                RoomPlacementRule != null && RoomPlacementRule.TryFindWallFixturePose(fixture, floorPoint, true, out var nearby) &&
                (nearby.position - floorPoint).sqrMagnitude <= .48f * .48f)
            {
                candidatePosition = nearby.position;
                candidateRotation = nearby.rotation;
                hasCandidatePose = true;
            }
            else BlockPointerCandidate(BistroBuilderRoomUsePlacementRule.WallSupportHint(fixture));
            return;
        }
        if (activeMember != null && activeMember.TryGetComponent<BistroBuilderDisplayMount>(out var display) && display.Tabletop)
        {
            bool required = activeMember.GetComponent<RestaurantPlaceableObject>()?.ItemDefinition?.RequiresTabletopSupport == true;
            if (TryBuildPointerRay(out var pointer) &&
                display.Pick(pointer, candidateRotation, useGridSnapping ? effectiveGridSize : 0f, out var onTable))
            {
                placementSnapService?.ReleaseCurrentCapture();
                candidatePosition = onTable;
                hasCandidatePose = true;
                return;
            }
            if (required)
            {
                BlockPointerCandidate("Coloca el equipo sobre una encimera, mesa o barra con espacio suficiente.");
                return;
            }
        }
        Vector3 surfacePoint;

        if (!TryGetPlacementSurfacePoint(
                out surfacePoint
            ))
        {
            BlockPointerCandidate("Apunta a una superficie de colocación.");
            return;
        }

        Vector3 nextPosition =
            surfacePoint +
            grabOffset;

        if (preserveOriginalWorldHeight)
        {
            nextPosition.y =
                originalWorldHeight;
        }

        if (useGridSnapping)
        {
            nextPosition.x =
                SnapValue(
                    nextPosition.x,
                    effectiveGridSize
                );

            nextPosition.z =
                SnapValue(
                    nextPosition.z,
                    effectiveGridSize
                );
        }

        if (placementSnapService != null &&
            placementSnapService.TryResolveSnap(
                activeMember,
                nextPosition,
                candidateRotation,
                IsAltModifierPressed(),
                out RestaurantPlacementSnapResult snapResult
            ))
        {
            candidatePosition =
                snapResult.RootPosition;

            candidateRotation =
                snapResult.RootRotation;
        }
        else
        {
            candidatePosition =
                nextPosition;
        }

        hasCandidatePose = true;
    }

    private void BlockPointerCandidate(string message)
    {
        if (!hasCandidatePose && lastValidationResult.UserMessage == message) return;
        hasCandidatePose = false;
        hasPublishedPreviewPose = false;
        placementSnapService?.ReleaseCurrentCapture();
        lastValidationResult = new RestaurantPlacementValidationResult(
            RestaurantPlacementValidationStatus.OutsideRegisteredAreas,
            activeMember, activeMember.GetComponent<RestaurantPlacementFootprint>(),
            null, null, null, null, RestaurantPlacementConflictType.None,
            RestaurantPlacementConstraintEvaluation.Invalid("pointer-surface", message, "Pointer has no placement surface."));
        PlacementValidationChanged?.Invoke(lastValidationResult);
        PublishMessage(message);
    }

    public bool TryPreviewActivePlacementAtWorldPose(
        Vector3 worldPosition,
        Quaternion worldRotation,
        out RestaurantPlacementValidationResult result,
        out RestaurantPlacementTransactionFailureReason
            failureReason)
    {
        result =
            default;

        failureReason =
            RestaurantPlacementTransactionFailureReason.None;

        if (activeMember == null ||
            transactionService == null ||
            !transactionService.HasActiveTransaction)
        {
            failureReason =
                RestaurantPlacementTransactionFailureReason
                    .NoActiveOperation;

            return false;
        }

        candidatePosition =
            worldPosition;

        candidateRotation =
            worldRotation;

        hasCandidatePose =
            true;

        hasPublishedPreviewPose =
            false;

        return TryPublishCandidatePose(
            true,
            out result,
            out failureReason
        );
    }

    private void PublishPreviewIfChanged()
    {
        if (TryPublishCandidatePose(
                false,
                out _,
                out RestaurantPlacementTransactionFailureReason
                    failureReason))
        {
            return;
        }

        if (failureReason ==
            RestaurantPlacementTransactionFailureReason.None)
        {
            return;
        }

        string message =
            "No se pudo actualizar la previsualización. " +
            "Motivo: " +
            failureReason +
            ".";

        PublishMessage(message);
        LogEvent(message);
    }

    private bool TryPublishCandidatePose(
        bool force,
        out RestaurantPlacementValidationResult result,
        out RestaurantPlacementTransactionFailureReason
            failureReason)
    {
        result =
            default;

        failureReason =
            RestaurantPlacementTransactionFailureReason.None;

        if (!hasCandidatePose ||
            activeMember == null)
        {
            failureReason =
                RestaurantPlacementTransactionFailureReason
                    .NoActiveOperation;

            return false;
        }

        if (transactionService == null)
        {
            failureReason =
                RestaurantPlacementTransactionFailureReason
                    .ValidationSystemUnavailable;

            return false;
        }

        if (!force &&
            hasPublishedPreviewPose &&
            ArePositionsEquivalent(
                candidatePosition,
                lastPublishedPosition
            ) &&
            AreRotationsEquivalent(
                candidateRotation,
                lastPublishedRotation
            ))
        {
            result =
                lastValidationResult;

            return true;
        }

        linkedGroupService?.PreparePreviewPose(
            activeMember,
            candidatePosition,
            candidateRotation
        );

        bool previewed =
            transactionService.TryPreviewPlacement(
                candidatePosition,
                candidateRotation,
                out result,
                out failureReason
            );

        if (!previewed)
        {
            placementSnapService?.SetCurrentSnapValidation(
                false
            );

            return false;
        }

        lastPublishedPosition =
            candidatePosition;

        lastPublishedRotation =
            candidateRotation;

        hasPublishedPreviewPose =
            true;

        lastValidationResult =
            result;

        PlacementValidationChanged?.Invoke(
            result
        );

        placementSnapService?.SetCurrentSnapValidation(
            result.IsValid
        );

        if (result.IsValid)
        {
            PublishMessage(
                "Posición válida."
            );
        }
        else
        {
            PublishMessage(
                BuildInvalidPlacementMessage(
                    result,
                    RestaurantPlacementTransactionFailureReason
                        .PlacementInvalid
                )
            );
        }

        return true;
    }

    private void CommitActivePlacement()
    {
        if (activeMember == null)
        {
            return;
        }

        RestaurantAreaMember memberBeingCommitted =
            activeMember;

        if (creationService != null &&
            creationService.HasActiveCreation)
        {
            bool creationCommitted =
                creationService.TryCommitActiveCreation(
                    out RestaurantPlaceableCreationResult
                        creationResult
                );

            lastValidationResult =
                creationResult.ValidationResult;

            PlacementValidationChanged?.Invoke(
                lastValidationResult
            );

            if (!creationCommitted)
            {
                string message = creationResult.ValidationResult.IsValid && !string.IsNullOrWhiteSpace(creationResult.Message)
                    ? creationResult.Message
                    : BuildInvalidPlacementMessage(creationResult.ValidationResult, creationResult.TransactionFailureReason);
                PublishMessage(message);
                placementFailureMessage = message;
                placementFailureUntil = Time.unscaledTime + 4f;

                LogEvent(
                    "Confirmación de creación rechazada. " + message + " " +
                    BuildPlacementDiagnosticMessage(
                        creationResult.ValidationResult,
                        creationResult.TransactionFailureReason,
                        creationResult.FailureReason.ToString(),
                        memberBeingCommitted
                    )
                );

                return;
            }

            string createdName =
                creationResult.Placeable != null
                    ? creationResult.Placeable.DisplayName
                    : memberBeingCommitted.name;

            linkedGroupService?.CompleteSession(
                memberBeingCommitted
            );

            ClearLocalPlacementState();

            PublishMessage(
                createdName +
                " creado correctamente."
            );

            LogEvent(
                "Creación confirmada para " +
                createdName +
                "."
            );

            return;
        }

        bool committed =
            transactionService.TryCommitPlacement(
                out RestaurantPlacementValidationResult result,
                out RestaurantPlacementTransactionFailureReason
                    failureReason
            );

        lastValidationResult =
            result;

        PlacementValidationChanged?.Invoke(
            result
        );

        if (!committed)
        {
            PublishMessage(
                BuildInvalidPlacementMessage(
                    result,
                    failureReason
                )
            );

            LogEvent(
                "Confirmación rechazada para " +
                memberBeingCommitted.name +
                ". " +
                BuildPlacementDiagnosticMessage(
                    result,
                    failureReason,
                    string.Empty,
                    memberBeingCommitted
                )
            );

            return;
        }

        linkedGroupService?.CompleteSession(
            memberBeingCommitted
        );

        ClearLocalPlacementState();

        PublishMessage(
            memberBeingCommitted.name +
            " colocado correctamente."
        );

        LogEvent(
            "Colocación confirmada para " +
            memberBeingCommitted.name +
            "."
        );
    }

    /// <summary>
    /// Busca bajo el cursor el objeto editable válido más próximo.
    ///
    /// Un raycast puede atravesar varios colliders. El suelo,
    /// elementos estructurales u otros colliders no editables no deben
    /// impedir seleccionar una mesa u otro artículo situado en el
    /// mismo rayo.
    ///
    /// Por ello se examinan todos los impactos recibidos y se escoge
    /// el RestaurantEditableObject más cercano, en lugar de escoger
    /// primero el collider más cercano y rechazar toda la selección
    /// cuando ese collider pertenece al suelo.
    /// </summary>
    private bool TryFindSelectableMemberUnderPointer(
        out RestaurantEditableObject editableObject,
        out RestaurantAreaMember member,
        out Vector3 selectedWorldPoint,
        out string rejectionReason
    )
    {
        editableObject = null;
        member = null;
        selectedWorldPoint = default;
        rejectionReason = string.Empty;

        Ray ray;

        if (!TryBuildPointerRay(
                out ray
            ))
        {
            rejectionReason =
                "No se pudo obtener la posición del puntero.";

            return false;
        }

        int hitCount =
            Physics.RaycastNonAlloc(
                ray,
                selectionHitBuffer,
                maximumRayDistance,
                selectableLayerMask,
                QueryTriggerInteraction.Ignore
            );

        if (hitCount <= 0)
        {
            rejectionReason =
                "No hay ningún objeto bajo el cursor.";

            return false;
        }

        RaycastHit nearestEditableHit =
            default;

        RestaurantEditableObject
            nearestEditableObject =
                null;

        float nearestEditableDistance =
            float.PositiveInfinity;

        RaycastHit nearestNonEditableHit =
            default;

        float nearestNonEditableDistance =
            float.PositiveInfinity;

        for (int index = 0;
             index < hitCount;
             index++)
        {
            RaycastHit hit =
                selectionHitBuffer[index];

            if (hit.collider == null)
            {
                continue;
            }

            RestaurantEditableObject
                candidateEditableObject =
                    hit.collider.GetComponentInParent<
                        RestaurantEditableObject
                    >();

            if (candidateEditableObject == null)
            {
                if (hit.distance <
                    nearestNonEditableDistance)
                {
                    nearestNonEditableDistance =
                        hit.distance;

                    nearestNonEditableHit =
                        hit;
                }

                continue;
            }

            if (hit.distance >=
                nearestEditableDistance)
            {
                continue;
            }

            nearestEditableDistance =
                hit.distance;

            nearestEditableHit =
                hit;

            nearestEditableObject =
                candidateEditableObject;
        }

        if (nearestEditableObject == null)
        {
            if (nearestNonEditableHit.collider != null)
            {
                rejectionReason =
                    nearestNonEditableHit
                        .collider
                        .gameObject
                        .name +
                    " no es un objeto editable.";
            }
            else
            {
                rejectionReason =
                    "No hay ningún objeto editable bajo el cursor.";
            }

            return false;
        }

        editableObject =
            nearestEditableObject;

        if (!editableObject.CanBeginEditing(
                out rejectionReason
            ))
        {
            editableObject = null;

            return false;
        }

        if (!editableObject.TryGetComponent(
                out member
            ))
        {
            rejectionReason =
                editableObject.name +
                " no tiene RestaurantAreaMember.";

            editableObject = null;

            return false;
        }

        if (!editableObject.TryGetComponent(
                out RestaurantPlacementFootprint _
            ))
        {
            rejectionReason =
                editableObject.name +
                " no tiene RestaurantPlacementFootprint.";

            editableObject = null;
            member = null;

            return false;
        }

        selectedWorldPoint =
            nearestEditableHit.point;

        return true;
    }

    /// <summary>
    /// Resuelve una posición inicial para una creación solicitada
    /// desde UI o desde las herramientas del Editor.
    ///
    /// Primero utiliza el puntero. Si el puntero está fuera de la
    /// vista de juego o no corta el suelo, utiliza el centro de la
    /// cámara para que la solicitud siga siendo determinista.
    /// </summary>
    private bool TryGetInitialCreationSurfacePoint(
        out Vector3 surfacePoint
    )
    {
        if (TryGetPlacementSurfacePoint(
                out surfacePoint
            ))
        {
            return true;
        }

        surfacePoint =
            default;

        if (interactionCamera == null)
        {
            return false;
        }

        Ray centerRay =
            interactionCamera.ViewportPointToRay(
                new Vector3(
                    0.5f,
                    0.5f,
                    0f
                )
            );

        int hitCount =
            Physics.RaycastNonAlloc(
                centerRay,
                surfaceHitBuffer,
                maximumRayDistance,
                placementSurfaceLayerMask,
                QueryTriggerInteraction.Ignore
            );

        float nearestDistance =
            float.PositiveInfinity;

        bool foundSurface =
            false;

        for (int index = 0;
             index < hitCount;
             index++)
        {
            RaycastHit hit =
                surfaceHitBuffer[index];

            if (hit.collider == null ||
                hit.distance >= nearestDistance)
            {
                continue;
            }

            nearestDistance =
                hit.distance;

            surfacePoint =
                hit.point;

            foundSurface =
                true;
        }

        return foundSurface;
    }

    private bool TryGetPlacementSurfacePoint(
        out Vector3 surfacePoint
    )
    {
        surfacePoint = default;

        Ray ray;

        if (!TryBuildPointerRay(
                out ray
            ))
        {
            return false;
        }

        int hitCount =
            Physics.RaycastNonAlloc(
                ray,
                surfaceHitBuffer,
                maximumRayDistance,
                placementSurfaceLayerMask,
                QueryTriggerInteraction.Ignore
            );

        float nearestDistance =
            float.PositiveInfinity;

        bool foundSurface = false;

        for (int index = 0;
             index < hitCount;
             index++)
        {
            RaycastHit hit =
                surfaceHitBuffer[index];

            if (hit.collider == null ||
                hit.distance >= nearestDistance)
            {
                continue;
            }

            if (IsColliderPartOfActiveMember(
                    hit.collider
                ))
            {
                continue;
            }

            nearestDistance =
                hit.distance;

            surfacePoint =
                hit.point;

            foundSurface =
                true;
        }

        return foundSurface;
    }

    private bool TryBuildPointerRay(
        out Ray ray
    )
    {
        ray = default;

        if (interactionCamera == null)
        {
            return false;
        }

        Mouse mouse =
            Mouse.current;

        if (mouse == null)
        {
            return false;
        }

        Vector2 pointerPosition =
            mouse.position.ReadValue();

        Vector3 screenPosition =
            new Vector3(
                pointerPosition.x,
                pointerPosition.y,
                0f
            );

        ray =
            interactionCamera.ScreenPointToRay(
                screenPosition
            );

        return true;
    }

    private bool IsColliderPartOfActiveMember(
        Collider candidateCollider
    )
    {
        if (candidateCollider == null ||
            activeMember == null)
        {
            return false;
        }

        Transform colliderTransform =
            candidateCollider.transform;

        return colliderTransform ==
                   activeMember.transform ||
               colliderTransform.IsChildOf(
                   activeMember.transform
               );
    }

    private static bool WasKeyPressedThisFrame(
        Key key
    )
    {
        Keyboard keyboard =
            Keyboard.current;

        if (keyboard == null ||
            key == Key.None)
        {
            return false;
        }

        return keyboard[key].wasPressedThisFrame;
    }

    /// <summary>
    /// Comprueba las teclas Control izquierda y derecha mediante
    /// el nuevo Input System.
    /// </summary>
    private static bool IsControlModifierPressed()
    {
        Keyboard keyboard =
            Keyboard.current;

        if (keyboard == null)
        {
            return false;
        }

        return keyboard.leftCtrlKey.isPressed ||
               keyboard.rightCtrlKey.isPressed;
    }

    private static bool IsAltModifierPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null &&
               (keyboard.leftAltKey.isPressed ||
                keyboard.rightAltKey.isPressed);
    }

    private static bool IsShiftModifierPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null &&
               (keyboard.leftShiftKey.isPressed ||
                keyboard.rightShiftKey.isPressed);
    }


    /// <summary>
    /// Indica si existe cualquier modificador de teclado activo.
    ///
    /// Se utiliza para separar de forma inequívoca las acciones
    /// simples del editor de los atajos compuestos.
    /// </summary>
    private static bool IsAnyKeyboardModifierPressed()
    {
        Keyboard keyboard =
            Keyboard.current;

        if (keyboard == null)
        {
            return false;
        }

        return
            keyboard.leftCtrlKey.isPressed ||
            keyboard.rightCtrlKey.isPressed ||
            keyboard.leftShiftKey.isPressed ||
            keyboard.rightShiftKey.isPressed ||
            keyboard.leftAltKey.isPressed ||
            keyboard.rightAltKey.isPressed;
    }

    private static bool WasMouseButtonPressedThisFrame(
        int buttonIndex
    )
    {
        Mouse mouse =
            Mouse.current;

        if (mouse == null)
        {
            return false;
        }

        switch (buttonIndex)
        {
            case 0:
                return
                    mouse.leftButton.wasPressedThisFrame;

            case 1:
                return
                    mouse.rightButton.wasPressedThisFrame;

            case 2:
                return
                    mouse.middleButton.wasPressedThisFrame;

            default:
                return false;
        }
    }

    private void CancelActivePlacementIfNeeded()
    {
        if (transactionService == null ||
            !transactionService.HasActiveTransaction)
        {
            return;
        }

        if (creationService != null &&
            creationService.HasActiveCreation)
        {
            creationService.TryCancelActiveCreation(
                out _
            );

            return;
        }

        transactionService.CancelPlacement();
    }

    private void ClearSelectionIfUnavailable()
    {
        if (selectedEditableObject == null ||
            selectedMember == null ||
            !selectedEditableObject.gameObject.activeInHierarchy)
        {
            ClearSelection();
        }
    }

    private void ClearLocalPlacementState()
    {
        placementSnapService?.EndSession();
        linkedGroupService?.ReleaseSession();

        activeMember = null;
        activeEditableObject = null;

        grabOffset = Vector3.zero;
        candidatePosition = Vector3.zero;
        candidateRotation = Quaternion.identity;

        originalWorldHeight = 0f;

        effectiveGridSize =
            Mathf.Max(
                0.01f,
                gridSize
            );

        effectiveRotationStepDegrees =
            Mathf.Clamp(
                rotationStepDegrees,
                1f,
                180f
            );

        hasCandidatePose = false;
        hasPublishedPreviewPose = false;

        lastPublishedPosition = Vector3.zero;
        lastPublishedRotation = Quaternion.identity;

        lastValidationResult = default;

        ActiveEditableObjectChanged?.Invoke(
            null
        );

        ActiveMemberChanged?.Invoke(
            null
        );
    }

    /// <summary>
    /// Construye un mensaje legible para rechazos del historial.
    /// </summary>
    private string BuildHistoryRejectionMessage(
        bool isRedo,
        RestaurantPlacementHistoryFailureReason
            failureReason,
        RestaurantPlacementValidationResult
            validationResult
    )
    {
        switch (failureReason)
        {
            case RestaurantPlacementHistoryFailureReason
                .NothingToUndo:

                return
                    "No hay ningún cambio que deshacer.";

            case RestaurantPlacementHistoryFailureReason
                .NothingToRedo:

                return
                    "No hay ningún cambio que rehacer.";

            case RestaurantPlacementHistoryFailureReason
                .PlacementOperationActive:

                return
                    "Confirma o cancela la colocación actual antes " +
                    "de utilizar el historial.";

            case RestaurantPlacementHistoryFailureReason
                .DestinationInvalid:

                return
                    "No se puede " +
                    (
                        isRedo
                            ? "rehacer"
                            : "deshacer"
                    ) +
                    " porque la posición de destino ya no es " +
                    "válida. Estado: " +
                    validationResult.Status +
                    ".";

            case RestaurantPlacementHistoryFailureReason
                .MemberUnavailable:

                return
                    "El objeto asociado al historial ya no está " +
                    "disponible.";

            case RestaurantPlacementHistoryFailureReason
                .ValidationSystemUnavailable:

                return
                    "No se puede validar la posición del historial.";

            case RestaurantPlacementHistoryFailureReason
                .TransactionSystemUnavailable:

                return
                    "El sistema transaccional de colocación no está " +
                    "disponible.";

            case RestaurantPlacementHistoryFailureReason
                .SnapshotInvalid:

            case RestaurantPlacementHistoryFailureReason
                .RestoreFailed:

                return
                    "No se pudo restaurar el estado guardado del " +
                    "objeto.";

            default:

                return
                    "No se pudo completar la operación de historial. " +
                    "Motivo: " +
                    failureReason +
                    ".";
        }
    }

    /// <summary>
    /// Construye un diagnóstico técnico completo para una colocación
    /// rechazada. El mismo formato puede alimentar posteriormente el
    /// panel contextual del modo edición y las herramientas de QA.
    /// </summary>
    private static string BuildPlacementDiagnosticMessage(
        RestaurantPlacementValidationResult result,
        RestaurantPlacementTransactionFailureReason
            transactionFailureReason,
        string operationFailureReason,
        RestaurantAreaMember member
    )
    {
        string areaName =
            result.CandidateArea != null
                ? result.CandidateArea.name
                : "None";

        string missingCapability =
            "None";

        if (result.MissingCapability != null)
        {
            missingCapability =
                !string.IsNullOrWhiteSpace(
                    result.MissingCapability.DisplayName
                )
                    ? result.MissingCapability.DisplayName
                    : (
                        !string.IsNullOrWhiteSpace(
                            result.MissingCapability.CapabilityId
                        )
                            ? result.MissingCapability.CapabilityId
                            : result.MissingCapability.name
                    );
        }

        string conflictingObject =
            "None";

        if (result.ConflictingFootprint != null)
        {
            conflictingObject =
                result.ConflictingFootprint.name;
        }
        else if (result.ConflictingObstacle != null)
        {
            conflictingObject =
                result.ConflictingObstacle.name;
        }

        Vector3 position =
            member != null
                ? member.transform.position
                : Vector3.zero;

        string operationFailure =
            string.IsNullOrWhiteSpace(
                operationFailureReason
            )
                ? "None"
                : operationFailureReason;

        string constraintRule =
            string.IsNullOrWhiteSpace(
                result.ConstraintEvaluation.RuleId
            )
                ? "None"
                : result.ConstraintEvaluation.RuleId;

        string constraintMessage =
            string.IsNullOrWhiteSpace(
                result.TechnicalMessage
            )
                ? "None"
                : result.TechnicalMessage;

        string relatedObject =
            result.RelatedObject != null
                ? result.RelatedObject.name
                : "None";

        return
            "Estado: " +
            result.Status +
            "; fallo de transacción: " +
            transactionFailureReason +
            "; fallo de operación: " +
            operationFailure +
            "; área candidata: " +
            areaName +
            "; capacidad ausente: " +
            missingCapability +
            "; conflicto: " +
            conflictingObject +
            "; tipo de conflicto: " +
            result.ConflictType +
            "; regla especializada: " +
            constraintRule +
            "; objeto relacionado: " +
            relatedObject +
            "; diagnóstico especializado: " +
            constraintMessage +
            "; posición: " +
            position.ToString("F3") +
            ".";
    }

    private string placementFailureMessage;
    private float placementFailureUntil;

    public string PlacementRejectionMessage => HasActivePlacement && !lastValidationResult.IsValid
        ? BuildInvalidPlacementMessage(lastValidationResult, RestaurantPlacementTransactionFailureReason.None)
        : !HasActivePlacement && Time.unscaledTime < placementFailureUntil ? placementFailureMessage : string.Empty;

    private string BuildInvalidPlacementMessage(
        RestaurantPlacementValidationResult result,
        RestaurantPlacementTransactionFailureReason
            failureReason
    )
    {
        if (!string.IsNullOrWhiteSpace(
                result.UserMessage
            ))
        {
            return result.UserMessage;
        }

        switch (result.Status)
        {
            case RestaurantPlacementValidationStatus
                .OutsideRegisteredAreas:

                return
                    "No se puede colocar el objeto fuera de " +
                    "las áreas registradas.";

            case RestaurantPlacementValidationStatus
                .MissingAreaDefinition:

                return
                    "El área seleccionada no tiene una " +
                    "definición válida.";

            case RestaurantPlacementValidationStatus
                .MissingRequiredCapability:

                return
                    "El área no admite este tipo de objeto.";

            case RestaurantPlacementValidationStatus
                .FootprintOutsideCandidateArea:

                return
                    "Parte del objeto queda fuera del área.";

            case RestaurantPlacementValidationStatus
                .PhysicalOverlap:

                return
                    "El objeto se solapa con otro elemento.";

            case RestaurantPlacementValidationStatus
                .MinimumClearanceViolation:

                return
                    "No se mantiene la separación mínima.";

            case RestaurantPlacementValidationStatus
                .PlacementConstraintViolation:

                return
                    "La posición incumple una regla funcional.";

            case RestaurantPlacementValidationStatus
                .SystemUnavailable:

                return
                    "El sistema de colocación no está disponible.";

            default:

                return
                    "No se puede confirmar la colocación. Motivo: " +
                    failureReason +
                    ".";
        }
    }

    private void PublishMessage(
        string message
    )
    {
        InteractionMessageChanged?.Invoke(
            message
        );
    }

    private void LogEvent(
        string message
    )
    {
        if (!logInteractionEvents)
        {
            return;
        }

        Debug.Log(
            message,
            this
        );
    }

    private bool IsPointerOverUserInterface()
    {
        bool eventSystemBlocked = EventSystem.current != null &&
                                  EventSystem.current.IsPointerOverGameObject();
        if (eventSystemBlocked) return true;
        return Mouse.current != null &&
               BistroBuilderRuntimePointerUiGuard.IsPointerBlocked(
                   Mouse.current.position.ReadValue());
    }

    private bool DependenciesAreAvailable()
    {
        return editModeService != null &&
               transactionService != null &&
               historyService != null &&
               creationService != null &&
               placementSnapService != null &&
               linkedGroupService != null &&
               interactionCamera != null;
    }

    private void CacheDependenciesIfNeeded()
    {
        if (editModeService == null)
        {
            TryGetComponent(
                out editModeService
            );
        }

        if (transactionService == null)
        {
            TryGetComponent(
                out transactionService
            );
        }

        if (historyService == null)
        {
            TryGetComponent(
                out historyService
            );
        }

        if (globalHistory == null)
        {
            globalHistory = FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>(
                FindObjectsInactive.Include);
        }

        if (editorV2SelectionCoordinator == null)
        {
            editorV2SelectionCoordinator =
                FindFirstObjectByType<
                    BistroBuilderEditorV2SelectionCoordinator>(
                        FindObjectsInactive.Include);
        }

        if (creationService == null)
        {
            TryGetComponent(
                out creationService
            );
        }

        if (placementSnapService == null)
        {
            TryGetComponent(
                out placementSnapService
            );
        }

        if (linkedGroupService == null)
        {
            TryGetComponent(
                out linkedGroupService
            );
        }

        if (interactionCamera == null)
        {
            interactionCamera =
                Camera.main;
        }
    }

    private void ValidateDependencies()
    {
        string controllerName =
            nameof(
                RestaurantEditInteractionController
            );

        if (editModeService == null)
        {
            Debug.LogError(
                controllerName +
                " necesita un " +
                nameof(RestaurantEditModeService) +
                ".",
                this
            );
        }

        if (transactionService == null)
        {
            Debug.LogError(
                controllerName +
                " necesita un " +
                nameof(
                    RestaurantPlacementTransactionService
                ) +
                ".",
                this
            );
        }

        if (historyService == null)
        {
            Debug.LogError(
                controllerName +
                " necesita un " +
                nameof(
                    RestaurantPlacementHistoryService
                ) +
                " para deshacer y rehacer.",
                this
            );
        }

        if (creationService == null)
        {
            Debug.LogError(
                controllerName +
                " necesita un " +
                nameof(
                    RestaurantPlaceableCreationService
                ) +
                " para crear artículos.",
                this
            );
        }

        if (placementSnapService == null)
        {
            Debug.LogError(
                controllerName +
                " necesita un " +
                nameof(RestaurantPlacementSnapService) +
                ".",
                this
            );
        }

        if (linkedGroupService == null)
        {
            Debug.LogError(
                controllerName +
                " necesita un " +
                nameof(RestaurantPlacementLinkedGroupService) +
                ".",
                this
            );
        }

        if (interactionCamera == null)
        {
            Debug.LogError(
                controllerName +
                " necesita una cámara de interacción.",
                this
            );
        }
    }

    private static float SnapValue(
        float value,
        float step
    )
    {
        if (step <= 0f)
        {
            return value;
        }

        return Mathf.Round(
                   value / step
               ) *
               step;
    }

    private static bool ArePositionsEquivalent(
        Vector3 first,
        Vector3 second
    )
    {
        const float tolerance = 0.0001f;

        return
            (
                first -
                second
            ).sqrMagnitude <=
            tolerance *
            tolerance;
    }

    private static bool AreRotationsEquivalent(
        Quaternion first,
        Quaternion second
    )
    {
        const float toleranceDegrees = 0.01f;

        return Quaternion.Angle(
            first,
            second
        ) <= toleranceDegrees;
    }

#if UNITY_EDITOR
    [ContextMenu(
        "Debug/Iniciar creación del artículo asignado"
    )]
    private void DebugBeginAssignedItemCreation()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning(
                "La creación de diagnóstico solo puede ejecutarse " +
                "durante Play.",
                this
            );

            return;
        }

        TryBeginPlaceableCreation(
            editorCreationTestDefinition
        );
    }

    private void Reset()
    {
        CacheDependenciesIfNeeded();
    }

    private void OnValidate()
    {
        CacheDependenciesIfNeeded();

        maximumRayDistance =
            Mathf.Max(
                1f,
                maximumRayDistance
            );

        gridSize =
            Mathf.Max(
                0.01f,
                gridSize
            );

        rotationStepDegrees =
            Mathf.Clamp(
                rotationStepDegrees,
                1f,
                180f
            );

        primaryMouseButton =
            Mathf.Clamp(
                primaryMouseButton,
                0,
                2
            );

        cancelMouseButton =
            Mathf.Clamp(
                cancelMouseButton,
                0,
                2
            );
    }
#endif
}
