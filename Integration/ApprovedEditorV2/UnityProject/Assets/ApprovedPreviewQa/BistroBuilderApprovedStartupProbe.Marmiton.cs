using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BistroBuilder.Marmiton;
using TMPro;
using UnityEngine;

// Kitchen porter: hiring, the opening rule, washing after every cleaned table and dishwasher priority.
public sealed partial class BistroBuilderApprovedStartupProbe
{
    private static bool MarmitonRoute => Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-marmiton-qa") >= 0;

    /// <summary>Other scenarios only need the opening requirement covered.</summary>
    private bool HireKitchenPorter()
    {
        var staff = FindFirstObjectByType<BistroBuilderStaffService>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var orders = FindFirstObjectByType<BistroBuilderCanonicalOrderIntegrationService>();
        string error = "Missing staff authorities";
        if (!staff || !schedule || !orders || !staff.TryCreateEmployee(new BistroBuilderEmployeeCreateRequest
            {
                firstName = "Iris", lastName = "Marmitón", roleId = BistroBuilderStaffRoleIds.KitchenPorter,
                salaryCentsPerService = 7000, hiredDayIndex = 1
            }, out var porter, out error) ||
            !schedule.TrySetScheduled(porter.employeeId, schedule.CurrentDayIndex, orders.CurrentMealService, true, out error))
        { Finish(false, "Kitchen porter fixture: " + error); return false; }
        return true;
    }

    private IEnumerator CheckMarmiton()
    {
        report.phase = "marmitón: apertura bloqueada";
        var staff = FindFirstObjectByType<BistroBuilderStaffPlayerFacade>();
        var staffScreen = FindFirstObjectByType<BistroBuilderStaffPlayerScreen>(FindObjectsInactive.Include);
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var washing = FindFirstObjectByType<BistroBuilderKitchenPorterService>();
        var presence = FindFirstObjectByType<MarmitonPresencia>();
        var tables = FindFirstObjectByType<RestaurantTableRegistry>();
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        string error;
        if (!ManagementCheck(staff && staffScreen && service && schedule && washing && presence && tables && spawner && saves,
            "Personal, servicio, lavado y presencia del marmitón disponibles")) yield break;
        string Feedback() => FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .FirstOrDefault(text => text.name == "ServiceFeedback")?.text ?? "";

        float ready = Time.realtimeSinceStartup + 20f;
        while ((saves.IsBusy || FindButton("RestaurantServiceMenu")?.IsInteractable() != true) && Time.realtimeSinceStartup < ready)
            yield return null;
        // The kitchen scenario ended a service: go back to a day that has not been opened yet.
        if (!FindFirstObjectByType<BistroBuilderEndOfDayService>().TryResetForLegacyLoad(out error)) { Finish(false, error); yield break; }
        var activity = FindButton("Ocultar Actividad");
        if (activity != null) Click(activity, out _);
        yield return new WaitForSecondsRealtime(.4f);
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!ManagementCheck(!service.AcceptsNewCustomers && Feedback().Contains("marmitón") && Feedback().Contains("Candidatos"),
            "Sin marmitón el restaurante no abre y el aviso dice dónde contratarlo · " + Feedback())) yield break;
        yield return Capture("marmiton-01-apertura-bloqueada.png");
        if (finished || !PressInterface("CloseRestaurantServiceMenu")) yield break;

