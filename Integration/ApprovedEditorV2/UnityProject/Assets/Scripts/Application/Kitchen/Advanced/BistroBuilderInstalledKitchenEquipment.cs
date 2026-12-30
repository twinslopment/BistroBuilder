using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Derives kitchen capabilities from confirmed furniture and the current room layout.</summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderInstalledKitchenEquipment : MonoBehaviour
{
    private const BistroBuilderKitchenEquipment Basics = BistroBuilderKitchenEquipment.Workbench |
        BistroBuilderKitchenEquipment.Washing | BistroBuilderKitchenEquipment.Refrigerator | BistroBuilderKitchenEquipment.Bin;

    private static readonly (BistroBuilderKitchenEquipment role, string label)[] EquipmentLabels =
    {
        (BistroBuilderKitchenEquipment.Workbench, "mesa de trabajo"),
        (BistroBuilderKitchenEquipment.Washing, "un puesto de lavado (fregadero o lavavajillas)"),
        (BistroBuilderKitchenEquipment.Refrigerator, "nevera"),
        (BistroBuilderKitchenEquipment.Bin, "cubo de basura"),
        (BistroBuilderKitchenEquipment.Fryer, "freidora bajo una campana"),
        (BistroBuilderKitchenEquipment.Range, "fogones"),
        (BistroBuilderKitchenEquipment.Grill, "plancha o parrilla"),
        (BistroBuilderKitchenEquipment.Oven, "horno"),
        (BistroBuilderKitchenEquipment.Bar, "barra de servicio")
    };

    private readonly List<(RestaurantPlaceableObject item, RestaurantArea area)> fryers = new();
    private readonly List<(RestaurantPlaceableObject item, RestaurantArea area)> extractors = new();
    private readonly List<(RestaurantPlaceableObject item, BistroBuilderKitchenEquipment role)> installed = new();
    private readonly List<RestaurantPlaceableObject> workFurniture = new();
    private readonly List<string> route = new(3);
    private readonly List<BistroBuilderMenuOfferItemSnapshot> offer = new(64);
    private RestaurantPlaceableRegistry placeables;
    private RestaurantAreaRegistry areas;
    private BistroBuilderRoomUsePlacementRule roomPlacement;
    private BistroBuilderEditDocumentRuntimeService documents;
    private RestaurantPlacementTransactionService moves;
    private BistroBuilderBarServiceRegistry bars;
    private BistroBuilderKitchenStationCatalog stations;
    private BistroBuilderMenuOfferService menu;
    private int cachedFrame = -1;
    private BistroBuilderKitchenEquipment equipment;
    private Coroutine notification;

    public event Action Changed;

    public static void Install(BistroBuilderEditDocumentRuntimeService documentService,
        BistroBuilderRoomUsePlacementRule roomRule)
    {
        var kitchen = FindFirstObjectByType<BistroBuilderAdvancedKitchenService>();
        var serviceState = FindFirstObjectByType<RestaurantServiceStateService>();
        var registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var areaRegistry = FindFirstObjectByType<RestaurantAreaRegistry>();
        var menuOffer = FindFirstObjectByType<BistroBuilderMenuOfferService>();
        var availability = FindFirstObjectByType<BistroBuilderDishAvailabilityService>();
        if (kitchen == null || kitchen.StationCatalog == null || serviceState == null || availability == null ||
            registry == null || areaRegistry == null || menuOffer == null || documentService == null || roomRule == null)
            return;
        var installed = kitchen.GetComponent<BistroBuilderInstalledKitchenEquipment>();
        if (installed != null) return;

        installed = kitchen.gameObject.AddComponent<BistroBuilderInstalledKitchenEquipment>();
        installed.placeables = registry;
        installed.areas = areaRegistry;
        installed.roomPlacement = roomRule;
        installed.documents = documentService;
        installed.moves = FindFirstObjectByType<RestaurantPlacementTransactionService>();
        installed.bars = FindFirstObjectByType<BistroBuilderBarServiceRegistry>();
        installed.stations = kitchen.StationCatalog;
        installed.menu = menuOffer;
        installed.Subscribe();
        serviceState.BindInstalledKitchen(installed);
        availability.BindInstalledKitchen(installed);
    }

    private void Subscribe()
    {
        placeables.PlaceableRegistered += OnPlaceableChanged;
        placeables.PlaceableUnregistered += OnPlaceableChanged;
        areas.AreaRegistered += OnAreaChanged;
        areas.AreaUnregistered += OnAreaChanged;
        areas.AreaOperationalStateChanged += OnAreaStateChanged;
        documents.DocumentPublished += OnLayoutPublished;
        if (moves != null) moves.PlacementCommittedWithHistory += OnPlacementCommitted;
        if (bars != null)
        {
            bars.SpotRegistered += OnBarChanged;
            bars.SpotUnregistered += OnBarChanged;
        }
    }

    private void OnDestroy()
    {
        if (placeables != null)
        {
            placeables.PlaceableRegistered -= OnPlaceableChanged;
            placeables.PlaceableUnregistered -= OnPlaceableChanged;
        }
        if (areas != null)
        {
            areas.AreaRegistered -= OnAreaChanged;
            areas.AreaUnregistered -= OnAreaChanged;
            areas.AreaOperationalStateChanged -= OnAreaStateChanged;
        }
        if (documents != null) documents.DocumentPublished -= OnLayoutPublished;
        if (moves != null) moves.PlacementCommittedWithHistory -= OnPlacementCommitted;
        if (bars != null)
        {
            bars.SpotRegistered -= OnBarChanged;
            bars.SpotUnregistered -= OnBarChanged;
        }
    }

    private void OnPlaceableChanged(RestaurantPlaceableObject item)
    {
        if (item != null && item.ItemDefinition != null &&
            item.ItemDefinition.KitchenEquipment != BistroBuilderKitchenEquipment.None)
            Invalidate();
    }

    private void OnAreaChanged(RestaurantArea _) => Invalidate();
    private void OnAreaStateChanged(RestaurantArea _, bool operational) => Invalidate();
    private void OnLayoutPublished(BistroBuilderEditDocument _) => Invalidate();
    private void OnBarChanged(BistroBuilderBarServiceSpot _) => Invalidate();
    private void OnPlacementCommitted(RestaurantPlacementCommittedChange _) => Invalidate();

    private void Invalidate()
    {
        cachedFrame = -1;
        if (notification == null && isActiveAndEnabled)
            notification = StartCoroutine(NotifyAfterChanges());
    }

    private IEnumerator NotifyAfterChanges()
    {
        yield return null;
        notification = null;
        Changed?.Invoke();
    }

    public bool TryCheckBasics(out string reason)
    {
        Refresh();
        var missing = Basics & ~equipment;
        reason = missing == BistroBuilderKitchenEquipment.None ? string.Empty :
            "Instala en Cocina " + Describe(missing) + ".";
        return missing == BistroBuilderKitchenEquipment.None;
    }

    /// <summary>Fregaderos y lavavajillas confirmados dentro de una Cocina operativa.</summary>
    public void CopyWashingStations(List<RestaurantPlaceableObject> destination) =>
        CopyInstalled(BistroBuilderKitchenEquipment.Washing, destination);

    /// <summary>Muebles de ese tipo confirmados dentro de una Cocina operativa.</summary>
    public void CopyInstalled(BistroBuilderKitchenEquipment role, List<RestaurantPlaceableObject> destination)
    {
        Refresh();
        destination.Clear();
        foreach (var entry in installed)
            if (entry.item != null && (entry.role & role) != 0) destination.Add(entry.item);
    }

    public bool TryCheckMenu(BistroBuilderMealServiceAvailability mealService, out string reason)
    {
        if (!menu.TryGetOffer(mealService, BistroBuilderServiceMode.TableService, false, offer, out reason))
            return false;
        if (HasFoodInOffer()) return true;
        if ((equipment & BistroBuilderKitchenEquipment.Bar) != 0)
        {
            if (!menu.TryGetOffer(mealService, BistroBuilderServiceMode.BarService, false, offer, out reason))
                return false;
            if (HasFoodInOffer()) return true;
        }
        reason = "Activa en la carta al menos un plato que puedas preparar con el equipo y las existencias actuales.";
        return false;
    }

    public bool TryCheckOpening(out string reason)
    {
        // Re-read confirmed transforms and areas when opening, including changes made in this frame.
        cachedFrame = -1;
        return TryCheckBasics(out reason) && TryCheckMenu(menu.CurrentMealService, out reason);
    }

    private bool HasFoodInOffer()
    {
        foreach (var item in offer)
            if (item.Course != BistroBuilderDishCourse.Beverage) return true;
        return false;
    }

    public bool CanPrepare(BistroBuilderDishDefinition dish, out string reason)
    {
        reason = string.Empty;
        if (dish == null || !stations.TryResolveRoute(dish.DishId, route, out var pastry, dish.RequiredStation))
        {
            reason = "El plato necesita una estación de preparación configurada.";
            return false;
        }

        Refresh();
        BistroBuilderKitchenEquipment required = BistroBuilderKitchenEquipment.None;
        foreach (string stationId in route)
        {
            if (!stations.TryGetStation(stationId, out var station))
            {
                reason = "Falta una estación de preparación de este plato.";
                return false;
            }
            required |= EquipmentFor(station.kind,
                pastry != BistroBuilderKitchenEquipment.None ? pastry : BistroBuilderKitchenEquipment.Range);
        }

        var missing = required & ~equipment;
        if (missing == BistroBuilderKitchenEquipment.None) return true;
        reason = "Equipo necesario: " + Describe(missing) + ".";
        return false;
    }

    private static BistroBuilderKitchenEquipment EquipmentFor(
        BistroBuilderKitchenStationKind kind, BistroBuilderKitchenEquipment pastry) => kind switch
    {
        BistroBuilderKitchenStationKind.ColdPrep or BistroBuilderKitchenStationKind.Plating =>
            BistroBuilderKitchenEquipment.Workbench,
        BistroBuilderKitchenStationKind.Range => BistroBuilderKitchenEquipment.Range,
        BistroBuilderKitchenStationKind.Grill => BistroBuilderKitchenEquipment.Grill,
        BistroBuilderKitchenStationKind.Oven => BistroBuilderKitchenEquipment.Oven,
        BistroBuilderKitchenStationKind.Pastry => pastry,
        BistroBuilderKitchenStationKind.Fryer => BistroBuilderKitchenEquipment.Fryer,
        BistroBuilderKitchenStationKind.Bar => BistroBuilderKitchenEquipment.Bar,
        _ => BistroBuilderKitchenEquipment.None
    };

    /// <summary>
    /// Suelo desde el que se trabaja en un puesto: delante del mueble que tiene instalado el jugador. Los huecos de una
    /// misma estación se reparten entre sus muebles y a lo largo del frente. Falso si no hay mueble de ese tipo.
    /// </summary>
    public bool TryGetWorkPoint(string stationId, int slot, out Vector3 point)
    {
        const float standingDistance = .32f, slotSpacing = .5f;
        point = default;
        if (!stations.TryGetStation(stationId, out var station)) return false;
        Refresh();
        var role = EquipmentFor(station.kind, BistroBuilderKitchenEquipment.Range | BistroBuilderKitchenEquipment.Oven);
        workFurniture.Clear();
        foreach (var entry in installed)
            if (entry.item != null && (entry.role & role) != 0) workFurniture.Add(entry.item);
        if (workFurniture.Count == 0) return false;

        slot = Mathf.Max(0, slot);
        var furniture = workFurniture[slot % workFurniture.Count];
        point = furniture.transform.position;
        if (!furniture.TryGetComponent<RestaurantPlacementFootprint>(out var footprint)) return true;
        var shape = footprint.BuildCurrentShape();
        int along = slot / workFurniture.Count;
        float side = (along % 2 == 0 ? 1f : -1f) * ((along + 1) / 2) * slotSpacing;
        float reach = Mathf.Max(0f, shape.HalfWidth - .25f);
        float height = point.y;
        point = shape.Center + shape.ForwardAxis * (shape.HalfDepth + standingDistance) +
            shape.RightAxis * Mathf.Clamp(side, -reach, reach);
        point.y = height;
        return true;
    }

    private void Refresh()
    {
        if (cachedFrame == Time.frameCount) return;

        equipment = BistroBuilderKitchenEquipment.None;
        fryers.Clear();
        extractors.Clear();
        installed.Clear();
        foreach (var item in placeables.RegisteredPlaceables)
        {
            if (item == null || !item.isActiveAndEnabled || item.ItemDefinition == null) continue;
            var role = item.ItemDefinition.KitchenEquipment;
            if (role == BistroBuilderKitchenEquipment.None ||
                !areas.TryFindAreaContainingPosition(item.transform.position, out var area, false) ||
                !area.IsOperational || area.Definition == null || area.Definition.AreaTypeId != "kitchen")
                continue;

            if (item.ItemDefinition.RequiresWallSupport &&
                !roomPlacement.HasWallSupport(item.ItemDefinition, item.transform.position, item.transform.rotation))
                continue;
            if ((role & BistroBuilderKitchenEquipment.Fryer) != 0)
                fryers.Add((item, area));
            if ((role & BistroBuilderKitchenEquipment.Extractor) != 0)
                extractors.Add((item, area));
            installed.Add((item, role));
            equipment |= role & ~BistroBuilderKitchenEquipment.Fryer;
        }

        foreach (var fryer in fryers)
        {
            if (!HasOperatingFryer(fryer.item, fryer.area)) continue;
            equipment |= BistroBuilderKitchenEquipment.Fryer;
            break;
        }

        if (bars != null)
        {
            foreach (var spot in bars.RegisteredSpots)
            {
                if (spot == null || !spot.isActiveAndEnabled) continue;
                equipment |= BistroBuilderKitchenEquipment.Bar;
                break;
            }
        }
        cachedFrame = Time.frameCount;
    }

    private bool HasOperatingFryer(RestaurantPlaceableObject fryer, RestaurantArea area)
    {
        if (!fryer.TryGetComponent<RestaurantPlacementFootprint>(out var footprint) ||
            !BistroBuilderDisplayMount.HasTabletopSupport(footprint, fryer.transform.position, fryer.transform.rotation) ||
            !fryer.TryGetComponent<BistroBuilderDisplayMount>(out var mount))
            return false;
        var fryerShape = footprint.BuildCurrentShape();
        float fryerTop = mount.MountedBottomHeight + fryer.ItemDefinition.HeightCentimeters * .01f;
        foreach (var hood in extractors)
        {
            if (hood.area != area || !hood.item.TryGetComponent<RestaurantPlacementFootprint>(out var coverage))
                continue;
            float hoodBottom = hood.item.transform.position.y + hood.item.ItemDefinition.WallMountBottomMeters;
            if (IsUnderExtractor(fryerShape.Center, fryerTop, coverage.BuildCurrentShape(), hoodBottom))
                return true;
        }
        return false;
    }

    public static bool IsUnderExtractor(Vector3 fryerCenter, float fryerTop,
        RestaurantPlacementShape extractor, float extractorBottom)
    {
        Vector3 offset = fryerCenter - extractor.Center;
        return extractorBottom > fryerTop &&
            Mathf.Abs(Vector3.Dot(offset, extractor.RightAxis)) <= extractor.HalfWidth &&
            Mathf.Abs(Vector3.Dot(offset, extractor.ForwardAxis)) <= extractor.HalfDepth;
    }

    private static string Describe(BistroBuilderKitchenEquipment missing)
    {
        var labels = new List<string>(4);
        foreach (var item in EquipmentLabels)
            if ((missing & item.role) != 0) labels.Add(item.label);
        return string.Join(", ", labels);
    }
}
