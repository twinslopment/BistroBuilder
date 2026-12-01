using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Representa visualmente el movimiento de un camarero.
///
/// Traduce los estados operativos del camarero en desplazamientos
/// hacia mesas o cocina y notifica cuándo se alcanza el destino.
///
/// También resuelve correctamente las asignaciones cuyo destino
/// ya está alcanzado, evitando que una tarea quede bloqueada
/// esperando un movimiento de distancia cero.
/// </summary>
public sealed class WaiterMovementView : MonoBehaviour
{
    [Header("Referencias")]

    [SerializeField]
    private Waiter waiter;

    [SerializeField]
    private KitchenSystem kitchenSystem;

    [SerializeField]
    private BistroBuilderWaiterRoutingService routingService;

    [SerializeField]
    private BistroBuilderNavigationService navigationService;

    [SerializeField, Min(0.1f)]
    private float circulationRadius = 0.28f;

[Header("Movimiento")]

    [SerializeField, Min(0.1f)]
    private float movementSpeed = 2.5f;

    [SerializeField, Min(0.01f)]
    private float arrivalDistance = 0.05f;

    /// <summary>
    /// Se emite una sola vez cuando el camarero alcanza
    /// el destino correspondiente a su tarea actual.
    /// </summary>
    public event Action<WaiterMovementView> DestinationReached;

    public bool HasReachedDestination { get; private set; }

    /// <summary>
    /// Destino de la solicitud de movimiento actualmente activa.
    /// </summary>
    private Transform currentDestination;

    private bool isMoving;
    private bool useServiceMotion;
    private float serviceAcceleration = 1.7f;
    private float currentSpeed;
    private Transform contactApproach;
    private bool aligningContact;
    private Vector3 contactFacing;
    private float alignmentWaitStarted = -1f;
    public bool IsMoving => isMoving;
    public Transform CurrentDestination => currentDestination;

    public void ConfigureServiceMotion(float speed, float acceleration)
    {
        useServiceMotion = true;
        movementSpeed = Mathf.Max(0.1f, speed);
        serviceAcceleration = Mathf.Max(0.1f, acceleration);
    }

    public IEnumerator MoveToServicePoint(Transform destination, float timeoutSeconds = 30f)
    {
        if (destination == null) yield break;
        BeginMovement(destination);
        uint request = movementRequestVersion;
        float deadline = Time.time + Mathf.Max(1f, timeoutSeconds);
        while (isMoving && request == movementRequestVersion && Time.time < deadline) yield return null;
        if (isMoving && request == movementRequestVersion) ResetForRuntimeLoad();
    }

