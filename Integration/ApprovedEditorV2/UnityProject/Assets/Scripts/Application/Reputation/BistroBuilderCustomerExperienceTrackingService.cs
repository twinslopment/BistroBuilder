using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 8B-8D. Mide la experiencia real de cada grupo y la cierra contra el cobro
/// financiero canónico. No es autoridad de servicio, comandas ni Finanzas.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bistro Builder/Reputation/Customer Experience Tracking Service")]
public sealed class BistroBuilderCustomerExperienceTrackingService : MonoBehaviour
{
    [SerializeField] private BistroBuilderReputationService reputationService;
    [SerializeField] private TableAssignmentSystem tableAssignmentSystem;
    [SerializeField] private OrderSystem orderSystem;
    [SerializeField] private BistroBuilderCanonicalOrderService canonicalOrderService;
    [SerializeField] private BistroBuilderFinanceService financeService;
    [SerializeField] private BistroBuilderDishCatalogService dishCatalogService;
    [SerializeField] private BistroBuilderRestaurantMenuService restaurantMenuService;
    [SerializeField] private BistroBuilderGeneralGameStateService generalGameStateService;
    [SerializeField] private BistroBuilderUpgradeEffectsService upgradeEffectsService;
    [SerializeField] private BistroBuilderAdvancedCustomerProfileService advancedCustomerProfileService;
    [SerializeField] private BistroBuilderAdvancedKitchenService advancedKitchenService;
    [SerializeField] private BistroBuilderServiceTimingCatalog serviceTimingCatalog;

    private readonly Dictionary<int, BistroBuilderReputationVisitRuntimeRecord> visitsByGroup =
        new Dictionary<int, BistroBuilderReputationVisitRuntimeRecord>();
    private readonly Dictionary<int, CustomerGroup> groupsById =
        new Dictionary<int, CustomerGroup>();
    private readonly Dictionary<string, int> groupByOrderId =
        new Dictionary<string, int>(StringComparer.Ordinal);
    private readonly List<int> staleGroupIds = new List<int>(16);

    public event Action ExperienceRuntimeChanged;
    public event Action<BistroBuilderAdvancedCustomerVisitOutcome>
        AdvancedVisitOutcomeCompleted;
    public int ActiveVisitCount
    {
        get
        {
            int count = 0;
            foreach (BistroBuilderReputationVisitRuntimeRecord visit in visitsByGroup.Values)
                if (visit != null && !visit.finalized) count++;
            return count;
        }
    }
    public int LastRecordedSatisfactionBasisPoints { get; private set; }
    public string LastRecordedExperienceId { get; private set; } = string.Empty;
    public BistroBuilderAdvancedCustomerProfileService AdvancedCustomerProfileService =>
        advancedCustomerProfileService;
    public BistroBuilderAdvancedCustomerExperienceResult LastAdvancedExperience { get; private set; }

    private void Awake() => CacheDependencies();

    private void OnEnable()
    {
        CacheDependencies();
        Subscribe();
        SynchronizeGroups();
    }

    private void OnDisable()
    {
        Unsubscribe();
        ClearTrackedGroupBindings();
    }

    private void Update()
    {
        if (!Application.isPlaying ||
            BistroBuilderActiveServiceRuntimeLoadScope.IsRestoring)
            return;

        SynchronizeGroups();
        float delta = Time.deltaTime;
        if (delta <= 0f) return;

        foreach (KeyValuePair<int, CustomerGroup> pair in groupsById)
        {
            if (pair.Value == null ||
                !visitsByGroup.TryGetValue(pair.Key, out var visit) ||
                visit == null || visit.finalized)
                continue;
            AccumulateWait(visit, pair.Value.CurrentState, delta);
        }
    }

    public bool ValidateConfiguration(out string error)
    {
        CacheDependencies();
        if (reputationService == null || tableAssignmentSystem == null ||
            orderSystem == null || canonicalOrderService == null ||
            financeService == null || dishCatalogService == null ||
            restaurantMenuService == null ||
            generalGameStateService == null ||
            upgradeEffectsService == null ||
            advancedCustomerProfileService == null ||
            serviceTimingCatalog == null)
        {
            error = "Experience Tracking necesita Reputación, clientes, comandas, Finanzas, catálogo y calendario.";
            return false;
        }
        if (!reputationService.ValidateConfiguration(out error) ||
            !orderSystem.ValidateConfiguration(out error) ||
            !canonicalOrderService.ValidateConfiguration(out error) ||
            !financeService.ValidateConfiguration(out error) ||
            !dishCatalogService.ValidateConfiguration(out error) ||
            !restaurantMenuService.ValidateConfiguration(out error) ||
            !generalGameStateService.ValidateConfiguration(out error) ||
            !upgradeEffectsService.ValidateConfiguration(out error) ||
            !advancedCustomerProfileService.ValidateConfiguration(out error) ||
            !serviceTimingCatalog.Validate(out error))
            return false;
        error = string.Empty;
        return true;
    }

