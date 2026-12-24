using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckServicePressure()
    {
        const BistroBuilderMealServiceAvailability lunch = BistroBuilderMealServiceAvailability.Lunch;
        const string fideua = "fideua";
        const string dessert = "arroz_con_leche";
        const string plating = "station.plating";
        const string fideo = "ingredient_fideo_fideua";
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        var menu = FindFirstObjectByType<BistroBuilderRestaurantMenuService>();
        var offers = FindFirstObjectByType<BistroBuilderMenuOfferService>();
        var orders = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        var inventory = FindFirstObjectByType<BistroBuilderInventoryService>();
        var recipes = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var closing = FindFirstObjectByType<BistroBuilderEndOfDayService>();
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        var kitchen = FindFirstObjectByType<BistroBuilderAdvancedKitchenService>();
        var calendar = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        var endScreen = FindFirstObjectByType<BistroBuilderEndOfDayPlayerScreen>();
        string error = string.Empty;
        if (!ManagementCheck(service && menu && offers && orders && inventory && recipes && finance &&
            closing && spawner && kitchen && calendar && saves && endScreen, "Service QA authorities are present"))
            yield break;

        bool UseMenu(params string[] included)
        {
            var items = new List<BistroBuilderMenuItemRuntimeState>();
            if (!menu.TryGetSnapshot(items, out error)) return false;
            foreach (var item in items)
            {
                bool enable = included.Contains(item.DishId);
                if (item.Enabled == enable) continue;
                if (!enable && item.SignatureDish)
                {
                    var signature = menu.TrySetSignatureDish(item.DishId, false);
                    if (!signature.Succeeded) { error = signature.Message; return false; }
                }
                var result = menu.TrySetEnabled(item.DishId, enable);
                if (!result.Succeeded) { error = result.Message; return false; }
            }
            return true;
        }

        var buffer = new List<BistroBuilderCanonicalOrder>();
        BistroBuilderCanonicalOrder OrderFor(CustomerGroup group)
        {
            string reference = BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(group.GroupId);
            return buffer.LastOrDefault(order => order.CustomerGroupReferenceId == reference);
        }
        BistroBuilderFinanceTransactionRecord Payment(BistroBuilderCanonicalOrder order)
        {
            if (order != null && finance.TryGetTransactionByOperationId("sale_table_" + order.OrderId, out var entry))
                return entry;
            return null;
        }

        Screen.SetResolution(1920, 1080, FullScreenMode.FullScreenWindow);
        yield return new WaitForSecondsRealtime(1.5f);
        report.phase = "opening pressure fixture via the normal service menu";
        if (!UseMenu(fideua)) { Finish(false, error); yield break; }
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        if (!ManagementCheck(service.AcceptsNewCustomers, "Day 1 opens through the normal HUD")) yield break;
        spawner.StopForRuntimeLoad();
        if (!spawner.TrySpawnExternalTableServiceGroup(4, out var first, out error))
        { Finish(false, error); yield break; }
        report.phase = "ordering the shared preparation";
        float until = Time.realtimeSinceStartup + 55f;
        while (Time.realtimeSinceStartup < until)
        {
            orders.CopyOrderSnapshotsTo(buffer);
            if (OrderFor(first) != null) break;
            yield return new WaitForSecondsRealtime(.10f);
        }
        var firstOrder = OrderFor(first);
        if (!ManagementCheck(firstOrder != null && firstOrder.Lines.Count == 1 &&
            firstOrder.Lines[0].DishId == fideua && firstOrder.Lines[0].PortionCount == 4,
            "Table 1 orders one shared Fideuá for four guests")) yield break;

        if (!UseMenu(dessert) || !spawner.TrySpawnExternalTableServiceGroup(2, out var second, out error) ||
            !spawner.TrySpawnExternalTableServiceGroup(3, out var third, out error))
        { Finish(false, error); yield break; }
        var groups = new[] { first, second, third };
        string[] groupReferences = groups.Select(group => BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(group.GroupId)).ToArray();
        // Hold the final station with its regular equipment-fault policy so four
        // prepared lines reach the queue. Upstream cooking and release are live.
        if (!kitchen.TryForceIncident(plating, BistroBuilderKitchenIncidentKind.EquipmentFailure, out error))
        { Finish(false, error); yield break; }
        float queueFixtureDeadline = Time.realtimeSinceStartup + 36f;
        bool buildingQueue = true;
        var frameTimes = new List<double>(10000);
        int maxPendingTables = 0, maxPlating = 0, maxPlatingWait = 0, fees = 0;
        bool observedFourthWaiting = false, capturedActiveTables = false;
        double previousFrame = Time.realtimeSinceStartupAsDouble;
        float sampleAt = 0f;
        until = Time.realtimeSinceStartup + 140f;
        report.phase = "running three overlapping tables and measuring the plating queue";
        while (Time.realtimeSinceStartup < until)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now > previousFrame) frameTimes.Add(now - previousFrame);
            previousFrame = now;
            if (now >= sampleAt)
            {
                sampleAt = (float)now + .12f;
                orders.CopyOrderSnapshotsTo(buffer);
                var simultaneous = buffer.Where(o => groupReferences.Contains(o.CustomerGroupReferenceId)).ToArray();
                fees = simultaneous.Count(o => Payment(o) != null);
                if (fees == 3) break;
                maxPendingTables = Math.Max(maxPendingTables, groups.Count(g => g != null &&
                    g.HasAssignedTable && g.CurrentState != CustomerGroupState.Leaving &&
                    g.CurrentState != CustomerGroupState.Finished));
                if (!kitchen.TryBuildSnapshot(out var snapshot, out error))
                { Finish(false, error); yield break; }
                var station = snapshot.stations.Single(row => row.stationId == plating);
                maxPlating = Math.Max(maxPlating, station.activeCount);
                maxPlatingWait = Math.Max(maxPlatingWait, station.queuedCount);
                observedFourthWaiting |= station.activeCount == 3 && station.queuedCount > 0;
                if (buildingQueue && (station.queuedCount >= 4 || now >= queueFixtureDeadline))
                    buildingQueue = false;
                if (buildingQueue && station.blockedSeconds < 1.5f && station.activeCount == 0 &&
                    !kitchen.TryForceIncident(plating, BistroBuilderKitchenIncidentKind.EquipmentFailure, out error))
                { Finish(false, error); yield break; }
                if (maxPendingTables == 3 && !capturedActiveTables)
                {
                    capturedActiveTables = true;
                    yield return Capture("presion-tres-mesas.png");
                    if (finished) yield break;
                    previousFrame = Time.realtimeSinceStartupAsDouble;
                }
            }
            yield return null;
        }
        var sample = frameTimes.OrderBy(x => x).ToArray();
        string performance = sample.Length > 0 ? FormattableString.Invariant(
            $"{Screen.width}x{Screen.height}, {sample.Length / sample.Sum():F1} FPS, p95 {sample[(int)((sample.Length - 1) * .95)] * 1000:F1} ms, {sample.Count(x => x > .150)} frames >150 ms") : "No frame samples";
        report.checks.Add("Pressure timing: " + performance);
        Debug.Log("BB_PRESSURE_QA|TIMING|" + performance);
        report.checks.Add($"Plating observed peak {maxPlating}/3, maximum waiting {maxPlatingWait}, fourth waiting while full: {observedFourthWaiting}");
        Debug.Log($"BB_PRESSURE_QA|PLATING|active={maxPlating}|waiting={maxPlatingWait}|fourth={observedFourthWaiting}");
        if (!ManagementCheck(fees == 3 && maxPendingTables == 3 && maxPlating <= 3,
            $"Day 1 pressure: {fees}/3 payments, {maxPendingTables} tables active together, {kitchen.DebugDumpStations()}"))
            yield break;
        var settled = buffer.Where(o => groupReferences.Contains(o.CustomerGroupReferenceId)).ToArray();
        if (!ManagementCheck(settled.Select(o => o.TableReferenceId).Distinct().Count() == 3 &&
            settled.Where(o => o.OrderId != firstOrder.OrderId).SelectMany(o => o.Lines)
                .Count(l => l.DishId == dessert && l.PortionCount == 1 &&
                    l.State == BistroBuilderCanonicalOrderLineState.Consumed) == 5,
            "Three distinct tables complete one shared dish and five individual desserts")) yield break;

        report.phase = "exercising a real shortfall of one available portion";
        if (!UseMenu(fideua, dessert) || !recipes.TryGetRecipeByDishId(fideua, out var recipe))
        { Finish(false, "Could not set up the stock check. " + error); yield break; }
        var noodle = recipe.Ingredients.Single(row => row.Ingredient.IngredientId == fideo);
        if (!noodle.TryGetCanonicalMilliUnits(out long onlyOne, out error) ||
            !inventory.TryCorrectOnHand("qa_pressure_stock_one", "qa_pressure", fideo, onlyOne, "Prueba: una sola ración de fideuá", out error))
        { Finish(false, error); yield break; }
        var offer = new List<BistroBuilderMenuOfferItemSnapshot>();
        if (!offers.TryGetOffer(lunch, BistroBuilderServiceMode.TableService, true, offer, out error))
        { Finish(false, error); yield break; }
        var shortDish = offer.Single(item => item.DishId == fideua);
        if (!ManagementCheck(!shortDish.IsOrderable && shortDish.Availability.AvailablePortions == 1 &&
            shortDish.PrimaryRejectionReason == BistroBuilderMenuOfferRejectionReason.OutOfStock,
            "One remaining portion makes the shared Fideuá unavailable")) yield break;
        if (!spawner.TrySpawnExternalTableServiceGroup(2, out var fallback, out error))
        { Finish(false, error); yield break; }
        string fallbackReference = BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(fallback.GroupId);
        until = Time.realtimeSinceStartup + 90f;
        BistroBuilderCanonicalOrder alternative = null;
        while (Time.realtimeSinceStartup < until)
        {
            orders.CopyOrderSnapshotsTo(buffer);
            alternative = buffer.LastOrDefault(o => o.CustomerGroupReferenceId == fallbackReference);
            if (Payment(alternative) != null) break;
            yield return new WaitForSecondsRealtime(.2f);
        }
        if (!ManagementCheck(Payment(alternative) != null && alternative.Lines.Count == 2 &&
            alternative.Lines.All(line => line.DishId == dessert && line.PortionCount == 1) &&
            inventory.TryGetStockSnapshot(fideo, out var left) && left.OnHandCanonicalMilliUnits == onlyOne,
            "The two guests buy individual alternatives and the unusable Fideuá portion stays in stock"))
            yield break;
        long salesTotal = settled.Sum(order => Payment(order).amountCents) + Payment(alternative).amountCents;

        report.phase = "closing and checking the actual day-one summary";
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!PressInterface("OpenRestaurantServiceClosure")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("INICIAR CIERRE")) yield break;
        until = Time.realtimeSinceStartup + 45f;
        while (closing.Phase != BistroBuilderEndOfDayPhase.SummaryReady && Time.realtimeSinceStartup < until) yield return null;
        if (!ManagementCheck(closing.TryGetLatestSummary(out var summary) && summary.dayIndex == 1 &&
            summary.paidOrderCount == 4 && summary.consumedLineCount == 8 && summary.revenueCents == salesTotal &&
            summary.abandonedGroupCount == 0, $"Day 1 reconciles four payments, eight preparations and {salesTotal} cents"))
            yield break;
        yield return Capture("presion-cierre-dia-1.png");
        if (!PressInterface("SIGUIENTE DIA")) yield break;
        if (endScreen.IsOpen) endScreen.Hide();
        report.phase = "saving and reloading while preparing day two";
        if (!ManagementCheck(calendar.DayIndex == 2 && service.CurrentState == RestaurantServiceState.Preparing,
            "Next Day prepares day 2")) yield break;
        long savedCash = finance.CurrentBalanceCents;
        int savedTransactions = finance.CreateSnapshot().transactions.Count;
        if (!inventory.TryGetStockSnapshot(fideo, out var savedStock) ||
            !saves.TrySaveSlot(907, "Presión del servicio", out error)) { Finish(false, error); yield break; }
        until = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < until) yield return null;
        if (!ManagementCheck(!saves.IsBusy && saves.LastResult?.Succeeded == true, "Day 2 saved in the isolated slot"))
            yield break;
        if (savedStock.OnHandCanonicalMilliUnits > 0 &&
            !inventory.TryCorrectOnHand("qa_pressure_after_save", "qa_pressure", fideo, 0, "Mutación de prueba antes de cargar", out error))
        { Finish(false, error); yield break; }
        if (!saves.TryLoadSlot(907, out error)) { Finish(false, error); yield break; }
        until = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < until) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        if (!ManagementCheck(!saves.IsBusy && saves.LastResult?.Succeeded == true && calendar.DayIndex == 2 &&
            finance.CurrentBalanceCents == savedCash && finance.CreateSnapshot().transactions.Count == savedTransactions &&
            closing.TryGetSummary(1, out var restoredDay) && restoredDay.revenueCents == salesTotal &&
            inventory.TryGetStockSnapshot(fideo, out var restoredStock) &&
            restoredStock.OnHandCanonicalMilliUnits == savedStock.OnHandCanonicalMilliUnits,
            $"Reload preserves day, cash, {savedTransactions} ledger entries, day-one summary and stock"))
            yield break;
        report.phase = "blocking an unstaffed opening and editing the live Personal schedule";
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var staff = FindFirstObjectByType<BistroBuilderStaffService>();
        var staffSession = FindFirstObjectByType<BistroBuilderStaffSessionService>();
        var bridge = FindFirstObjectByType<BistroBuilderStaffScheduleSessionBridge>();
        var staffScreen = FindFirstObjectByType<BistroBuilderStaffPlayerScreen>(FindObjectsInactive.Include);
        if (!ManagementCheck(schedule && staff && staffSession && bridge && staffScreen,
            "Schedule and Personal authorities are present")) yield break;
        var meal = offers.CurrentMealService;
        if (!schedule.TryBuildCoverage(2, meal, out var emptyCoverage, out error))
        { Finish(false, error); yield break; }
        if (!ManagementCheck(emptyCoverage.scheduledWaiters == 0 && emptyCoverage.scheduledCooks == 0 &&
            schedule.IsEditable, "A loaded day without a roster can be planned during Preparing")) yield break;

        string ServiceFeedback() => FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .FirstOrDefault(text => text.name == "ServiceFeedback")?.text ?? "";

        long unassignedRevision = schedule.Revision;
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!ManagementCheck(!service.AcceptsNewCustomers && schedule.Revision == unassignedRevision &&
            ServiceFeedback().Contains("Personal") && ServiceFeedback().Contains("0 en sala y 0 en cocina"),
            "Opening refuses an empty schedule and directs the player to Personal → Horarios without hidden assignments"))
            yield break;
        yield return Capture("horarios-apertura-bloqueada.png");
        if (!PressInterface("CloseRestaurantServiceMenu")) yield break;

        var crew = new List<BistroBuilderEmployeeRecord>();
        foreach (string role in new[] { "waiter", "cook", BistroBuilderStaffRoleIds.KitchenPorter })
        {
            var example = staff.CreateSnapshot().employees.First(employee => employee.roleId == role);
            var request = new BistroBuilderEmployeeCreateRequest
            {
                firstName = role == "waiter" ? "Noa" : role == "cook" ? "Teo" : "Pau",
                lastName = "Prueba",
                roleId = role,
                salaryCentsPerService = example.salaryCentsPerService,
                hiredDayIndex = 2
            };
            if (!staff.TryCreateEmployee(request, out var employee, out error))
            { Finish(false, error); yield break; }
            crew.Add(employee);
        }

        if (!PressInterface("BBNav_Personal")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("Horarios")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("Asignar " + crew[0].FullName)) yield break;
        staffScreen.Hide();
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!ManagementCheck(!service.AcceptsNewCustomers && ServiceFeedback().Contains("1 en sala y 0 en cocina"),
            "A partial roster still blocks the service and identifies the missing kitchen coverage")) yield break;
        if (!PressInterface("CloseRestaurantServiceMenu")) yield break;
        if (!PressInterface("BBNav_Personal")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("Horarios")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("Asignar " + crew[1].FullName)) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!PressInterface("Asignar " + crew[2].FullName)) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!schedule.TryBuildCoverage(2, meal, out var selectedCoverage, out error))
        { Finish(false, error); yield break; }
        if (!ManagementCheck(selectedCoverage.scheduledWaiters == 1 && selectedCoverage.scheduledCooks == 1 &&
            crew.All(employee => schedule.IsScheduled(employee.employeeId, 2, meal)),
            "Assigning Noa and Teo in the visible schedule fills both roles during Preparing")) yield break;
        yield return Capture("horarios-turno-dia-2.png");
        staffScreen.Hide();
        if (!saves.TrySaveSlot(908, "Turno decidido", out error)) { Finish(false, error); yield break; }
        until = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < until) yield return null;
        if (saves.LastResult?.Succeeded != true ||
            !schedule.TrySetScheduled(crew[1].employeeId, 2, meal, false, out error) ||
            !saves.TryLoadSlot(908, out error))
        { Finish(false, "Could not round-trip the edited schedule. " + error); yield break; }
        until = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < until) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        if (!ManagementCheck(!saves.IsBusy && saves.LastResult?.Succeeded == true &&
            crew.All(employee => schedule.IsScheduled(employee.employeeId, 2, meal)),
            "The chosen waiter and cook survive save and load")) yield break;

        report.phase = "reopening day two with the planned staff";
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        if (!ManagementCheck(service.AcceptsNewCustomers && calendar.DayIndex == 2, "The HUD reopens day 2 after reload"))
            yield break;
        spawner.StopForRuntimeLoad();
        yield return Capture("presion-dia-2-reabierto.png");

        report.phase = "serving the first table after reopening on day two";
        if (!ManagementCheck(bridge.IsCurrentSessionAligned(out _) &&
            staffSession.CreateSessionSnapshot().bindings.Select(binding => binding.employeeId)
                .SequenceEqual(new[] { crew[0].employeeId }) &&
            !schedule.TrySetScheduled(crew[0].employeeId, 2, meal, false, out _) &&
            !staffSession.CanDismissEmployee(crew[1].employeeId, out _),
            "Only the planned waiter takes the service, and the active rota and cook are protected")) yield break;
        if (!spawner.TrySpawnExternalTableServiceGroup(1, out var returningTable, out error))
        { Finish(false, error); yield break; }
        string dayTwoGroup = BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(returningTable.GroupId);
        BistroBuilderCanonicalOrder dayTwoOrder = null;
        var observedCooks = new HashSet<string>();
        until = Time.realtimeSinceStartup + 85f;
        while (Time.realtimeSinceStartup < until)
        {
            orders.CopyOrderSnapshotsTo(buffer);
            dayTwoOrder = buffer.LastOrDefault(o => o.CustomerGroupReferenceId == dayTwoGroup &&
                !settled.Any(previous => previous.OrderId == o.OrderId) && o.OrderId != alternative.OrderId);
            if (dayTwoOrder != null && kitchen.TryBuildSnapshot(out var kitchenNow, out _))
                foreach (var task in kitchenNow.stations.SelectMany(station => station.tasks))
                    if (task.canonicalOrderId == dayTwoOrder.OrderId && task.active)
                        observedCooks.Add(task.cookEmployeeId);
            if (Payment(dayTwoOrder) != null) break;
            yield return new WaitForSecondsRealtime(.25f);
        }
        if (!ManagementCheck(Payment(dayTwoOrder)?.dayIndex == 2 &&
            dayTwoOrder.Lines.All(line => line.DishId == dessert && line.PortionCount == 1) &&
            observedCooks.SetEquals(new[] { crew[1].employeeId }),
            "The planned cook prepares the day-two dish and the table pays. Last guest state: " +
                (returningTable != null ? returningTable.CurrentState.ToString() : "departed")))
            yield break;
    }
}
