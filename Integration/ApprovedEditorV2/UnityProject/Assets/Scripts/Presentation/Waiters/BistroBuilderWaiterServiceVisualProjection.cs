using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Rebuilds disposable props from canonical orders and Interaction custody after load or cancellation.</summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderWaiterServiceVisualProjection : MonoBehaviour
{
    private readonly List<BistroBuilderCanonicalOrder> orders = new List<BistroBuilderCanonicalOrder>();
    private readonly Dictionary<string, BistroBuilderWaiterServiceItemVisual> views = new Dictionary<string, BistroBuilderWaiterServiceItemVisual>(StringComparer.Ordinal);
    private BistroBuilderCanonicalOrderService canonical;
    private BistroBuilderInteractionService interaction;
    private BistroBuilderDishCatalogService catalog;
    private BistroBuilderCustomerDiningService dining;
    private BistroBuilderWaiterServiceProfile profile;
    private float nextRefresh;

    private void Awake()
    {
        canonical = GetComponent<BistroBuilderCanonicalOrderService>();
        interaction = FindFirstObjectByType<BistroBuilderInteractionService>();
        catalog = FindFirstObjectByType<BistroBuilderDishCatalogService>();
        dining = FindFirstObjectByType<BistroBuilderCustomerDiningService>();
        profile = Resources.Load<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceProfile.ResourcePath);
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.3f;
        ReconcileNow();
    }

    public void ReconcileNow()
    {
        if (canonical == null || profile == null) return;
        orders.Clear(); canonical.CopyOrderSnapshotsTo(orders);
        views.Clear();
        foreach (var view in FindObjectsByType<BistroBuilderWaiterServiceItemVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            views[view.LineId] = view;
        var tables = FindObjectsByType<RestaurantTable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        var barSpots = FindObjectsByType<BistroBuilderBarServiceSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        var actors = FindObjectsByType<BistroBuilderWaiterServicePresentation>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        var kitchen = FindFirstObjectByType<KitchenSystem>();
        var logical = interaction != null ? interaction.GetActiveGrantSnapshot() : Array.Empty<BistroBuilderInteractionGrantRecord>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var order in orders)
        {
            BistroBuilderCustomerDiningOrderRuntime meal = null; bool mealRead = false;
            RestaurantTable table = null;
            foreach (var candidate in tables)
                if (BistroBuilderServiceModeUtility.BuildDestinationReference(candidate, null) == order.ServiceDestinationReferenceId) { table = candidate; break; }
            BistroBuilderBarServiceSpot bar = null;
            if (table == null)
                foreach (var candidate in barSpots)
                    if (BistroBuilderServiceModeUtility.BuildDestinationReference(null, candidate) == order.ServiceDestinationReferenceId) { bar = candidate; break; }
            foreach (var line in order.Lines)
            {
                seen.Add(line.LineId);
                views.TryGetValue(line.LineId, out var view);
                if (view != null && view.InInteraction) continue;
                bool ready = line.State == BistroBuilderCanonicalOrderLineState.ReadyForPickup || line.State == BistroBuilderCanonicalOrderLineState.AssignedForDelivery;
                bool inTransit = line.State == BistroBuilderCanonicalOrderLineState.InTransit;
                bool onTable = line.State == BistroBuilderCanonicalOrderLineState.Served || line.State == BistroBuilderCanonicalOrderLineState.Consumed;
                CustomerGroup occupants = table != null ? table.AssignedCustomerGroup : bar != null ? bar.AssignedCustomerGroup : null;
                bool reused = occupants != null && BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(occupants.GroupId) != order.CustomerGroupReferenceId;
                BistroBuilderInteractionGrantRecord dirty = null;
                foreach (var grant in logical)
                    if (grant.kind == BistroBuilderInteractionGrantKind.Custody && grant.resourceId == BistroBuilderDishCustodyCoordinator.DirtyDishResourcePrefix + line.LineId) { dirty = grant; break; }
                if (dirty != null && dirty.holderId.StartsWith("dirty-return:", StringComparison.Ordinal))
                { if (view != null) Destroy(view.gameObject); continue; }
                if ((!ready && !inTransit && !onTable) || (onTable && (reused || (table == null && bar == null) || (table != null && table.CurrentState == TableState.Free) || (bar != null && bar.IsFree))))
                { if (view != null) Destroy(view.gameObject); continue; }
                Transform support = null;
                if (onTable && table != null) BistroBuilderWaiterServiceProps.TryResolveSurface(table.gameObject, out support);
                else if (onTable && bar != null) BistroBuilderWaiterServiceProps.TryResolveSurface(bar.gameObject, out support);
                else if (kitchen != null) BistroBuilderWaiterServiceProps.TryResolveSurface(kitchen.gameObject, out support);
                if (view == null && support != null)
                {
                    bool drink = catalog != null && catalog.TryGetDefinition(line.DishId, out var definition) && definition.Category == BistroBuilderDishCategory.Beverage;
                    view = BistroBuilderWaiterServiceItemVisual.Create(profile, support, line.DishId, drink, bar != null || onTable);
                    view.CanonicalOrderId = order.OrderId; view.LineId = line.LineId; view.Table = table; view.BarSpot = bar;
                    view.name = "ServiceItem_" + line.LineId; view.Source = support; view.TableSupport = onTable ? support : null;
                    views[line.LineId] = view;
                }
                if (view == null) continue;
                BistroBuilderWaiterServicePresentation carrier = null;
                foreach (var actor in actors)
                {
                    var waiter = actor.GetComponent<Waiter>();
                    bool ownsDirty = dirty != null && dirty.holderId == "waiter:" + waiter.WaiterId;
                    bool ownsTransit = inTransit && ((waiter.AssignedOrder != null && waiter.AssignedOrder.CanonicalOrderId == order.OrderId && waiter.AssignedOrderLineId == line.LineId) ||
                        (waiter.AssignedDeliveryRun != null && HasLine(waiter.AssignedDeliveryRun, line.LineId)));
                    if (ownsDirty || ownsTransit) { carrier = actor; break; }
                }
                if (carrier != null && carrier.Props != null)
                {
                    view.LeavePass();
                    if (view.CarrierId == 0 || view.transform.parent == null) carrier.Props.AttachRecovered(view);
                }
                else if (support != null)
                {
                    foreach (var actor in actors) actor.Props?.ReleaseProjection(view);
                    view.CarrierId = 0;
                    view.transform.SetParent(support, false);
                    BistroBuilderWaiterServiceProps.PreservePropSize(view.transform);
                    view.TableSupport = onTable ? support : view.TableSupport;
                    if (onTable)
                    {
                        if (!mealRead) { mealRead = true; if (dining == null) dining = FindFirstObjectByType<BistroBuilderCustomerDiningService>(); if (dining != null) dining.TryGetOrderRuntimeSnapshot(order.OrderId, out meal); }
                        view.SetConsumption(Waits(view, line, order, table) ? 0f : Consumed(line, meal));
                    }
                    view.transform.localPosition = onTable ? BistroBuilderWaiterServiceProps.TableOffset(view) : view.PassOffset(support);
                }
            }
        }
        foreach (var pair in views)
            if (!seen.Contains(pair.Key) && pair.Value != null && !pair.Value.InInteraction) Destroy(pair.Value.gameObject);
    }

    /// <summary>El comensal no empieza a comer con el vaso vacío delante: espera a que le sirvan, salvo que la mesa ya esté pidiendo la cuenta.</summary>
    private bool Waits(BistroBuilderWaiterServiceItemVisual view, BistroBuilderCanonicalOrderLine line, BistroBuilderCanonicalOrder order, RestaurantTable table)
    {
        if (view.IsDrink || table == null || table.CurrentState == TableState.WaitingForBill || table.CurrentState == TableState.Paying || table.CurrentState == TableState.Dirty) return false;
        foreach (var other in order.Lines)
            if (other.PrimaryCustomerId == line.PrimaryCustomerId && views.TryGetValue(other.LineId, out var drink) && drink != null && drink.NeedsPour) return true;
        return false;
    }

    /// <summary>Qué parte de esta línea lleva consumida el comensal, según el servicio de comedor (0-1).</summary>
    private float Consumed(BistroBuilderCanonicalOrderLine line, BistroBuilderCustomerDiningOrderRuntime meal)
    {
        if (line.State == BistroBuilderCanonicalOrderLineState.Consumed) return 1f;
        if (meal == null) return 0f;
        for (int i = 0; i < meal.Customers.Count; i++)
        {
            var customer = meal.Customers[i]; if (customer == null || customer.CustomerId != line.PrimaryCustomerId) continue;
            if (customer.HasConsumedLine(line.LineId)) return 1f;
            if (customer.State != BistroBuilderCustomerDiningCustomerState.Eating || customer.CurrentCourseIndex != line.CourseIndex) return 0f;
            float whole = Mathf.Max(.1f, customer.EatingDurationSeconds > 0f ? customer.EatingDurationSeconds : dining.DefaultEatingDurationSeconds + i * dining.PerCustomerEatingDurationOffsetSeconds);
            return Mathf.Clamp01(1f - customer.RemainingEatingSeconds / whole);
        }
        return 0f;
    }

    private static bool HasLine(BistroBuilderDeliveryRun run, string lineId)
    {
        foreach (var item in run.Items) if (item.OrderLineId == lineId && !item.IsFinished) return true;
        return false;
    }
}
