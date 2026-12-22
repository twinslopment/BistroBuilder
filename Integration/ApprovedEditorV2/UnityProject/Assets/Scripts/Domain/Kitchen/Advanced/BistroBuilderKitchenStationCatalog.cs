using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "KitchenStationCatalog",
    menuName = "Bistro Builder/Kitchen/Advanced Station Catalog")]
public sealed class BistroBuilderKitchenStationCatalog : ScriptableObject
{
    [SerializeField] private List<BistroBuilderKitchenStationDefinition> stations =
        new List<BistroBuilderKitchenStationDefinition>();
    [SerializeField] private List<BistroBuilderKitchenDishRouteDefinition> routes =
        new List<BistroBuilderKitchenDishRouteDefinition>();

    public IReadOnlyList<BistroBuilderKitchenStationDefinition> Stations => stations;
    public IReadOnlyList<BistroBuilderKitchenDishRouteDefinition> Routes => routes;

    public void ReplaceData(
        IList<BistroBuilderKitchenStationDefinition> stationDefinitions,
        IList<BistroBuilderKitchenDishRouteDefinition> routeDefinitions)
    {
        stations = new List<BistroBuilderKitchenStationDefinition>();
        routes = new List<BistroBuilderKitchenDishRouteDefinition>();
        if (stationDefinitions != null)
            for (int i = 0; i < stationDefinitions.Count; i++)
                if (stationDefinitions[i] != null) stations.Add(stationDefinitions[i].DeepClone());
        if (routeDefinitions != null)
            for (int i = 0; i < routeDefinitions.Count; i++)
                if (routeDefinitions[i] != null) routes.Add(routeDefinitions[i].DeepClone());
    }

    public bool TryGetStation(string stationId, out BistroBuilderKitchenStationDefinition station)
    {
        station = null;
        string normalized = BistroBuilderStaffStableIdUtility.Normalize(stationId);
        for (int i = 0; stations != null && i < stations.Count; i++)
        {
            BistroBuilderKitchenStationDefinition candidate = stations[i];
            if (candidate != null && string.Equals(candidate.stationId, normalized, StringComparison.Ordinal))
            {
                station = candidate.DeepClone();
                return true;
            }
        }
        return false;
    }

    public bool TryResolveRoute(string dishId, List<string> destination,
        BistroBuilderKitchenStationType? requiredStation = null) =>
        TryResolveRoute(dishId, destination, out _, requiredStation);

    public bool TryResolveRoute(string dishId, List<string> destination, out BistroBuilderKitchenEquipment pastryEquipment,
        BistroBuilderKitchenStationType? requiredStation = null)
    {
        if (destination == null) throw new ArgumentNullException(nameof(destination));
        destination.Clear();
        pastryEquipment = BistroBuilderKitchenEquipment.None;
        string normalized = BistroBuilderOrderIdUtility.Normalize(dishId);
        for (int i = 0; routes != null && i < routes.Count; i++)
        {
            BistroBuilderKitchenDishRouteDefinition route = routes[i];
            if (route == null || !string.Equals(
                    BistroBuilderOrderIdUtility.Normalize(route.dishId), normalized,
                    StringComparison.Ordinal)) continue;
            pastryEquipment = route.pastryEquipment;
            if (route.stationIds != null)
                for (int j = 0; j < route.stationIds.Count; j++)
                {
                    string stationId = BistroBuilderStaffStableIdUtility.Normalize(route.stationIds[j]);
                    if (BistroBuilderStaffStableIdUtility.IsValid(stationId)) destination.Add(stationId);
                }
            return destination.Count > 0;
        }
        if (requiredStation.HasValue)
        {
            string primary = PrimaryStationFor(requiredStation.Value);
            if (!TryGetStation(primary, out _)) return false;
            destination.Add(primary);
            if (primary != "station.bar" && primary != "station.plating")
            {
                if (!TryGetStation("station.plating", out _))
                {
                    destination.Clear();
                    return false;
                }
                destination.Add("station.plating");
            }
            return true;
        }

        if (stations != null && stations.Count > 0 && stations[0] != null)
        {
            destination.Add(stations[0].stationId);
            return true;
        }
        return false;
    }

