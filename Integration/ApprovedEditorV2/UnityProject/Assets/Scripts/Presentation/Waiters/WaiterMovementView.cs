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
    public float CurrentSpeed => isMoving && !passQueueHolding ? currentSpeed : 0f;
    /// <summary>Último tramo hacia un mueble: metros que quedan (infinito si no se está acercando) y hacia dónde quedará mirando.</summary>
    public float ServiceApproachDistance => aligningContact && isMoving ? Vector3.Distance(transform.position, GetArrivalPosition()) : float.PositiveInfinity;
    public Vector3 ServiceFacing => contactFacing.normalized;
    // Giro de persona: arranca con ganas y se frena al encararse, en vez de girar a velocidad fija.
    private float TurnStep(Vector3 facing) => Mathf.Clamp(Quaternion.Angle(transform.rotation, Quaternion.LookRotation(facing)) * 8f, 55f, 460f) * Time.deltaTime;
    public Transform CurrentDestination => currentDestination;

    public void ConfigureServiceMotion(float speed, float acceleration)
    {
        useServiceMotion = true;
        movementSpeed = Mathf.Max(0.1f, speed);
        serviceAcceleration = Mathf.Max(0.1f, acceleration);
    }

    public IEnumerator MoveToServicePoint(Transform destination, float timeoutSeconds = 18f)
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
        Vector3 Candidate(int side, float along, bool exact = false)
        {
            Vector3 n = SideNormal(side);
            Vector3 shift = exact ? Vector3.zero : -Vector3.Cross(Vector3.up, n) * HandSideOffset;
            Vector3 p = contact; p.y = transform.position.y;
            if (side < 2) { p.x = side == 0 ? bounds.min.x - clearance : bounds.max.x + clearance; p.z = Mathf.Clamp(along + shift.z, bounds.min.z, bounds.max.z); }
            else { p.z = side == 2 ? bounds.min.z - clearance : bounds.max.z + clearance; p.x = Mathf.Clamp(along + shift.x, bounds.min.x, bounds.max.x); }
            return p;
        }
        // Junto al comensal: de frente o al lado de su silla (+-0,22 / +-0,44 / +-0,60 m), nunca a
        // mas de 0,82 m del punto de servicio. Los comensales sentados son obstaculo (Navigation).
        float[] offsets = { 0f, .22f, -.22f, .33f, -.33f, .44f, -.44f, .52f, -.52f, .60f, -.60f };
        for (int side = 0; side < 4; side++)
            foreach (float offset in offsets)
            {
                Vector3 p = Candidate(side, (side < 2 ? contact.z : contact.x) + offset);
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(contact.x, contact.z)) <= .82f) { candidates.Add(p); normals.Add(SideNormal(side)); }
            }
        // Al pase se va por el lado de la sala; por dentro de la cocina, solo si no queda otra.
        var inside = new List<Vector3>(); var insideNormals = new List<Vector3>(); bool atPass = furniture.GetComponentInParent<RestaurantTable>() == null && waiter != null && waiter.CurrentState == WaiterState.WaitingForDish && currentDestination != null;
        if (atPass)
        {
            Vector3 roomSide = PassAwayDirection(currentDestination);
            for (int i = candidates.Count - 1; i >= 0; i--)
                if (Vector3.Dot(-normals[i], roomSide) < -.5f) { inside.Add(candidates[i]); insideNormals.Add(normals[i]); candidates.RemoveAt(i); normals.RemoveAt(i); }
        }
        // En una mesa con sillas manda el hueco: en medio de dos sillas o en la esquina, donde el cuerpo cabe sin meterse en nada.
        var table = furniture.GetComponentInParent<RestaurantTable>(); var gaps = new List<float>();
        if (table != null)
        {
            bool gapped = false;   // con huecos medidos, solo vale el centro del hueco: 5 cm a un lado ya es rozar al comensal
            for (int side = 0; side < 4; side++)
            {
                BistroBuilderWaiterObstacles.Gaps(table, -SideNormal(side), gaps);
                foreach (float along in gaps)
                {
                    Vector3 p = Candidate(side, along, true);
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(contact.x, contact.z)) <= .95f) { candidates.Add(p); normals.Add(SideNormal(side)); gapped |= BistroBuilderWaiterObstacles.Room(p + SideNormal(side) * .155f, BistroBuilderWaiterObstacles.Body) >= .018f; }
                }
            }
            for (int i = candidates.Count - 1; i >= 0; i--)
                if (BistroBuilderWaiterObstacles.Room(candidates[i] + normals[i] * .155f, BistroBuilderWaiterObstacles.Body) < (gapped ? .018f : -.03f)) { candidates.RemoveAt(i); normals.RemoveAt(i); }
        }
        Vector3 selected = transform.position; Vector3 selectedNormal = Vector3.zero; float best = float.PositiveInfinity;
        var route = new List<Vector3>();
        int withoutRoute = 0, withoutReturn = 0, occupied = 0, routeQueries = 0;
        var searchClock = System.Diagnostics.Stopwatch.StartNew();
        // Hasta 0,72 m del objeto el brazo llega bien: ahí manda no dar vueltas alrededor de la mesa.
        float Score(Vector3 candidate, Vector3 normal)
        {
            // Lo que le queda por alargar el brazo derecho cuando ya se ha arrimado: cruzarlo por delante cuesta más que abrirlo.
            Vector3 to = contact - candidate; float ahead = Vector3.Dot(to, normal) - .155f, side = Vector3.Dot(to, Vector3.Cross(Vector3.up, normal)) - .17f;
            float reach = new Vector2(ahead, side < 0f ? side * 1.12f : side).magnitude;
            return Vector3.Distance(transform.position, candidate) + (BistroBuilderWaiterObstacles.AcrossFurniture(transform.position, candidate) ? 1.4f : 0f) + reach * .5f + 6f * Mathf.Max(0f, reach - .56f);
        }
        // La puntuacion no depende de la ruta: se ordenan los candidatos de mejor a peor y se
        // valida (ruta + vuelta a cocina) solo hasta encontrar el primero valido. Antes se
        // calculaban 2 rutas por cada candidato (hasta ~60 en el mismo frame): tirones visibles.
        bool allowSeated = false;
        var allCandidates = new List<Vector3>();
        var allNormals = new List<Vector3>();
        bool ThisSide(int i) => !BistroBuilderWaiterObstacles.AcrossFurniture(transform.position, candidates[i]);
        void EvaluateBestFirst(bool thisSide = false)
        {
            if (!thisSide) { allCandidates.AddRange(candidates); allNormals.AddRange(normals); }
            var order = new List<int>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++) if (!thisSide || ThisSide(i)) order.Add(i);
            order.Sort((a, b) => Score(candidates[a], normals[a]).CompareTo(Score(candidates[b], normals[b])));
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
            float score = Score(candidate, normal);
            if (score < best) { selected = candidate; selectedNormal = normal; best = score; }
        }
        // Si por este lado del mueble solo estorba un compañero que está acabando, se le espera un momento: rodearlo tarda más.
        for (float waited = 0f; navigationService != null; waited += .2f)
        {
            EvaluateBestFirst(true);
            if (!float.IsPositiveInfinity(best) || waited >= (atPass ? 5f : 1.8f)) break;
            bool colleague = false;
            for (int i = 0; i < candidates.Count && !colleague; i++) colleague = ThisSide(i) && !navigationService.IsStandPointFree(GetNavigationOwnerId(), candidates[i], circulationRadius, true);
            bool seated = false;
            for (int i = 0; i < candidates.Count && !seated; i++) seated = ThisSide(i) && navigationService.IsStandPointFree(GetNavigationOwnerId(), candidates[i], circulationRadius, true) && navigationService.SeatedClearance(candidates[i], circulationRadius) > -.24f;
            if (!colleague || seated) break;
            yield return new WaitForSeconds(.2f);
        }
        if (float.IsPositiveInfinity(best)) EvaluateBestFirst();
        if (float.IsPositiveInfinity(best) && inside.Count > 0) { candidates.AddRange(inside); normals.AddRange(insideNormals); EvaluateBestFirst(); }
        int nearCandidates = candidates.Count;
        if (float.IsPositiveInfinity(best) && occupied > 0 && navigationService != null)
        {
            // Entre dos sillas, junto al comensal, como haria un camarero: se admite pasar de lado (hasta 17 cm menos de
            // holgura) antes que servir desde el otro lado de la mesa, donde el brazo no llega.
            allowSeated = true;
            var order = new List<int>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++) if (navigationService.SeatedClearance(candidates[i], circulationRadius) > -.24f) order.Add(i);
            order.Sort((a, b) => Score(candidates[a], normals[a]).CompareTo(Score(candidates[b], normals[b])));
            foreach (int i in order) { Evaluate(candidates[i], normals[i]); if (!float.IsPositiveInfinity(best)) break; }
            allowSeated = false;
            // El buen sitio lo tiene otro camarero que está acabando: se le espera un momento antes que servir desde lejos.
            for (float waited = 0f; float.IsPositiveInfinity(best) && table != null && waited < 2.2f; waited += .25f)
            {
                bool colleague = false;
                foreach (int i in order) if (!navigationService.IsStandPointFree(GetNavigationOwnerId(), candidates[i], circulationRadius, true)) { colleague = true; break; }
                if (!colleague) break;
                yield return new WaitForSeconds(.25f);
                allowSeated = true;
                foreach (int i in order) { Evaluate(candidates[i], normals[i]); if (!float.IsPositiveInfinity(best)) break; }
                allowSeated = false;
            }
        }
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
        if (Trace && table != null && Vector2.Distance(new Vector2(selected.x, selected.z), new Vector2(contact.x, contact.z)) > .95f)
        {
            string w = ""; for (int i = 0; i < allCandidates.Count && i < 30; i++) w += allCandidates[i].ToString("0.00") + " h=" + (navigationService.SeatedClearance(allCandidates[i], circulationRadius)).ToString("0.00") + (navigationService.IsStandPointFree(GetNavigationOwnerId(), allCandidates[i], circulationRadius, true) ? " libre; " : " otro; ");
            Debug.Log("[LEJOS] Camarero " + waiter.WaiterId + " contacto " + contact.ToString("0.00") + ": " + w, this);
        }
        Debug.Log("[SITIO] Camarero " + (waiter != null ? waiter.WaiterId.ToString() : "?") + ": mesa " + bounds.size.x.ToString("0.00") + " x " + bounds.size.z.ToString("0.00") + ", a " +
            (float.IsPositiveInfinity(best) ? "ninguno" : Vector2.Distance(new Vector2(selected.x, selected.z), new Vector2(contact.x, contact.z)).ToString("0.00") + " m") + " del objeto; " + occupied + " ocupados, " + withoutRoute + " sin ruta, " + withoutReturn + " sin vuelta.", this);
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
    private float blockedSince = -1f, walledSince = -1f, replanAfter = -1f; private BistroBuilderCrowd.Body crowd;
    private static readonly List<WaiterMovementView> onDuty = new List<WaiterMovementView>();
    // ───────── cruzarse con un compañero ─────────
    /// <summary>Hacia dónde quiere ir ahora (cero si está parado) y lo que se mueve de verdad.</summary>
    public Vector3 IntendedDirection { get; private set; }
    public Vector3 Drift { get; private set; }
    private Vector3 driftFrom; private bool driftPrimed;
    /// <summary>Los pone la presentación: si lleva bandeja y dónde se ve el cuerpo.</summary>
    public bool CarriesTray { get; set; }
    public Vector3 BodyPosition { get; set; }
    public static IReadOnlyList<WaiterMovementView> OnDuty => onDuty;
    /// <summary>Espera su turno en la fila del pase.</summary>
    public bool IsQueued => passQueueHolding || passQueueWaiting;

    private BistroBuilderWaiterServicePresentation presentation; private float returnToSpotAt = -1f, nextLook, replaceAfter;
    /// <summary>Se apunta entre la gente que hay de pie en la sala: así todos cuentan con él y él con todos (BistroBuilderCrowd).</summary>
    private void JoinCrowd()
    {
        if (presentation == null) presentation = GetComponent<BistroBuilderWaiterServicePresentation>();
        bool going = isMoving && !passQueueHolding && currentDestination != null;
        crowd = BistroBuilderCrowd.Report(this, 0, transform.position, .24f);
        crowd.going = crowd.steers = going; crowd.tray = CarriesTray ? .10f : 0f; crowd.face = transform.forward;
        crowd.movable = passQueueHolding || !isMoving && waiter.CurrentState == WaiterState.Idle && !(presentation != null && presentation.IsBusy);
        crowd.rank = (going && LeavingRail ? 4 : going && EnteringRail ? 2 : 0) + (CarriesTray ? 2 : 1); crowd.path = routePoints; crowd.next = currentRouteIndex; Vector3 end = GetArrivalPosition(); end.y = 0f; crowd.end = end;
        if (!going) { crowd.wish = crowd.v = Vector3.zero; crowd.heldSince = -1f; crowd.yieldTo = null; }
    }
    /// <summary>Entre dos sillas no se puede abrir: sigue recto o espera.</summary>
    private bool OnRail => LeavingRail || EnteringRail && Time.time > railOffUntil;
    // Detrás de la barra hay sitio para cruzarse: no cuenta como hueco entre sillas.
    private bool LeavingRail => (chairDoors & 1) != 0 && (behindBar & 1) == 0 && currentRouteIndex == 0;
    private bool EnteringRail => (chairDoors & 2) != 0 && (behindBar & 2) == 0 && currentRouteIndex >= routePoints.Count - 1 && routePoints.Count > 1;
    private int behindBar; private float railOffUntil = -1f;
    /// <summary>De pie encima de otro o metido en una silla (al colocarse el turno, por ejemplo).</summary>
    private bool Cramped => crowd != null && (BistroBuilderCrowd.Taken(crowd, crowd.at, .45f) || BistroBuilderWaiterObstacles.Push(transform.position, .17f, true).magnitude > .03f);
    private bool Asked(out Vector3 aside)
    {
        aside = default; if (crowd == null || crowd.asideFor == null) return false; aside = crowd.aside; aside.y = transform.position.y; crowd.asideFor = null;
        Vector3 d = aside - transform.position; d.y = 0f; return d.magnitude > .12f;
    }

    /// <summary>Anda hacia el siguiente punto de su camino contando con los que tiene cerca. Sustituye a los apaños de antes (apartarse, dar pasos atrás, codos).</summary>
    private void CrowdStep(string ownerId, Vector3 goal)
    {
        float dt = Time.deltaTime; if (dt <= 0f) return; Vector3 here = transform.position, arrival = GetArrivalPosition(), heading = goal - here; heading.y = 0f;
        float distance = Vector3.Distance(here, arrival);
        // Entrando a un hueco se encuentra de frente al que sale: puede echarse atrás, no se quedan los dos clavados.
        if (EnteringRail && crowd.heldSince >= 0f && Time.time - crowd.heldSince > .6f && !BistroBuilderCrowd.Taken(crowd, crowd.end, .5f)) railOffUntil = Time.time + 2.5f;
        bool rail = OnRail;
        IntendedDirection = heading.magnitude > .02f ? heading.normalized : Vector3.zero;
        float stoppingSpeed = Mathf.Sqrt(2f * serviceAcceleration * Mathf.Max(0f, distance - arrivalDistance * 0.5f));
        currentSpeed = Mathf.MoveTowards(currentSpeed, Mathf.Min(movementSpeed, stoppingSpeed), serviceAcceleration * dt);
        float pace = Mathf.Max(.025f, currentSpeed);
        // Primero se gira y luego echa a andar; al llegar se va encarando a la mesa en el último medio metro.
        bool last = distance <= arrivalDistance * 2f; Vector3 facing = last ? ArrivalFacing() : crowd.v.magnitude > .30f ? crowd.v : heading; facing.y = 0f;
        if (!last && facing.sqrMagnitude > .0001f)
        {
            Vector3 way = heading.sqrMagnitude > .0001f ? heading : facing;
            pace *= Mathf.Lerp(.12f, 1f, Mathf.InverseLerp(95f, 40f, Mathf.Min(Vector3.Angle(transform.forward, way), Vector3.Angle(transform.forward, facing))));
            Vector3 arrive = ArrivalFacing(); arrive.y = 0f;
            if (distance < .55f && currentRouteIndex >= routePoints.Count - 1 && arrive.sqrMagnitude > .0001f && Vector3.Angle(facing, arrive) < 110f)
                facing = Vector3.Slerp(facing.normalized, arrive.normalized, Mathf.SmoothStep(0f, .75f, 1f - distance / .55f));
        }
        if (facing.sqrMagnitude > .0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), TurnStep(facing));

        Vector3 to = BistroBuilderCrowd.Step(navigationService, BistroBuilderNavigationAgentMask.Waiter, crowd, goal, pace, rail, dt);
        to.y = Mathf.MoveTowards(here.y, goal.y, Mathf.Max(.2f, pace) * dt); transform.position = to;
        // Si ha tenido que frenar o dar un rodeo, vuelve a coger velocidad desde lo que lleva, no de golpe.
        currentSpeed = Mathf.Min(currentSpeed, crowd.v.magnitude / Mathf.Max(.12f, pace / Mathf.Max(.025f, currentSpeed)) + .10f + serviceAcceleration * dt);
        navigationService.ReportNavigationPosition(ownerId, to); navigationService.RefreshDestination(ownerId);

        // Si se ha apartado tanto que en línea recta tiene un mueble por medio, vuelve a buscar el camino.
        bool walled = !rail && distance > 1f && !crowd.Yielding && (chairDoors & 2) == 0 | currentRouteIndex < routePoints.Count - 2 && BistroBuilderCrowd.Walled(navigationService, BistroBuilderNavigationAgentMask.Waiter, to, goal, .9f);
        if (!walled) walledSince = -1f; else if (walledSince < 0f) walledSince = Time.time;
        if (crowd.wantsRoute || walledSince >= 0f && Time.time - walledSince > .35f && Time.time > replanAfter)
        {
            crowd.wantsRoute = false; walledSince = -1f; replanAfter = Time.time + 1.5f;
            RebuildRouteTo(arrival, BistroBuilderNavigationReplanLevel.RouteSuffixRepair); return;
        }
        while (currentRouteIndex < routePoints.Count - 1)
        {
            Vector3 off = to - routePoints[currentRouteIndex]; off.y = 0f;
            bool door = LeavingRail || (chairDoors & 2) != 0 && (behindBar & 2) == 0 && currentRouteIndex == routePoints.Count - 2;
            if (off.magnitude <= WaypointDistance || door && currentRouteIndex == 0 && off.magnitude < .35f && BistroBuilderCrowd.Taken(crowd, routePoints[0], .55f) || !door && BistroBuilderCrowd.Reached(to, routePoints, currentRouteIndex, .10f)) currentRouteIndex++; else break;
        }
        // Iba a esperar a un rincón y alguien se ha puesto ahí: se queda donde está o se busca otro, no empuja.
        if (distance < 1.3f && crowd.heldSince >= 0f && Time.time - crowd.heldSince > .8f && Time.time > replaceAfter && BistroBuilderCrowd.Taken(crowd, crowd.end, .5f))
        {
            replaceAfter = Time.time + 2f;
            if (passQueueWaiting) { passQueueSlot = QueuePlace(to); RetargetQueueMovement(ownerId, passQueueSlot); return; }
            // Tampoco hace falta pisar el punto exacto de la barra o de la mesa si un compañero trabaja ahí: atiende desde al lado.
            bool beside = distance < .85f && !aligningContact && currentDestination != kitchenPickupFloorApproach && currentDestination != contactApproach && Time.time - crowd.heldSince > 1.4f;
            if (currentDestination == idleSpot || currentDestination == trayStation || beside) { hasReservedArrival = true; reservedArrivalPosition = to; }
            else replaceAfter = Time.time + .3f;
        }
        TryCompleteCurrentMovement();
    }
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
        if (!onDuty.Contains(this)) onDuty.Add(this);
    }

    private void OnDisable()
    {
        onDuty.Remove(this); BistroBuilderCrowd.Forget(this, 0); BistroBuilderCrowd.Release(this);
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
        if (driftPrimed && Time.deltaTime > 0f)
        {
            Vector3 d = (transform.position - driftFrom) / Time.deltaTime; d.y = 0f; if (d.magnitude > 4f) d = Drift;
            Drift = Vector3.Lerp(Drift, d, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }
        driftFrom = transform.position; driftPrimed = true;

        if (useServiceMotion && navigationService != null) JoinCrowd();
        if (!isMoving || currentDestination == null)
        {
            IntendedDirection = Vector3.zero;
            // Libre y parado en medio del paso de alguien: se quita de ahí andando.
            if (Asked(out Vector3 aside) && waiter.CurrentState == WaiterState.Idle && !(presentation != null && presentation.IsBusy))
            {
                if (idleRelocationRoutine != null) { StopCoroutine(idleRelocationRoutine); idleRelocationRoutine = null; }
                WalkToIdleSpot(aside, transform.forward); returnToSpotAt = BistroBuilderWaiterClock.Now + 3f;
            }
            else if (crowd != null && crowd.movable && Time.time > nextLook)
            {   // dos libres en el mismo sitio (al empezar el turno, por ejemplo): uno se busca otro
                nextLook = Time.time + 1f + (waiter.WaiterId % 5) * .23f;
                if (idleRelocationRoutine == null && Cramped) ScheduleIdleRelocationAwayFromPass();
            }
            if (returnToSpotAt > 0f && BistroBuilderWaiterClock.Now > returnToSpotAt) { returnToSpotAt = -1f; if (waiter.CurrentState == WaiterState.Idle) ScheduleIdleRelocationAwayFromPass(); }
            return;
        }

        if ((passQueueWaiting || passQueuePending) && TickPassQueue(ownerId)) return;

        if (!EnsureScheduledRouteReady(ownerId)) return;

        if (navigationService != null &&
            plannedNavigationRevision != navigationService.Revision)
            ReplanCurrentRoute(BistroBuilderNavigationReplanLevel.RouteSuffixRepair);

        // Si al dejar pasar a alguien lo han sacado del hueco entre dos sillas, vuelve a entrar por delante: en diagonal se queda atascado en el respaldo.
        if (useServiceMotion && (chairDoors & 2) != 0 && (behindBar & 2) == 0 && Time.time > railOffUntil && routePoints.Count >= 2 && currentRouteIndex == routePoints.Count - 1)
        {
            Vector3 door = routePoints[currentRouteIndex - 1], axis = routePoints[currentRouteIndex] - door, off = transform.position - door; axis.y = off.y = 0f;
            float length = axis.magnitude, inward = length > .01f ? Vector3.Dot(off, axis / length) : 0f;
            if (length > .15f && inward < length * .7f && (off - axis / length * inward).magnitude > .17f) currentRouteIndex--;
        }

        if (useServiceMotion && navigationService != null && !((chairDoors & 1) != 0 && currentRouteIndex == 0))
            BistroBuilderCrowd.Around(navigationService, BistroBuilderNavigationAgentMask.Waiter, crowd, routePoints, currentRouteIndex, (chairDoors & 2) != 0 ? 1 : 0);

        Vector3 movementTarget = currentRouteIndex < routePoints.Count
            ? routePoints[currentRouteIndex]
            : GetArrivalPosition();
        if (useServiceMotion && navigationService != null) { CrowdStep(ownerId, movementTarget); return; }
        float stepSpeed = movementSpeed;
        if (useServiceMotion)
        {
            float distance = Vector3.Distance(transform.position, GetArrivalPosition());
            float stoppingSpeed = Mathf.Sqrt(2f * serviceAcceleration * Mathf.Max(0f, distance - arrivalDistance * 0.5f));
            currentSpeed = Mathf.MoveTowards(currentSpeed, Mathf.Min(movementSpeed, stoppingSpeed), serviceAcceleration * Time.deltaTime);
            stepSpeed = Mathf.Max(0.025f, currentSpeed);
            Vector3 facing = distance <= arrivalDistance * 2f ? ArrivalFacing() : movementTarget - transform.position;
            facing.y = 0f;
            // Primero se gira y luego echa a andar; y al llegar se va encarando a la mesa en el último medio metro.
            if (distance > arrivalDistance * 2f && facing.sqrMagnitude > .0001f)
            {
                stepSpeed *= Mathf.Lerp(.12f, 1f, Mathf.InverseLerp(95f, 40f, Vector3.Angle(transform.forward, facing)));
                Vector3 arrive = ArrivalFacing(); arrive.y = 0f;
                if (distance < .55f && currentRouteIndex >= routePoints.Count - 1 && arrive.sqrMagnitude > .0001f && Vector3.Angle(facing, arrive) < 110f)
                    facing = Vector3.Slerp(facing.normalized, arrive.normalized, Mathf.SmoothStep(0f, .75f, 1f - distance / .55f));
            }
            if (facing.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), TurnStep(facing));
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
            if (blockedSince < 0f) blockedSince = BistroBuilderWaiterClock.Now;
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

        if (currentRouteIndex < routePoints.Count - 1)
        {
            Vector3 point = routePoints[currentRouteIndex], off = transform.position - point; off.y = 0f;
            if (off.sqrMagnitude <= WaypointDistance * WaypointDistance) currentRouteIndex++;
        }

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
            Transform nearDiner = changedWaiter.CurrentState == WaiterState.WalkingToServeTable && changedWaiter.AssignedTable != null ? ArriveNextToFirstDiner(changedWaiter, destination) : null;
            if (nearDiner != null) return nearDiner;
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

    /// <summary>
    /// Va directo al hueco desde el que se sirve el primer plato, en vez de pasar antes por el punto genérico de la mesa
    /// (que a menudo está en el otro lado y obligaba a rodearla con la bandeja cargada).
    /// </summary>
    private Transform ArriveNextToFirstDiner(Waiter changedWaiter, Transform servicePoint)
    {
        var table = changedWaiter.AssignedTable; var stop = changedWaiter.AssignedDeliveryRun != null ? changedWaiter.AssignedDeliveryRun.CurrentStop : null;
        var presenter = GetComponent<BistroBuilderWaiterServicePresentation>();
        if (navigationService == null || !useServiceMotion || stop == null || presenter == null || presenter.Props == null) return null;
        for (int i = 0; i < stop.Items.Count; i++)
        {
            var item = stop.Items[i]; if (item.IsFinished) continue;
            if (!presenter.Props.TryGetServiceContact(BistroBuilderWaiterGesture.Serve, table.gameObject, item.Order, item.OrderLineId, out Vector3 contact, out Renderer furniture)) return null;
            Bounds bounds = furniture.bounds; float clearance = circulationRadius + .125f, best = float.PositiveInfinity; Vector3 chosen = default; var gaps = new List<float>();
            foreach (Vector3 outward in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                bool onX = Mathf.Abs(outward.x) > .5f; BistroBuilderWaiterObstacles.Gaps(table, outward, gaps);
                foreach (float along in gaps)
                {
                    Vector3 stand = onX ? new Vector3(outward.x > 0f ? bounds.max.x + clearance : bounds.min.x - clearance, transform.position.y, along) : new Vector3(along, transform.position.y, outward.z > 0f ? bounds.max.z + clearance : bounds.min.z - clearance);
                    Vector3 to = contact - stand; float ahead = Vector3.Dot(to, -outward) - .155f, side = Vector3.Dot(to, Vector3.Cross(Vector3.up, -outward)) - .17f, reach = new Vector2(ahead, side < 0f ? side * 1.12f : side).magnitude;
                    if (reach > .66f || BistroBuilderWaiterObstacles.Room(stand, BistroBuilderWaiterObstacles.Body) < -.03f) continue;
                    Vector3 wait = stand + outward * .30f;
                    float score = Vector3.Distance(transform.position, wait) + (BistroBuilderWaiterObstacles.AcrossFurniture(transform.position, wait) ? 1.4f : 0f) + reach * .5f + 6f * Mathf.Max(0f, reach - .56f);
                    if (score >= best || !navigationService.IsStandPointFree(GetNavigationOwnerId(), stand, circulationRadius, true)) continue;
                    if (!navigationService.TryBuildRoute(GetNavigationOwnerId() + ":probe", BistroBuilderNavigationAgentMask.Waiter, transform.position, wait, circulationRadius, probeRoute, out _, out _) || !CanReturnToKitchenFrom(wait)) continue;
                    best = score; chosen = wait; chosen.y = servicePoint.position.y;
                }
            }
            return float.IsPositiveInfinity(best) ? null : SetServicePointProxy(servicePoint, bounds.center, chosen);
        }
        return null;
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
    private bool InTheWay()
    {
        foreach (var o in onDuty)
        {
            if (o == null || o == this || !o.isMoving || o.IntendedDirection == Vector3.zero) continue; Vector3 d = transform.position - o.transform.position; d.y = 0f;
            if (d.magnitude < .95f && Vector3.Dot(d.normalized, o.IntendedDirection) > .3f) return true;
        }
        return false;
    }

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
        bool amongTables = offset.magnitude > 1.6f;
        if (amongTables && !useServiceMotion) yield break;

        if (amongTables)
        {
            // Libre entre las mesas tapa el pasillo a los demás: si no le sale otra cosa enseguida, se va a un sitio tranquilo.
            // Si alguien ya está intentando pasar por ahí, se va sin esperar.
            for (float waited = 0f; waited < 1.5f && !InTheWay() && !Cramped; waited += .2f)
            {
                yield return new WaitForSeconds(.2f);
                if (waiter == null || waiter.CurrentState != WaiterState.Idle || isMoving) yield break;
            }
        }
        if (!QuietSpot(pass, IdleFromPass, out Vector3 spot)) yield break;
        Vector3 already = spot - transform.position; already.y = 0f; if (already.magnitude < .3f) yield break;
        if (waiter.CurrentState != WaiterState.Idle || isMoving) yield break;
        WalkToIdleSpot(spot, pass - spot);
    }

    private const float IdleFromPass = 2.6f; private const int NearPass = 3;
    /// <summary>Un rincón donde esperar sin estorbar (junto a la pared, fuera de los caminos entre cocina, mesas y puerta), uno para cada camarero.</summary>
    private bool QuietSpot(Vector3 pass, float fromPass, out Vector3 spot)
    {
        spot = transform.position; return navigationService != null && BistroBuilderCrowd.Claim(navigationService, this, transform.position, pass, transform.position.y, circulationRadius, fromPass, out spot);
    }
    private bool queueNear;
    /// <summary>Junto al pase solo esperan los tres siguientes, a un lado; el resto aguarda en un rincón hasta que le falte poco, en vez de hacer fila por mitad de la sala.</summary>
    private Vector3 QueuePlace(Vector3 slot)
    {
        if (!useServiceMotion || currentDestination == null) return slot;
        queueNear = navigationService.GetServiceQueueIndex(PassQueueId, GetNavigationOwnerId()) <= NearPass;
        return QuietSpot(currentDestination.position, queueNear ? 1.3f : 3.6f, out Vector3 spot) ? new Vector3(spot.x, slot.y, spot.z) : slot;
    }
    private void WalkToIdleSpot(Vector3 spot, Vector3 facing)
    {
        if (idleSpot == null) idleSpot = new GameObject("BB_WaiterIdleSpot_" + waiter.WaiterId).transform;
        facing.y = 0f; idleSpot.SetPositionAndRotation(spot, Quaternion.LookRotation(facing.sqrMagnitude > .01f ? facing : Vector3.forward));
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
        if (destination != idleSpot && destination != trayStation) BistroBuilderCrowd.Release(this);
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
                    slot = QueuePlace(slot);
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
                if (alignmentWaitStarted < 0f) alignmentWaitStarted = BistroBuilderWaiterClock.Now;
                if (BistroBuilderWaiterClock.Now - alignmentWaitStarted < 1.5f) return;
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
        behindBar = 0;
        if (useServiceMotion && navigationService != null && RouteBehindBar(target)) return;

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
            ThreadChairs(target);

            plannedNavigationRevision = navigationService.Revision;
            return;
        }

        routePoints.Clear();
        if (routingService != null)
            routingService.TryBuildRoute(transform.position, target, routePoints, out _);
        if (routePoints.Count == 0)
            routePoints.Add(target);
    }

    /// <summary>Camino que empieza o acaba detrás de la barra: se entra y se sale por su abertura. False si no es el caso.</summary>
    private bool RouteBehindBar(Vector3 target)
    {
        Vector3 from = transform.position; bool leaves = BistroBuilderCrowd.Gate(navigationService, from, out Vector3 outside), enters = BistroBuilderCrowd.Gate(navigationService, target, out Vector3 inside);
        if (!leaves && !enters) return false;
        var path = new List<Vector3>(); int doors = 0; Vector3 straight = target - from; straight.y = 0f;
        if (leaves && enters && straight.magnitude < 2.2f) path.Add(target);
        else
        {
            var middle = new List<Vector3>(); Vector3 a = from, b = target;
            if (leaves) { a = outside; doors |= 1; } else if (BistroBuilderWaiterObstacles.TryGetDoor(from, out Vector3 exit)) { a = exit; a.y = from.y; doors |= 1; }
            if (enters) { b = inside; doors |= 2; } else if (BistroBuilderWaiterObstacles.TryGetDoor(target, out Vector3 entry)) { b = entry; b.y = target.y; doors |= 2; }
            if (!BistroBuilderCrowd.Route(navigationService, a, b, middle)) return false;
            if ((doors & 1) != 0) path.Add(a); path.AddRange(middle); if ((doors & 2) != 0) path.Add(target);
        }
        navigationService.CancelNavigation(GetNavigationOwnerId()); routePoints.Clear(); routePoints.AddRange(path); chairDoors = doors; behindBar = (leaves ? 1 : 0) | (enters ? 2 : 0); plannedNavigationRevision = navigationService.Revision; return true;
    }

    /// <summary>
    /// Junto a una mesa se entra y se sale en línea recta por el hueco entre dos sillas (hasta detrás de los respaldos),
    /// en vez de cortar en diagonal por encima de ellas. Navigation sigue calculando el camino entre un hueco y otro.
    /// </summary>
    private void ThreadChairs(Vector3 target)
    {
        chairDoors = behindBar = 0;
        if (routePoints.Count == 0 || !useServiceMotion || passQueueWaiting) return;
        Vector3 from = transform.position; bool leaves = BistroBuilderWaiterObstacles.TryGetDoor(from, out Vector3 exit), enters = BistroBuilderWaiterObstacles.TryGetDoor(target, out Vector3 entry);
        if (!leaves && !enters)
        {
            BistroBuilderWaiterObstacles.Loosen(routePoints, from, WalkingRoom);
            if (BistroBuilderWaiterObstacles.Crosses(from, routePoints, out var inTheWay)) GoAround(from, target, inTheWay, routePoints);
            currentRouteIndex = 0; return;
        }
        exit.y = from.y; entry.y = target.y;
        // Ya está en el hueco del destino: derecho.
        if (enters && (new Vector2(exit.x - entry.x, exit.z - entry.z).magnitude < .14f || new Vector2(from.x - entry.x, from.z - entry.z).magnitude < .16f)) { routePoints.Clear(); routePoints.Add(target); return; }
        var middle = new List<Vector3>(); Vector3 a = leaves ? exit : from, b = enters ? entry : target;
        if (!navigationService.TryBuildRoute(GetNavigationOwnerId(), BistroBuilderNavigationAgentMask.Waiter, a, b, circulationRadius, middle, out _, out _))
        {   // sin ruta entre los dos huecos: se aprovecha la que ya había, apartada de sillas y mesas
            middle.Clear(); middle.AddRange(routePoints);
            if (enters) { if (middle.Count > 0) middle.RemoveAt(middle.Count - 1); middle.Add(entry); }
        }
        BistroBuilderWaiterObstacles.Loosen(middle, a, WalkingRoom);
        if (BistroBuilderWaiterObstacles.Crosses(a, middle, out var table)) GoAround(a, b, table, middle);
        routePoints.Clear();
        if (leaves) { routePoints.Add(exit); chairDoors |= 1; }
        routePoints.AddRange(middle);
        if (enters)
        {
            if (routePoints.Count == 0 || (routePoints[routePoints.Count - 1] - entry).sqrMagnitude > .0004f) routePoints.Add(entry); else routePoints[routePoints.Count - 1] = entry;
            routePoints.Add(target); chairDoors |= 2;
        }
        currentRouteIndex = 0;
        if (Trace) { string w = ""; foreach (var p in routePoints) w += p.ToString("0.00") + " "; Debug.Log("[HUECO] Camarero " + waiter.WaiterId + " de " + from.ToString("0.00") + " a " + target.ToString("0.00") + " sale=" + leaves + " entra=" + enters + ": " + w, this); }
    }
    private static readonly List<Vector3> corners = new List<Vector3>(4);
    /// <summary>Navigation admite cruzar un mueble si está pegado al destino: en ese caso se rodea por las esquinas de la mesa, comprobando con Navigation cada tramo.</summary>
    private void GoAround(Vector3 a, Vector3 b, BistroBuilderWaiterObstacles.Shape table, List<Vector3> path)
    {
        BistroBuilderWaiterObstacles.Corners(table, .30f, corners);
        var options = new List<KeyValuePair<float, Vector3[]>>();
        void Offer(params Vector3[] via)
        {
            for (int i = 0; i < via.Length; i++) via[i].y = a.y;
            float length = 0f; Vector3 p = a; foreach (var v in via) { length += Vector3.Distance(p, v); p = v; }
            options.Add(new KeyValuePair<float, Vector3[]>(length + Vector3.Distance(p, b), via));
        }
        for (int i = 0; i < 4; i++) { Offer(corners[i]); Offer(corners[i], corners[(i + 1) % 4]); Offer(corners[i], corners[(i + 3) % 4]); }
        options.Sort((x, y) => x.Key.CompareTo(y.Key));
        var part = new List<Vector3>(); var whole = new List<Vector3>(); int queries = 0; string owner = GetNavigationOwnerId();
        foreach (var option in options)
        {
            whole.Clear(); Vector3 p = a; bool good = true;
            for (int i = 0; i <= option.Value.Length && good; i++)
            {
                Vector3 next = i < option.Value.Length ? option.Value[i] : b; part.Clear(); part.Add(next);
                good = queries < 10 && !BistroBuilderWaiterObstacles.Crosses(p, part, out _);
                if (!good) break;
                queries++; part.Clear();
                good = navigationService.TryBuildRoute(owner, BistroBuilderNavigationAgentMask.Waiter, p, next, circulationRadius, part, out _, out _) && !BistroBuilderWaiterObstacles.Crosses(p, part, out _);
                whole.AddRange(part); p = next;
            }
            if (!good) continue;
            path.Clear(); path.AddRange(whole); return;
        }
    }
    public static bool Trace;
    private int chairDoors;
    private const float WalkingRoom = .23f;
    /// <summary>En los puntos de paso no hace falta clavar el sitio: así no se frena en cada esquina.</summary>
    private float WaypointDistance => (chairDoors & 1) != 0 && currentRouteIndex == 0 ? .12f : (chairDoors & 2) != 0 && currentRouteIndex == routePoints.Count - 2 ? .13f : Mathf.Max(arrivalDistance, .08f);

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
            ThreadChairs(GetArrivalPosition());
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
                slot = QueuePlace(slot);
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
            if (useServiceMotion)
            {
                // Le toca pronto: deja el rincón donde esperaba y se acerca. O alguien le pide paso: se aparta andando y sigue esperando ahí.
                bool closer = !queueNear && index <= NearPass, aside = Asked(out Vector3 away) && passQueueHolding;
                if (closer || aside) { passQueueHolding = false; passQueueSlot = closer ? QueuePlace(passQueueSlot) : away; RetargetQueueMovement(ownerId, passQueueSlot); return true; }
            }
            if (!passQueueHolding) return false;
            navigationService.RefreshDestination(ownerId);
            Vector3 facing = currentDestination.position - transform.position; facing.y = 0f;
            if (facing.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), TurnStep(facing));
            return true;
        }

        passQueueWaiting = false;
        passQueueHolding = false;
        BistroBuilderCrowd.Release(this);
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
        if (!QuietSpot(pass.position, IdleFromPass, out Vector3 spot)) spot = pass.position + WaitingSpotOffset(away, lateral);
        Vector3 look = pass.position - spot; look.y = 0f; if (look.sqrMagnitude > .01f) away = -look.normalized;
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
