using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class BistroBuilderAdvancedKitchen12SelfTest
{
    [MenuItem("Tools/Bistro Builder/Kitchen/12 - Autotest", false, 12002)]
    private static void RunFromMenu()
    {
        bool ok = Run(out int passed, out int failed, out string report);
        if (ok) Debug.Log(report); else Debug.LogError(report);
    }

    public static void RunFromCommandLine()
    {
        if (!Run(out _, out _, out string report))
            throw new InvalidOperationException(report);
        Debug.Log(report);
    }

    public static bool Run(
        out int passed,
        out int failed,
        out string report)
    {
        passed = 0;
        failed = 0;
        var log = new StringBuilder("BLOQUE 12 — AUTOTEST\n");

        Check(BistroBuilderAdvancedKitchenPolicy.ResolveLoad(1, 0, 2, false) ==
            BistroBuilderKitchenLoadState.Fluid, "Carga fluida", ref passed, ref failed, log);
        Check(BistroBuilderAdvancedKitchenPolicy.ResolveLoad(2, 1, 2, false) ==
            BistroBuilderKitchenLoadState.Loaded, "Carga cargada", ref passed, ref failed, log);
        Check(BistroBuilderAdvancedKitchenPolicy.ResolveLoad(2, 5, 2, false) ==
            BistroBuilderKitchenLoadState.Saturated, "Carga saturada", ref passed, ref failed, log);
        Check(BistroBuilderAdvancedKitchenPolicy.ResolveLoad(1, 1, 2, true) ==
            BistroBuilderKitchenLoadState.Blocked, "Carga bloqueada", ref passed, ref failed, log);
        Check(BistroBuilderAdvancedKitchenPolicy.ApplySpeed(10f, 20000) < 5.01f,
            "Equipo rápido reduce tiempo", ref passed, ref failed, log);
        Check(BistroBuilderAdvancedKitchenPolicy.StableRoll("kitchen12", 10000) ==
            BistroBuilderAdvancedKitchenPolicy.StableRoll("kitchen12", 10000),
            "Incidencias deterministas", ref passed, ref failed, log);

        var station = new BistroBuilderKitchenStationDefinition
        {
            stationId = "station.test",
            displayName = "Test",
            kind = BistroBuilderKitchenStationKind.Range,
            baseCapacity = 2,
            speedBasisPoints = 10000,
            reliabilityBasisPoints = 9950,
            equipmentTier = 2
        };
        Check(station.TryValidate(out _), "Definición de estación", ref passed, ref failed, log);

        var cook = new BistroBuilderEmployeeRecord
        {
            employeeId = "emp_11111111111111111111111111111111",
            roleId = "cook",
            experiencePoints = 900,
            skills = new BistroBuilderEmployeeSkillSet
            {
                speed = 80, attentiveness = 80, organization = 75, hospitality = 50
            }
        };
        int skilledQuality = BistroBuilderAdvancedKitchenPolicy.ResolveQuality(
            cook, station, BistroBuilderKitchenLoadState.Fluid, BistroBuilderKitchenIncidentKind.None);
        int baseQuality = BistroBuilderAdvancedKitchenPolicy.ResolveQuality(
            null, station, BistroBuilderKitchenLoadState.Fluid, BistroBuilderKitchenIncidentKind.None);
        Check(skilledQuality > baseQuality, "Cocinero experto mejora calidad", ref passed, ref failed, log);
        int saturatedQuality = BistroBuilderAdvancedKitchenPolicy.ResolveQuality(
            cook, station, BistroBuilderKitchenLoadState.Saturated, BistroBuilderKitchenIncidentKind.None);
        Check(saturatedQuality < skilledQuality, "Saturación penaliza calidad", ref passed, ref failed, log);

        BistroBuilderKitchenStationCatalog catalog =
            AssetDatabase.LoadAssetAtPath<BistroBuilderKitchenStationCatalog>(
                BistroBuilderAdvancedKitchen12Seed.CatalogPath);
        Check(catalog != null && catalog.TryValidate(out _),
            "Catálogo canónico válido", ref passed, ref failed, log);
        Check(CoversDishCatalog(catalog), "Cada plato del catálogo tiene una ruta de cocina explícita",
            ref passed, ref failed, log);
        if (catalog != null)
        {
            var route = new List<string>();
            Check(HasTwoStages(catalog, "bacalao_al_pil_pil", "station.range", route) &&
                HasTwoStages(catalog, "gambas_al_ajillo", "station.range", route) &&
                HasTwoStages(catalog, "salmorejo_cordobes", "station.cold", route),
                "Pil pil y gambas usan fuegos. El salmorejo usa preparación fría. Los tres se emplatan.",
                ref passed, ref failed, log);
            Check(catalog.TryResolveRouteForRestore("bacalao_al_pil_pil", "station.cold", 0, 1, route) &&
                route.Count == 1 && route[0] == "station.cold",
                "La comanda antigua conserva su etapa de preparación", ref passed, ref failed, log);
            Check(catalog.TryResolveRouteForRestore("bacalao_al_pil_pil", "station.plating", 1, 2, route) &&
                route.Count == 2 && route[0] == "station.range",
                "La comanda nueva retoma el emplatado después de los fuegos", ref passed, ref failed, log);
            Check(!catalog.TryResolveRouteForRestore("bacalao_al_pil_pil", "station.grill", 0, 1, route),
                "Se rechaza una estación ajena a la ruta de la comanda", ref passed, ref failed, log);
        }

        var hood = new RestaurantPlacementShape(Vector3.zero, Vector3.right, Vector3.forward,
            new Vector2(.66f, .21f), 0f);
        Check(BistroBuilderInstalledKitchenEquipment.IsUnderExtractor(new Vector3(.3f, 0f, .1f), 1.31f, hood, 1.52f) &&
            !BistroBuilderInstalledKitchenEquipment.IsUnderExtractor(new Vector3(0f, 0f, .6f), 1.31f, hood, 1.52f) &&
            !BistroBuilderInstalledKitchenEquipment.IsUnderExtractor(Vector3.zero, 1.6f, hood, 1.52f),
            "Una campana cubre la freidora solo sobre su huella y con altura suficiente",
            ref passed, ref failed, log);

        var dishwasher = ScriptableObject.CreateInstance<RestaurantPlaceableItemDefinition>();
        try
        {
            var data = new SerializedObject(dishwasher);
            bool registered = BistroBuilder.Editor.Savic.SavicGenericPlaceablePublisher.CompleteDishwasherEquipment(
                data, RestaurantPlaceableItemCategory.KitchenEquipment, "Lavavajillas profesional");
            data.ApplyModifiedPropertiesWithoutUndo();
            Check(registered && dishwasher.KitchenEquipment == BistroBuilderKitchenEquipment.Washing,
                "Un lavavajillas de cocina cubre el mismo puesto de lavado que el fregadero",
                ref passed, ref failed, log);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(dishwasher);
        }

        BistroBuilderKitchenRuntimeSnapshot multi = BuildAdvancedSnapshot(false);
        Check(multi.TryValidate(out _), "Persistencia multicapacidad válida", ref passed, ref failed, log);
        BistroBuilderKitchenRuntimeSnapshot duplicate = BuildAdvancedSnapshot(true);
        Check(!duplicate.TryValidate(out _), "Persistencia rechaza slots duplicados", ref passed, ref failed, log);

        Check(Enum.IsDefined(typeof(BistroBuilderKitchenIntakeMode), BistroBuilderKitchenIntakeMode.Paused),
            "Modo de pausa definido", ref passed, ref failed, log);
        Check(Enum.IsDefined(typeof(BistroBuilderKitchenIncidentKind), BistroBuilderKitchenIncidentKind.EquipmentFailure),
            "Averías definidas", ref passed, ref failed, log);
        Check(BistroBuilderAdvancedKitchenPolicy.MaxPlayerPriorityOrders == 3,
            "Máximo de tres comandas priorizadas", ref passed, ref failed, log);
        Check(BistroBuilderAdvancedKitchenPolicy.CanAddPlayerPriorityOrder(2, false),
            "Tercera comanda priorizada permitida", ref passed, ref failed, log);
        Check(!BistroBuilderAdvancedKitchenPolicy.CanAddPlayerPriorityOrder(3, false),
            "Cuarta comanda priorizada rechazada", ref passed, ref failed, log);
        Check(BistroBuilderAdvancedKitchenPolicy.CanAddPlayerPriorityOrder(3, true),
            "Reaplicar prioridad a la misma comanda es idempotente", ref passed, ref failed, log);

        report = log.Append("Resultado: ").Append(passed).Append(" OK / ")
            .Append(failed).Append(" fallos.").ToString();
        return failed == 0;
    }

    private static bool CoversDishCatalog(BistroBuilderKitchenStationCatalog catalog)
    {
        var dishes = AssetDatabase.LoadAssetAtPath<BistroBuilderDishCatalog>(
            "Assets/Data/BistroBuilder/Menu/BistroBuilderDishCatalog.asset");
        if (catalog == null || dishes == null || dishes.DefinitionCount == 0) return false;

        var routeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var route in catalog.Routes)
            if (route != null) routeIds.Add(route.dishId);
        foreach (var dish in dishes.Definitions)
            if (dish == null || !routeIds.Contains(dish.DishId)) return false;
        return true;
    }

    private static bool HasTwoStages(BistroBuilderKitchenStationCatalog catalog,
        string dishId, string firstStation, List<string> route)
    {
        return catalog.TryResolveRoute(dishId, route) && route.Count == 2 &&
            route[0] == firstStation && route[1] == "station.plating";
    }

    private static BistroBuilderKitchenRuntimeSnapshot BuildAdvancedSnapshot(bool duplicateSlot)
    {
        var snapshot = new BistroBuilderKitchenRuntimeSnapshot
        {
            kitchenId = "kitchen_test",
            nextSequence = 2,
            advancedEnabled = true,
            advancedIntakeMode = (int)BistroBuilderKitchenIntakeMode.Normal
        };
        snapshot.workItems.Add(Work("line_12_a", 0, 0));
        snapshot.workItems.Add(Work("line_12_b", 1, duplicateSlot ? 0 : 1));
        snapshot.stationStates.Add(new BistroBuilderKitchenStationRuntimeSaveData
        {
            stationId = "station.range",
            blockedSeconds = 0f,
            lastIncidentKind = 0
        });
        return snapshot;
    }

    private static BistroBuilderKitchenLineWorkSaveData Work(
        string lineId,
        long sequence,
        int slot)
    {
        return new BistroBuilderKitchenLineWorkSaveData
        {
            canonicalOrderId = "order_12_test",
            orderLineId = lineId,
            dishId = "dish_12_test",
            legacyOrderId = 12,
            sequence = sequence,
            totalDurationSeconds = 2f,
            remainingDurationSeconds = 1f,
            wasActive = true,
            advanced = true,
            stationId = "station.range",
            stationSlotIndex = slot,
            stageIndex = 0,
            stageCount = 1,
            priority = (int)BistroBuilderKitchenPriorityKind.Normal,
            qualityBasisPoints = 7000,
            incidentKind = 0
        };
    }

    private static void Check(
        bool condition,
        string name,
        ref int passed,
        ref int failed,
        StringBuilder log)
    {
        if (condition) { passed++; log.Append("OK — ").AppendLine(name); }
        else { failed++; log.Append("FAIL — ").AppendLine(name); }
    }
}
