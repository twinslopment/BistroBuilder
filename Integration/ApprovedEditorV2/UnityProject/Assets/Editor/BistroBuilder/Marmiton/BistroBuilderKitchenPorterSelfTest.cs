using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BistroBuilder.Marmiton;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Autotest del marmitón: rol, mercado, turnos, equipo de lavado publicado y perfil del personaje.</summary>
public static class BistroBuilderKitchenPorterSelfTest
{
    private const BistroBuilderMealServiceAvailability Lunch = BistroBuilderMealServiceAvailability.Lunch;

    [MenuItem("Bistro Builder/Marmiton/Autotest")]
    public static void RunFromMenu()
    {
        bool ok = Run(out _, out _, out string report);
        if (ok) Debug.Log(report); else Debug.LogError(report);
    }

    public static bool Run(out int passed, out int failed, out string report)
    {
        int good = 0, bad = 0;
        var log = new StringBuilder("AUTOTEST MARMITÓN\n");
        void Check(bool ok, string text) { if (ok) good++; else bad++; log.AppendLine((ok ? "PASS · " : "FAIL · ") + text); }

        var roles = Resources.Load<BistroBuilderStaffRoleCatalog>("BistroBuilder/Staff/StaffRoleCatalog");
        var market = Resources.Load<BistroBuilderStaffRecruitmentProfile>("BistroBuilder/Staff/StaffRecruitmentProfile");
        var shifts = Resources.Load<BistroBuilderStaffScheduleProfile>("BistroBuilder/Staff/StaffScheduleProfile");
        const string porter = BistroBuilderStaffRoleIds.KitchenPorter;
        string error = string.Empty;
        Check(roles.TryValidate(out error) && roles.TryGetRole(porter, out var role) && role.displayName == "Marmitón" && role.active &&
            role.operationalAdapterId == BistroBuilderStaffOperationalAdapterIds.KitchenPorterAgent, "El puesto de marmitón está publicado " + error);
        Check(market.TryValidate(roles, out error) && market.EnabledRoleIds.Contains(porter), "El mercado puede ofrecer marmitones " + error);

        Check(BistroBuilderStaffRecruitmentEngine.TryGenerateInitialMarket(market, roles, 1, out var initial, out error) &&
            new[] { "waiter", "cook", porter }.All(id => initial.candidates.Any(candidate => candidate.roleId == id)),
            "El primer mercado trae candidatos de los tres puestos " + error);
        var without = initial.DeepClone();
        foreach (var candidate in without.candidates.Where(candidate => candidate.roleId == porter)) candidate.roleId = "waiter";
        Check(BistroBuilderStaffRecruitmentEngine.TryOfferMissingRoles(without, market, roles, new[] { "waiter", "cook" }, out var offered, out error) &&
            offered.candidates.Count(candidate => candidate.roleId == porter) == 1 && offered.candidates.Count == without.candidates.Count &&
            offered.revision == without.revision + 1 && without.candidates.All(candidate => candidate.roleId != porter),
            "Sin marmitón en plantilla ni en el mercado, aparece un candidato aunque el mercado esté lleno " + error);
        Check(BistroBuilderStaffRecruitmentEngine.TryOfferMissingRoles(without, market, roles, new[] { "waiter", "cook", porter }, out var same, out _) &&
            ReferenceEquals(same, without), "Con marmitón contratado el mercado no cambia");

        var staff = BistroBuilderStaffEngine.CreateEmptySnapshot();
        foreach (string id in new[] { "waiter", "cook", porter, porter })
            staff.employees.Add(new BistroBuilderEmployeeRecord
            {
                employeeId = "emp_" + (staff.employees.Count + 1).ToString("x32"), roleId = id, salaryCentsPerService = 7000 + staff.employees.Count,
                employmentStatus = BistroBuilderEmploymentStatus.Active, availability = BistroBuilderEmployeeAvailability.Available
            });
        Check(BistroBuilderStaffSchedulePlanner.TryCompleteMinimumPlan(BistroBuilderStaffScheduleEngine.CreateEmptySnapshot(), staff, roles, shifts,
                1, Lunch, out var plan, out error) && plan.shifts.Count == 3 &&
            plan.shifts.Count(shift => staff.employees.First(employee => employee.employeeId == shift.employeeId).roleId == porter) == 1,
            "Completar el turno asigna un camarero, un cocinero y un solo marmitón " + error);

        var catalog = AssetDatabase.LoadAssetAtPath<RestaurantPlaceableCatalogDefinition>(
            "Assets/Data/Restaurant/EditMode/Catalog/RestaurantPlaceableCatalog_Main.asset");
        foreach (var (id, dishwasher) in new[] { ("bb_kitchen_lavavajillas_01", true), ("bb_kitchen_fregadero_01", false), ("bb_dining_fregadero", false) })
        {
            bool found = catalog.TryGetItem(id, out var item) && item.HasValidPrefab && item.CatalogIcon &&
                item.KitchenEquipment == BistroBuilderKitchenEquipment.Washing;
            Check(found, id + ": en el catálogo, con foto y función de lavado");
            if (!found) continue;
            CheckStation(item, dishwasher, Check);
        }
        var profile = Resources.Load<MarmitonPerfil>(MarmitonPerfil.Ruta);
        Check(profile && profile.Personaje && profile.Personaje.GetComponent<MarmitonGestos>(), "El perfil del personaje está en Resources");

        passed = good;
        failed = bad;
        report = log.Append(good).Append(" PASS · ").Append(bad).Append(" FAIL").ToString();
        return bad == 0;
    }

    // En cada puesto el marmitón queda delante del mueble, mirándolo y sin pisar su huella.
    private static void CheckStation(RestaurantPlaceableItemDefinition item, bool dishwasher, Action<bool, string> check)
    {
        var profile = Resources.Load<MarmitonPerfil>(MarmitonPerfil.Ruta);
        var instance = Object.Instantiate(item.Prefab.gameObject, new Vector3(3, 0, -2), Quaternion.Euler(0, 90, 0));
        var actor = Object.Instantiate(profile.Personaje);
        try
        {
            var station = instance.GetComponentInChildren<MuebleMarmiton>();
            bool ok = station && station.EsLavavajillas == dishwasher;
            check(ok, item.ItemId + ": tiene puesto de marmitón");
            if (!ok) return;
            var stand = actor.GetComponent<MarmitonGestos>().DondePonerse(
                dishwasher ? GestoMarmiton.AbrirLavavajillas : GestoMarmiton.PlatosAlFregadero, station);
            Vector3 local = instance.transform.InverseTransformPoint(stand.position);
            float gap = local.z - item.DepthCentimeters * .005f;
            float facing = Vector3.Angle(stand.rotation * Vector3.forward, -instance.transform.forward);
            check(gap > .15f && gap < .8f && Mathf.Abs(local.x) < item.WidthCentimeters * .005f && Mathf.Abs(local.y) < .01f && facing < 2f,
                $"{item.ItemId}: se coloca delante a {gap:F2} m, de frente ({facing:F1}°)");
        }
        finally
        {
            Object.DestroyImmediate(instance);
            Object.DestroyImmediate(actor);
        }
    }
}