        report.phase = "marmitón: contratación";
        if (!PressInterface("BBNav_Personal")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("Contratar")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!staff.TryBuildSnapshot(out var market, out error)) { Finish(false, error); yield break; }
        var porters = market.candidates.Where(candidate => candidate.roleId == BistroBuilderStaffRoleIds.KitchenPorter).ToArray();
        if (!ManagementCheck(porters.Length >= 1, porters.Length + " candidatos a marmitón en el mercado inicial") ||
            !PressInterface("Filtro Marmitón (" + porters.Length + ")")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        yield return Capture("marmiton-02-candidatos.png");
        if (finished || !PressInterface("Fila " + porters[0].fullName)) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!PressInterface("Contratar candidato")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!PressInterface("Confirmar")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!staff.TryBuildSnapshot(out market, out error)) { Finish(false, error); yield break; }
        var hired = market.employees.FirstOrDefault(employee => employee.roleId == BistroBuilderStaffRoleIds.KitchenPorter);
        if (!ManagementCheck(hired != null && hired.fullName == porters[0].fullName, "El marmitón contratado pasa a Plantilla")) yield break;
        if (!PressInterface("Horarios")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("Rellenar automáticamente")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        var meal = FindFirstObjectByType<BistroBuilderMenuOfferService>().CurrentMealService;
        if (!ManagementCheck(schedule.TryBuildCoverage(1, meal, out var coverage, out error) && coverage.isSufficient &&
            coverage.scheduledKitchenPorters == 1, "Rellenar automáticamente completa el turno con el marmitón")) yield break;
        yield return Capture("marmiton-03-horarios.png");
        if (finished) yield break;
        staffScreen.Hide();

        report.phase = "marmitón: fregadero";
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        yield return new WaitForSecondsRealtime(.4f);
        if (!ManagementCheck(service.AcceptsNewCustomers, "Con el marmitón en el turno el servicio abre · " + Feedback())) yield break;
        spawner.StopForRuntimeLoad();
        yield return new WaitForSecondsRealtime(1.2f);
        var agent = presence.Agentes.FirstOrDefault();
        if (!ManagementCheck(agent && presence.Agentes.Count == 1, "El marmitón del turno está en la cocina")) yield break;
        if (!ManagementCheck(!staff.TryDismissEmployee(hired.employeeId, out _, out error), "No se le puede despedir durante el servicio · " + error)) yield break;
        yield return WashOneTable("fregadero", false, new[] { GestoMarmiton.PlatosAlFregadero, GestoMarmiton.LavarPlatos });
        if (finished) yield break;

        report.phase = "marmitón: instalar el lavavajillas";
        service.TryCloseServiceImmediately();
        yield return new WaitForSecondsRealtime(1.5f);
        if (!ManagementCheck(presence.Agentes.Count == 0, "Al cerrar, el marmitón termina y se va")) yield break;
        yield return InstallDishwasher();
        if (finished) yield break;
        if (!service.TryRestoreState(RestaurantServiceState.Open, true)) { Finish(false, "Could not reopen the service"); yield break; }
        spawner.StopForRuntimeLoad();
        yield return new WaitForSecondsRealtime(1.5f);
        if (!ManagementCheck(presence.Agentes.Count == 1, "El marmitón vuelve al reabrir")) yield break;
        yield return WashOneTable("lavavajillas", true,
            new[] { GestoMarmiton.AbrirLavavajillas, GestoMarmiton.ColocarPlatos, GestoMarmiton.CerrarLavavajillas });
        if (finished) yield break;

        report.phase = "marmitón: dos mesas seguidas y guardado a mitad de un lavado";
        int before = washing.Completed;
        var free = tables.RegisteredTables.Where(table => table.CurrentState == TableState.Free && table.AssignedCustomerGroup == null).Take(2).ToArray();
        foreach (var table in free) table.SetState(TableState.Dirty);
        float until = Time.realtimeSinceStartup + 120f;
        while (washing.Completed < before + free.Length && Time.realtimeSinceStartup < until) yield return null;
        if (!ManagementCheck(free.Length == 2 && washing.Completed == before + 2, "Dos mesas limpiadas a la vez son dos lavados, uno detrás de otro")) yield break;
        // An open service is only saved with its arrival calendar, so this one starts normally.
        service.TryRestoreState(RestaurantServiceState.Closed, true);
        yield return new WaitForSecondsRealtime(1f);
        service.TryRestoreState(RestaurantServiceState.Open, true);
        yield return new WaitForSecondsRealtime(1f);
        free[0].SetState(TableState.Dirty);
        until = Time.realtimeSinceStartup + 60f;
        while (washing.Washing == 0 && Time.realtimeSinceStartup < until) yield return null;
        yield return new WaitForSecondsRealtime(3f);
        if (!saves.TrySaveSlot(954, "Marmitón lavando", out error)) { Finish(false, error); yield break; }
        while (saves.IsBusy) yield return null;
        if (!saves.TryLoadSlot(954, out error)) { Finish(false, error); yield break; }
        while (saves.IsBusy) yield return null;
        yield return new WaitForSecondsRealtime(2f);
        spawner.StopForRuntimeLoad();
        if (!ManagementCheck(saves.LastResult?.Succeeded == true && service.AcceptsNewCustomers && presence.Agentes.Count == 1 &&
            washing.Washing == 0 && washing.Pending == 0,
            $"Cargar a mitad de un lavado recupera el servicio con el marmitón preparado ({presence.Agentes.Count}, {washing.Washing}, {washing.Pending})")) yield break;
        yield return WashOneTable("lavavajillas-tras-cargar", true, Array.Empty<GestoMarmiton>(), false);
        // Known fixture noise: day 1 is closed more than once and the worktop was taken out, so nobody can order food.
        report.errors.RemoveAll(entry => entry.Contains("El OperationId ya existe con un contenido financiero distinto") ||
            entry.Contains("No existen platos pedibles") || entry.StartsWith("No se pudo crear la comanda de la mesa", StringComparison.Ordinal));
    }

