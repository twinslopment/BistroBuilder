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
    private BistroBuilderWaiterServiceProfile profile;
    private float nextRefresh;

    private void Awake()
    {
        canonical = GetComponent<BistroBuilderCanonicalOrderService>();
        interaction = FindFirstObjectByType<BistroBuilderInteractionService>();
        catalog = FindFirstObjectByType<BistroBuilderDishCatalogService>();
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
                    var visual = Instantiate(drink ? profile.drinkPrefab : profile.platePrefab, support);
                    BistroBuilderWaiterServiceProps.PreservePropSize(visual.transform);
                    view = visual.AddComponent<BistroBuilderWaiterServiceItemVisual>();
                    view.CanonicalOrderId = order.OrderId; view.LineId = line.LineId; view.Table = table; view.BarSpot = bar; view.IsDrink = drink;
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
                    if (view.CarrierId == 0 || view.transform.parent == null) carrier.Props.AttachRecovered(view);
                }
                else if (support != null)
                {
                    foreach (var actor in actors) actor.Props?.ReleaseProjection(view);
                    view.CarrierId = 0;
                    view.transform.SetParent(support, false);
                    BistroBuilderWaiterServiceProps.PreservePropSize(view.transform);
                    view.TableSupport = onTable ? support : view.TableSupport;
                    view.transform.localPosition = onTable ? BistroBuilderWaiterServiceProps.TableOffset(view) : Vector3.zero;
                }
            }
        }
        foreach (var pair in views)
            if (!seen.Contains(pair.Key) && pair.Value != null && !pair.Value.InInteraction) Destroy(pair.Value.gameObject);
    }

    private static bool HasLine(BistroBuilderDeliveryRun run, string lineId)
    {
        foreach (var item in run.Items) if (item.OrderLineId == lineId && !item.IsFinished) return true;
        return false;
    }
}
