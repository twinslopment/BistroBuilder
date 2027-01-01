using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Connects existing waiter flows to Animation V1. Does not choose tasks, move the logical root,
/// reserve furniture, change orders, or own props. Domain mutations arrive as contact callbacks.
/// </summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderWaiterServicePresentation : MonoBehaviour
{
    [SerializeField] private BistroBuilderWaiterServiceProfile profile;
    private Waiter waiter;
    private Animator animator;
    private BistroBuilderCharacterAnimationServiceV1 service;
    private BistroBuilderWaiterServiceProps props;
    private BistroBuilderAnimationExecutionHandle activeHandle;
    private BistroBuilderWaiterGestureResult activeResult;
    private uint generation;
    private int carryLayer = -1;
    private float carryWeight;
    private BistroBuilderOperationalSpatialCoordinator passCoordinator;
    private string passOwner;

    /// <summary>
    /// SOLO BUILD DE REVISION: si el pase sigue bloqueado tras la espera, se registra quien lo
    /// bloquea y se continua el gesto sin la reserva espacial, para poder revisar las animaciones
    /// de recogida/servicio mientras se corrige la reserva real. La activa unicamente
    /// BistroBuilderWaiterPreviewDebugBootstrap; en el juego normal sigue valiendo false.
    /// </summary>
    public static bool PreviewAllowPassWithoutLease;
    /// <summary>Quién de la plantilla es camarera. Sin asignar, todos llevan el cuerpo de siempre.</summary>
    public static Func<int, bool> IsWaitress;
    private Transform characterVisual;
    // Gestos de mesa: están hechos con el borde a 11-18 cm del cuerpo y la navegación deja al camarero a unos 40.
    // El cuerpo visual (no la posición lógica) se acerca lo que falta mientras dura el gesto. x = derecha, y = delante.
    private const float MaxTableStep = 0.32f;
    private Vector3 tableStep, tableStepWanted, tableStepVelocity;
    private float approachStep;
    private float visualTurn, visualTurnVelocity; private bool visualTurnPrimed; private Quaternion visualTurnBase;
    private static readonly int WalkRate = Animator.StringToHash("WalkRate");
    private bool hasWalkRate;
    private BistroBuilderWaiterFluidMotion fluid;
    private WaiterMovementView movementView;
    // Entre dos gestos seguidos no se vuelve a la postura de reposo: se espera un instante por si llega el siguiente.
    private float releasePoseAt = -1f;
    private GameObject lastTarget; private float lastFinishedAt = -10f;
    private const float StandOff = .405f;   // distancia a la que deja la navegación (radio de paso + 12,5 cm)
    private float visualFloorY;
    // Correccion medida sobre los huesos de los pies: el cuerpo visual se dibujaba por encima del suelo.
    private float footGroundOffset;
    private bool footGroundInitialized;
    private float lastLoggedFootOffset = float.NaN;
    private float nextFootLogAt;
    private string floorSourceName = "posicion del actor";

    public bool IsConfigured => profile != null && animator != null && animator.isHuman;
    public bool IsBusy => activeResult != null;
    public BistroBuilderWaiterServiceProfile Profile => profile;
    public Animator Animator => animator;
    public BistroBuilderWaiterServiceProps Props => props;

    public static BistroBuilderWaiterServicePresentation Ensure(Waiter source)
    {
        if (source == null) return null;
        var current = source.GetComponent<BistroBuilderWaiterServicePresentation>();
        if (current != null) return current;
        // Legacy/headless fixtures keep their existing flows when no animation runtime is installed.
        if (FindFirstObjectByType<BistroBuilderCharacterAnimationServiceV1>() == null) return null;
        var defaults = Resources.Load<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceProfile.ResourcePath);
        if (defaults == null) return null;
        if (defaults.waitress != null && IsWaitress != null && IsWaitress(source.WaiterId)) defaults = defaults.waitress;
        current = source.gameObject.AddComponent<BistroBuilderWaiterServicePresentation>();
        current.Configure(defaults);
        return current;
    }

    private void Awake() { waiter = GetComponent<Waiter>(); }
    private void Start()
    {
        if (profile != null && !IsConfigured && IsCopy)
        {   // puede ser copia de una camarera: el perfil de partida es siempre el general
            var general = Resources.Load<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceProfile.ResourcePath); if (general != null) profile = general;
        }
        if (profile != null && !IsConfigured) Configure(profile.waitress != null && waiter != null && IsWaitress != null && IsWaitress(waiter.WaiterId) ? profile.waitress : profile);
    }
    private void OnDisable() { Cancel("Waiter disabled."); }

    /// <summary>
    /// Los camareros de más de cada turno se crean copiando a uno que ya está vestido. La copia traía el cuerpo y las cosas del otro sin medir el suelo
    /// (salían hundidos hasta la cintura y sin andar propio): se le quita todo eso y se viste desde cero.
    /// </summary>
    private bool IsCopy => characterVisual == null && transform.Find(VisualName) != null;
    private const string VisualName = "WaiterCharacter";
    private static readonly string[] Belongings = { VisualName, "ServiceTrayLeft", "OrderTablet", "PaymentTerminal", "Menu", "BillFolder", "WaterJug", "WineBottle", "CleaningCloth" };
    private void UndressCopy()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (System.Array.IndexOf(Belongings, child.name) >= 0 || child.GetComponent<BistroBuilderWaiterServiceItemVisual>() != null) DestroyImmediate(child.gameObject);
        }
    }

    public void Configure(BistroBuilderWaiterServiceProfile configuredProfile)
    {
        profile = configuredProfile;
        if (waiter == null) waiter = GetComponent<Waiter>();
        if (IsCopy) UndressCopy();
        animator = GetComponentInChildren<Animator>(true);
        if (animator == null && profile != null && profile.characterPrefab != null)
        {
            // Replace only the prototype body, preserving the logical actor, colliders and all domain components.
            Renderer prototype = GetComponent<Renderer>();
            // Legacy capsules use a centre pivot; their physical lower bound is the foot plane.
            // Actors already authored with a foot pivot need no offset. Never infer this from render bounds.
            Collider actorCollider = GetComponent<Collider>();
            float groundY = actorCollider != null && actorCollider.enabled ? actorCollider.bounds.min.y : transform.position.y;
            // Distintos prototipos de esta escena usan convenciones de pivote distintas (centrado vs. en los pies).
            // Inferir el suelo solo por el collider hunde o levanta al personaje segun el prototipo.
            // Un sondeo hacia el suelo real, ignorando el propio collider, es independiente de esa convencion.
            if (actorCollider != null && actorCollider.enabled)
            {
                Vector3 probeOrigin = new Vector3(transform.position.x, actorCollider.bounds.max.y + 0.25f, transform.position.z);
                float probeDistance = actorCollider.bounds.size.y + 2f;
                var hits = Physics.RaycastAll(probeOrigin, Vector3.down, probeDistance, ~0, QueryTriggerInteraction.Ignore);
                // El primer impacto podia ser un mueble (en la prueba, una silla a 0,92 m) y el camarero quedaba
                // flotando a esa altura todo el servicio. El suelo es la superficie horizontal mas baja bajo el actor.
                bool floorFound = false;
                foreach (var hit in hits)
                {
                    if (hit.collider == actorCollider || hit.collider.isTrigger || hit.normal.y < 0.7f) continue;
                    if (hit.collider.GetComponentInParent<Waiter>() != null) continue;
                    if (floorFound && hit.point.y >= groundY) continue;
                    groundY = hit.point.y;
                    floorSourceName = hit.collider.name;
                    floorFound = true;
                }
            }
            GameObject visual = Instantiate(profile.characterPrefab, transform);
            visual.name = VisualName;
            Vector3 scale = transform.lossyScale;
            visual.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(scale.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 1f / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
            visual.transform.localPosition = Vector3.zero;
            visual.transform.position += Vector3.up * (groundY - visual.transform.position.y);
            characterVisual = visual.transform;
            visualFloorY = groundY;
            if (prototype != null) prototype.enabled = false;
            animator = visual.GetComponentInChildren<Animator>();
        }
        if (animator == null || profile == null) return;
        animator.runtimeAnimatorController = profile.controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        carryLayer = animator.GetLayerIndex("CarryLeft");
        var player = GetComponent<BistroBuilderMotionRecipePlayerV1>();
        if (player == null) player = gameObject.AddComponent<BistroBuilderMotionRecipePlayerV1>();
        player.ConfigureRuntime(animator, GetComponent<BistroBuilderCharacterAnimationDriver>());
        player.FullBodyBlendSeconds = 0.3f;
        player.Choreographed = true;
        fluid = GetComponent<BistroBuilderWaiterFluidMotion>();
        if (fluid == null) fluid = gameObject.AddComponent<BistroBuilderWaiterFluidMotion>();
        fluid.Configure(animator);
        fluid.ControllerDriven = () => !player.IsDriving;
        hasWalkRate = false;
        foreach (var parameter in animator.parameters) if (parameter.nameHash == WalkRate) hasWalkRate = true;
        // Cada camarero empieza la espera en un punto distinto: si no, todos respiran a la vez.
        if (hasWalkRate) animator.Play("MocapIdle", 0, Mathf.Repeat(waiter.WaiterId * .37f, 1f));
        movementView = GetComponent<WaiterMovementView>();
        var binding = GetComponent<BistroBuilderAnimationActorBinding>();
        if (binding == null) binding = gameObject.AddComponent<BistroBuilderAnimationActorBinding>();
        binding.ConfigureRuntime(string.Empty, GetComponent<BistroBuilderCharacterAnimationDriver>(), player, GetComponent<BistroBuilderCharacterRigAdapter>(), GetComponent<BistroBuilderCarryPresenter>());
        var locomotion = GetComponent<BistroBuilderLocomotionAnimationPresenter>();
        if (locomotion == null) locomotion = gameObject.AddComponent<BistroBuilderLocomotionAnimationPresenter>();
        locomotion.ConfigureRuntime(animator);
        GetComponent<WaiterMovementView>()?.ConfigureServiceMotion(profile.walkSpeed, profile.acceleration);
        props = GetComponent<BistroBuilderWaiterServiceProps>();
        if (props == null) props = gameObject.AddComponent<BistroBuilderWaiterServiceProps>();
        props.Configure(profile, animator, waiter);
        fluid.Body = props.Body; props.Gait = fluid.Gait;
        // Some prototype waiters only had order-taking. Materialize the existing flows, not a parallel service system.
        if (FindFirstObjectByType<OrderSystem>(FindObjectsInactive.Include) != null)
        {
            if (GetComponent<WaiterTableServiceFlow>() == null) gameObject.AddComponent<WaiterTableServiceFlow>();
            if (GetComponent<FoodDeliveryServiceFlow>() == null) gameObject.AddComponent<FoodDeliveryServiceFlow>();
            if (GetComponent<BillServiceFlow>() == null) gameObject.AddComponent<BillServiceFlow>();
            if (GetComponent<TableCleaningServiceFlow>() == null) gameObject.AddComponent<TableCleaningServiceFlow>();
        }
        var canonical = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        if (canonical != null && canonical.GetComponent<BistroBuilderWaiterServiceVisualProjection>() == null)
            canonical.gameObject.AddComponent<BistroBuilderWaiterServiceVisualProjection>();
        ResolveService();
    }

    private void LateUpdate()
    {
        long __perf = BistroBuilderPerfProbe.Begin();
        try
        {
        if (!IsConfigured) return;
        // The prototype's authored service anchors have different pivot heights on the same floor.
        // Preserve the floor calibrated from its physical capsule while Navigation follows those anchors.
        if (characterVisual != null)
        {
            Vector3 position = characterVisual.position;
            position.y = visualFloorY + footGroundOffset;
            // El acercamiento a la mesa se hace andando, en el último medio metro; parado no se desliza. Se deshace al echar a andar.
            bool working = IsBusy && props != null && props.HasVisualContact, moving = movementView != null && movementView.IsMoving;
            Vector3 stepGoal = tableStep;
            if (working) stepGoal = tableStepWanted;
            else if (approachStep > 0f && movementView != null && movementView.ServiceApproachDistance < .55f) stepGoal = movementView.ServiceFacing * (approachStep * .6f);   // el resto, ya parado: con la pierna en el aire la rodilla daría en el mueble
            else if (moving)
            {
                Vector3 root = transform.position; root.y = characterVisual.position.y;
                stepGoal = Vector3.ClampMagnitude(BistroBuilderWaiterObstacles.Push(root, .17f, true), .30f);
            }
            else stepGoal = tableStep + BistroBuilderWaiterObstacles.Push(characterVisual.position, BistroBuilderWaiterObstacles.Body, false);   // parado, tampoco dentro de una silla
            tableStep = Vector3.SmoothDamp(tableStep, stepGoal, ref tableStepVelocity, .15f, 1.2f, Mathf.Max(.0001f, Time.deltaTime));
            Vector3 ahead = tableStep;
            if (releasePoseAt >= 0f && !IsBusy && (moving || BistroBuilderWaiterClock.Now >= releasePoseAt)) ReleasePose(.42f);
            if (fluid != null)
            {
                fluid.Walking = moving && movementView.CurrentSpeed > .22f && fluid.Speed > (fluid.Walking ? .13f : .22f);   // cediendo el paso no se queda con la pierna en el aire
                // mientras se gira en el sitio da pasos, no patina
                fluid.InGesture = false; fluid.Reach = props != null ? props.Reach : 0f;
                float clipSpeed = Mathf.Max(.3f, profile.walkClipSpeed), rate = Mathf.Clamp(fluid.Speed / (clipSpeed * .88f), .62f, 1.6f);
                fluid.Floor = visualFloorY; if (fluid.Gait != null && fluid.Gait.Weight > 0f) rate = fluid.Gait.ClipRate;
                if (hasWalkRate) animator.SetFloat(WalkRate, rate, .08f, Time.deltaTime);
                fluid.Stride = Mathf.Clamp01(fluid.Speed / (clipSpeed * rate));   // despacio da pasos cortos, no zancadas a cámara lenta
                fluid.KeepsTall = working && props.Gesture != BistroBuilderWaiterGesture.ClearTable;
                fluid.CarryingTray = props != null && props.HasTray;
                fluid.Liveliness = working ? .45f : moving ? .5f : 1f;
                fluid.LookAt(props != null && props.TryGetAttention(out Vector3 attention) ? attention : (Vector3?)null);
            }
            position.x = transform.position.x + ahead.x; position.z = transform.position.z + ahead.z;
            characterVisual.position = position;
            // Si se está abriendo de lado mientras anda, mira hacia donde va de verdad: no se desliza de costado.
            if (!visualTurnPrimed) { visualTurnPrimed = true; visualTurnBase = characterVisual.localRotation; }
            float lateral = moving && !working && approachStep <= 0f ? Vector3.Dot(tableStepVelocity, transform.right) : 0f;
            float turn = Mathf.Clamp(Mathf.Atan2(lateral, Mathf.Max(.6f, movementView != null ? movementView.CurrentSpeed : 0f)) * Mathf.Rad2Deg * .8f, -24f, 24f);
            visualTurn = Mathf.SmoothDamp(visualTurn, Mathf.Abs(turn) > 2f ? turn : 0f, ref visualTurnVelocity, .14f, 160f, Mathf.Max(.0001f, Time.deltaTime));
            characterVisual.localRotation = Quaternion.AngleAxis(visualTurn, Vector3.up) * visualTurnBase;
            if (movementView != null) { movementView.BodyPosition = characterVisual.position; movementView.CarriesTray = props != null && props.HasTray && props.CarriedCount > 0; }
            GroundFeetOnFloor();
        }
        carryWeight = Mathf.MoveTowards(carryWeight, props != null && props.HasTray ? 1f : 0f, Time.deltaTime * 4f);
        if (carryLayer >= 0) animator.SetLayerWeight(carryLayer, 0f);   // la bandeja la lleva BistroBuilderWaiterChoreography
            }
        finally { BistroBuilderPerfProbe.End("Camareros: presentacion", __perf); }
    }

    // El Animator ya ha escrito la pose al llegar a LateUpdate: se mide donde quedan realmente las suelas
    // y se desplaza el cuerpo visual para que el pie mas bajo pise el suelo calibrado. No toca la posicion
    // logica del camarero (navegacion, colisiones), solo su representacion.
    private void GroundFeetOnFloor()
    {
        if (animator == null || !animator.isHuman) return;
        Transform left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        if (left == null || right == null) return;
        float leftSole = left.position.y - animator.leftFeetBottomHeight;
        float rightSole = right.position.y - animator.rightFeetBottomHeight;
        float sole = Mathf.Min(leftSole, rightSole);
        float target = Mathf.Clamp(footGroundOffset + (visualFloorY - sole), -1.5f, 1.5f);
        float previous = footGroundOffset;
        footGroundOffset = footGroundInitialized ? Mathf.Lerp(footGroundOffset, target, 1f - Mathf.Exp(-12f * Time.deltaTime)) : target;
        footGroundInitialized = true;
        Vector3 position = characterVisual.position;
        position.y += footGroundOffset - previous;
        characterVisual.position = position;

        if (BistroBuilderWaiterClock.Now < nextFootLogAt) return;
        if (!float.IsNaN(lastLoggedFootOffset) && Mathf.Abs(footGroundOffset - lastLoggedFootOffset) < 0.05f) return;
        nextFootLogAt = BistroBuilderWaiterClock.Now + 2f;
        lastLoggedFootOffset = footGroundOffset;
        Debug.Log("[SUELO] Camarero " + (waiter != null ? waiter.WaiterId.ToString() : name) + ": suelo y=" +
            visualFloorY.ToString("0.00") + " (detectado sobre '" + floorSourceName + "'), las suelas estaban a " +
            (sole - visualFloorY).ToString("0.00") + " m; correccion visual aplicada=" + footGroundOffset.ToString("0.00") + " m.", this);
    }

    private void ReleasePose(float seconds)
    {
        releasePoseAt = -1f;
        fluid?.Bridge(seconds);
        GetComponent<BistroBuilderMotionRecipePlayerV1>()?.ReturnToBaselinePose();
    }

    public void Cancel(string reason)
    {
        generation++;
        if (activeResult != null) { activeResult.Cancelled = true; activeResult.Error = reason; }
        if (activeHandle.IsValid && service != null) service.TryInterrupt(activeHandle, reason);
        activeHandle = default;
        activeResult = null;
        ReleasePass();
        props?.HideDevices();
        props?.ReconcileCommittedItems();
        props?.AbortContact();
        ReleasePose(.35f);
    }

    /// <summary>Fallback retains legacy headless actors; configured actors require the real recipe to succeed.</summary>
    public static IEnumerator Perform(Waiter source, BistroBuilderWaiterGesture gesture, GameObject target,
        float legacyDuration, BistroBuilderWaiterGestureResult result, Func<bool> confirm = null,
        RestaurantOrder order = null, string lineId = null)
    {
        var presenter = source != null ? source.GetComponent<BistroBuilderWaiterServicePresentation>() : null;
        if (presenter == null || !presenter.IsConfigured)
        {
            yield return new WaitForSeconds(Mathf.Max(0.01f, legacyDuration));
            result.TryCommit(confirm);
            result.Completed = true;
            yield break;
        }
        if (gesture == BistroBuilderWaiterGesture.Pickup || gesture == BistroBuilderWaiterGesture.Serve || gesture == BistroBuilderWaiterGesture.ClearTable ||
            gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.PresentBill || gesture == BistroBuilderWaiterGesture.CollectPayment || gesture == BistroBuilderWaiterGesture.Unload ||
            gesture == BistroBuilderWaiterGesture.DeliverMenu || gesture == BistroBuilderWaiterGesture.PourWater || gesture == BistroBuilderWaiterGesture.PourWine)
        {
            var movement = source.GetComponent<WaiterMovementView>();
            // Segundo gesto en la misma mesa (carta y nota, cuenta y cobro): ya está en su sitio, encadena sin recolocarse.
            bool chained = target != null && presenter.lastTarget == target && BistroBuilderWaiterClock.Now - presenter.lastFinishedAt < 1f &&
                (gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.CollectPayment);
            float edge = WantedEdge(gesture);
            presenter.approachStep = edge > 0f ? StandOff - edge : 0f;
            // Lo que va a dejar o usar lo lleva ya en la mano al acercarse; la bandeja vacía la guarda antes.
            bool carriesProp = !chained && (gesture == BistroBuilderWaiterGesture.DeliverMenu || gesture == BistroBuilderWaiterGesture.PresentBill || gesture == BistroBuilderWaiterGesture.PourWater ||
                gesture == BistroBuilderWaiterGesture.PourWine || gesture == BistroBuilderWaiterGesture.ClearTable);
            if (carriesProp && !BistroBuilderWaiterServiceProps.WorksWithTray(gesture) && presenter.Props.HasTray && presenter.Props.CarriedCount == 0)
            {
                var stow = new BistroBuilderWaiterGestureResult();
                yield return presenter.Play(BistroBuilderWaiterGesture.StowTray, target, stow);
            }
            if (carriesProp) presenter.Props.BeginApproach(gesture);
            if (!chained && movement != null && presenter.Props.TryGetServiceContact(gesture, target, order, lineId, out var point, out var furniture))
            {
                // The service flow requests its final approach through the existing navigation authority.
                // The animation itself still preserves the logical root and cannot stretch a two-metre arm.
                yield return movement.MoveToSurfaceContact(point, furniture);
                if (!movement.HasReachedDestination) { presenter.Props.EndApproach(); result.Error = "No native navigation route reaches this furniture contact."; yield break; }
            }
        }
        yield return presenter.Play(gesture, target, result, confirm, order, lineId);
    }

    public IEnumerator Play(BistroBuilderWaiterGesture gesture, GameObject target,
        BistroBuilderWaiterGestureResult result, Func<bool> confirm = null,
        RestaurantOrder order = null, string lineId = null)
    {
        // (17/12) Limpiar la mesa ya no recoge platos en la bandeja: el camarero pasa el paño y los platos y bebidas se desvanecen.
        if (gesture == BistroBuilderWaiterGesture.Pickup && props != null && (!props.HasTray || props.TrayUnderArm))
        {
            var takeTray = new BistroBuilderWaiterGestureResult();
            yield return Play(BistroBuilderWaiterGesture.TakeTray, target, takeTray);
            if (!takeTray.Succeeded) { result.Error = takeTray.Error; yield break; }
        }
        bool deviceGesture = gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.PresentBill || gesture == BistroBuilderWaiterGesture.CollectPayment ||
            gesture == BistroBuilderWaiterGesture.DeliverMenu || gesture == BistroBuilderWaiterGesture.PourWater || gesture == BistroBuilderWaiterGesture.PourWine ||
            gesture == BistroBuilderWaiterGesture.ClearTable;   // con el paño en la mano no lleva la bandeja
        if (deviceGesture && props != null && props.HasTray)
        {
            if (props.CarriedCount > 0) { result.Error = "Cannot use a tablet while carrying a loaded tray."; yield break; }
            if (!BistroBuilderWaiterServiceProps.WorksWithTray(gesture))
            {
                var stow = new BistroBuilderWaiterGestureResult();
                yield return Play(BistroBuilderWaiterGesture.StowTray, target, stow);
                if (!stow.Succeeded) { result.Error = stow.Error; yield break; }
            }
        }
        if (IsBusy || !IsConfigured || !profile.TryGet(gesture, out var definition))
        { result.Error = "Waiter presentation unavailable or already occupied."; yield break; }
        ResolveService();
        if (service == null) { result.Error = "Animation V1 service is missing."; yield break; }
        if (props != null && gesture == BistroBuilderWaiterGesture.Pickup && props.CarriedCount >= waiter.FoodDeliveryCapacity)
        { result.Error = "Tray has no free load slot."; yield break; }
        uint run = ++generation;
        activeResult = result;
        props?.Prepare(gesture, target, order, lineId);
        bool keepsPlace = gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.CollectPayment || gesture == BistroBuilderWaiterGesture.StowTray;
        tableStepWanted = keepsPlace ? tableStep : MissingTableStep(gesture, target, order, lineId);
        approachStep = 0f;
        BistroBuilderMotionTiming timing = BistroBuilderWaiterGestureTimings.For(gesture);

        var family = gesture == BistroBuilderWaiterGesture.Pickup || gesture == BistroBuilderWaiterGesture.Serve || gesture == BistroBuilderWaiterGesture.Unload
            ? BistroBuilderInteractionFamily.Transfer : BistroBuilderInteractionFamily.Social;
        BistroBuilderAnimationTargetBinding targetBinding = target != null ? target.GetComponent<BistroBuilderAnimationTargetBinding>() : null;
        string slotId = string.Empty;
        if (targetBinding != null)
            for (int i = 0; i < targetBinding.Slots.Count; i++)
                if (targetBinding.Slots[i].Family == family) { slotId = targetBinding.Slots[i].SlotId; break; }
        var request = new BistroBuilderAnimationExecutionRequest
        {
            ownerId = "waiter:" + waiter.WaiterId,
            actorId = "waiter:" + waiter.WaiterId,
            family = family,
            operation = family == BistroBuilderInteractionFamily.Transfer ? BistroBuilderInteractionOperation.Place : BistroBuilderInteractionOperation.Use,
            requestedMotionId = definition.motionId,
            target = targetBinding != null && slotId.Length > 0 ? targetBinding.Handle : default,
            slotId = slotId,
            commitNormalizedTime = timing != null ? timing.Contact : definition.contactTime,
            startImmediately = true,
            requiresAuthoritativeCommit = true,
            protectedQualityWindow = true,
            watchdogTimeoutSeconds = 15f,
            recoveryMode = BistroBuilderMotionRecoveryMode.PreserveCommittedPose
        };
        var tasks = FindFirstObjectByType<WaiterTaskCoordinator>();
        var claims = FindFirstObjectByType<BistroBuilderWaiterTaskClaimCoordinator>();
        if (tasks != null && claims != null)
            foreach (var task in tasks.ActiveTasks)
                if (task.AssignedWaiter == waiter && (string.IsNullOrEmpty(lineId) || task.OrderLineId == lineId) && claims.TryGetClaim(task, out var claim))
                { request.logicalGrant = claim; break; }
        BistroBuilderMotionExecutionResult finished = null;
        Action<BistroBuilderAnimationExecutionHandle> onCommit = handle =>
        {
            if (!handle.Equals(activeHandle) || run != generation) return;
            bool ownsPass = string.IsNullOrEmpty(passOwner) || (passCoordinator != null && passCoordinator.TryAcquirePassTransfer(passOwner, 8f, out _));
            bool accepted = ownsPass && result.TryCommit(confirm);
            if (!ownsPass) result.Error = "The kitchen pass reservation was lost before contact.";
            if (accepted) props?.ConfirmContact(gesture, target, order, lineId);
            service.TryAcknowledgeAuthoritativeCommit(handle, accepted, result.Error);
        };
        Action<BistroBuilderMotionExecutionResult> onFinish = value => { if (value.handle.Equals(activeHandle)) finished = value; };
        service.AuthoritativeCommitRequested += onCommit;
        service.ExecutionFinished += onFinish;
        try
        {
            if (gesture == BistroBuilderWaiterGesture.Pickup && target != null && target.GetComponent<BistroBuilderKitchenSpatialAdapter>() != null)
            {
                passCoordinator = FindFirstObjectByType<BistroBuilderOperationalSpatialCoordinator>();
                passOwner = "waiter:" + waiter.WaiterId;
                if (passCoordinator == null)
                { result.Error = "The kitchen's BBSIS coordinator is unavailable."; yield break; }
                float passWaitUntil = BistroBuilderWaiterClock.Now + 12f;
                BistroBuilderSpatialLeaseDecision decision;
                while (!passCoordinator.TryAcquirePassTransfer(passOwner, 8f, out decision))
                {
                    // Pase ocupado por otro camarero: se espera turno en vez de abortar la ronda.
                    if (run != generation) { result.Error = decision.message; yield break; }
                    if (BistroBuilderWaiterClock.Now >= passWaitUntil)
                    {
                        string blocker = DescribePassBlocker(target);
                        if (!PreviewAllowPassWithoutLease) { result.Error = decision.message + " " + blocker; yield break; }
                        Debug.LogWarning("[PRUEBA PASE] Camarero " + waiter.WaiterId + ": pase bloqueado 12 s (" + decision.message +
                            " " + blocker + "). Build de revision: se recoge sin reserva espacial.", this);
                        ReleasePass();
                        break;
                    }
                    yield return new WaitForSecondsRealtime(0.25f);
                }
            }
            releasePoseAt = -1f;
            fluid?.Bridge(.38f);
            var player = GetComponent<BistroBuilderMotionRecipePlayerV1>();
            if (player != null) player.NextTiming = timing;
            if (!service.TryStart(request, out activeHandle, out string error)) { result.Error = error; yield break; }
            float remainingWatchdog = request.watchdogTimeoutSeconds + 4f;
            float nextPassRefresh = BistroBuilderWaiterClock.Now + 1f;
            while (finished == null && run == generation && remainingWatchdog > 0f)
            {
                if (target == null && gesture != BistroBuilderWaiterGesture.Unload) { Cancel("Interaction target removed."); break; }
                if (!string.IsNullOrEmpty(passOwner) && BistroBuilderWaiterClock.Now >= nextPassRefresh)
                {
                    if (passCoordinator == null || !passCoordinator.TryAcquirePassTransfer(passOwner, 8f, out _)) { Cancel("Kitchen pass reservation expired."); break; }
                    nextPassRefresh = BistroBuilderWaiterClock.Now + 1f;
                }
                if (service.TryGetProgress(activeHandle, out var progress)) props?.UpdateGesture(gesture, progress.normalizedTime);
                if (Time.deltaTime > 0f) remainingWatchdog -= BistroBuilderWaiterClock.Delta;
                yield return null;
            }
            if (finished == null && run == generation) Cancel("Gesture watchdog expired.");
            result.Completed = finished != null && finished.code == BistroBuilderMotionResultCode.Completed;
            if (!result.Completed && string.IsNullOrEmpty(result.Error)) result.Error = finished != null ? finished.message : "Gesture interrupted or timed out.";
        }
        finally
        {
            ReleasePass();
            service.AuthoritativeCommitRequested -= onCommit;
            service.ExecutionFinished -= onFinish;
            if (run == generation)
            {
                activeHandle = default;
                activeResult = null;
                props?.Finish(gesture);
                // (23/12) También al completarse: el grafo de un gesto de cuerpo entero seguía mandando sobre el Animator y el
                // camarero caminaba con la última postura (agachado tras limpiar la mesa).
                lastTarget = target; lastFinishedAt = BistroBuilderWaiterClock.Now;
                // Solo carta y cuenta tienen otro gesto justo detrás.
                bool followed = gesture == BistroBuilderWaiterGesture.DeliverMenu || gesture == BistroBuilderWaiterGesture.PresentBill;
                if (result.Completed && followed) releasePoseAt = BistroBuilderWaiterClock.Now + .30f; else ReleasePose(.42f);
            }
        }
    }

    /// <summary>Paso que falta (derecha, delante) para tener la mesa, o el vaso que se llena, donde lo tiene el gesto aprobado.</summary>
    private Vector3 MissingTableStep(BistroBuilderWaiterGesture gesture, GameObject table, RestaurantOrder order, string lineId)
    {
        bool pour = gesture == BistroBuilderWaiterGesture.PourWater || gesture == BistroBuilderWaiterGesture.PourWine;
        float wantedEdge = WantedEdge(gesture);
        if (wantedEdge < 0f) return Vector3.zero;
        if (props == null || !props.TryGetServiceContact(gesture, table, order, lineId, out Vector3 point, out Renderer furniture)) return Vector3.zero;
        Vector3 origin = transform.position; origin.y = furniture.bounds.center.y;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, forward);
        float edge = furniture.bounds.IntersectRay(new Ray(origin, forward), out float hit) ? hit : -1f;
        if (edge < 0f) return Vector3.zero;
        Vector2 step = new Vector2(0f, Mathf.Clamp(edge - wantedEdge, 0f, MaxTableStep));
        if (gesture == BistroBuilderWaiterGesture.Pickup || gesture == BistroBuilderWaiterGesture.Serve)
        {
            // Un pasito de lado para tener el plato o el vaso delante de la mano derecha en vez de estirarse.
            float limit = gesture == BistroBuilderWaiterGesture.Pickup ? .26f : .20f, wantedSide = Vector3.Dot(point - transform.position, right) - .14f;
            step.x = Mathf.Clamp(wantedSide, -limit, limit);
            if (gesture == BistroBuilderWaiterGesture.Serve) step.x = Mathf.Clamp(wantedSide, -.50f, .50f);
        }
        if (pour)
        {
            // Se vierte con el vaso delante, un poco a la derecha, a unos 38 cm; el cuerpo nunca entra en la mesa.
            Vector3 glass = point - transform.position;
            step.x = Mathf.Clamp(Vector3.Dot(glass, right) - 0.05f, -0.30f, 0.30f);
            step.y = Mathf.Clamp(Vector3.Dot(glass, forward) - 0.38f, 0f, Mathf.Clamp(edge - wantedEdge, 0f, MaxTableStep));
        }
        // De lado, hasta donde quepa el cuerpo: nunca dentro de una silla ni de un comensal.
        if (gesture != BistroBuilderWaiterGesture.Pickup)
        {
            float body = BistroBuilderWaiterObstacles.Body + (step.x > 0f ? .055f : 0f);   // hacia la derecha cuenta también el codo que trabaja: no se arrima al comensal de ese lado
            float free = 0f, sign = Mathf.Sign(step.x); Vector3 stand = transform.position + forward * step.y; float now = Mathf.Min(0f, BistroBuilderWaiterObstacles.Room(stand, body));
            while (free < Mathf.Abs(step.x) && BistroBuilderWaiterObstacles.Room(stand + right * (sign * Mathf.Min(free + .02f, Mathf.Abs(step.x))), body) >= now - .001f) free += .02f;
            step.x = sign * Mathf.Min(free, Mathf.Abs(step.x));
        }
        Debug.Log("[MESA] Camarero " + waiter.WaiterId + " " + gesture + ": objeto a " + Vector3.Dot(point - transform.position, right).ToString("0.00") + " m de lado y " + Vector3.Dot(point - transform.position, forward).ToString("0.00") + " de frente, borde a " + edge.ToString("0.00") + " m, paso " + step.ToString("0.00") +
 " m; superficie a " + (point.y - visualFloorY).ToString("0.00") + " m del suelo.", this);
        return forward * step.y + right * step.x;
    }

    /// <summary>Distancia del cuerpo al borde de la mesa con la que se hizo cada gesto (negativa: no se acerca).</summary>
    private static float WantedEdge(BistroBuilderWaiterGesture gesture) => 
        gesture == BistroBuilderWaiterGesture.ClearTable || gesture == BistroBuilderWaiterGesture.PourWater || gesture == BistroBuilderWaiterGesture.PourWine ||
        gesture == BistroBuilderWaiterGesture.PresentBill || gesture == BistroBuilderWaiterGesture.DeliverMenu || gesture == BistroBuilderWaiterGesture.Serve ? 0.25f :
        gesture == BistroBuilderWaiterGesture.Pickup ? 0.31f : -1f;   // el pase llega hasta el suelo: con menos, la rodilla da en él

    /// <summary>Al vaciar la bandeja en una mesa: llena los vasos con la jarra y las copas con la botella (un gesto por bebida).</summary>
    public static IEnumerator PourPendingDrinks(Waiter source, RestaurantTable table)
    {
        var presenter = source != null ? source.GetComponent<BistroBuilderWaiterServicePresentation>() : null;
        if (table == null || presenter == null || !presenter.IsConfigured || presenter.props == null || presenter.props.CarriedCount > 0) yield break;
        foreach (var gesture in new[] { BistroBuilderWaiterGesture.PourWater, BistroBuilderWaiterGesture.PourWine })
        {
            if (!presenter.profile.TryGet(gesture, out _) || !presenter.props.HasGlassToPour(table.gameObject, gesture)) continue;
            var result = new BistroBuilderWaiterGestureResult();
            yield return Perform(source, gesture, table.gameObject, 0.1f, result);
            if (!result.Completed) Debug.LogWarning("[MESA] Camarero " + source.WaiterId + ": no pudo servir la bebida (" + result.Error + ").", source);
        }
    }

    private static string DescribePassBlocker(GameObject kitchenTarget)
    {
        var adapter = kitchenTarget != null ? kitchenTarget.GetComponent<BistroBuilderKitchenSpatialAdapter>() : null;
        var spatial = FindFirstObjectByType<BistroBuilderSpatialInteractionService>();
        if (adapter == null || spatial == null || !adapter.TryGetPassVolume(out BistroBuilderSpatialVolume volume, out _))
            return "[bloqueador desconocido]";
        if (!spatial.TryFindBlockingLease(volume, out BistroBuilderSpatialLease lease) || lease == null)
            return "[sin lease bloqueante ahora]";
        return "[bloquea owner=" + lease.ownerId + " tipo=" + lease.kind + " puerto=" + lease.portId +
            " subject=" + lease.subjectId + " centro=" + lease.volume.center + " expiraEn=" +
            (lease.expiresAtUnscaled > 0f ? (lease.expiresAtUnscaled - BistroBuilderWaiterClock.Now).ToString("0.0") + "s" : "nunca") + "]";
    }

    private void ReleasePass()
    {
        if (!string.IsNullOrEmpty(passOwner)) passCoordinator?.ReleaseOperationalOwner(passOwner);
        passOwner = null;
    }

    private void ResolveService()
    {
        if (service == null) service = FindFirstObjectByType<BistroBuilderCharacterAnimationServiceV1>();
        service?.RefreshRegistry();
    }
}