    public BistroBuilderReputationRuntimeSnapshot CreateRuntimeSnapshot()
    {
        var snapshot = new BistroBuilderReputationRuntimeSnapshot();
        foreach (BistroBuilderReputationVisitRuntimeRecord visit in visitsByGroup.Values)
            snapshot.visits.Add(visit.DeepClone());
        snapshot.visits.Sort((a, b) => a.groupId.CompareTo(b.groupId));
        return snapshot;
    }

    /// <summary>
    /// Expone una copia de solo lectura del runtime de una visita activa.
    /// Permite a presentación/comportamiento reaccionar sin duplicar cronómetros.
    /// </summary>
    public bool TryGetRuntimeVisit(
        int groupId,
        out BistroBuilderReputationVisitRuntimeRecord visit)
    {
        visit = null;
        if (groupId < 1 ||
            !visitsByGroup.TryGetValue(groupId, out var stored) ||
            stored == null || stored.finalized)
            return false;
        visit = stored.DeepClone();
        return true;
    }

    public bool TryExplainServiceDelay(
        CustomerGroup group,
        BistroBuilderServiceTimingPhase phase,
        int mitigationBasisPoints,
        out string error)
    {
        error = string.Empty;
        if (group == null ||
            group.GroupId < 1 ||
            !Enum.IsDefined(typeof(BistroBuilderServiceTimingPhase), phase) ||
            !IsGroupWaitingForPhase(group, phase) ||
            mitigationBasisPoints <= 0 ||
            mitigationBasisPoints > 10000)
        {
            error =
                "La explicación de demora no es válida en este momento.";
            return false;
        }

        RegisterGroup(group);
        if (!visitsByGroup.TryGetValue(
                group.GroupId,
                out BistroBuilderReputationVisitRuntimeRecord visit
            ) ||
            visit == null ||
            visit.finalized)
        {
            error = "No existe una visita activa para explicar la demora.";
            return false;
        }

        if (GetDelayExplanationMitigation(visit, phase) > 0)
        {
            error = "La demora de esta necesidad ya fue explicada.";
            return false;
        }

        SetDelayExplanationMitigation(
            visit,
            phase,
            mitigationBasisPoints
        );
        visit.waiterContextActionCount = Math.Min(
            64,
            visit.waiterContextActionCount + 1
        );
        ExperienceRuntimeChanged?.Invoke();
        return true;
    }

    public bool TryExplainBillDelay(
        CustomerGroup group,
        int mitigationBasisPoints,
        out string error)
    {
        return TryExplainServiceDelay(
            group,
            BistroBuilderServiceTimingPhase.BillDelivery,
            mitigationBasisPoints,
            out error
        );
    }

    public bool TryApologizeForServiceIncident(
        CustomerGroup group,
        bool applyTimingIncidentRecovery,
        BistroBuilderServiceTimingPhase timingPhase,
        int timingMitigationBasisPoints,
        bool coverExplicitIncidents,
        out string error)
    {
        error = string.Empty;
        if (group == null ||
            group.GroupId < 1 ||
            (applyTimingIncidentRecovery &&
             !Enum.IsDefined(
                 typeof(BistroBuilderServiceTimingPhase),
                 timingPhase
             )) ||
            (!applyTimingIncidentRecovery && !coverExplicitIncidents) ||
            timingMitigationBasisPoints < 0 ||
            timingMitigationBasisPoints > 10000)
        {
            error = "La disculpa no es válida en este momento.";
            return false;
        }

        RegisterGroup(group);
        if (!visitsByGroup.TryGetValue(
                group.GroupId,
                out BistroBuilderReputationVisitRuntimeRecord visit
            ) ||
            visit == null ||
            visit.finalized)
        {
            error = "No existe una visita activa para aplicar la disculpa.";
            return false;
        }

        bool changed = false;

        if (applyTimingIncidentRecovery)
        {
            if (!IsGroupWaitingForPhase(group, timingPhase))
            {
                error =
                    "La incidencia temporal ya no está activa.";
                return false;
            }

            if (GetIncidentApologyMitigation(visit, timingPhase) == 0 &&
                timingMitigationBasisPoints > 0)
            {
                SetIncidentApologyMitigation(
                    visit,
                    timingPhase,
                    timingMitigationBasisPoints
                );
                changed = true;
            }
        }

        if (coverExplicitIncidents &&
            visit.recoverableServiceIncidentCount >
                visit.apologizedServiceIncidentCount)
        {
            visit.apologizedServiceIncidentCount =
                visit.recoverableServiceIncidentCount;
            RefreshServiceIncidentImpact(visit);
            changed = true;
        }

        if (!changed)
        {
            error = "Esta incidencia ya tiene una disculpa aplicada.";
            return false;
        }

        visit.waiterContextActionCount = Math.Min(
            64,
            visit.waiterContextActionCount + 1
        );
        ExperienceRuntimeChanged?.Invoke();
        return true;
    }

