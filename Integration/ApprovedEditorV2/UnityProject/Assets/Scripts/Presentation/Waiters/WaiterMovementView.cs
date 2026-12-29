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
    private float blockedSince = -1f, squeezedSince = -1f, walledSince = -1f, replanAfter = -1f, elbowSince = -1f, elbowLast = -1f; private Vector3 sidestep;
    private uint progressVersion = uint.MaxValue, finishingVersion = uint.MaxValue; private float progressBest, progressAt;
    private static readonly List<WaiterMovementView> onDuty = new List<WaiterMovementView>();
    private float Nearest(Vector3 p)
    {
        float near = 9f;
        for (int i = 0; i < onDuty.Count; i++) if (onDuty[i] != null && onDuty[i] != this) near = Mathf.Min(near, Vector2.Distance(new Vector2(p.x, p.z), new Vector2(onDuty[i].transform.position.x, onDuty[i].transform.position.z)));
        return near;
    }

    // ───────── cruzarse con un compañero ─────────
    /// <summary>Hacia dónde quiere ir ahora (cero si está parado) y lo que se mueve de verdad.</summary>
    public Vector3 IntendedDirection { get; private set; }
    public Vector3 Drift { get; private set; }
    private Vector3 driftFrom; private bool driftPrimed;
    /// <summary>Los pone la presentación: si lleva bandeja y dónde se ve el cuerpo.</summary>
    public bool CarriesTray { get; set; }
    public Vector3 BodyPosition { get; set; }
    public static IReadOnlyList<WaiterMovementView> OnDuty => onDuty;
    private bool Going => isMoving && !passQueueHolding && IntendedDirection != Vector3.zero;

    /// <summary>
    /// Cuánto apartarse de lado (en metros) para pasar limpio junto a los compañeros con los que se va a cruzar en el próximo segundo y medio.
    /// Los dos se abren a su izquierda, así las bandejas (mano izquierda) quedan por fuera; si el otro ya va claramente por un lado, se respeta.
    /// </summary>
    public Vector3 Sidestep(Vector3 me, bool body)
    {
        if (!Going) return Vector3.zero;
        Vector3 dir = IntendedDirection, left = Vector3.Cross(dir, Vector3.up), v = dir * Mathf.Max(currentSpeed, .8f), total = Vector3.zero;
        for (int i = 0; i < onDuty.Count; i++)
        {
            var o = onDuty[i]; if (o == null || o == this) continue;
            Vector3 rel = (body ? o.BodyPosition : o.transform.position) - me; rel.y = 0f; float away = rel.magnitude; if (away > 2.8f || away < .001f) continue;
            if (Vector3.Dot(rel, dir) < -.15f) continue;   // ya ha quedado atrás
            Vector3 ov = o.Going ? o.IntendedDirection * Mathf.Max(o.currentSpeed, .8f) : Vector3.zero, rv = ov - v;
            float t = rv.sqrMagnitude > .01f ? Mathf.Clamp(-Vector3.Dot(rel, rv) / rv.sqrMagnitude, 0f, 1.8f) : 0f;
            Vector3 c = rel + rv * t; float x = -Vector3.Dot(c, left), along = Vector3.Dot(c, dir);
            bool onRight = x > -.12f; float need = .74f + (CarriesTray && !onRight ? .14f : 0f) + (o.CarriesTray && !o.Going ? .10f : 0f);
            if (c.magnitude >= need || Mathf.Abs(along) > need) continue;
            float shift = Mathf.Max(0f, onRight ? need - x : need + x);
            bool also = o.Going && Vector3.Dot(-rel, o.IntendedDirection) > -.15f && !(o.aligningContact && o.ServiceApproachDistance < .9f);
            total += left * ((onRight ? 1f : -1f) * shift * (also ? .60f : 1f) * Mathf.InverseLerp(1.8f, .7f, t));
        }
        // Los clientes que llegan o se van andan en grupo y no se apartan: les cede el paso entero.
        if (BistroBuilderWaiterObstacles.WalkingGroup(me, left, 3.2f, out Vector3 centre, out Vector3 theirs, out float spread))
        {
            Vector3 rel = centre - me, rv = theirs - v; rel.y = 0f;
            float t = rv.sqrMagnitude > .01f ? Mathf.Clamp(-Vector3.Dot(rel, rv) / rv.sqrMagnitude, 0f, 2f) : 0f; Vector3 c = rel + rv * t;
            float x = -Vector3.Dot(c, left), need = .46f + spread; bool onRight = x > -.12f;
            if (Mathf.Abs(x) < need && Mathf.Abs(Vector3.Dot(c, dir)) < need && Vector3.Dot(rel, dir) > -.3f)
                return Vector3.ClampMagnitude(total + left * ((onRight ? need - x : -(need + x)) * Mathf.InverseLerp(2f, 1.1f, t)), 1.05f);
        }
        return Vector3.ClampMagnitude(total, .62f);
    }

    /// <summary>¿Estoy en medio del camino de un compañero que sale con la bandeja cargada? Entonces, un paso a un lado.</summary>
    private bool MakeWay(out Vector3 to)
    {
        to = transform.position; if (CarriesTray) return false;
        foreach (var o in onDuty)
        {
            if (o == null || o == this || !o.CarriesTray || !o.isMoving || o.IntendedDirection == Vector3.zero) continue;
            Vector3 rel = transform.position - o.transform.position, dir = o.IntendedDirection; rel.y = 0f; float ahead = Vector3.Dot(rel, dir);
            if (rel.magnitude > 1.25f || ahead < -.10f) continue;
            Vector3 left = Vector3.Cross(dir, Vector3.up), aside = rel - dir * ahead; float off = aside.magnitude; if (off > .72f) continue;
            // La bandeja va a su izquierda: si duda, se aparta hacia la derecha de él.
            Vector3 way = off > .08f ? aside / off : -left; float metres = 1.05f * Time.deltaTime;
            foreach (Vector3 d in new[] { way, (way + dir).normalized, dir })
            {
                Vector3 p = transform.position + d * metres; bool free = BistroBuilderWaiterObstacles.Push(p, .2f, true).magnitude < .01f;
                for (int i = 0; free && i < onDuty.Count; i++)
                {
                    var q = onDuty[i]; if (q == null || q == this) continue; Vector3 g = p - q.transform.position, h = transform.position - q.transform.position; g.y = h.y = 0f;
                    if (g.magnitude < .50f && g.magnitude < h.magnitude) free = false;
                }
                if (free) { to = p; return true; }
            }
        }
        return false;
    }

    private float backUntil = -1f; private WaiterMovementView backFrom;
    private bool Stuck(float seconds) => isMoving && progressVersion == movementRequestVersion && BistroBuilderWaiterClock.Now - progressAt > seconds;
    /// <summary>Quién pasa primero si dos se quedan cara a cara: el que sale de entre dos sillas, luego el que lleva la bandeja cargada.</summary>
    private int PassingRank => ((chairDoors & 1) != 0 && currentRouteIndex == 0 ? 2 : 0) + (CarriesTray ? 1 : 0);

    /// <summary>Dos camareros atascados uno frente a otro: el que tiene menos prisa da unos pasos atrás, deja salir al otro y luego sigue.</summary>
    private bool StepBack(out Vector3 to)
    {
        to = transform.position; if (!useServiceMotion) return false;
        if (backUntil < 0f)
        {
            if (!Stuck(1.1f)) return false;
            foreach (var o in onDuty)
            {
                if (o == null || o == this || !o.Going || !o.Stuck(.5f) || o.backUntil >= 0f) continue;
                Vector3 d = o.transform.position - transform.position; d.y = 0f; if (d.magnitude > .95f) continue;
                int mine = PassingRank, theirs = o.PassingRank;
                if (mine > theirs || (mine == theirs && waiter.WaiterId < o.waiter.WaiterId)) continue;
                backFrom = o; backUntil = BistroBuilderWaiterClock.Now + 2.6f; break;
            }
            if (backUntil < 0f) return false;
        }
        Vector3 off = backFrom != null ? transform.position - backFrom.transform.position : Vector3.forward * 9f; off.y = 0f;
        if (backFrom == null || BistroBuilderWaiterClock.Now > backUntil || off.magnitude > 1.25f) { backUntil = -1f; backFrom = null; progressAt = BistroBuilderWaiterClock.Now; return false; }
        Vector3 way = off.sqrMagnitude > 1e-4f ? off.normalized : -transform.forward, dir = backFrom.IntendedDirection, across = Vector3.Cross(Vector3.up, dir != Vector3.zero ? dir : way);
        if (Vector3.Dot(across, way) < 0f) across = -across;
        float metres = .85f * Time.deltaTime, here = BistroBuilderWaiterObstacles.Push(transform.position, .20f, true).magnitude;
        foreach (Vector3 d in new[] { (way + across).normalized, way, across, (way - across).normalized })
        {
            Vector3 p = transform.position + d * metres;
            if (BistroBuilderWaiterObstacles.Push(p, .20f, true).magnitude > here + .0005f || Vector2.Distance(new Vector2(p.x, p.z), new Vector2(backFrom.transform.position.x, backFrom.transform.position.z)) < off.magnitude) continue;
            bool free = true; foreach (var q in onDuty) if (q != null && q != this && q != backFrom) { Vector3 g = p - q.transform.position, h = transform.position - q.transform.position; g.y = h.y = 0f; if (g.magnitude < .55f && g.magnitude < h.magnitude) free = false; }
            if (free) { to = p; break; }
        }
        return true;   // si no hay por dónde, al menos espera quieto
    }

    /// <summary>Hueco de espera del pase, corrido hacia el lado contrario a la sala: el que sale con la bandeja cargada no se encuentra al siguiente de frente.</summary>
    private Vector3 QueueAside(Vector3 slot)
    {
        if (!useServiceMotion || currentDestination == null || navigationService == null) return slot;
        Vector3 away = PassAwayDirection(currentDestination), lateral = Vector3.Cross(Vector3.up, away), mean = Vector3.zero; int n = 0;
        foreach (var s in BistroBuilderWaiterObstacles.Still) if (s.kind == BistroBuilderWaiterObstacles.Kind.Table) { mean += s.center; n++; }
        if (n == 0) return slot;
        float side = Vector3.Dot(mean / n - currentDestination.position, lateral) > 0f ? -1f : 1f; string owner = GetNavigationOwnerId();
        foreach (float metres in new[] { .85f, .60f })
        {
            Vector3 p = slot + lateral * (side * metres);
            if (BistroBuilderWaiterObstacles.Push(p, .25f, true).sqrMagnitude > .0004f || !navigationService.IsStandPointFree(owner, p, circulationRadius, true)) continue;
            if (navigationService.TryBuildRoute(owner + ":probe", BistroBuilderNavigationAgentMask.Waiter, transform.position, p, circulationRadius, probeRoute, out _, out _)) return p;
        }
        return slot;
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
        onDuty.Remove(this);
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

        if (!isMoving || currentDestination == null) { IntendedDirection = Vector3.zero; return; }

        if ((passQueueWaiting || passQueuePending) && TickPassQueue(ownerId)) return;

        if (!EnsureScheduledRouteReady(ownerId)) return;

        if (navigationService != null &&
            plannedNavigationRevision != navigationService.Revision)
            ReplanCurrentRoute(BistroBuilderNavigationReplanLevel.RouteSuffixRepair);

        // Si al dejar pasar a alguien lo han sacado del hueco entre dos sillas, vuelve a entrar por delante: en diagonal se queda atascado en el respaldo.
        if (useServiceMotion && (chairDoors & 2) != 0 && routePoints.Count >= 2 && currentRouteIndex == routePoints.Count - 1)
        {
            Vector3 door = routePoints[currentRouteIndex - 1], axis = routePoints[currentRouteIndex] - door, off = transform.position - door; axis.y = off.y = 0f;
            float length = axis.magnitude, inward = length > .01f ? Vector3.Dot(off, axis / length) : 0f;
            if (length > .15f && inward < length * .7f && (off - axis / length * inward).magnitude > .17f) currentRouteIndex--;
        }

        Vector3 movementTarget = currentRouteIndex < routePoints.Count
            ? routePoints[currentRouteIndex]
            : GetArrivalPosition();
        Vector3 plannedTarget = movementTarget;
        if (useServiceMotion)
        {
            Vector3 heading = movementTarget - transform.position; heading.y = 0f; float ahead = heading.magnitude;
            IntendedDirection = ahead > .02f ? heading / ahead : Vector3.zero;
            bool door = (chairDoors & 1) != 0 && currentRouteIndex == 0 || (chairDoors & 2) != 0 && currentRouteIndex >= routePoints.Count - 2;
            if (!door && ahead > .05f && Vector3.Distance(transform.position, GetArrivalPosition()) > .9f)
            {
                Vector3 aside = Sidestep(transform.position, false);
                sidestep = Vector3.Lerp(sidestep, aside, 1f - Mathf.Exp(-7f * Time.deltaTime));
                if (sidestep.magnitude > .03f)
                {
                    Vector3 aim = transform.position + IntendedDirection * .85f + sidestep * 1.25f; aim.y = movementTarget.y;
                    if (BistroBuilderWaiterObstacles.Push(Vector3.Lerp(transform.position, aim, .45f), .22f, true).magnitude < .02f) movementTarget = aim;
                }
            }
            else sidestep = Vector3.zero;
            if (StepBack(out Vector3 back))
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, serviceAcceleration * Time.deltaTime);
                Vector3 look = backFrom != null ? backFrom.transform.position - transform.position : transform.forward; look.y = 0f;
                if (look.sqrMagnitude > .0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 120f * Time.deltaTime);
                transform.position = back; navigationService?.ReportNavigationPosition(ownerId, transform.position); navigationService?.RefreshDestination(ownerId); return;
            }
        }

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
        // Junto a su sitio y sin nadie cerca no hay nada que negociar: si lleva casi un segundo sin acercarse, termina él los últimos pasos.
        bool finishing = false;
        if (useServiceMotion && navigationService != null)
        {
            float left = Vector3.Distance(transform.position, GetArrivalPosition());
            if (progressVersion != movementRequestVersion || left < progressBest - .015f) { progressVersion = movementRequestVersion; progressBest = left; progressAt = BistroBuilderWaiterClock.Now; }
            if (left < 1.1f && (finishingVersion == movementRequestVersion || BistroBuilderWaiterClock.Now - progressAt > .8f))
            {
                Vector3 step = Vector3.MoveTowards(transform.position, plannedTarget, Mathf.Clamp(currentSpeed, .35f, .9f) * Time.deltaTime);
                float near = Nearest(step);
                finishing = (near > .50f || near >= Nearest(transform.position)) && BistroBuilderWaiterObstacles.Push(step, .12f, true).magnitude <= BistroBuilderWaiterObstacles.Push(transform.position, .12f, true).magnitude + .002f;
                if (finishing) { finishingVersion = movementRequestVersion; movementTarget = plannedTarget; proposed = step; }
            }
        }
        bool canMove = finishing || navigationService == null ||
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
        if (!canMove && navigationService != null && movementTarget != plannedTarget)
        {   // por ese lado no cabe: por donde iba
            movementTarget = plannedTarget;
            canMove = navigationService.TryResolveMovementStep(ownerId, BistroBuilderNavigationAgentMask.Waiter, transform.position, movementTarget,
                stepSpeed, circulationRadius, 0, Time.deltaTime, out proposed, out decision);
        }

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
        // Al apartarse de un compañero no se mete en una silla ni en un comensal: sigue recto o espera a que pase.
        if (useServiceMotion && navigationService != null && !finishing)
        {
            float before = BistroBuilderWaiterObstacles.Push(transform.position, .15f, true).magnitude, after = BistroBuilderWaiterObstacles.Push(proposed, .15f, true).magnitude;
            if (after > .02f && after > before + .0005f && (currentRouteIndex < routePoints.Count - 1 || BistroBuilderWaiterObstacles.Push(GetArrivalPosition(), .15f, true).magnitude < .02f))
            {
                Vector3 straight = Vector3.MoveTowards(transform.position, movementTarget, stepSpeed * Time.deltaTime);
                float now = Nearest(transform.position), then = Nearest(straight);
                if (BistroBuilderWaiterObstacles.Push(straight, .15f, true).magnitude <= Mathf.Max(before, .02f) + .0005f && (then > .52f || then >= now)) { proposed = straight; squeezedSince = -1f; }
                else
                {   // espera un momento a que pase; si sigue ahí, resbala por el borde de la silla, nunca a través
                    if (squeezedSince < 0f) squeezedSince = Time.time;
                    if (now < .85f && Time.time - squeezedSince < .8f) proposed = transform.position;
                    else proposed = Vector3.MoveTowards(transform.position, proposed + BistroBuilderWaiterObstacles.Push(proposed, .15f, true), Mathf.Max(.6f, stepSpeed) * Time.deltaTime);
                }
            }
            else squeezedSince = -1f;
            // Si lo han apartado tanto que en línea recta tiene sillas por medio, no insiste contra ellas: busca otra vez el camino.
            Vector3 toward = movementTarget - transform.position; toward.y = 0f; bool walled = false;
            for (float m = .15f; !walled && m < Mathf.Min(.9f, toward.magnitude - .10f); m += .15f) walled = BistroBuilderWaiterObstacles.Push(transform.position + toward.normalized * m, .10f, true).magnitude > .06f;
            if (!walled) walledSince = -1f;
            else if (walledSince < 0f) walledSince = Time.time;
            else if (Time.time - walledSince > .5f && Time.time > replanAfter)
            {
                walledSince = -1f; replanAfter = Time.time + 1.5f; transform.position = proposed;
                navigationService.ReportNavigationPosition(ownerId, transform.position); navigationService.RefreshDestination(ownerId);
                RebuildRouteTo(GetArrivalPosition(), BistroBuilderNavigationReplanLevel.RouteSuffixRepair); return;
            }
        }
        // Quien va de vacío al pase cede el sitio al que sale con la bandeja cargada: se aparta de su camino en vez de quedarse los dos cara a cara.
        if (useServiceMotion && (passQueueWaiting || passQueuePending || inPassQueue) && MakeWay(out Vector3 way)) proposed = way;
        // Dos camareros no ocupan nunca el mismo sitio: si el paso lo mete en un compañero, le bordea; y si no hay por dónde, espera.
        if (useServiceMotion && navigationService != null)
        {
            const float Elbow = .47f; float now = Nearest(transform.position), then = Nearest(proposed);
            // Un cliente que se marcha cuenta igual que un compañero.
            bool walker = BistroBuilderWaiterObstacles.Walker(proposed, Mathf.Min(then, .44f), out Vector3 customer);
            if (walker) { then = Vector2.Distance(new Vector2(customer.x, customer.z), new Vector2(proposed.x, proposed.z)); now = Vector2.Distance(new Vector2(customer.x, customer.z), new Vector2(transform.position.x, transform.position.z)); }
            if (then < Elbow && then < now - .0003f)
            {
                if (elbowSince < 0f || Time.time - elbowLast > .6f) elbowSince = Time.time;
                elbowLast = Time.time;
                if (Time.time - elbowSince < 3f || then < .30f)
                {
                    Vector3 other = walker ? customer : proposed; float close = 9f;
                    if (!walker) foreach (var o in onDuty) if (o != null && o != this) { float d = Vector2.Distance(new Vector2(o.transform.position.x, o.transform.position.z), new Vector2(proposed.x, proposed.z)); if (d < close) { close = d; other = o.transform.position; } }
                    Vector3 step = proposed - transform.position, away = transform.position - other; away.y = 0f; away = away.sqrMagnitude > 1e-5f ? away.normalized : -transform.forward; float height = step.y; step.y = 0f;
                    float wanted = step.magnitude; step += away * Mathf.Max(0f, -Vector3.Dot(step, away));
                    if (step.magnitude < wanted * .35f) step += Vector3.Cross(-away, Vector3.up) * (wanted * .5f);   // de frente: cada uno por su izquierda
                    if (walker && now < .42f) step += away * (.7f * Time.deltaTime);
                    step.y = height; Vector3 round = transform.position + step;
                    proposed = BistroBuilderWaiterObstacles.Push(round, .15f, true).magnitude <= BistroBuilderWaiterObstacles.Push(transform.position, .15f, true).magnitude + .001f ? round : transform.position;
                }
            }
        }
        if (Trace && Time.time > traceAt && BistroBuilderWaiterObstacles.Push(proposed, .12f, false).magnitude > .03f)
        {
            traceAt = Time.time + .25f; BistroBuilderNavigationDecisionTrace seen = null; navigationService?.TryGetNavigationTrace(ownerId, out seen);
            Debug.Log("[ROCE] Camarero " + waiter.WaiterId + " en " + transform.position.ToString("0.00") + " hacia " + movementTarget.ToString("0.00") + " (punto " + currentRouteIndex + " de " + routePoints.Count + "), paso a " + proposed.ToString("0.000") + ", velocidad " + decision.velocity.ToString("0.00") + ": " + (seen != null ? seen.lastDecision : ""), this);
        }
        transform.position = proposed;
        navigationService?.ReportNavigationPosition(ownerId, transform.position);
        navigationService?.RefreshDestination(ownerId);

        if (currentRouteIndex < routePoints.Count - 1)
        {
            Vector3 point = routePoints[currentRouteIndex], off = transform.position - point; off.y = 0f;
            if (off.sqrMagnitude <= WaypointDistance * WaypointDistance) currentRouteIndex++;
            else if (useServiceMotion && off.magnitude < .75f && !((chairDoors & 1) != 0 && currentRouteIndex == 0) && !((chairDoors & 2) != 0 && currentRouteIndex >= routePoints.Count - 2))
            {   // si al apartarse ya lo ha dejado al lado, no vuelve atrás a pisarlo
                Vector3 next = routePoints[currentRouteIndex + 1] - point; next.y = 0f;
                if (Vector3.Dot(off, next) > 0f) currentRouteIndex++;
            }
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
            if (o == null || o == this || !o.Going) continue; Vector3 d = transform.position - o.transform.position; d.y = 0f;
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

        Vector3 away = new Vector3(-pass.x, 0f, -pass.z);
        if (away.sqrMagnitude < 0.01f) { away = -kitchen.PickupPoint.forward; away.y = 0f; }
        if (away.sqrMagnitude < 0.01f) away = Vector3.back;
        away.Normalize();
        Vector3 lateral = Vector3.Cross(Vector3.up, away);
        Vector3 spot = pass + WaitingSpotOffset(away, lateral);
        spot.y = transform.position.y;
        if (amongTables)
        {
            // Libre entre las mesas tapa el pasillo a los demás: si no le sale otra cosa enseguida, vuelve a su sitio junto a la cocina.
            // Si alguien ya está intentando pasar por ahí, se va sin esperar.
            for (float waited = 0f; waited < 1.5f && !InTheWay(); waited += .2f)
            {
                yield return new WaitForSeconds(.2f);
                if (waiter == null || waiter.CurrentState != WaiterState.Idle || isMoving) yield break;
            }
            Vector3 already = spot - transform.position; already.y = 0f; if (already.magnitude < .8f) yield break;
        }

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
                    slot = QueueAside(slot);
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

    /// <summary>
    /// Junto a una mesa se entra y se sale en línea recta por el hueco entre dos sillas (hasta detrás de los respaldos),
    /// en vez de cortar en diagonal por encima de ellas. Navigation sigue calculando el camino entre un hueco y otro.
    /// </summary>
    private void ThreadChairs(Vector3 target)
    {
        chairDoors = 0;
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
    public static bool Trace; private float traceAt;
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
                slot = QueueAside(slot);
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
            if (useServiceMotion && MakeWay(out Vector3 clear)) transform.position = clear;
            Vector3 facing = currentDestination.position - transform.position; facing.y = 0f;
            if (facing.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), TurnStep(facing));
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