    public static string PrimaryStationFor(BistroBuilderKitchenStationType type) => type switch
    {
        BistroBuilderKitchenStationType.ColdPreparation => "station.cold",
        BistroBuilderKitchenStationType.HotKitchen => "station.range",
        BistroBuilderKitchenStationType.Grill => "station.grill",
        BistroBuilderKitchenStationType.Fryer => "station.fryer",
        BistroBuilderKitchenStationType.Oven => "station.oven",
        BistroBuilderKitchenStationType.Pastry => "station.pastry",
        BistroBuilderKitchenStationType.Bar => "station.bar",
        _ => "station.plating"
    };

    public bool TryResolveRouteForRestore(
        string dishId, string stationId, int stageIndex, int stageCount, List<string> destination,
        BistroBuilderKitchenStationType? requiredStation = null)
    {
        if (!TryResolveRoute(dishId, destination, requiredStation)) return false;
        if (destination.Count == stageCount && stageIndex >= 0 && stageIndex < stageCount &&
            string.Equals(destination[stageIndex], stationId, StringComparison.Ordinal))
            return true;

        // Antes de tener una ruta explícita, la comanda usaba una sola etapa en la primera estación.
        if (stageCount != 1 || stageIndex != 0 ||
            stations == null || stations.Count == 0 || stations[0] == null ||
            !string.Equals(stations[0].stationId, stationId, StringComparison.Ordinal))
            return false;

        destination.Clear();
        destination.Add(stationId);
        return true;
    }

    public bool TryValidate(out string error)
    {
        error = string.Empty;
        if (stations == null || stations.Count == 0)
        {
            error = "La cocina avanzada necesita al menos una estación.";
            return false;
        }
        var stationIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < stations.Count; i++)
        {
            BistroBuilderKitchenStationDefinition station = stations[i];
            if (station == null || !station.TryValidate(out error) || !stationIds.Add(station.stationId))
            {
                error = string.IsNullOrWhiteSpace(error)
                    ? "El catálogo contiene estaciones duplicadas."
                    : error;
                return false;
            }
        }
        var dishIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; routes != null && i < routes.Count; i++)
        {
            BistroBuilderKitchenDishRouteDefinition route = routes[i];
            if (route == null)
            {
                error = "El catálogo contiene una ruta nula.";
                return false;
            }
            string dishId = BistroBuilderOrderIdUtility.Normalize(route.dishId);
            if (!BistroBuilderOrderIdUtility.IsValid(dishId) || !dishIds.Add(dishId) ||
                route.stationIds == null || route.stationIds.Count == 0 || route.stationIds.Count > 3)
            {
                error = "La ruta de cocina de " + dishId + " no es válida.";
                return false;
            }
            if (route.pastryEquipment != BistroBuilderKitchenEquipment.None &&
                ((route.pastryEquipment & ~(BistroBuilderKitchenEquipment.Range | BistroBuilderKitchenEquipment.Oven)) != 0 ||
                 !route.stationIds.Contains("station.pastry")))
            {
                error = "El equipo de pastelería no corresponde a la ruta de " + dishId + ".";
                return false;
            }
            var routeStations = new HashSet<string>(StringComparer.Ordinal);
            for (int j = 0; j < route.stationIds.Count; j++)
            {
                string stationId = BistroBuilderStaffStableIdUtility.Normalize(route.stationIds[j]);
                if (!stationIds.Contains(stationId) || !routeStations.Add(stationId))
                {
                    error = "La ruta " + dishId + " referencia una estación inválida o repetida.";
                    return false;
                }
            }
        }
        error = string.Empty;
        return true;
    }
}