    public bool TryApologizeForIncident(
        CustomerGroup group,
        bool applyBillIncidentRecovery,
        int billMitigationBasisPoints,
        bool coverExplicitIncidents,
        out string error)
    {
        return TryApologizeForServiceIncident(
            group,
            applyBillIncidentRecovery,
            BistroBuilderServiceTimingPhase.BillDelivery,
            billMitigationBasisPoints,
            coverExplicitIncidents,
            out error
        );
    }

    private static bool IsGroupWaitingForPhase(
        CustomerGroup group,
        BistroBuilderServiceTimingPhase phase)
    {
        if (group == null)
            return false;

        switch (phase)
        {
            case BistroBuilderServiceTimingPhase.TakeOrder:
                return group.CurrentState ==
                    CustomerGroupState.WaitingForWaiter;
            case BistroBuilderServiceTimingPhase.FoodDelivery:
                return group.CurrentState ==
                    CustomerGroupState.WaitingForFood;
            case BistroBuilderServiceTimingPhase.BillDelivery:
                return group.CurrentState ==
                    CustomerGroupState.WaitingForBill;
            default:
                return false;
        }
    }

    private static int GetDelayExplanationMitigation(
        BistroBuilderReputationVisitRuntimeRecord visit,
        BistroBuilderServiceTimingPhase phase)
    {
        if (visit == null)
            return 0;

        switch (phase)
        {
            case BistroBuilderServiceTimingPhase.TakeOrder:
                return visit.waiterDelayExplanationMitigationBasisPoints;
            case BistroBuilderServiceTimingPhase.FoodDelivery:
                return visit.foodDelayExplanationMitigationBasisPoints;
            case BistroBuilderServiceTimingPhase.BillDelivery:
                return visit.billDelayExplanationMitigationBasisPoints;
            default:
                return 0;
        }
    }

    private static int GetIncidentApologyMitigation(
        BistroBuilderReputationVisitRuntimeRecord visit,
        BistroBuilderServiceTimingPhase phase)
    {
        if (visit == null)
            return 0;

        switch (phase)
        {
            case BistroBuilderServiceTimingPhase.TakeOrder:
                return visit.waiterIncidentApologyMitigationBasisPoints;
            case BistroBuilderServiceTimingPhase.FoodDelivery:
                return visit.foodIncidentApologyMitigationBasisPoints;
            case BistroBuilderServiceTimingPhase.BillDelivery:
                return visit.billIncidentApologyMitigationBasisPoints;
            default:
                return 0;
        }
    }

    private static void SetDelayExplanationMitigation(
        BistroBuilderReputationVisitRuntimeRecord visit,
        BistroBuilderServiceTimingPhase phase,
        int value)
    {
        switch (phase)
        {
            case BistroBuilderServiceTimingPhase.TakeOrder:
                visit.waiterDelayExplanationMitigationBasisPoints = value;
                break;
            case BistroBuilderServiceTimingPhase.FoodDelivery:
                visit.foodDelayExplanationMitigationBasisPoints = value;
                break;
            case BistroBuilderServiceTimingPhase.BillDelivery:
                visit.billDelayExplanationMitigationBasisPoints = value;
                break;
        }
    }

    private static void SetIncidentApologyMitigation(
        BistroBuilderReputationVisitRuntimeRecord visit,
        BistroBuilderServiceTimingPhase phase,
        int value)
    {
        switch (phase)
        {
            case BistroBuilderServiceTimingPhase.TakeOrder:
                visit.waiterIncidentApologyMitigationBasisPoints = value;
                break;
            case BistroBuilderServiceTimingPhase.FoodDelivery:
                visit.foodIncidentApologyMitigationBasisPoints = value;
                break;
            case BistroBuilderServiceTimingPhase.BillDelivery:
                visit.billIncidentApologyMitigationBasisPoints = value;
                break;
        }
    }

    public static bool IsRecoverableServiceIncidentKind(
        BistroBuilderAdvancedOrderIncidentKind incidentKind)
    {
        switch (incidentKind)
        {
            case BistroBuilderAdvancedOrderIncidentKind.WrongDish:
            case BistroBuilderAdvancedOrderIncidentKind.DuplicateOrder:
            case BistroBuilderAdvancedOrderIncidentKind.KitchenError:
            case BistroBuilderAdvancedOrderIncidentKind.QualityIssue:
            case BistroBuilderAdvancedOrderIncidentKind.AllergyRisk:
            case BistroBuilderAdvancedOrderIncidentKind.MissingItem:
            case BistroBuilderAdvancedOrderIncidentKind.ServiceError:
                return true;
            default:
                return false;
        }
    }