    public IEnumerator MoveToSurfaceContact(Vector3 contact, Renderer furniture)
    {
        if (furniture == null) yield break;
        Bounds bounds = furniture.bounds;
        // Leave room for the near-rim grip as the dish rises past shoulder height.
        // Standing directly against the pass puts that wrist inside the arm's minimum reach.
        float clearance = circulationRadius + .125f;
        // Se trabaja de frente al mueble con el objeto delante de la mano derecha (la bandeja va
        // en la izquierda): el cuerpo se desplaza HandSideOffset hacia la izquierda del objeto.
        // Antes el camarero quedaba con el plato a su izquierda, junto a la bandeja, y la mano
        // derecha tenia que cruzar por delante del cuerpo.
        const float HandSideOffset = .15f;
        var candidates = new List<Vector3>();
        var normals = new List<Vector3>();
        Vector3 SideNormal(int side) => side == 0 ? Vector3.right : side == 1 ? Vector3.left : side == 2 ? Vector3.forward : Vector3.back;
        Vector3 Candidate(int side, float along)
        {
            Vector3 n = SideNormal(side);
            Vector3 shift = -Vector3.Cross(Vector3.up, n) * HandSideOffset;
            Vector3 p = contact; p.y = transform.position.y;
            if (side < 2) { p.x = side == 0 ? bounds.min.x - clearance : bounds.max.x + clearance; p.z = Mathf.Clamp(along + shift.z, bounds.min.z, bounds.max.z); }
            else { p.z = side == 2 ? bounds.min.z - clearance : bounds.max.z + clearance; p.x = Mathf.Clamp(along + shift.x, bounds.min.x, bounds.max.x); }
            return p;
        }
        // Junto al comensal: de frente o al lado de su silla (+-0,22 / +-0,44 / +-0,60 m), nunca a
        // mas de 0,82 m del punto de servicio. Los comensales sentados son obstaculo (Navigation).
        float[] offsets = { 0f, .22f, -.22f, .44f, -.44f, .60f, -.60f };
        for (int side = 0; side < 4; side++)
            foreach (float offset in offsets)
            {
                Vector3 p = Candidate(side, (side < 2 ? contact.z : contact.x) + offset);
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(contact.x, contact.z)) <= .82f) { candidates.Add(p); normals.Add(SideNormal(side)); }
            }
        Vector3 selected = transform.position; Vector3 selectedNormal = Vector3.zero; float best = float.PositiveInfinity;
        var route = new List<Vector3>();
        int withoutRoute = 0, withoutReturn = 0, occupied = 0, routeQueries = 0;
        var searchClock = System.Diagnostics.Stopwatch.StartNew();
        float Score(Vector3 candidate) => Vector3.Distance(transform.position, candidate) +
            4f * Vector2.Distance(new Vector2(candidate.x, candidate.z), new Vector2(contact.x, contact.z));
        // La puntuacion no depende de la ruta: se ordenan los candidatos de mejor a peor y se
        // valida (ruta + vuelta a cocina) solo hasta encontrar el primero valido. Antes se
        // calculaban 2 rutas por cada candidato (hasta ~60 en el mismo frame): tirones visibles.
        bool allowSeated = false;
        var allCandidates = new List<Vector3>();
        var allNormals = new List<Vector3>();
        void EvaluateBestFirst()
        {
            allCandidates.AddRange(candidates); allNormals.AddRange(normals);
            var order = new List<int>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++) order.Add(i);
            order.Sort((a, b) => Score(candidates[a]).CompareTo(Score(candidates[b])));
            foreach (int i in order)
            {
                Evaluate(candidates[i], normals[i]);
                if (!float.IsPositiveInfinity(best)) return;
            }
        }
        void Evaluate(Vector3 candidate, Vector3 normal)
        {
            if (navigationService != null && !navigationService.IsStandPointFree(GetNavigationOwnerId(), candidate, circulationRadius, allowSeated)) { occupied++; return; }
            routeQueries++;
            if (navigationService != null && !navigationService.TryBuildRoute(GetNavigationOwnerId(), BistroBuilderNavigationAgentMask.Waiter, transform.position, candidate, circulationRadius, route, out _, out _)) { withoutRoute++; return; }
            if (!CanReturnToKitchenFrom(candidate)) { withoutReturn++; return; }
            float score = Score(candidate);
            if (score < best) { selected = candidate; selectedNormal = normal; best = score; }
        }
        EvaluateBestFirst();
        int nearCandidates = candidates.Count;
        if (float.IsPositiveInfinity(best))
        {
            // Las sillas suelen ocupar justo los puntos frente al cubierto: se prueba todo el contorno
            // del mueble (cada 0,3 m) hasta 1,3 m del punto de contacto.
            candidates.Clear(); normals.Clear();
            for (int side = 0; side < 4; side++)
            {
                float edgeFrom = side < 2 ? bounds.min.z : bounds.min.x, edgeTo = side < 2 ? bounds.max.z : bounds.max.x;
                for (float along = edgeFrom; along <= edgeTo + .001f; along += .3f)
                {
                    Vector3 p = Candidate(side, along);
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(contact.x, contact.z)) <= 1.3f) { candidates.Add(p); normals.Add(SideNormal(side)); }
                }
            }
            EvaluateBestFirst();
        }
        if (float.IsPositiveInfinity(best) && occupied > 0 && navigationService != null)
        {
            // Mesa llena y comensales muy juntos: en vez de no servir, se elige el hueco con mas
            // espacio entre comensales (lo que haria un camarero real, inclinandose entre dos sillas).
            // Otro camarero de pie o en camino sigue siendo un bloqueo absoluto.
            allowSeated = true;
            var order = new List<int>(allCandidates.Count);
            for (int i = 0; i < allCandidates.Count; i++) order.Add(i);
            order.Sort((a, b) => navigationService.SeatedClearance(allCandidates[b], circulationRadius)
                .CompareTo(navigationService.SeatedClearance(allCandidates[a], circulationRadius)));
            foreach (int i in order)
            {
                Evaluate(allCandidates[i], allNormals[i]);
                if (!float.IsPositiveInfinity(best))
                {
                    Debug.LogWarning("Contacto de servicio entre comensales muy juntos: se sirve desde el hueco mas amplio (" +
                        (navigationService.SeatedClearance(selected, circulationRadius) * 100f).ToString("0") + " cm de holgura).", this);
                    break;
                }
            }
        }
        searchClock.Stop();
        if (searchClock.Elapsed.TotalMilliseconds > 8.0)
            Debug.Log("[COSTE] Camarero " + (waiter != null ? waiter.WaiterId.ToString() : "?") + ": punto de servicio en " +
                searchClock.Elapsed.TotalMilliseconds.ToString("0") + " ms (" + routeQueries + " consultas de ruta).", this);
        HasReachedDestination = false;
        if (float.IsPositiveInfinity(best))
        {
            float here = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(contact.x, contact.z));
            string detail = furniture.name + ": " + nearCandidates + " puntos cercanos y " + candidates.Count + " del contorno, " +
                withoutRoute + " sin ruta, " + withoutReturn + " sin vuelta a cocina, " + occupied + " ocupados por otro; camarero a " + here.ToString("0.00") + " m del contacto";
            if (here <= 1.4f)
            {
                Debug.LogWarning("Contacto de servicio en " + detail + ". Se atiende desde la posicion actual.", this);
                Vector3 facing = contact - transform.position; facing.y = 0f;
                if (facing.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(facing.normalized);
                HasReachedDestination = true;
                yield break;
            }
            Debug.LogWarning("Contacto de servicio sin punto alcanzable en " + detail + ".", this);
            yield break;
        }
        if (contactApproach == null) { contactApproach = new GameObject("BB_ServiceContactApproach").transform; contactApproach.SetParent(furniture.transform, true); }
        else contactApproach.SetParent(furniture.transform, true);
        // De frente al mueble (perpendicular a su borde), no girado hacia el plato.
        contactFacing = selectedNormal.sqrMagnitude > .5f ? selectedNormal : contact - selected; contactFacing.y = 0f;
        contactApproach.SetPositionAndRotation(selected, Quaternion.LookRotation(contactFacing.normalized));
        aligningContact = true;
        try { yield return MoveToServicePoint(contactApproach); }
        finally { aligningContact = false; }
    }
    private readonly List<Vector3> routePoints = new List<Vector3>(16);
    private int currentRouteIndex;
    private Vector3 reservedArrivalPosition;
    private bool hasReservedArrival;
    private float blockedSince = -1f;
    private int plannedNavigationRevision;
    public BistroBuilderWaiterRouteKind CurrentRouteKind =>
        routingService != null ? routingService.LastRouteKind : BistroBuilderWaiterRouteKind.DirectFallback;

    /// <summary>
    /// Corrutina utilizada cuando el camarero ya está dentro
    /// de la distancia de llegada al recibir una nueva tarea.
    ///
    /// La notificación se retrasa un frame para que el sistema
    /// de tareas termine primero de registrar la asignación.
    /// </summary>
    private Coroutine deferredArrivalRoutine;

    /// <summary>
    /// Identificador interno de la solicitud de movimiento.
    ///
    /// Permite descartar una llegada diferida si, antes de ejecutarse,
    /// el camarero ha recibido otro destino.
    /// </summary>
    private uint movementRequestVersion;

    private void Awake()
    {
        if (waiter == null)
        {
            waiter = GetComponent<Waiter>();
        }
        if (routingService == null)
        {
            routingService = FindFirstObjectByType<BistroBuilderWaiterRoutingService>();
        }
        if (navigationService == null)
        {
            navigationService = FindFirstObjectByType<BistroBuilderNavigationService>();
        }
    }

    private void OnEnable()
    {
        if (waiter == null)
        {
            Debug.LogError(
                "WaiterMovementView necesita una referencia a Waiter.",
                this
            );

            enabled = false;
            return;
        }

        waiter.StateChanged += HandleWaiterStateChanged;
    }

    private void OnDisable()
    {
        if (waiter != null)
        {
            waiter.StateChanged -= HandleWaiterStateChanged;
        }

        CancelDeferredArrival();

        currentDestination = null;
        isMoving = false;
        HasReachedDestination = false;

        movementRequestVersion++;
        navigationService?.CancelNavigation(GetNavigationOwnerId());
        navigationService?.RemoveAgentPresence(GetNavigationOwnerId());
        inPassQueue = false; passQueueWaiting = false; passQueueHolding = false; passQueuePending = false;
        hasReservedArrival = false;
        blockedSince = -1f;
    }

    private void Update()
    {
        long __perf = BistroBuilderPerfProbe.Begin();
        try
        {
        string ownerId = GetNavigationOwnerId();
        if (navigationService != null)
        {
            navigationService.UpdateAgentPresence(
                ownerId,
                BistroBuilderNavigationAgentMask.Waiter,
                transform.position,
                circulationRadius,
                0);
            navigationService.ReportNavigationPosition(ownerId, transform.position);
        }

        if (!isMoving || currentDestination == null) return;

        if ((passQueueWaiting || passQueuePending) && TickPassQueue(ownerId)) return;

        if (!EnsureScheduledRouteReady(ownerId)) return;

        if (navigationService != null &&
            plannedNavigationRevision != navigationService.Revision)
            ReplanCurrentRoute(BistroBuilderNavigationReplanLevel.RouteSuffixRepair);

        Vector3 movementTarget = currentRouteIndex < routePoints.Count
            ? routePoints[currentRouteIndex]
            : GetArrivalPosition();

        float stepSpeed = movementSpeed;
        if (useServiceMotion)
        {
            float distance = Vector3.Distance(transform.position, GetArrivalPosition());
            float stoppingSpeed = Mathf.Sqrt(2f * serviceAcceleration * Mathf.Max(0f, distance - arrivalDistance * 0.5f));
            currentSpeed = Mathf.MoveTowards(currentSpeed, Mathf.Min(movementSpeed, stoppingSpeed), serviceAcceleration * Time.deltaTime);
            stepSpeed = Mathf.Max(0.025f, currentSpeed);
            Vector3 facing = distance <= arrivalDistance * 2f ? ArrivalFacing() : movementTarget - transform.position;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), 240f * Time.deltaTime);
        }

        Vector3 proposed = transform.position;
        BistroBuilderNavigationLocalMoveDecision decision = default;
        bool canMove = navigationService == null ||
            navigationService.TryResolveMovementStep(
                ownerId,
                BistroBuilderNavigationAgentMask.Waiter,
                transform.position,
                movementTarget,
                stepSpeed,
                circulationRadius,
                0,
                Time.deltaTime,
                out proposed,
                out decision);

        if (navigationService == null)
        {
            proposed = Vector3.MoveTowards(
                transform.position,
                movementTarget,
                stepSpeed * Time.deltaTime);
            decision = default;
            canMove = true;
        }

        if (!canMove)
        {
            if (blockedSince < 0f) blockedSince = Time.unscaledTime;
            BistroBuilderNavigationWaitingReason reason =
                decision.waitingReason == BistroBuilderNavigationWaitingReason.None
                    ? BistroBuilderNavigationWaitingReason.Yield
                    : decision.waitingReason;
            navigationService?.ReportNavigationPosition(
                ownerId,
                transform.position,
                reason,
                decision.yieldingTo);

            if (navigationService != null &&
                navigationService.TryGetNavigationTrace(
                    ownerId,
                    out BistroBuilderNavigationDecisionTrace trace))
            {
                if (trace.recoveryStage ==
                    BistroBuilderNavigationRecoveryStage.FullReplan)
                    ReplanCurrentRoute(BistroBuilderNavigationReplanLevel.FullReplan);
                else if (trace.recoveryStage ==
                         BistroBuilderNavigationRecoveryStage.CorridorRepair)
                    ReplanCurrentRoute(BistroBuilderNavigationReplanLevel.CorridorRepair);
            }

            navigationService?.RefreshDestination(ownerId);
            return;
        }

        blockedSince = -1f;
        transform.position = proposed;
        navigationService?.ReportNavigationPosition(ownerId, transform.position);
        navigationService?.RefreshDestination(ownerId);

        if ((transform.position - movementTarget).sqrMagnitude <=
            arrivalDistance * arrivalDistance &&
            currentRouteIndex < routePoints.Count - 1)
            currentRouteIndex++;

        TryCompleteCurrentMovement();
            }
        finally { BistroBuilderPerfProbe.End("Camareros: movimiento", __perf); }
    }
    /// <summary>
    /// Traduce los estados de desplazamiento del camarero
    /// en destinos físicos de la escena.
    ///
    /// Los estados que no implican movimiento se ignoran.
    /// No se cancela aquí un movimiento previo porque los eventos
    /// de estado pueden producir asignaciones anidadas durante
    /// el cambio del camarero a Idle.
    /// </summary>
    private void HandleWaiterStateChanged(
        Waiter changedWaiter,
        WaiterState newState
    )
    {
        Transform destination = newState switch
        {
            WaiterState.WalkingToTable =>
                GetTableServicePoint(changedWaiter),

            WaiterState.WalkingToKitchen =>
                GetKitchenPickupPoint(),

            WaiterState.WalkingToServeTable =>
                GetAssignedServicePoint(changedWaiter),

            WaiterState.WalkingToBill =>
                GetTableServicePoint(changedWaiter),

            WaiterState.WalkingToCleanTable =>
                GetTableServicePoint(changedWaiter),

            WaiterState.WalkingToBar =>
                GetAssignedServicePoint(changedWaiter),

            WaiterState.WalkingToBarBill =>
                GetAssignedServicePoint(changedWaiter),

            _ => null
        };

        if (destination == null)
        {
            if (newState == WaiterState.Idle && useServiceMotion) navigationService?.ReleaseDestination(GetNavigationOwnerId());
            if (newState == WaiterState.Idle) ScheduleIdleRelocationAwayFromPass();
            return;
        }

        BeginMovement(destination);
    }

    /// <summary>
    /// Obtiene el punto de servicio del destino operativo asignado. Puede ser
    /// una mesa o una plaza de barra y nunca depende de una mesa proxy.
    /// </summary>
    private Transform GetAssignedServicePoint(Waiter changedWaiter)
    {
        if (changedWaiter == null)
        {
            return null;
        }

        Transform destination = changedWaiter.AssignedWaiterServicePoint;

        if (destination != null)
        {
            return changedWaiter.AssignedTable != null
                ? ResolveReachableServicePoint(destination, changedWaiter.AssignedTable.transform)
                : destination;
        }

        Debug.LogError(
            "El camarero " + changedWaiter.WaiterId +
            " no tiene un punto de servicio operativo asignado.",
            this
        );

        return null;
    }

    /// <summary>
    /// Obtiene el punto de servicio de la mesa
    /// actualmente asignada al camarero.
    /// </summary>
    private Transform GetTableServicePoint(
        Waiter changedWaiter
    )
    {
        RestaurantTable assignedTable =
            changedWaiter.AssignedTable;

        if (assignedTable == null)
        {
            Debug.LogError(
                $"El camarero {changedWaiter.WaiterId} " +
                "no tiene mesa asignada.",
                this
            );

            return null;
        }

        if (assignedTable.WaiterServicePoint == null)
        {
            Debug.LogError(
                $"La mesa {assignedTable.TableId} " +
                "no tiene WaiterServicePoint.",
                assignedTable
            );

            return null;
        }

        return ResolveReachableServicePoint(assignedTable.WaiterServicePoint, assignedTable.transform);
    }

    /// <summary>
    /// Obtiene el punto de recogida de comandas de cocina.
    /// </summary>
    private Transform GetKitchenPickupPoint()
    {
        // Una ronda 367G puede proceder de una cocina distinta de la
        // referencia provisional instalada en este componente. La ronda
        // activa es la autoridad del punto de recogida.
        KitchenSystem activeKitchen =
            waiter != null && waiter.AssignedDeliveryRun != null
                ? waiter.AssignedDeliveryRun.SourceKitchen
                : kitchenSystem;

        if (activeKitchen == null)
        {
            Debug.LogError(
                "WaiterMovementView necesita una cocina de origen " +
                "para ir al punto de recogida.",
                this
            );

            return null;
        }

        if (activeKitchen.PickupPoint == null)
        {
            Debug.LogError(
                "KitchenSystem no tiene PickupPoint asignado.",
                activeKitchen
            );

            return null;
        }

        return ResolveKitchenPickupFloorApproach(activeKitchen.PickupPoint);
    }

    private Transform kitchenPickupFloorApproach;

    /// <summary>
    /// El PickupPoint de cocina esta a la altura del mueble (para que la
    /// comida se vea apoyada en la encimera), no a la altura de paso de
    /// un personaje. Caminar literalmente hasta esa Transform deja al
    /// camarero con los pies a la altura de la encimera en vez de en el
    /// suelo (bug real, detectado el 18/11/2026: los camareros quedaban
    /// flotando/plantados junto a la cocina sin completar la recogida).
    /// Aqui se resuelve un punto de aproximacion en la misma columna XZ
    /// pero proyectado al suelo, para que la navegacion deje al camarero
    /// de pie junto al mueble y no a la altura de la encimera.
    /// </summary>
    private readonly List<Vector3> probeRoute = new List<Vector3>(32);
    private readonly Dictionary<Transform, Transform> servicePointProxies = new Dictionary<Transform, Transform>();
    private readonly HashSet<Transform> reportedTrapServicePoints = new HashSet<Transform>();
    private Coroutine idleRelocationRoutine;
    private Transform idleSpot;

    // Cola del pase (autoridad: BistroBuilderNavigationService.ServiceOccupancy).
    private const string PassQueueId = "kitchen.pass";
    private bool inPassQueue;
    private bool passQueueWaiting;
    private bool passQueueHolding;
    private Vector3 passQueueSlot;
    private bool passQueuePending;
    private Transform trayStation;
    // Se entra en la cola al llegar cerca del pase: el turno es de quien esta alli, no de quien
    // lo pidio desde la otra punta de la sala.
    private const float PassQueueJoinRadius = 3.5f;

    /// <summary>
    /// Devuelve true si desde <paramref name="from"/> existe una ruta normal de vuelta al pase de
    /// cocina. Un punto que solo se alcanza "de entrada" (por ejemplo pegado o al otro lado de una
    /// pared de la terraza) deja al camarero atrapado: el log mostraba camareros parados para
    /// siempre en (10.05, 0, -3.65), junto a la mesa 1010, con estado WalkingToKitchen y sin ruta.
    /// </summary>
    private bool CanReturnToKitchenFrom(Vector3 from)
    {
        if (navigationService == null) return true;
        KitchenSystem kitchen = kitchenSystem != null ? kitchenSystem : FindFirstObjectByType<KitchenSystem>();
        if (kitchen == null || kitchen.PickupPoint == null) return true;
        Vector3 pass = ResolveKitchenPickupFloorApproach(kitchen.PickupPoint).position;
        if (Vector2.Distance(new Vector2(from.x, from.z), new Vector2(pass.x, pass.z)) < 0.05f) return true;
        return navigationService.TryBuildRoute(GetNavigationOwnerId() + ":probe", BistroBuilderNavigationAgentMask.Waiter,
            from, pass, circulationRadius, probeRoute, out _, out _);
    }

    private Transform ResolveReachableServicePoint(Transform servicePoint, Transform tableTransform)
    {
        if (servicePoint == null || tableTransform == null) return servicePoint;
        if (navigationService != null && !navigationService.IsStandPointFree(GetNavigationOwnerId(),
                servicePoint.position, circulationRadius, ignoreSeated: true))
        {
            Transform alternative = ResolveUnoccupiedTablePoint(servicePoint, tableTransform);
            if (alternative != null) return alternative;
        }
        if (CanReturnToKitchenFrom(servicePoint.position)) return servicePoint;

        Vector3 center = tableTransform.position;
        Vector3 mirrored = new Vector3(2f * center.x - servicePoint.position.x, servicePoint.position.y, 2f * center.z - servicePoint.position.z);
        if (!CanReturnToKitchenFrom(mirrored))
        {
            if (reportedTrapServicePoints.Add(servicePoint))
                Debug.LogWarning("Punto de servicio sin ruta de vuelta en " + servicePoint.position +
                    " (mesa en " + center + ") y tampoco hay alternativa en el lado opuesto.", this);
            return servicePoint;
        }

        if (reportedTrapServicePoints.Add(servicePoint))
            Debug.LogWarning("Punto de servicio " + servicePoint.position + " sin ruta de vuelta (fuera de la zona transitable); " +
                "se atiende la mesa desde el lado opuesto " + mirrored + ".", this);
        return SetServicePointProxy(servicePoint, center, mirrored);
    }

    private Transform ResolveUnoccupiedTablePoint(Transform servicePoint, Transform table)
    {
        Vector3 center = table.position;
        Vector3 offset = servicePoint.position - center;
        Vector3 lateral = Vector3.Cross(Vector3.up, offset);
        string ownerId = GetNavigationOwnerId();
        // A waiter from the previous shift can still stand at the authored
        // service point. Select another side using the regular navigation.
        foreach (Vector3 direction in new[] { -offset, lateral, -lateral })
        {
            Vector3 candidate = center + direction;
            candidate.y = servicePoint.position.y;
            if (!navigationService.IsStandPointFree(ownerId, candidate, circulationRadius) ||
                !navigationService.TryBuildRoute(ownerId + ":probe", BistroBuilderNavigationAgentMask.Waiter,
                    transform.position, candidate, circulationRadius, probeRoute, out _, out _) ||
                !CanReturnToKitchenFrom(candidate)) continue;
            Debug.Log($"Camarero {waiter.WaiterId}: {waiter.CurrentState} desde un punto libre de la mesa {waiter.AssignedTable.TableId}.", this);
            return SetServicePointProxy(servicePoint, center, candidate);
        }
        return null;
    }

    private Transform SetServicePointProxy(Transform servicePoint, Vector3 center, Vector3 position)
    {
        if (!servicePointProxies.TryGetValue(servicePoint, out Transform proxy) || proxy == null)
        {
            proxy = new GameObject("BB_ServicePointReachable_" + servicePoint.GetInstanceID()).transform;
            servicePointProxies[servicePoint] = proxy;
        }
        Vector3 facing = center - position;
        facing.y = 0f;
        proxy.SetPositionAndRotation(position, facing.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(facing) : servicePoint.rotation);
        return proxy;
    }

    private Transform lastRescueDestination;
    private int rescueAttempts;

    /// <summary>
    /// Un camarero que queda dentro de la huella de un mueble (log: camarero 1 parado para siempre en
    /// (-0.32, 0, 2.45), dentro de la barra) no obtiene ninguna ruta y se quedaba congelado. Se busca
    /// el punto libre mas cercano (hasta 1.6 m) desde el que si hay ruta al destino, se le saca alli
    /// y se reintenta el movimiento. Maximo dos rescates por destino para no entrar en bucle.
    /// </summary>
    private const bool EnableTrappedRescue = false;

    private bool TryRescueFromTrappedPosition(Transform destination)
    {
        if (navigationService == null || destination == null) return false;
        if (lastRescueDestination != destination) { lastRescueDestination = destination; rescueAttempts = 0; }
        if (rescueAttempts >= 2) return false;
        rescueAttempts++;

        Vector3 origin = transform.position;
        for (float r = 0.4f; r <= 1.61f; r += 0.4f)
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                Vector3 candidate = origin + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                if (!navigationService.TryBuildRoute(GetNavigationOwnerId() + ":probe", BistroBuilderNavigationAgentMask.Waiter,
                        candidate, destination.position, circulationRadius, probeRoute, out _, out _))
                    continue;
                Debug.LogWarning("Camarero " + (waiter != null ? waiter.WaiterId.ToString() : "?") + ": atrapado en " + origin +
                    " sin ruta a " + destination.name + "; se le recoloca en " + candidate + " y se reintenta.", this);
                navigationService.CancelNavigation(GetNavigationOwnerId());
                transform.position = candidate;
                navigationService.ReportNavigationPosition(GetNavigationOwnerId(), candidate);
                BeginMovement(destination);
                return true;
            }
        return false;
    }

    private void ScheduleIdleRelocationAwayFromPass()
    {
        if (!isActiveAndEnabled) return;
        if (idleRelocationRoutine != null) StopCoroutine(idleRelocationRoutine);
        idleRelocationRoutine = StartCoroutine(RelocateIdleAwayFromPass());
    }

    /// <summary>
    /// Un camarero que se queda libre de pie en el punto de recogida ocupa el volumen espacial
    /// del pase (BBSIS) y todos los demas reciben "Conflicto espacial con lease activo" al intentar
    /// recoger (log del 18/11/2026: un unico plato servido en toda la partida). Al quedar libre
    /// cerca del pase, se aparta unos pasos hacia la sala, cada uno a su hueco.
    /// </summary>
    private IEnumerator RelocateIdleAwayFromPass()
    {
        // Se espera un poco: el cambio a Idle suele ir seguido de una nueva asignacion inmediata.
        yield return new WaitForSeconds(0.35f);
        idleRelocationRoutine = null;
        if (waiter == null || waiter.CurrentState != WaiterState.Idle || isMoving) yield break;
        // Sigue libre tras la espera: ya no necesita el pase.
        LeavePassQueue();
        KitchenSystem kitchen = kitchenSystem != null ? kitchenSystem : FindFirstObjectByType<KitchenSystem>();
        if (kitchen == null || kitchen.PickupPoint == null) yield break;

        Vector3 pass = ResolveKitchenPickupFloorApproach(kitchen.PickupPoint).position;
        Vector3 offset = transform.position - pass; offset.y = 0f;
        if (offset.magnitude > 1.6f) yield break;

        Vector3 away = new Vector3(-pass.x, 0f, -pass.z);
        if (away.sqrMagnitude < 0.01f) { away = -kitchen.PickupPoint.forward; away.y = 0f; }
        if (away.sqrMagnitude < 0.01f) away = Vector3.back;
        away.Normalize();
        Vector3 lateral = Vector3.Cross(Vector3.up, away);
        Vector3 spot = pass + WaitingSpotOffset(away, lateral);
        spot.y = transform.position.y;

        if (navigationService != null && !navigationService.TryBuildRoute(GetNavigationOwnerId() + ":probe",
                BistroBuilderNavigationAgentMask.Waiter, transform.position, spot, circulationRadius, probeRoute, out _, out _))
            yield break;
        if (waiter.CurrentState != WaiterState.Idle || isMoving) yield break;

        if (idleSpot == null) idleSpot = new GameObject("BB_WaiterIdleSpot_" + waiter.WaiterId).transform;
        idleSpot.SetPositionAndRotation(spot, Quaternion.LookRotation(-away));
        BeginMovement(idleSpot);
    }

    public Transform GetKitchenPickupFloorApproach(Transform pickupPoint)
    {
        return pickupPoint == null ? null : ResolveKitchenPickupFloorApproach(pickupPoint);
    }

    private Transform ResolveKitchenPickupFloorApproach(Transform target)
    {
        // Se toma el impacto MAS BAJO bajo la columna del punto (el suelo), no el primero:
        // el primero puede ser una encimera, un plato u otro camarero parado ahi mismo.
        float groundY = target.position.y;
        bool foundGround = false;
        foreach (RaycastHit hit in Physics.RaycastAll(target.position + Vector3.up * 2f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null && hit.collider.GetComponentInParent<Waiter>() != null) continue;
            if (!foundGround || hit.point.y < groundY) { groundY = hit.point.y; foundGround = true; }
        }

        Vector3 floorPosition = new Vector3(target.position.x, groundY, target.position.z);

        if (kitchenPickupFloorApproach == null)
            kitchenPickupFloorApproach = new GameObject("BB_KitchenPickupFloorApproach").transform;

        kitchenPickupFloorApproach.SetPositionAndRotation(floorPosition, target.rotation);
        return kitchenPickupFloorApproach;
    }

    /// <summary>
    /// Inicia una nueva solicitud de movimiento.
    ///
    /// Si el camarero ya está en el destino, programa la llegada
    /// para el siguiente frame en lugar de dejarla depender
    /// exclusivamente del desplazamiento visual.
    /// </summary>
    private void BeginMovement(
        Transform destination
    )
    {
        CancelDeferredArrival();
        currentDestination = destination;
        routePoints.Clear();
        currentRouteIndex = 0;
        navigationService?.CancelNavigation(GetNavigationOwnerId());
        HasReachedDestination = false;
        isMoving = true;
        blockedSince = -1f;
        hasReservedArrival = false;
        alignmentWaitStarted = -1f;

        bool toPass = destination == kitchenPickupFloorApproach;
        // Dejar la bandeja vacia no necesita el pase (StowTray no transfiere nada en el pase):
        // se deja en la zona de espera junto a la cocina, sin coger turno. En la prueba 20261120a
        // un camarero espero 30 s en la cola solo para guardar la bandeja y acabo por timeout.
        if (toPass && waiter != null && waiter.CurrentState != WaiterState.WalkingToKitchen &&
            waiter.CurrentState != WaiterState.WaitingForDish)
        {
            destination = TrayStation(destination);
            currentDestination = destination;
            toPass = false;
        }
        Vector3 target = destination.position;
        if (!toPass && destination != contactApproach) LeavePassQueue();
        passQueueWaiting = false;
        passQueueHolding = false;
        passQueuePending = false;
        bool reserveArrival = true;
        if (toPass && navigationService != null)
        {
            string queueOwner = GetNavigationOwnerId();
            Vector3 flat = transform.position - destination.position; flat.y = 0f;
            if (!inPassQueue && flat.magnitude > PassQueueJoinRadius)
            {
                // Aun lejos: camina hacia el pase sin reservarlo; al entrar en el radio coge turno.
                passQueuePending = true;
                reserveArrival = false;
            }
            else
            {
                inPassQueue = true;
                if (navigationService.JoinServiceQueue(PassQueueId, queueOwner) > 0 &&
                    navigationService.TryResolveServiceQueueSlot(PassQueueId, queueOwner, destination.position,
                        PassAwayDirection(destination), BistroBuilderNavigationAgentMask.Waiter, circulationRadius, out Vector3 slot))
                {
                    passQueueWaiting = true;
                    passQueueSlot = slot;
                    target = slot;
                }
            }
        }
        if (navigationService != null && reserveArrival)
        {
            if (useServiceMotion) navigationService.ReleaseDestination(GetNavigationOwnerId());
            hasReservedArrival = navigationService.TryReserveDestination(
                GetNavigationOwnerId(),
                BistroBuilderNavigationAgentMask.Waiter,
                target,
                circulationRadius,
                0,
                out reservedArrivalPosition);
            if (hasReservedArrival) target = reservedArrivalPosition;
        }
        RebuildRouteTo(target);
        movementRequestVersion++;

        if (!IsWithinArrivalDistance(destination)) return;
        uint requestedVersion = movementRequestVersion;
        deferredArrivalRoutine = StartCoroutine(
            CompleteArrivalNextFrame(requestedVersion, destination));
    }

    /// <summary>
    /// Completa una llegada de distancia cero en el siguiente frame.
    ///
    /// El retraso evita que DestinationReached se emita dentro
    /// de la propia llamada que todavía está asignando la tarea.
    /// </summary>
    private IEnumerator CompleteArrivalNextFrame(
        uint requestedVersion,
        Transform expectedDestination
    )
    {
        yield return null;

        deferredArrivalRoutine = null;

        bool requestIsStillValid =
            isMoving &&
            requestedVersion == movementRequestVersion &&
            currentDestination == expectedDestination &&
            expectedDestination != null;

        if (!requestIsStillValid)
        {
            yield break;
        }

        // El destino podría haberse desplazado durante el frame.
        // En ese caso, el movimiento normal continuará en Update.
        if (!IsWithinArrivalDistance(expectedDestination))
        {
            yield break;
        }

        CompleteMovement();
    }

    /// <summary>
    /// Comprueba en cada frame si el destino activo
    /// ya se encuentra dentro del margen de llegada.
    /// </summary>
    private void TryCompleteCurrentMovement()
    {
        if (currentDestination == null)
        {
            return;
        }

        if (!IsWithinArrivalDistance(currentDestination))
        {
            return;
        }

        CompleteMovement();
    }

    /// <summary>
    /// Comprueba la distancia utilizando magnitud al cuadrado
    /// para evitar calcular una raíz cuadrada en cada frame.
    /// </summary>
    private bool IsWithinArrivalDistance(
        Transform destination
    )
    {
        if (destination == null)
        {
            return false;
        }

        float distanceSquared =
            (transform.position - GetArrivalPosition())
            .sqrMagnitude;

        float arrivalDistanceSquared =
            arrivalDistance * arrivalDistance;

        return distanceSquared <= arrivalDistanceSquared;
    }

    /// <summary>
    /// Finaliza la solicitud actual y notifica a los flujos
    /// operativos que el camarero ha llegado.
    ///
    /// El movimiento se cierra antes de emitir el evento para
    /// impedir notificaciones duplicadas.
    /// </summary>
    private void CompleteMovement()
    {
        if (!isMoving ||
            currentDestination == null)
        {
            return;
        }

        if (passQueuePending) return; // TickPassQueue le da turno o hueco en el siguiente frame.

        if (passQueueWaiting)
        {
            // En el hueco de espera no hay llegada logica: se espera turno quieto.
            if (!passQueueHolding)
            {
                passQueueHolding = true;
                currentSpeed = 0f;
                navigationService?.CompleteNavigation(GetNavigationOwnerId());
            }
            return;
        }

        if (useServiceMotion)
        {
            Vector3 facing = ArrivalFacing();
            // Un camarero que nunca termina de encararse (mesa con geometria atipica, jitter de
            // navegacion) no debe bloquear el servicio para siempre: tras 1.5s de espera se completa
            // la llegada con la mejor orientacion alcanzada hasta entonces.
            if (facing.sqrMagnitude > 0.0001f && Quaternion.Angle(transform.rotation, Quaternion.LookRotation(facing)) > 3f)
            {
                if (alignmentWaitStarted < 0f) alignmentWaitStarted = Time.unscaledTime;
                if (Time.unscaledTime - alignmentWaitStarted < 1.5f) return;
            }
        }

        alignmentWaitStarted = -1f;
        CancelDeferredArrival();

        Transform reachedDestination =
            currentDestination;

        transform.position = GetArrivalPosition();
        navigationService?.CompleteNavigation(GetNavigationOwnerId());
        navigationService?.ReleaseDestination(GetNavigationOwnerId());
        hasReservedArrival = false;

        currentDestination = null;
        isMoving = false;
        currentSpeed = 0f;
        HasReachedDestination = true;

        movementRequestVersion++;

        Debug.Log(
            $"Camarero {waiter.WaiterId} ha llegado a su destino.",
            this
        );

        DestinationReached?.Invoke(this);
    }

    /// <summary>
    /// Cancela cualquier desplazamiento transitorio antes de reconstruir
    /// un servicio cargado. No emite DestinationReached ni modifica la
    /// posición restaurada posteriormente por el proveedor de guardado.
    /// </summary>
    public void ResetForRuntimeLoad()
    {
        CancelDeferredArrival();
        currentDestination = null;
        isMoving = false;
        HasReachedDestination = false;
        navigationService?.CancelNavigation(GetNavigationOwnerId());
        navigationService?.RemoveAgentPresence(GetNavigationOwnerId());
        inPassQueue = false; passQueueWaiting = false; passQueueHolding = false; passQueuePending = false;
        hasReservedArrival = false;
        blockedSince = -1f;
        movementRequestVersion++;
    }

    /// <summary>
    /// Cancela únicamente una llegada diferida pendiente.
    /// No modifica una solicitud de movimiento válida.
    /// </summary>
    private string GetNavigationOwnerId()
    {
        return waiter != null
            ? "waiter:" + waiter.WaiterId
            : "waiter-view:" + GetInstanceID();
    }

    private Vector3 ArrivalFacing()
    {
        if (aligningContact) return contactFacing;
        Vector3 direction = currentDestination != null ? currentDestination.forward : transform.forward;
        if (waiter != null && waiter.AssignedTable != null && waiter.CurrentState != WaiterState.WalkingToKitchen && waiter.CurrentState != WaiterState.CleaningTable)
            direction = waiter.AssignedTable.transform.position - transform.position;
        direction.y = 0f;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
    }

    private Vector3 GetArrivalPosition()
    {
        return hasReservedArrival
            ? reservedArrivalPosition
            : passQueueWaiting
                ? passQueueSlot
            : currentDestination != null
                ? currentDestination.position
                : transform.position;
    }

    private void ReplanCurrentRoute(
        BistroBuilderNavigationReplanLevel level =
            BistroBuilderNavigationReplanLevel.RouteSuffixRepair)
    {
        if (!isMoving || currentDestination == null) return;
        RebuildRouteTo(GetArrivalPosition(), level);
    }

    private void RebuildRouteTo(
        Vector3 target,
        BistroBuilderNavigationReplanLevel level =
            BistroBuilderNavigationReplanLevel.Steering)
    {
        currentRouteIndex = 0;

        if (navigationService != null)
        {
            string ownerId = GetNavigationOwnerId();
            if (navigationService.TryGetNavigationTrace(ownerId, out _))
            {
                if (navigationService.TryReplanNavigation(
                        ownerId,
                        transform.position,
                        target,
                        level,
                        out BistroBuilderNavigationRoute rebuilt) &&
                    rebuilt != null && rebuilt.points != null)
                {
                    routePoints.Clear();
                    routePoints.AddRange(rebuilt.points);
                }
            }
            else
            {
                routePoints.Clear();
                var request = new BistroBuilderNavigationRequest
                {
                    ownerId = ownerId,
                    agentMask = BistroBuilderNavigationAgentMask.Waiter,
                    origin = transform.position,
                    destination = target,
                    nominalSpeed = movementSpeed,
                    mobilityRadius = circulationRadius,
                    externalUrgency = 0
                };

                if (navigationService.TryStartNavigation(
                        request,
                        out BistroBuilderNavigationPlan plan,
                        out _) &&
                    plan != null && plan.route != null && plan.route.points != null)
                    routePoints.AddRange(plan.route.points);
            }

            plannedNavigationRevision = navigationService.Revision;
            return;
        }

        routePoints.Clear();
        if (routingService != null)
            routingService.TryBuildRoute(transform.position, target, routePoints, out _);
        if (routePoints.Count == 0)
            routePoints.Add(target);
    }

    private bool EnsureScheduledRouteReady(string ownerId)
    {
        if (navigationService == null || routePoints.Count > 0)
            return true;

        if (navigationService.TryGetNavigationPlan(
                ownerId,
                out BistroBuilderNavigationPlan plan) &&
            plan != null && plan.route != null && plan.route.points != null &&
            plan.route.points.Count > 0)
        {
            routePoints.AddRange(plan.route.points);
            currentRouteIndex = 0;
            plannedNavigationRevision = navigationService.Revision;
            return true;
        }

        if (navigationService.TryGetNavigationTrace(
                ownerId,
                out BistroBuilderNavigationDecisionTrace trace) &&
            trace.state == BistroBuilderNavigationTravelState.RequestingRoute)
        {
            navigationService.ReportNavigationPosition(
                ownerId,
                transform.position,
                BistroBuilderNavigationWaitingReason.AwaitingCorridor);
            navigationService.RefreshDestination(ownerId);
            return false;
        }

        // NAVIGATION_CROWD.md: las regresiones de ruta se resuelven en Navigation, no con parches de movimiento
        // en la presentacion. El rescate por teletransporte queda desactivado; el fallo se registra.
        if (EnableTrappedRescue && currentDestination != null && TryRescueFromTrappedPosition(currentDestination))
            return false;
        Debug.LogWarning("Camarero " + (waiter != null ? waiter.WaiterId.ToString() : "?") + ": sin ruta desde " +
            transform.position + " hasta " + (currentDestination != null ? currentDestination.name + "@" + currentDestination.position : "?") +
            " (estado " + (waiter != null ? waiter.CurrentState.ToString() : "?") + ").", this);
        navigationService.ReleaseDestination(ownerId);
        hasReservedArrival = false;
        isMoving = false;
        currentDestination = null;
        return false;
    }
    /// <summary>
    /// Espera en el hueco de la cola del pase. Devuelve true si este frame no hay que mover.
    /// Al llegar el turno, se redirige al pase sin emitir llegada ni cambiar la solicitud.
    /// </summary>
    private bool TickPassQueue(string ownerId)
    {
        if (navigationService == null) { passQueueWaiting = false; passQueueHolding = false; passQueuePending = false; return false; }
        if (passQueuePending)
        {
            Vector3 flat = transform.position - currentDestination.position; flat.y = 0f;
            if (flat.magnitude > PassQueueJoinRadius) return false;
            passQueuePending = false;
            inPassQueue = true;
            if (navigationService.JoinServiceQueue(PassQueueId, ownerId) > 0 &&
                navigationService.TryResolveServiceQueueSlot(PassQueueId, ownerId, currentDestination.position,
                    PassAwayDirection(currentDestination), BistroBuilderNavigationAgentMask.Waiter, circulationRadius, out Vector3 slot))
            {
                passQueueWaiting = true;
                passQueueHolding = false;
                passQueueSlot = slot;
                RetargetQueueMovement(ownerId, slot);
                return true;
            }
            Debug.Log("Camarero " + (waiter != null ? waiter.WaiterId.ToString() : "?") + ": pase libre al llegar, va a recoger.", this);
            RetargetQueueMovement(ownerId, currentDestination.position);
            return true;
        }
        int index = navigationService.GetServiceQueueIndex(PassQueueId, ownerId);
        if (index < 0) index = navigationService.JoinServiceQueue(PassQueueId, ownerId);
        if (index > 0)
        {
            if (!passQueueHolding) return false;
            navigationService.RefreshDestination(ownerId);
            Vector3 facing = currentDestination.position - transform.position; facing.y = 0f;
            if (facing.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), 240f * Time.deltaTime);
            return true;
        }

        passQueueWaiting = false;
        passQueueHolding = false;
        Debug.Log("Camarero " + (waiter != null ? waiter.WaiterId.ToString() : "?") + ": turno de pase, va a recoger.", this);
        RetargetQueueMovement(ownerId, currentDestination.position);
        return true;
    }

    /// <summary>Cambia el punto de llegada sin emitir llegada ni invalidar la solicitud en curso.</summary>
    private void RetargetQueueMovement(string ownerId, Vector3 target)
    {
        navigationService.CancelNavigation(ownerId);
        navigationService.ReleaseDestination(ownerId);
        hasReservedArrival = navigationService.TryReserveDestination(
            ownerId, BistroBuilderNavigationAgentMask.Waiter, target, circulationRadius, 0, out reservedArrivalPosition);
        if (hasReservedArrival) target = reservedArrivalPosition;
        routePoints.Clear();
        RebuildRouteTo(target);
        blockedSince = -1f;
    }

    /// <summary>
    /// Punto donde se deja la bandeja vacia: la zona de espera junto a la cocina (la misma
    /// distancia a la que se apartan los camareros libres), en el hueco de este camarero.
    /// </summary>
    /// <summary>
    /// Hueco propio de cada camarero en la zona de espera junto a la cocina: 3 por fila a 0,9 m,
    /// filas a 0,9 m. Antes el hueco era (id % 3) y los camareros 1 y 4 compartian el mismo.
    /// </summary>
    private Vector3 WaitingSpotOffset(Vector3 away, Vector3 lateral)
    {
        int index = waiter != null ? Mathf.Max(0, waiter.WaiterId - 1) : 0;
        int column = index % 3 - 1;
        int row = index / 3;
        return away * (3.0f + row * 0.9f) + lateral * (column * 0.9f);
    }

    private Transform TrayStation(Transform pass)
    {
        Vector3 away = PassAwayDirection(pass);
        Vector3 lateral = Vector3.Cross(Vector3.up, away);
        Vector3 spot = pass.position + WaitingSpotOffset(away, lateral);
        if (trayStation == null) trayStation = new GameObject("BB_WaiterTrayStation_" + (waiter != null ? waiter.WaiterId : 0)).transform;
        trayStation.SetPositionAndRotation(spot, Quaternion.LookRotation(-away));
        return trayStation;
    }

    private void LeavePassQueue()
    {
        if (inPassQueue) navigationService?.LeaveServiceQueue(PassQueueId, GetNavigationOwnerId());
        inPassQueue = false;
        passQueueWaiting = false;
        passQueueHolding = false;
        passQueuePending = false;
    }

    private Vector3 PassAwayDirection(Transform pass)
    {
        Vector3 towardRoom = new Vector3(-pass.position.x, 0f, -pass.position.z);
        Vector3 back = -pass.forward; back.y = 0f;
        if (back.sqrMagnitude > 0.0001f && (towardRoom.sqrMagnitude < 0.0001f || Vector3.Dot(back, towardRoom) > 0f))
            return back.normalized;
        return towardRoom.sqrMagnitude > 0.0001f ? towardRoom.normalized : Vector3.back;
    }

    private void CancelDeferredArrival()
    {
        if (deferredArrivalRoutine == null)
        {
            return;
        }

        StopCoroutine(deferredArrivalRoutine);
        deferredArrivalRoutine = null;
    }
}
