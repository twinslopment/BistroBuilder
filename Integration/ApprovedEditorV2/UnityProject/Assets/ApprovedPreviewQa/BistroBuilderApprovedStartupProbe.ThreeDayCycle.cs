using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckThreeDayCycle()
    {
        const int saveSlot = 906;
        const string supplierId = "supplier_mercado_central";
        var dailyDishes = new[]
        {
            new[] { "pan_con_tomate", "tortilla_patatas", "flan" },
            new[] { "merluza_horno", "croquetas_bacalao", "calamares_a_la_romana" },
            new[] { "pollo_al_ajillo", "sepia_plancha" }
        };
        var newIngredients = new[] { "ingredient_calamar", "ingredient_perejil", "ingredient_vino_blanco_cocina" };
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        var menu = FindFirstObjectByType<BistroBuilderRestaurantMenuService>();
        var editor = FindFirstObjectByType<BistroBuilderMenuEditorService>();
        var offer = FindFirstObjectByType<BistroBuilderMenuOfferService>();
        var photos = BistroBuilderDishImageCatalog.LoadDefault();
        var kitchen = FindFirstObjectByType<BistroBuilderAdvancedKitchenService>();
        var kitchenSpace = FindFirstObjectByType<BistroBuilderOperationalSpatialCoordinator>();
        var staff = FindFirstObjectByType<BistroBuilderStaffService>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var payroll = FindFirstObjectByType<BistroBuilderStaffPayrollFinanceBridge>();
        var supplierOrders = FindFirstObjectByType<BistroBuilderSupplierPurchaseOrderService>();
        var logistics = FindFirstObjectByType<BistroBuilderSupplierLogisticsService>();
        var market = FindFirstObjectByType<BistroBuilderSupplierMarketService>();
        var inventory = FindFirstObjectByType<BistroBuilderInventoryService>();
        var warehouse = FindFirstObjectByType<BistroBuilderInventoryWarehouseService>();
        var recipes = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        var orderService = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var reputation = FindFirstObjectByType<BistroBuilderReputationService>();
        var closing = FindFirstObjectByType<BistroBuilderEndOfDayService>();
        var calendar = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        var summaryScreen = FindFirstObjectByType<BistroBuilderEndOfDayPlayerScreen>();
        if (!ManagementCheck(service && menu && editor && offer && photos && kitchen && kitchenSpace && staff && schedule &&
            payroll && supplierOrders && logistics && market && inventory && warehouse && recipes && spawner &&
            orderService && finance && reputation && closing && calendar && saves && summaryScreen,
            "The three-day run uses the real game authorities")) yield break;

        report.phase = "checking the eight published dishes in Carta";
        if (!PressInterface("BBNav_Carta")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("Platos")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        var dishSnapshots = new List<BistroBuilderMenuEditorDishSnapshot>();
        if (!editor.TryBuildSnapshot(dishSnapshots, out _, out string error)) { Finish(false, error); yield break; }
        var dishes = dishSnapshots.ToDictionary(dish => dish.DishId);
        foreach (string id in dailyDishes.SelectMany(day => day))
        {
            if (!ManagementCheck(dishes.TryGetValue(id, out var dish) && dish.Included && dish.HasValidRecipe &&
                dish.HasValidEconomics && dish.CostPerPortionCents > 0 && dish.GrossMarginCents > 0 &&
                dish.PreparationSeconds > 0 && photos.TryGetImage(id, out _) &&
                recipes.TryGetRecipeByDishId(id, out var recipe) && recipe.YieldPortions == 1,
                $"Carta · {id}: photo, one-person recipe, {dish?.PreparationSeconds}s, " +
                $"price {dish?.CurrentPriceCents} cents and portion cost {dish?.CostPerPortionCents} cents")) yield break;
        }
        if (!ManagementCheck(!dishes["calamares_a_la_romana"].IsOrderable &&
            !dishes["sepia_plancha"].IsOrderable && !dishes["pollo_al_ajillo"].IsOrderable,
            "Carta blocks the three dishes whose new ingredients are still unstocked")) yield break;
        yield return Capture("carta-tanda.png");
        FindFirstObjectByType<BistroBuilderCartaView>().RequestClose();

        report.phase = "ordering the three missing ingredients on day one";
        long beforeOrder = finance.CurrentBalanceCents;
        if (!supplierOrders.TryCreateDraft(supplierId, out var draft, out error)) { Finish(false, error); yield break; }
        foreach (string ingredient in newIngredients)
        {
            string offerId = $"offer_{supplierId}_package_{ingredient}_pack_8ud";
            int packs = ingredient == "ingredient_calamar" ? 2 : 1;
            if (!supplierOrders.TrySetDraftLine(draft.purchaseOrderId, offerId, packs, out _, out error))
            { Finish(false, error); yield break; }
        }
        if (!supplierOrders.TryConfirmOrder(draft.purchaseOrderId, out _, out error) ||
            !logistics.TryPlanConfirmedOrders(out _, out error) ||
            !logistics.TryGetPlanByOrder(draft.purchaseOrderId, out var plan))
        { Finish(false, "Could not order and plan the replenishment. " + error); yield break; }
        if (!ManagementCheck(finance.CurrentBalanceCents == beforeOrder && plan.plannedDeliveryGameDay <= 2 &&
            newIngredients.All(id => inventory.TryGetStockSnapshot(id, out var stock) && stock.OnHandCanonicalMilliUnits == 0),
            "Day 1 confirms a real purchase for day 2 without crediting stock or debiting cash early")) yield break;

        var secondCrew = new List<BistroBuilderEmployeeRecord>();
        foreach (string role in new[] { "waiter", "cook", BistroBuilderStaffRoleIds.KitchenPorter })
        {
            var request = new BistroBuilderEmployeeCreateRequest
            {
                firstName = role == "waiter" ? "Noa" : role == "cook" ? "Teo" : "Pau",
                lastName = "Prueba",
                roleId = role,
                salaryCentsPerService = role == "waiter" ? 8400 : 11000,
                hiredDayIndex = 1
            };
            if (!staff.TryCreateEmployee(request, out var employee, out error)) { Finish(false, error); yield break; }
            secondCrew.Add(employee);
        }
        var originalCrew = staff.CreateSnapshot().employees.Where(employee =>
            schedule.IsScheduled(employee.employeeId, 1, offer.CurrentMealService)).ToArray();
        var orders = new List<BistroBuilderCanonicalOrder>();
        var usedOrders = new HashSet<string>();
        var summaries = new List<BistroBuilderEndOfDaySummary>();
        var paidSalaries = new List<long>();
        string deliveryReceiptId = string.Empty;
        for (int day = 1; day <= dailyDishes.Length; day++)
        {
            report.phase = $"preparing day {day} and its real staff rota";
            var meal = offer.CurrentMealService;
            var crew = day == 2 ? secondCrew.ToArray() : originalCrew;
            if (day > 1)
            {
                foreach (var employee in crew)
                    if (!schedule.TrySetScheduled(employee.employeeId, day, meal, true, out error))
                    { Finish(false, error); yield break; }
            }
            long salary = crew.Sum(employee => employee.salaryCentsPerService);
            var cookIds = crew.Where(employee => employee.roleId == "cook").Select(employee => employee.employeeId);
            if (!schedule.TryBuildCoverage(day, meal, out var coverage, out error)) { Finish(false, error); yield break; }
            if (!ManagementCheck(calendar.DayIndex == day && coverage.isSufficient && crew.Length == 3 &&
                coverage.projectedSalaryCents == salary && coverage.scheduledWaiters == 1 && coverage.scheduledCooks == 1 && coverage.scheduledKitchenPorters == 1,
                $"Day {day} begins with one waiter, one cook and one kitchen porter, scheduled payroll {salary} cents")) yield break;

            if (day == 2)
            {
                report.phase = "waiting for the physical supplier delivery on day two";
                if (!market.TryAdvanceToGameDay(day, out error) || !logistics.TryAdvanceToGameDay(day, out error))
                { Finish(false, error); yield break; }
                float deadline = Time.realtimeSinceStartup + 100f;
                BistroBuilderPurchaseOrderRecord received = null;
                while (Time.realtimeSinceStartup < deadline)
                {
                    if (supplierOrders.TryGetOrder(draft.purchaseOrderId, out received) &&
                        received.status == BistroBuilderPurchaseOrderStatus.Delivered) break;
                    yield return new WaitForSecondsRealtime(.15f);
                }
                if (!ManagementCheck(received?.status == BistroBuilderPurchaseOrderStatus.Delivered,
                    $"The physical supplier delivery reaches the restaurant on day 2 ({received?.status})")) yield break;
                var receipts = new List<BistroBuilderInventoryWarehouseReceiptSnapshot>();
                warehouse.CopyReceiptsTo(receipts, 500, out error);
                deliveryReceiptId = received.deliveryReceiptId;
                var purchasePayments = finance.CreateSnapshot().transactions.Where(t =>
                    t.sourceSystemId == BistroBuilderSupplierPurchaseFinancePolicy.SourceSystemId &&
                    t.sourceReferenceId == received.purchaseOrderId).ToArray();
                if (!ManagementCheck(receipts.Count(receipt => receipt.ReceiptId == deliveryReceiptId) == 1 &&
                    purchasePayments.Length == 1 && purchasePayments[0].kind == BistroBuilderFinanceTransactionKind.Debit &&
                    purchasePayments[0].amountCents == received.totalCents && newIngredients.All(id =>
                        inventory.TryGetStockSnapshot(id, out var stock) && stock.OnHandCanonicalMilliUnits ==
                        received.confirmedLines.Where(line => line.ingredientId == id).Sum(line => line.totalNetQuantityMicrounits) / 1000L),
                    $"One receipt credits the exact three quantities and one supplier debit of {received.totalCents} cents")) yield break;
                foreach (string id in new[] { "calamares_a_la_romana", "pollo_al_ajillo", "sepia_plancha" })
                {
                    if (!EnableOnlyCycleDish(menu, id, out error) || !offer.TryEvaluateDish(id, meal,
                        BistroBuilderServiceMode.TableService, out var available, out error))
                    { Finish(false, error); yield break; }
                    if (!ManagementCheck(available.IsOrderable,
                        $"Actual delivery makes {id} orderable")) yield break;
                }
                if (!PressInterface("BBNav_Inventario")) yield break;
                yield return new WaitForSecondsRealtime(.25f);
                var inventoryView = FindFirstObjectByType<BistroBuilderInventarioView>();
                inventoryView.SetSection(3);
                yield return new WaitForSecondsRealtime(.25f);
                yield return Capture("dia-2-recepcion.png");
                inventoryView.Close();
                yield return new WaitForSecondsRealtime(.25f);
            }

            if (!EnableOnlyCycleDish(menu, dailyDishes[day - 1][0], out error)) { Finish(false, error); yield break; }
            if (!PressInterface("RestaurantServiceMenu")) yield break;
            yield return new WaitForSecondsRealtime(.3f);
            if (!PressInterface("OpenRestaurantService")) yield break;
            if (!ManagementCheck(service.AcceptsNewCustomers && payroll.ActiveEmployeeCount == 2 && payroll.ActivePayrollCents == salary,
                $"Day {day} opens through the HUD and captures both actual salaries")) yield break;
            spawner.StopForRuntimeLoad();
            if (day == 1)
            {
                foreach (string station in new[] { "station.fryer", "station.oven", "station.grill" })
                for (int index = 0; index < 2; index++)
                {
                    const string workId = "qa_cycle_station_access";
                    bool accessible = kitchenSpace.TryAcquireKitchenWork(station, workId, index, out error);
                    kitchenSpace.ReleaseKitchenWork(workId);
                    if (!ManagementCheck(accessible, $"Kitchen access · {station}, place {index + 1}: {error}")) yield break;
                }
            }
            int reputationBefore = reputation.TotalExperiences;
            long salesCents = 0;
            int preparations = 0;
            foreach (string dishId in dailyDishes[day - 1])
            {
                report.phase = $"day {day}, cooking, serving and charging {dishId}";
                if (!EnableOnlyCycleDish(menu, dishId, out error) ||
                    !recipes.TryGetRecipeByDishId(dishId, out var recipe)) { Finish(false, error); yield break; }
                var stockBefore = new Dictionary<string, long>();
                if (!TryMeasureCycleStock(inventory, recipe, stockBefore, out error)) { Finish(false, error); yield break; }
                if (!spawner.TrySpawnExternalTableServiceGroup(1, out var group, out error)) { Finish(false, error); yield break; }
                string groupRef = BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(group.GroupId);
                BistroBuilderFinanceTransactionRecord sale = null;
                BistroBuilderCanonicalOrder order = null;
                var cooksSeen = new HashSet<string>();
                var stationsSeen = new HashSet<string>();
                string expectedStation = dishes[dishId].RequiredStation switch
                {
                    BistroBuilderKitchenStationType.ColdPreparation => "station.cold",
                    BistroBuilderKitchenStationType.HotKitchen => "station.range",
                    BistroBuilderKitchenStationType.Pastry => "station.pastry",
                    BistroBuilderKitchenStationType.Oven => "station.oven",
                    BistroBuilderKitchenStationType.Fryer => "station.fryer",
                    BistroBuilderKitchenStationType.Grill => "station.grill",
                    _ => string.Empty
                };
                float serveDeadline = Time.realtimeSinceStartup + 90f;
                while (Time.realtimeSinceStartup < serveDeadline)
                {
                    orderService.CopyOrderSnapshotsTo(orders);
                    order = orders.LastOrDefault(o => o.CustomerGroupReferenceId == groupRef && !usedOrders.Contains(o.OrderId));
                    if (order != null && kitchen.TryBuildSnapshot(out var kitchenState, out _))
                    {
                        foreach (var task in kitchenState.stations.SelectMany(station => station.tasks))
                        {
                            if (task.canonicalOrderId != order.OrderId || !task.active) continue;
                            cooksSeen.Add(task.cookEmployeeId);
                            stationsSeen.Add(task.stationId);
                        }
                    }
                    if (order != null && finance.TryGetTransactionByOperationId("sale_table_" + order.OrderId, out sale)) break;
                    yield return new WaitForSecondsRealtime(.2f);
                }
                if (sale == null)
                {
                    var activeWaiters = FindObjectsByType<Waiter>(FindObjectsSortMode.None);
                    Debug.LogWarning("BB_CYCLE|WAITERS|" + string.Join("; ", activeWaiters.Select(waiter =>
                    {
                        var move = waiter.GetComponent<WaiterMovementView>();
                        return $"{waiter.WaiterId} {waiter.CurrentState} at {waiter.transform.position} to {move?.CurrentDestination?.position}";
                    })));
                }
                if (!ManagementCheck(order != null && sale?.dayIndex == day && order.State == BistroBuilderCanonicalOrderState.Completed &&
                    order.Lines.Count > 0 && order.Lines.All(line => line.DishId == dishId && line.PortionCount == 1 &&
                        line.State == BistroBuilderCanonicalOrderLineState.Consumed) && cooksSeen.SetEquals(cookIds) &&
                    stationsSeen.SetEquals(new[] { expectedStation, "station.plating" }) && sale.amountCents > 0 &&
                    order.CalculateTotalPriceCents() == (long)dishes[dishId].CurrentPriceCents * order.Lines.Count,
                    $"Day {day} serves, consumes and charges {dishId} ({sale?.amountCents} cents) with its scheduled cook. " +
                    $"Stations: {string.Join(", ", stationsSeen)}")) yield break;
                usedOrders.Add(order.OrderId);
                preparations += order.Lines.Count;
                salesCents += sale.amountCents;
                foreach (var ingredient in recipe.Ingredients)
                {
                    if (!ingredient.TryGetCanonicalMilliUnits(out long quantity, out error)) { Finish(false, error); yield break; }
                    stockBefore[ingredient.Ingredient.IngredientId] -= quantity * order.Lines.Count;
                }
                if (!ManagementCheck(stockBefore.All(entry => inventory.TryGetStockSnapshot(entry.Key, out var stock) &&
                    stock.OnHandCanonicalMilliUnits == entry.Value), $"Exact recipe consumption for {dishId}")) yield break;
                Debug.Log($"BB_CYCLE|PAID|{day}|{dishId}|{sale.amountCents}");
            }

            report.phase = $"closing day {day} and reconciling payroll, sales and reputation";
            if (!PressInterface("RestaurantServiceMenu")) yield break;
            yield return new WaitForSecondsRealtime(.25f);
            if (!PressInterface("OpenRestaurantServiceClosure")) yield break;
            yield return new WaitForSecondsRealtime(.30f);
            if (!PressInterface("INICIAR CIERRE")) yield break;
            float closeDeadline = Time.realtimeSinceStartup + 45f;
            while (closing.Phase != BistroBuilderEndOfDayPhase.SummaryReady && Time.realtimeSinceStartup < closeDeadline) yield return null;
            var dayLedger = finance.CreateSnapshot().transactions.Where(transaction => transaction.dayIndex == day).ToArray();
            var payments = dayLedger.Where(transaction => transaction.categoryId == BistroBuilderOperatingExpensePolicy.PayrollCategoryId).ToArray();
            if (!ManagementCheck(closing.TryGetSummary(day, out var summary) && summary.revenueCents == salesCents &&
                summary.paidOrderCount == dailyDishes[day - 1].Length && summary.consumedLineCount == preparations &&
                summary.abandonedGroupCount == 0 && summary.totalExpensesCents >= salary && payments.Length == 1 &&
                payments[0].kind == BistroBuilderFinanceTransactionKind.Debit && payments[0].amountCents == salary &&
                payments[0].operationId == BistroBuilderOperatingExpensePolicy.BuildPayrollOperationId(
                    BistroBuilderStaffPayrollFinanceBridge.BuildScheduledPayrollRunId(day, meal)) &&
                reputation.TotalExperiences > reputationBefore && summary.reputationAfterBasisPoints == reputation.GlobalScoreBasisPoints,
                $"Day {day} closes with {salesCents} cents sales, {salary} cents payroll debited once, " +
                $"{summary?.servedGroupCount} visits and reputation {summary?.reputationAfterBasisPoints} bp")) yield break;
            summaries.Add(summary);
            paidSalaries.Add(salary);
            yield return Capture($"dia-{day}-cierre.png");
            if (day < dailyDishes.Length)
            {
                if (!PressInterface("SIGUIENTE DIA")) yield break;
                if (summaryScreen.IsOpen) summaryScreen.Hide();
                yield return new WaitForSecondsRealtime(.4f);
            }
        }

        report.phase = "saving and reloading the completed three-day cycle";
        long balance = finance.CurrentBalanceCents;
        int transactionCount = finance.TransactionCount;
        int reputationScore = reputation.GlobalScoreBasisPoints;
        int experiences = reputation.TotalExperiences;
        var remainingStock = newIngredients.ToDictionary(id => id, id =>
            inventory.TryGetStockSnapshot(id, out var stock) ? stock.OnHandCanonicalMilliUnits : -1L);
        if (!saves.TrySaveSlot(saveSlot, "Ciclo de tres días", out error)) { Finish(false, error); yield break; }
        float saveDeadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < saveDeadline) yield return null;
        if (saves.LastResult?.Succeeded != true || !saves.TryLoadSlot(saveSlot, out error))
        { Finish(false, "Could not save and reload the completed cycle. " + error); yield break; }
        saveDeadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < saveDeadline) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        var salariesAfterLoad = finance.CreateSnapshot().transactions.Where(t =>
            t.categoryId == BistroBuilderOperatingExpensePolicy.PayrollCategoryId).OrderBy(t => t.dayIndex);
        if (!ManagementCheck(saves.LastResult?.Succeeded == true && calendar.DayIndex == 3 && service.IsClosed &&
            finance.CurrentBalanceCents == balance && finance.TransactionCount == transactionCount &&
            salariesAfterLoad.Select(t => t.amountCents).SequenceEqual(paidSalaries) &&
            reputation.GlobalScoreBasisPoints == reputationScore && reputation.TotalExperiences == experiences &&
            remainingStock.All(entry => inventory.TryGetStockSnapshot(entry.Key, out var stock) &&
                stock.OnHandCanonicalMilliUnits == entry.Value) &&
            supplierOrders.TryGetOrder(draft.purchaseOrderId, out var delivered) &&
            delivered.deliveryReceiptId == deliveryReceiptId && summaries.All(before =>
                closing.TryGetSummary(before.dayIndex, out var after) && JsonUtility.ToJson(before) == JsonUtility.ToJson(after)),
            "Save/Load restores all three closings, cash, one payroll per service, delivery, stock and reputation")) yield break;
        Debug.Log($"BB_CYCLE|PASS|DAYS=3|DISHES={usedOrders.Count}|REVENUE={summaries.Sum(s => s.revenueCents)}|PAYROLL={paidSalaries.Sum()}");
    }

    private IEnumerator CheckCycleLegacySave(string fixtureSlot)
    {
        report.phase = "loading a copy of a previously published save";
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        var market = FindFirstObjectByType<BistroBuilderSupplierMarketService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var inventory = FindFirstObjectByType<BistroBuilderInventoryService>();
        var calendar = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var recipeCatalog = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
        const int slot = 908;
        string storage = Path.Combine(output, "Old", Guid.NewGuid().ToString("N"));
        string copy = Path.Combine(storage, $"slot_{slot:D3}");
        var expectedMarket = market.CreateSnapshot();
        BistroBuilderSupplierIntegratedSaveState savedSuppliers;
        BistroBuilderFinanceSnapshot savedFinance;
        try
        {
            foreach (string sourceFile in Directory.EnumerateFiles(fixtureSlot, "*", SearchOption.AllDirectories))
            {
                string target = Path.Combine(copy, Path.GetRelativePath(fixtureSlot, sourceFile));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(sourceFile, target);
            }
            string sections = Path.GetDirectoryName(Directory.EnumerateFiles(copy,
                "supplier.integrated.runtime.json", SearchOption.AllDirectories).Single());
            savedSuppliers = JsonUtility.FromJson<BistroBuilderSupplierIntegratedSaveState>(
                File.ReadAllText(Path.Combine(sections, "supplier.integrated.runtime.json")));
            savedFinance = JsonUtility.FromJson<BistroBuilderFinanceSnapshot>(
                File.ReadAllText(Path.Combine(sections, "finance.runtime.json")));
        }
        catch (Exception exception)
        {
            Finish(false, "Could not copy the legacy fixture. " + exception.Message);
            yield break;
        }

        float saveReadyDeadline = Time.realtimeSinceStartup + 30f;
        while (saves.IsBusy && Time.realtimeSinceStartup < saveReadyDeadline) yield return null;
        if (!saves.TrySetStorage(new BistroBuilderFileSaveStorage(storage, new BistroBuilderJsonSaveSerializer(), 2, true),
                out string error) || !saves.TryLoadSlot(slot, out error)) { Finish(false, error); yield break; }
        float deadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        var restoredMarket = market.CreateSnapshot();
        var restoredById = restoredMarket.offerStates.ToDictionary(offer => offer.supplierOfferId);
        var previousById = savedSuppliers.market.offerStates.ToDictionary(offer => offer.supplierOfferId);
        var newOffers = expectedMarket.offerStates.Where(offer => !previousById.ContainsKey(offer.supplierOfferId)).ToArray();
        if (!ManagementCheck(saves.LastResult?.Succeeded == true && calendar.DayIndex == 2 &&
            finance.CurrentBalanceCents == savedFinance.currentBalanceCents && finance.TransactionCount == savedFinance.transactions.Count &&
            restoredMarket.marketSeed == savedSuppliers.market.marketSeed && restoredMarket.marketRevision == savedSuppliers.market.marketRevision &&
            restoredById.Count == expectedMarket.offerStates.Count && restoredById.Count - previousById.Count == newOffers.Length &&
            previousById.All(old => JsonUtility.ToJson(restoredById[old.Key]) == JsonUtility.ToJson(old.Value)) &&
            newOffers.All(fresh =>
                JsonUtility.ToJson(restoredById[fresh.supplierOfferId]) == JsonUtility.ToJson(fresh)),
            $"Previous build save loads with its cash, payroll and market history intact, plus {newOffers.Length} new offers")) yield break;
        if (!ManagementCheck(inventory.TryGetStockSnapshot("ingredient_calamar", out var stock) && stock.OnHandCanonicalMilliUnits == 0 &&
            recipeCatalog.TryGetRecipeByDishId("calamares_a_la_romana", out var recipe) && recipe.YieldPortions == 1,
            "The existing restaurant gains the recipe and empty stock, ready for purchasing")) yield break;
        var incomplete = restoredMarket.DeepClone();
        incomplete.offerStates.RemoveAt(0);
        if (!ManagementCheck(!market.TryRestoreSnapshot(incomplete, out _) && market.OfferCount == restoredById.Count,
            "A current-revision market snapshot with a missing offer is still rejected without mutating the active market")) yield break;
    }

    private static bool EnableOnlyCycleDish(BistroBuilderRestaurantMenuService menu, string dishId, out string error)
    {
        var items = new List<BistroBuilderMenuItemRuntimeState>();
        if (!menu.TryGetSnapshot(items, out error)) return false;
        foreach (var item in items)
        {
            bool enable = item.DishId == dishId;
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

    private static bool TryMeasureCycleStock(BistroBuilderInventoryService inventory,
        BistroBuilderRecipeDefinition recipe, Dictionary<string, long> totals, out string error)
    {
        foreach (var ingredient in recipe.Ingredients)
        {
            string id = ingredient.Ingredient.IngredientId;
            if (!inventory.TryGetStockSnapshot(id, out var stock) || stock.OnHandCanonicalMilliUnits <= 0)
            {
                error = $"Missing stock of {id} for {recipe.RecipeId}";
                return false;
            }
            totals[id] = stock.OnHandCanonicalMilliUnits;
        }
        error = string.Empty;
        return true;
    }
}