    public bool TryApplyWaiterContextAction(
        CustomerGroup group,
        BistroBuilderWaiterContextActionKind action,
        out string error)
    {
        error = string.Empty;
        if (group == null || group.GroupId < 1 ||
            !Enum.IsDefined(typeof(BistroBuilderWaiterContextActionKind), action) ||
            action == BistroBuilderWaiterContextActionKind.None)
        {
            error = "La acción contextual de camarero es inválida.";
            return false;
        }

        RegisterGroup(group);
        if (!visitsByGroup.TryGetValue(
                group.GroupId,
                out BistroBuilderReputationVisitRuntimeRecord visit
            ) || visit == null || visit.finalized)
        {
            error = "No existe una visita activa para aplicar la atención contextual.";
            return false;
        }

        switch (action)
        {
            case BistroBuilderWaiterContextActionKind.Apologize:
                visit.waiterCareCreditSeconds = Math.Min(
                    20f, visit.waiterCareCreditSeconds + 3f);
                break;
            case BistroBuilderWaiterContextActionKind.CalmCustomer:
                visit.waiterCareCreditSeconds = Math.Min(
                    20f, visit.waiterCareCreditSeconds + 7f);
                break;
            case BistroBuilderWaiterContextActionKind.ExplainDelay:
                visit.foodCareCreditSeconds = Math.Min(
                    25f, visit.foodCareCreditSeconds + 5f);
                break;
            case BistroBuilderWaiterContextActionKind.ReviewOrder:
                visit.waiterCareCreditSeconds = Math.Min(
                    20f, visit.waiterCareCreditSeconds + 2f);
                break;
            case BistroBuilderWaiterContextActionKind.AccelerateBill:
                visit.billCareCreditSeconds = Math.Min(
                    15f, visit.billCareCreditSeconds + 5f);
                break;
            case BistroBuilderWaiterContextActionKind.SuggestiveSale:
                break;
        }

        visit.waiterContextActionCount = Math.Min(
            64, visit.waiterContextActionCount + 1);
        ExperienceRuntimeChanged?.Invoke();
        return true;
    }
    public bool TryRestoreRuntimeSnapshot(
        BistroBuilderReputationRuntimeSnapshot snapshot,
        out string error)
    {
        if (!TryValidateRuntimeSnapshot(snapshot, out error))
            return false;

        ClearTrackedGroupBindings();
        visitsByGroup.Clear();
        groupByOrderId.Clear();
        for (int i = 0; i < snapshot.visits.Count; i++)
        {
            BistroBuilderReputationVisitRuntimeRecord visit = snapshot.visits[i].DeepClone();
            visitsByGroup.Add(visit.groupId, visit);
            if (!visit.finalized &&
                !string.IsNullOrWhiteSpace(visit.canonicalOrderId))
                groupByOrderId[visit.canonicalOrderId] = visit.groupId;
        }
        SynchronizeRecoverableServiceIncidentsForAllVisits();
        SynchronizeGroups();
        ExperienceRuntimeChanged?.Invoke();
        error = string.Empty;
        return true;
    }

    public bool TryResetRuntimeForLegacyLoad(out string error)
    {
        ClearTrackedGroupBindings();
        visitsByGroup.Clear();
        groupByOrderId.Clear();
        LastAdvancedExperience = null;
        ExperienceRuntimeChanged?.Invoke();
        error = string.Empty;
        return true;
    }

