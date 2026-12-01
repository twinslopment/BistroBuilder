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
    private Transform characterVisual;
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
        current = source.gameObject.AddComponent<BistroBuilderWaiterServicePresentation>();
        current.Configure(defaults);
        return current;
    }

    private void Awake() { waiter = GetComponent<Waiter>(); }
    private void Start() { if (profile != null && !IsConfigured) Configure(profile); }
    private void OnDisable() { Cancel("Waiter disabled."); }

    public void Configure(BistroBuilderWaiterServiceProfile configuredProfile)
    {
        profile = configuredProfile;
        if (waiter == null) waiter = GetComponent<Waiter>();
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
            visual.name = "WaiterCharacter";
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
            characterVisual.position = position;
            GroundFeetOnFloor();
        }
        carryWeight = Mathf.MoveTowards(carryWeight, props != null && props.HasTray ? 1f : 0f, Time.deltaTime * 4f);
        if (carryLayer >= 0) animator.SetLayerWeight(carryLayer, carryWeight);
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

        if (Time.unscaledTime < nextFootLogAt) return;
        if (!float.IsNaN(lastLoggedFootOffset) && Mathf.Abs(footGroundOffset - lastLoggedFootOffset) < 0.05f) return;
        nextFootLogAt = Time.unscaledTime + 2f;
        lastLoggedFootOffset = footGroundOffset;
        Debug.Log("[SUELO] Camarero " + (waiter != null ? waiter.WaiterId.ToString() : name) + ": suelo y=" +
            visualFloorY.ToString("0.00") + " (detectado sobre '" + floorSourceName + "'), las suelas estaban a " +
            (sole - visualFloorY).ToString("0.00") + " m; correccion visual aplicada=" + footGroundOffset.ToString("0.00") + " m.", this);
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
        GetComponent<BistroBuilderMotionRecipePlayerV1>()?.ReturnToBaselinePose();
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
            gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.PresentBill || gesture == BistroBuilderWaiterGesture.CollectPayment || gesture == BistroBuilderWaiterGesture.Unload)
        {
            var movement = source.GetComponent<WaiterMovementView>();
            if (movement != null && presenter.Props.TryGetServiceContact(gesture, target, order, lineId, out var point, out var furniture))
            {
                // The service flow requests its final approach through the existing navigation authority.
                // The animation itself still preserves the logical root and cannot stretch a two-metre arm.
                yield return movement.MoveToSurfaceContact(point, furniture);
                if (!movement.HasReachedDestination) { result.Error = "No native navigation route reaches this furniture contact."; yield break; }
            }
        }
        yield return presenter.Play(gesture, target, result, confirm, order, lineId);
    }

    public IEnumerator Play(BistroBuilderWaiterGesture gesture, GameObject target,
        BistroBuilderWaiterGestureResult result, Func<bool> confirm = null,
        RestaurantOrder order = null, string lineId = null)
    {
        if ((gesture == BistroBuilderWaiterGesture.Pickup || gesture == BistroBuilderWaiterGesture.ClearTable) && props != null && !props.HasTray)
        {
            var takeTray = new BistroBuilderWaiterGestureResult();
            yield return Play(BistroBuilderWaiterGesture.TakeTray, target, takeTray);
            if (!takeTray.Succeeded) { result.Error = takeTray.Error; yield break; }
        }
        bool deviceGesture = gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.PresentBill || gesture == BistroBuilderWaiterGesture.CollectPayment;
        if (deviceGesture && props != null && props.HasTray)
        {
            if (props.CarriedCount > 0) { result.Error = "Cannot use a tablet while carrying a loaded tray."; yield break; }
            var stow = new BistroBuilderWaiterGestureResult();
            yield return Play(BistroBuilderWaiterGesture.StowTray, target, stow);
            if (!stow.Succeeded) { result.Error = stow.Error; yield break; }
        }
        if (IsBusy || !IsConfigured || !profile.TryGet(gesture, out var definition))
        { result.Error = "Waiter presentation unavailable or already occupied."; yield break; }
        ResolveService();
        if (service == null) { result.Error = "Animation V1 service is missing."; yield break; }
        if (props != null && (gesture == BistroBuilderWaiterGesture.Pickup || gesture == BistroBuilderWaiterGesture.ClearTable) && props.CarriedCount >= waiter.FoodDeliveryCapacity)
        { result.Error = "Tray has no free load slot."; yield break; }
        uint run = ++generation;
        activeResult = result;
        props?.Prepare(gesture, target, order, lineId);

        var family = gesture == BistroBuilderWaiterGesture.Pickup || gesture == BistroBuilderWaiterGesture.Serve || gesture == BistroBuilderWaiterGesture.ClearTable || gesture == BistroBuilderWaiterGesture.Unload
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
            commitNormalizedTime = definition.contactTime,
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
                float passWaitUntil = Time.unscaledTime + 12f;
                BistroBuilderSpatialLeaseDecision decision;
                while (!passCoordinator.TryAcquirePassTransfer(passOwner, 8f, out decision))
                {
                    // Pase ocupado por otro camarero: se espera turno en vez de abortar la ronda.
                    if (run != generation) { result.Error = decision.message; yield break; }
                    if (Time.unscaledTime >= passWaitUntil)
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
            if (!service.TryStart(request, out activeHandle, out string error)) { result.Error = error; yield break; }
            float remainingWatchdog = request.watchdogTimeoutSeconds + 4f;
            float nextPassRefresh = Time.unscaledTime + 1f;
            while (finished == null && run == generation && remainingWatchdog > 0f)
            {
                if (target == null && gesture != BistroBuilderWaiterGesture.Unload) { Cancel("Interaction target removed."); break; }
                if (!string.IsNullOrEmpty(passOwner) && Time.unscaledTime >= nextPassRefresh)
                {
                    if (passCoordinator == null || !passCoordinator.TryAcquirePassTransfer(passOwner, 8f, out _)) { Cancel("Kitchen pass reservation expired."); break; }
                    nextPassRefresh = Time.unscaledTime + 1f;
                }
                if (service.TryGetProgress(activeHandle, out var progress)) props?.UpdateGesture(gesture, progress.normalizedTime);
                if (Time.deltaTime > 0f) remainingWatchdog -= Time.unscaledDeltaTime;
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
                if (!result.Completed) GetComponent<BistroBuilderMotionRecipePlayerV1>()?.ReturnToBaselinePose();
            }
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
            (lease.expiresAtUnscaled > 0f ? (lease.expiresAtUnscaled - Time.unscaledTime).ToString("0.0") + "s" : "nunca") + "]";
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