    private IEnumerator WashOneTable(string name, bool dishwasher, GestoMarmiton[] shots, bool byWaiter = true)
    {
        var washing = FindFirstObjectByType<BistroBuilderKitchenPorterService>();
        var presence = FindFirstObjectByType<MarmitonPresencia>();
        var tables = FindFirstObjectByType<RestaurantTableRegistry>();
        int before = washing.Completed;
        var table = tables.RegisteredTables.FirstOrDefault(item => item.CurrentState == TableState.Free && item.AssignedCustomerGroup == null);
        if (!ManagementCheck(table, name + ": hay una mesa libre para ensuciar")) yield break;
        if (byWaiter) table.SetState(TableState.Dirty);
        else // the only waiter is busy with guests: raise the same notice he would
            ((Action<RestaurantTable>)typeof(TableCleaningServiceFlow).GetField("TableCleaned",
                BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Invoke(table);
        var pending = new List<GestoMarmiton>(shots);
        var seen = new List<GestoMarmiton>();
        MuebleMarmiton used = null;
        // With no room to step aside the porter waits at the station itself.
        Vector3 start = presence.Agentes.First().transform.position, last = default;
        float walked = 0, needed = 0;
        float inGesture = 0, until = Time.realtimeSinceStartup + 120f;
        while (washing.Completed == before && Time.realtimeSinceStartup < until)
        {
            var agent = presence.Agentes.FirstOrDefault();
            if (agent && agent.Mueble)
            {
                used = agent.Mueble;
                if (!agent.Gestos.Ocupado)
                {
                    if (last != default) walked += Vector3.Distance(agent.transform.position, last);
                    if (shots.Length > 0 && seen.Count == 0 && walked > .35f && needed == 0)
                    {
                        needed = 1;
                        ShootPorter(agent.transform, "marmiton-" + name + "-andando.png");
                    }
                    inGesture = 0;
                }
                else
                {
                    var gesture = agent.Gestos.Actual;
                    if (seen.Count == 0) needed = Vector3.Distance(start, agent.transform.position);
                    if (seen.Count == 0 || seen[^1] != gesture) { seen.Add(gesture); inGesture = 0; }
                    inGesture += Time.deltaTime;
                    if (pending.Contains(gesture) && inGesture > 3f)
                    {
                        pending.Remove(gesture);
                        ShootPorter(agent.transform, "marmiton-" + name + "-" + gesture + ".png");
                    }
                    var stand = agent.Gestos.DondePonerse(gesture, used);
                    if (Vector3.Distance(stand.position, agent.transform.position) > .02f)
                    { Finish(false, name + ": el marmitón hace el gesto fuera de su sitio"); yield break; }
                }
                last = agent.transform.position;
            }
            yield return null;
        }
        var expected = dishwasher
            ? new[] { GestoMarmiton.AbrirLavavajillas, GestoMarmiton.ColocarPlatos, GestoMarmiton.CerrarLavavajillas }
            : new[] { GestoMarmiton.PlatosAlFregadero, GestoMarmiton.LavarPlatos };
        ManagementCheck(washing.Completed == before + 1 && used && used.EsLavavajillas == dishwasher && walked >= needed - .05f && seen.SequenceEqual(expected),
            $"{name}: limpiar la mesa {table.TableId} hace que el marmitón vaya y complete {string.Join(", ", seen)} (anda {walked:F2} m)");
    }

    private void ShootPorter(Transform porter, string filename)
    {
        var source = Camera.main ? Camera.main : FindFirstObjectByType<Camera>();
        const int width = 1280, height = 960;
        var shot = new GameObject("Camera_Marmiton").AddComponent<Camera>();
        try
        {
            shot.CopyFrom(source);
            shot.enabled = false;
            shot.rect = new Rect(0, 0, 1, 1);
            shot.aspect = width / (float)height;
            shot.orthographic = false;
            shot.nearClipPlane = .05f;
            shot.fieldOfView = 50f;
            Vector3 focus = porter.position + porter.forward * .4f + Vector3.up * .85f;
            Vector3 eye = focus - porter.forward * 1.1f + porter.right * 1.5f + Vector3.up * 1.0f;
            shot.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
            SaveDetailedCloseUp(shot, source, width, height, filename);
        }
        finally { Destroy(shot.gameObject); }
    }

    private IEnumerator InstallDishwasher()
    {
        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        var creation = FindFirstObjectByType<RestaurantPlaceableCreationService>();
        var panel = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>(FindObjectsInactive.Include);
        var editMode = FindFirstObjectByType<RestaurantEditModeService>();
        var navigation = FindFirstObjectByType<BistroBuilderNavigationService>();
        var kitchen = FindFirstObjectByType<RestaurantServiceStateService>().InstalledKitchen;
        var commit = typeof(RestaurantEditInteractionController).GetMethod("CommitActivePlacement", BindingFlags.Instance | BindingFlags.NonPublic);
        if (!ManagementCheck(interaction.TryEnterEditMode(), "Se puede volver a editar con el local cerrado")) yield break;
        yield return new WaitForSecondsRealtime(.6f);
        panel.SelectGalleryCategory((int)RestaurantPlaceableItemCategory.KitchenEquipment);
        yield return new WaitForSecondsRealtime(.4f);
        var item = panel.GalleryResults.FirstOrDefault(entry => entry.ItemId == "bb_kitchen_lavavajillas_01");
        var sink = panel.GalleryResults.FirstOrDefault(entry => entry.ItemId == "bb_kitchen_fregadero_01");
        if (!ManagementCheck(item && sink && item.CatalogIcon && sink.CatalogIcon, "El catálogo de Cocina ofrece el lavavajillas y el fregadero nuevos")) yield break;
        var gallery = FindFirstObjectByType<BistroBuilderGalleryViva>();
        typeof(BistroBuilderGalleryViva).GetMethod("ChooseFeatured", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.Invoke(gallery, new object[] { Array.IndexOf(panel.GalleryResults.ToArray(), item) });
        yield return new WaitForSecondsRealtime(.4f);
        yield return Capture("marmiton-04-catalogo.png");
        if (finished) yield break;
        // The fixture kitchen is tiny: take out the worktop and what stands on it.
        var deletion = FindFirstObjectByType<RestaurantPlaceableDeletionService>();
        var registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        foreach (string id in new[] { "bb_kitchen_freidora_01", "bb_dining_cafetera", "bb_kitchen_mesa_trabajo_01" })
            foreach (var old in registry.RegisteredPlaceables.Where(entry => entry && entry.ItemDefinition && entry.ItemDefinition.ItemId == id).ToArray())
                deletion.TryDelete(old, out _);
        yield return null;
        var stations = new List<RestaurantPlaceableObject>();
        kitchen.CopyWashingStations(stations);
        Vector3 around = stations[0].transform.position;
        interaction.ClearSelection();
        if (!ManagementCheck(interaction.TryBeginPlaceableCreation(item), "El lavavajillas se puede comprar")) yield break;
        interaction.SetWorldInputSuppressed(true);
        bool placed = false, facedWall = false;
        string reason = "";
        var route = new List<Vector3>();
        var areas = FindFirstObjectByType<RestaurantAreaRegistry>();
        for (float ring = 0; ring <= 6f && !placed; ring += .25f)
        for (int step = 0; step < 24 && !placed; step++)
        for (int turn = 0; turn < 4 && !placed; turn++)
        {
            float angle = step * Mathf.PI / 12f;
            var position = around + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * ring;
            position = new Vector3(Mathf.Round(position.x * 20) / 20, around.y, Mathf.Round(position.z * 20) / 20);
            var rotation = Quaternion.Euler(0, 90 * turn, 0);
            if (!areas.TryFindAreaContainingPosition(position, out var area, false) || area.Definition?.AreaTypeId != "kitchen") continue;
            if (!interaction.TryPreviewActivePlacementAtWorldPose(position, rotation, out var verdict, out _) || !verdict.IsValid)
            { reason = verdict.UserMessage; continue; }
            // Keep the front clear for the open door and the porter.
            var front = position + rotation * Vector3.forward * .97f;
            if (!navigation.IsFreeWaiterStart(front, .3f) || !navigation.TryBuildRoute("qa:front", BistroBuilderNavigationAgentMask.Staff,
                    front + rotation * Vector3.forward * .4f, front, .25f, route, out _, out _)) { reason = "front blocked"; continue; }
            // Turned towards a wall it must be rejected with its own reason.
            for (int side = 0; side < 4 && !facedWall; side++)
            for (float push = 0; push < 2.4f && !facedWall; push += .05f)
            {
                var facing = Quaternion.Euler(0, 90 * side, 0);
                interaction.TryPreviewActivePlacementAtWorldPose(position + facing * Vector3.forward * push, facing, out var refused, out _);
                facedWall = refused.ConstraintEvaluation.RuleId == "front-access" && refused.UserMessage.Contains("Deja sitio delante");
            }
            if (!interaction.TryPreviewActivePlacementAtWorldPose(position, rotation, out verdict, out _) || !verdict.IsValid) continue;
            commit.Invoke(interaction, null);
            placed = !creation.HasActiveCreation;
        }
        interaction.SetWorldInputSuppressed(false);
        if (!ManagementCheck(placed, "El lavavajillas cabe en la cocina con sitio delante · " + reason)) yield break;
        if (!ManagementCheck(facedWall, "De cara a la pared se rechaza y se explica que hace falta sitio delante")) yield break;
        yield return new WaitForSecondsRealtime(.4f);
        var renovation = FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>();
        if (!ManagementCheck(renovation.TryApplyChanges(out var error), "La reforma se aplica · " + error)) yield break;
        if (editMode.IsEditModeActive && !ManagementCheck(editMode.TryExitEditMode(false, out var exit), "Se sale de la edición · " + exit)) yield break;
        yield return new WaitForSecondsRealtime(.6f);
        kitchen.CopyWashingStations(stations);
        ManagementCheck(stations.Count == 2, "La cocina tiene a la vez fregadero y lavavajillas");
    }
}