    public static bool TryValidateRuntimeSnapshot(
        BistroBuilderReputationRuntimeSnapshot snapshot,
        out string error)
    {
        if (snapshot == null ||
            !string.Equals(snapshot.schemaId,
                BistroBuilderReputationRuntimeSnapshot.CurrentSchemaId,
                StringComparison.Ordinal) ||
            snapshot.schemaVersion != BistroBuilderReputationRuntimeSnapshot.CurrentSchemaVersion ||
            snapshot.visits == null || snapshot.visits.Count > 128)
        {
            error = "reputation.runtime contiene una cabecera inválida.";
            return false;
        }

        var groups = new HashSet<int>();
        var orders = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < snapshot.visits.Count; i++)
        {
            var visit = snapshot.visits[i];
            if (!BistroBuilderCustomerExperienceEvaluator.TryValidateRuntimeVisit(
                    visit, out error) || !groups.Add(visit.groupId))
                return false;
            if (!string.IsNullOrWhiteSpace(visit.canonicalOrderId) &&
                (!BistroBuilderOrderIdUtility.IsValid(visit.canonicalOrderId) ||
                 !orders.Add(visit.canonicalOrderId)))
            {
                error = "reputation.runtime contiene una comanda inválida o duplicada.";
                return false;
            }
        }
        error = string.Empty;
        return true;
    }

    private void SynchronizeGroups()
    {
        if (tableAssignmentSystem == null) return;
        IReadOnlyList<CustomerGroup> registered = tableAssignmentSystem.RegisteredGroups;
        for (int i = 0; i < registered.Count; i++)
            RegisterGroup(registered[i]);

        staleGroupIds.Clear();
        foreach (KeyValuePair<int, CustomerGroup> pair in groupsById)
            if (pair.Value == null || !ContainsReference(registered, pair.Value))
                staleGroupIds.Add(pair.Key);
        for (int i = 0; i < staleGroupIds.Count; i++)
        {
            int id = staleGroupIds[i];
            if (groupsById.TryGetValue(id, out CustomerGroup group) && group != null)
                group.StateChanged -= HandleGroupStateChanged;
            groupsById.Remove(id);
            if (visitsByGroup.TryGetValue(id, out BistroBuilderReputationVisitRuntimeRecord visit))
            {
                if (visit != null && !string.IsNullOrWhiteSpace(visit.canonicalOrderId))
                    groupByOrderId.Remove(visit.canonicalOrderId);
                visitsByGroup.Remove(id);
            }
        }
    }

    private void RegisterGroup(CustomerGroup group)
    {
        if (group == null || group.GroupId < 1) return;

        if (groupsById.TryGetValue(
                group.GroupId,
                out CustomerGroup trackedGroup
            ))
        {
            if (ReferenceEquals(trackedGroup, group) && visitsByGroup.ContainsKey(group.GroupId)) return;
            if (!ReferenceEquals(trackedGroup, group))
            {
                if (trackedGroup != null)
                    trackedGroup.StateChanged -= HandleGroupStateChanged;

                groupsById[group.GroupId] = group;
            }
        }
        else
        {
            groupsById.Add(group.GroupId, group);
        }

        group.StateChanged -= HandleGroupStateChanged;
        group.StateChanged += HandleGroupStateChanged;

        if (!visitsByGroup.ContainsKey(group.GroupId))
            visitsByGroup.Add(group.GroupId, CreateVisit(group));
    }

    private void ClearTrackedGroupBindings()
    {
        foreach (CustomerGroup group in groupsById.Values)
        {
            if (group != null)
                group.StateChanged -= HandleGroupStateChanged;
        }

        groupsById.Clear();
        staleGroupIds.Clear();
    }

    private BistroBuilderReputationVisitRuntimeRecord CreateVisit(CustomerGroup group)
    {
        BistroBuilderCustomerAcquisitionTag tag =
            group.GetComponent<BistroBuilderCustomerAcquisitionTag>();
        return new BistroBuilderReputationVisitRuntimeRecord
        {
            groupId = group.GroupId,
            segmentId = tag != null && !string.IsNullOrWhiteSpace(tag.SegmentId)
                ? tag.SegmentId : "general",
            partySize = group.GroupSize,
            discoverySource = ResolveDiscoverySource(tag),
            foodQualityPotentialBasisPoints = Mathf.Clamp(7000 +
                upgradeEffectsService.FoodQualityPotentialBonusBasisPoints, 0, 10000),
            ambienceScoreBasisPoints = Mathf.Clamp(5000 +
                upgradeEffectsService.AmbienceBonusBasisPoints, 0, 10000)
        };
    }

    private void HandleGroupStateChanged(CustomerGroup group, CustomerGroupState state)
    {
        if (group == null) return;
        RegisterGroup(group);
        if (state == CustomerGroupState.Finished &&
            visitsByGroup.TryGetValue(group.GroupId, out var visit) &&
            !visit.finalized &&
            string.IsNullOrWhiteSpace(visit.canonicalOrderId))
        {
            FinalizeVisit(visit, out _);
        }
    }

    // Sentarse, esperar y marcharse sin comer es una mala visita aunque la espera fuese corta.
    private const int LeftWithoutEatingPenaltyBasisPoints = 5000;

    private void HandleGroupLeftWithoutOrder(CustomerGroup group, RestaurantTable table, bool outOfStock)
    {
        RegisterGroup(group);
        if (!visitsByGroup.TryGetValue(group.GroupId, out var visit) || visit.finalized) return;

        // Una comanda anulada al nacer no cuenta como servida: la visita se cierra al salir por la puerta.
        if (!string.IsNullOrWhiteSpace(visit.canonicalOrderId)) groupByOrderId.Remove(visit.canonicalOrderId);
        visit.canonicalOrderId = string.Empty;
        visit.referenceAmountCents = 0L;
        visit.serviceIncidentPenaltyBasisPoints = LeftWithoutEatingPenaltyBasisPoints;
        visit.serviceIncidentApologyRecoveryBasisPoints = 0;
        ExperienceRuntimeChanged?.Invoke();
    }

    private void HandleOrderCreated(RestaurantOrder order)
    {
        if (order?.CustomerGroup == null || !order.HasCanonicalOrder) return;
        RegisterGroup(order.CustomerGroup);
        if (!visitsByGroup.TryGetValue(order.CustomerGroup.GroupId, out var visit))
            return;

        if (!string.IsNullOrWhiteSpace(visit.canonicalOrderId))
            groupByOrderId.Remove(visit.canonicalOrderId);
        visit.canonicalOrderId = order.CanonicalOrderId;
        groupByOrderId[order.CanonicalOrderId] = visit.groupId;
        PopulateOrderReference(order.CanonicalOrderId, visit);
        ExperienceRuntimeChanged?.Invoke();
    }

    private void HandleCanonicalOrderChanged(
        BistroBuilderCanonicalOrderChangedEvent change)
    {
        if (string.IsNullOrWhiteSpace(change.OrderId) ||
            canonicalOrderService == null ||
            !groupByOrderId.TryGetValue(change.OrderId, out int groupId) ||
            !visitsByGroup.TryGetValue(
                groupId,
                out BistroBuilderReputationVisitRuntimeRecord visit
            ) ||
            visit == null ||
            visit.finalized ||
            !canonicalOrderService.TryGetOrderSnapshot(
                change.OrderId,
                out BistroBuilderCanonicalOrder order
            ) ||
            order == null)
        {
            return;
        }

        if (SynchronizeRecoverableServiceIncidents(order, visit))
            ExperienceRuntimeChanged?.Invoke();
    }

    private void HandleOrderCompleted(RestaurantOrder order)
    {
        if (order == null || !order.HasCanonicalOrder ||
            !groupByOrderId.TryGetValue(order.CanonicalOrderId, out int groupId) ||
            !visitsByGroup.TryGetValue(groupId, out var visit))
            return;

        visit.orderCompleted = true;
        if (visit.financeCaptured)
        {
            FinalizeVisit(visit, out _);
            return;
        }

        if (canonicalOrderService.TryGetOrderSnapshot(
                order.CanonicalOrderId, out BistroBuilderCanonicalOrder canonical) &&
            canonical != null && canonical.CalculateTotalPriceCents() == 0)
        {
            visit.financeCaptured = true;
            visit.paidAmountCents = 0L;
            FinalizeVisit(visit, out _);
        }
    }

    private void HandleFinanceTransaction(BistroBuilderFinanceTransactionRecord transaction)
    {
        if (transaction == null || transaction.kind != BistroBuilderFinanceTransactionKind.Credit ||
            !string.Equals(transaction.sourceSystemId,
                BistroBuilderSalesRevenuePolicy.SourceSystemId, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(transaction.sourceReferenceId) ||
            !groupByOrderId.TryGetValue(transaction.sourceReferenceId, out int groupId) ||
            !visitsByGroup.TryGetValue(groupId, out var visit))
            return;

        visit.financeCaptured = true;
        visit.paidAmountCents = transaction.amountCents;
        if (visit.orderCompleted)
            FinalizeVisit(visit, out _);
    }

    private bool FinalizeVisit(
        BistroBuilderReputationVisitRuntimeRecord visit,
        out string error)
    {
        error = string.Empty;
        if (visit == null || visit.finalized) return true;
        if (!BistroBuilderCustomerExperienceEvaluator.TryEvaluate(
                visit, generalGameStateService.DayIndex,
                out BistroBuilderCustomerExperienceRecord experience,
                out error))
            return false;

        LastAdvancedExperience = null;
        if (advancedCustomerProfileService.TryGetGroupProfile(
                visit.groupId,
                out BistroBuilderAdvancedCustomerGroupProfile groupProfile))
        {
            if (!BistroBuilderAdvancedCustomerExperienceEngine.TryEvaluate(
                    visit, experience, groupProfile,
                    out BistroBuilderAdvancedCustomerExperienceResult advanced,
                    out error))
                return false;
            experience.serviceScoreBasisPoints = advanced.aggregateServiceBasisPoints;
            experience.waitingScoreBasisPoints = advanced.aggregateWaitingBasisPoints;
            experience.foodQualityScoreBasisPoints = advanced.aggregateFoodQualityBasisPoints;
            experience.valueForMoneyScoreBasisPoints = advanced.aggregateValueBasisPoints;
            experience.ambienceScoreBasisPoints = advanced.aggregateAmbienceBasisPoints;
            experience.overallSatisfactionBasisPoints = advanced.aggregateSatisfactionBasisPoints;
            LastAdvancedExperience = advanced.DeepClone();
        }

        if (!reputationService.TryRecordExperience(
                experience, out _, out error))
            return false;

        visit.finalized = true;
        if (!string.IsNullOrWhiteSpace(visit.canonicalOrderId))
            groupByOrderId.Remove(visit.canonicalOrderId);

        var completedOutcome = new BistroBuilderAdvancedCustomerVisitOutcome
        {
            groupId = visit.groupId,
            experienceId = experience.experienceId,
            segmentId = experience.segmentId,
            dayIndex = experience.dayIndex,
            paidAmountCents = visit.paidAmountCents,
            overallSatisfactionBasisPoints = experience.overallSatisfactionBasisPoints,
            waitingScoreBasisPoints = experience.waitingScoreBasisPoints,
            foodQualityScoreBasisPoints = experience.foodQualityScoreBasisPoints,
            valueForMoneyScoreBasisPoints = experience.valueForMoneyScoreBasisPoints
        };
        AdvancedVisitOutcomeCompleted?.Invoke(completedOutcome);

        LastRecordedSatisfactionBasisPoints = experience.overallSatisfactionBasisPoints;
        LastRecordedExperienceId = experience.experienceId;
        ExperienceRuntimeChanged?.Invoke();
        return true;
    }

    private void PopulateOrderReference(
        string orderId,
        BistroBuilderReputationVisitRuntimeRecord visit)
    {
        if (!canonicalOrderService.TryGetOrderSnapshot(
                orderId, out BistroBuilderCanonicalOrder order) || order == null)
            return;

        long reference = 0L;
        float expected = 0f;
        long quality = 0L;
        int qualityCount = 0;
        for (int i = 0; i < order.Lines.Count; i++)
        {
            BistroBuilderCanonicalOrderLine line = order.Lines[i];
            if (line == null || line.State == BistroBuilderCanonicalOrderLineState.Cancelled)
                continue;

            if (dishCatalogService.TryGetDefinition(
                    line.DishId, out BistroBuilderDishDefinition dish) && dish != null)
            {
                reference += dish.BasePriceCents;
                expected = Mathf.Max(
                    expected,
                    ResolveEffectivePreparationSeconds(
                        line.DishId,
                        dish
                    )
                );
                int potential = 6500 + (dish.Complexity - 1) * 250;
                if (line.WasSignatureDishAtOrder) potential += 500;
                quality += Mathf.Clamp(potential, 5000, 9500);
                qualityCount++;
            }
            else
            {
                reference += line.PriceCentsAtOrder;
            }
        }

        visit.referenceAmountCents = Math.Max(0L, reference);
        // La receta está en segundos de cocina; el cliente espera segundos reales.
        visit.expectedFoodSeconds =
            BistroBuilderServiceTempo.ExpectedFoodSeconds(expected);
        if (qualityCount > 0)
            visit.foodQualityPotentialBasisPoints =
                Mathf.Clamp((int)Math.Round(quality / (double)qualityCount), 0, 10000);

        SynchronizeRecoverableServiceIncidents(order, visit);
    }

    private float ResolveEffectivePreparationSeconds(
        string dishId,
        BistroBuilderDishDefinition fallbackDefinition)
    {
        if (restaurantMenuService != null &&
            restaurantMenuService.TryResolvePreparationSettings(
                dishId,
                out _,
                out int preparationSeconds,
                out _
            ) &&
            preparationSeconds > 0)
        {
            return preparationSeconds;
        }

        return fallbackDefinition != null
            ? Mathf.Max(4f, fallbackDefinition.BasePreparationSeconds)
            : 4f;
    }

    private void SynchronizeRecoverableServiceIncidentsForAllVisits()
    {
        if (canonicalOrderService == null)
            return;

        foreach (BistroBuilderReputationVisitRuntimeRecord visit in
                 visitsByGroup.Values)
        {
            if (visit == null ||
                visit.finalized ||
                string.IsNullOrWhiteSpace(visit.canonicalOrderId) ||
                !canonicalOrderService.TryGetOrderSnapshot(
                    visit.canonicalOrderId,
                    out BistroBuilderCanonicalOrder order
                ) ||
                order == null)
            {
                continue;
            }

            SynchronizeRecoverableServiceIncidents(order, visit);
        }
    }

    private bool SynchronizeRecoverableServiceIncidents(
        BistroBuilderCanonicalOrder order,
        BistroBuilderReputationVisitRuntimeRecord visit)
    {
        if (order == null || visit == null)
            return false;

        int currentIncidentCount = 0;
        for (int index = 0; index < order.Lines.Count; index++)
        {
            BistroBuilderCanonicalOrderLine line = order.Lines[index];
            if (line != null &&
                IsRecoverableServiceIncidentKind(line.AdvancedIncidentKind))
            {
                currentIncidentCount++;
            }
        }

        int previousCount = visit.recoverableServiceIncidentCount;
        int previousPenalty = visit.serviceIncidentPenaltyBasisPoints;
        int previousRecovery =
            visit.serviceIncidentApologyRecoveryBasisPoints;

        visit.recoverableServiceIncidentCount = Math.Max(
            previousCount,
            currentIncidentCount
        );
        visit.apologizedServiceIncidentCount = Math.Min(
            visit.apologizedServiceIncidentCount,
            visit.recoverableServiceIncidentCount
        );
        RefreshServiceIncidentImpact(visit);

        return previousCount != visit.recoverableServiceIncidentCount ||
               previousPenalty != visit.serviceIncidentPenaltyBasisPoints ||
               previousRecovery !=
                   visit.serviceIncidentApologyRecoveryBasisPoints;
    }

    private void RefreshServiceIncidentImpact(
        BistroBuilderReputationVisitRuntimeRecord visit)
    {
        if (visit == null)
            return;

        if (serviceTimingCatalog == null)
        {
            serviceTimingCatalog =
                Resources.Load<BistroBuilderServiceTimingCatalog>(
                    BistroBuilderServiceTimingCatalog.ResourcesPath
                );
        }

        if (serviceTimingCatalog == null)
            return;

        long penalty =
            (long)visit.recoverableServiceIncidentCount *
            serviceTimingCatalog.RecoverableServiceIncidentPenaltyBasisPoints;
        visit.serviceIncidentPenaltyBasisPoints =
            Mathf.Clamp((int)Math.Min(10000L, penalty), 0, 10000);

        long recovery =
            (long)visit.apologizedServiceIncidentCount *
            serviceTimingCatalog
                .RecoverableServiceIncidentApologyRecoveryBasisPoints;
        visit.serviceIncidentApologyRecoveryBasisPoints =
            Mathf.Clamp(
                (int)Math.Min(
                    visit.serviceIncidentPenaltyBasisPoints,
                    recovery
                ),
                0,
                visit.serviceIncidentPenaltyBasisPoints
            );
    }

    private static void AccumulateWait(
        BistroBuilderReputationVisitRuntimeRecord visit,
        CustomerGroupState state,
        float delta)
    {
        switch (state)
        {
            case CustomerGroupState.WaitingForTable:
                visit.tableWaitSeconds += delta;
                break;
            case CustomerGroupState.WaitingForWaiter:
            case CustomerGroupState.WaitingForBarOrder:
                visit.waiterWaitSeconds += delta;
                break;
            case CustomerGroupState.WaitingForFood:
            case CustomerGroupState.WaitingForBarItems:
                visit.foodWaitSeconds += delta;
                break;
            case CustomerGroupState.WaitingForBill:
                visit.billWaitSeconds += delta;
                break;
        }
    }

    private static BistroBuilderRestaurantDiscoverySource ResolveDiscoverySource(
        BistroBuilderCustomerAcquisitionTag tag)
    {
        if (tag == null) return BistroBuilderRestaurantDiscoverySource.Organic;
        if (tag.ReturningVisit) return BistroBuilderRestaurantDiscoverySource.ReturningGuest;
        string source = (tag.DiscoverySourceId ?? string.Empty).Trim().ToLowerInvariant();
        if (source == "marketing" || tag.MarketingInfluenced)
            return BistroBuilderRestaurantDiscoverySource.Marketing;
        if (source == "word_of_mouth")
            return BistroBuilderRestaurantDiscoverySource.WordOfMouth;
        if (source == "reservation")
            return BistroBuilderRestaurantDiscoverySource.Reservation;
        return BistroBuilderRestaurantDiscoverySource.Organic;
    }

    private void Subscribe()
    {
        Unsubscribe();
        if (orderSystem != null)
        {
            orderSystem.OrderCreated += HandleOrderCreated;
            orderSystem.OrderCompleted += HandleOrderCompleted;
            orderSystem.GroupLeftWithoutOrder += HandleGroupLeftWithoutOrder;
        }
        if (financeService != null)
            financeService.TransactionPosted += HandleFinanceTransaction;
        if (canonicalOrderService != null)
            canonicalOrderService.OrdersChanged += HandleCanonicalOrderChanged;
    }

    private void Unsubscribe()
    {
        if (orderSystem != null)
        {
            orderSystem.OrderCreated -= HandleOrderCreated;
            orderSystem.OrderCompleted -= HandleOrderCompleted;
            orderSystem.GroupLeftWithoutOrder -= HandleGroupLeftWithoutOrder;
        }
        if (financeService != null)
            financeService.TransactionPosted -= HandleFinanceTransaction;
        if (canonicalOrderService != null)
            canonicalOrderService.OrdersChanged -= HandleCanonicalOrderChanged;
    }

    private void CacheDependencies()
    {
        if (reputationService == null) TryGetComponent(out reputationService);
        if (tableAssignmentSystem == null) TryGetComponent(out tableAssignmentSystem);
        if (orderSystem == null) TryGetComponent(out orderSystem);
        if (canonicalOrderService == null) TryGetComponent(out canonicalOrderService);
        if (financeService == null) TryGetComponent(out financeService);
        if (dishCatalogService == null) TryGetComponent(out dishCatalogService);
        if (restaurantMenuService == null)
        {
            if (!TryGetComponent(out restaurantMenuService))
            {
                restaurantMenuService =
                    FindFirstObjectByType<BistroBuilderRestaurantMenuService>(
                        FindObjectsInactive.Include
                    );
            }
        }
        if (generalGameStateService == null) TryGetComponent(out generalGameStateService);
        if (upgradeEffectsService == null) TryGetComponent(out upgradeEffectsService);
        if (advancedCustomerProfileService == null)
            TryGetComponent(out advancedCustomerProfileService);
        if (advancedKitchenService == null)
            TryGetComponent(out advancedKitchenService);
        if (serviceTimingCatalog == null)
        {
            serviceTimingCatalog =
                Resources.Load<BistroBuilderServiceTimingCatalog>(
                    BistroBuilderServiceTimingCatalog.ResourcesPath
                );
        }
    }

    private static bool ContainsReference(
        IReadOnlyList<CustomerGroup> groups,
        CustomerGroup target)
    {
        for (int i = 0; i < groups.Count; i++)
            if (ReferenceEquals(groups[i], target)) return true;
        return false;
    }

#if UNITY_EDITOR
    private void Reset() => CacheDependencies();
    private void OnValidate() => CacheDependencies();
#endif
}
