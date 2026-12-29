using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Vigila si queda género para servir al menos un plato de la carta en el servicio actual.
///
/// Solo cuenta como despensa vacía que la comida esté agotada: una carta sin platos, sin cocina para hacerlos o solo de
/// bebidas es otro problema y tiene sus propios avisos. No toca el inventario ni la carta.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bistro Builder/Inventory/Pantry Watch")]
public sealed class BistroBuilderPantryWatch : MonoBehaviour
{
    private const string StateFamily = "inventory.pantry";

    private readonly List<BistroBuilderMenuOfferItemSnapshot> offer = new List<BistroBuilderMenuOfferItemSnapshot>(48);
    private BistroBuilderMenuOfferService offers;
    private RestaurantServiceStateService service;
    private ActivityFeedService feed;
    private bool dirty = true, known;
    private float nextCheck, nextRoutineCheck;

    public bool IsEmpty { get; private set; }

    /// <summary>Cambia cada vez que hay que volver a avisar: al vaciarse o al abrir con la despensa vacía.</summary>
    public int WarningNumber { get; private set; }

    private void OnDisable()
    {
        if (offers != null) offers.OfferChanged -= HandleOfferChanged;
        if (service != null) service.ServiceOpened -= HandleServiceOpened;
        offers = null;
        service = null;
    }

    private void HandleOfferChanged(BistroBuilderMenuOfferChangedEvent change) => dirty = true;

    private void HandleServiceOpened()
    {
        dirty = true;
        if (IsEmpty) WarningNumber++;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (now < nextCheck || (!dirty && now < nextRoutineCheck)) return;
        nextCheck = now + .25f;
        nextRoutineCheck = now + 3f;
        if (!Resolve() || !TryRead(out bool empty)) return;
        dirty = false;
        if (known && empty == IsEmpty) return;
        known = true;
        IsEmpty = empty;
        if (empty) WarningNumber++;

        if (feed == null) return;
        var target = new ActivityTargetRef(ActivityTargetType.Inventory, "pantry");
        if (empty) feed.PublishState(ActivityEventId.InventoryPantryEmpty, StateFamily, target);
        else feed.ClearState(StateFamily, target);
    }

    private bool Resolve()
    {
        if (offers == null)
        {
            offers = FindFirstObjectByType<BistroBuilderMenuOfferService>();
            if (offers != null) offers.OfferChanged += HandleOfferChanged;
        }
        if (service == null)
        {
            service = FindFirstObjectByType<RestaurantServiceStateService>();
            if (service != null) service.ServiceOpened += HandleServiceOpened;
        }
        if (feed == null) feed = GetComponent<ActivityFeedService>();
        return offers != null;
    }

    private bool TryRead(out bool empty)
    {
        empty = false;
        if (!offers.TryGetOffer(offers.CurrentMealService, BistroBuilderServiceMode.TableService, true, offer, out _)) return false;
        bool soldOut = false;
        for (int i = 0; i < offer.Count; i++)
        {
            if (offer[i].CategoryId == BistroBuilderDishCategoryIdUtility.Beverage) continue;
            if (offer[i].IsOrderable)
            {
                // Un plato para compartir necesita raciones para el grupo mínimo: con menos, ya no se puede servir.
                if (offers.CatalogService == null || !offers.CatalogService.TryGetDefinition(offer[i].DishId, out var dish) ||
                    !dish.Shareable || offer[i].Availability.AvailablePortions >= dish.MinimumConsumers) return true;
                soldOut = true;
            }
            else soldOut |= offer[i].Availability.State == BistroBuilderDishAvailabilityState.OutOfStock;
        }
        empty = soldOut;
        return true;
    }
}
