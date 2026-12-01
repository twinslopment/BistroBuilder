using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckSecondDishBatch(string fixtureSlot)
    {
        const int fixtureNumber = 906;
        const int resultSlot = 905;
        const string supplierId = "supplier_mercado_central";
        const string leftoverDish = "croquetas_merluza";
        var selectedDishes = new (string Id, string Station)[]
        {
            (leftoverDish, "station.fryer"),
            ("boquerones", "station.cold"),
            ("queso_manchego", "station.cold"),
            ("albondigas_en_salsa", "station.range"),
            ("merluza_marinera", "station.range"),
            ("secreto_plancha", "station.grill"),
            ("natillas", "station.pastry"),
            ("champinones_al_ajillo", "station.range")
        };
        var newIngredients = new[]
        {
            "ingredient_boquerones", "ingredient_vinagre_vino_blanco", "ingredient_queso_manchego",
            "ingredient_carne_picada_mixta", "ingredient_almeja", "ingredient_secreto_cerdo",
            "ingredient_maicena", "ingredient_champinon"
        };
        const string merluza = "ingredient_merluza";
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        var calendar = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        var closing = FindFirstObjectByType<BistroBuilderEndOfDayService>();
        var endScreen = FindFirstObjectByType<BistroBuilderEndOfDayPlayerScreen>();
        var menu = FindFirstObjectByType<BistroBuilderRestaurantMenuService>();
        var editor = FindFirstObjectByType<BistroBuilderMenuEditorService>();
        var catalog = FindFirstObjectByType<BistroBuilderDishCatalogService>();
        var photos = BistroBuilderDishImageCatalog.LoadDefault();
        var offer = FindFirstObjectByType<BistroBuilderMenuOfferService>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var inventory = FindFirstObjectByType<BistroBuilderInventoryService>();
        var warehouse = FindFirstObjectByType<BistroBuilderInventoryWarehouseService>();
        var recipes = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var market = FindFirstObjectByType<BistroBuilderSupplierMarketService>();
        var purchase = FindFirstObjectByType<BistroBuilderSupplierPurchaseOrderService>();
        var logistics = FindFirstObjectByType<BistroBuilderSupplierLogisticsService>();
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        var orderService = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        var kitchen = FindFirstObjectByType<BistroBuilderAdvancedKitchenService>();
        if (!ManagementCheck(saves && calendar && service && closing && endScreen && menu && editor && catalog &&
            photos && offer && schedule && inventory && warehouse && recipes && finance && market &&
            purchase && logistics && spawner && orderService && kitchen,
            "The batch uses the real menu, stock, kitchen, supplier and save authorities")) yield break;

        report.phase = "loading the completed three-day restaurant from the previous build";
        string storage = Path.Combine(output, "F", Guid.NewGuid().ToString("N"));
        try
        {
            string slot = Path.Combine(storage, $"slot_{fixtureNumber:D3}");
            foreach (string source in Directory.EnumerateFiles(fixtureSlot, "*", SearchOption.AllDirectories))
            {
                string copy = Path.Combine(slot, Path.GetRelativePath(fixtureSlot, source));
                Directory.CreateDirectory(Path.GetDirectoryName(copy));
                File.Copy(source, copy);
            }
        }
        catch (Exception exception)
        {
            Finish(false, "Could not copy the previous build's save. " + exception.Message);
            yield break;
        }

        float deadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        if (!saves.TrySetStorage(new BistroBuilderFileSaveStorage(storage, new BistroBuilderJsonSaveSerializer(), 2, true),
                out string error) || !saves.TryLoadSlot(fixtureNumber, out error)) { Finish(false, error); yield break; }
        deadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        var meal = offer.CurrentMealService;
        var crew = new List<string>();
        schedule.CopyScheduledEmployeeIds(3, meal, crew);
        if (!ManagementCheck(!saves.IsBusy && saves.LastResult?.Succeeded == true && calendar.DayIndex == 3 &&
            menu.ItemCount == 25 && catalog.CanonicalDefinitionCount >= 33 && market.OfferCount >= 309 &&
            crew.Count == 2 && closing.TryGetSummary(3, out var priorClose) && priorClose.revenueCents == 5600 &&
            inventory.TryGetStockSnapshot(merluza, out var priorStock) && priorStock.OnHandCanonicalMilliUnits > 0 &&
            newIngredients.All(id => inventory.TryGetStockSnapshot(id, out var stock) && stock.OnHandCanonicalMilliUnits == 0),
            "The previous restaurant retains its 25 menu entries, two employees, closing and leftover stock, with at least 33 catalog entries and 309 market offers")) yield break;
        endScreen.Hide();
        yield return new WaitForSecondsRealtime(.5f);

        report.phase = "adding the eight published dishes from Carta";
        if (!PressInterface("BBNav_Carta")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("Platos")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        var menuSnapshots = new List<BistroBuilderMenuEditorDishSnapshot>();
        if (!editor.TryBuildSnapshot(menuSnapshots, out _, out error)) { Finish(false, error); yield break; }
        var dishes = menuSnapshots.ToDictionary(dish => dish.DishId);
        foreach (var selection in selectedDishes)
        {
            if (!ManagementCheck(dishes.TryGetValue(selection.Id, out var dish) && !dish.Included &&
                dish.HasValidRecipe && dish.HasValidEconomics && dish.CostPerPortionCents > 0 && dish.GrossMarginCents > 0 &&
                dish.PreparationSeconds > 0 && photos.TryGetImage(selection.Id, out _) &&
                recipes.TryGetRecipeByDishId(selection.Id, out var recipe) && recipe.YieldPortions == 1,
                $"Carta · {selection.Id}: photo, one-person recipe, {dish?.PreparationSeconds}s, " +
                $"price {dish?.CurrentPriceCents} cents and portion cost {dish?.CostPerPortionCents} cents")) yield break;
            var added = editor.TryAddDish(selection.Id);
            if (!added.Succeeded) { Finish(false, added.Message); yield break; }
        }
        yield return new WaitForSecondsRealtime(.25f);
        if (!PressInterface("Guardar cambios")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!ManagementCheck(menu.ItemCount == 33, "Carta adds all eight new dishes to the existing restaurant")) yield break;
        var carta = FindFirstObjectByType<BistroBuilderCartaView>();
        var search = carta.GetComponentsInChildren<TMP_InputField>().First(field => field.name == "Buscar plato");
        search.text = "marinera";
        search.onEndEdit.Invoke(search.text);
        yield return new WaitForSecondsRealtime(.3f);
        yield return Capture("carta-merluza-marinera.png");
        carta.RequestClose();
        yield return null;
        if (!ManagementCheck(!carta.IsOpen, "Carta closes after saving the new dishes")) yield break;
        if (!closing.TryAdvanceToNextDay(out error)) { Finish(false, error); yield break; }
        yield return new WaitForSecondsRealtime(.5f);

        report.phase = "buying eight new ingredients and replenishing merluza for day five";
        long beforePurchase = finance.CurrentBalanceCents;
        if (!purchase.TryCreateDraft(supplierId, out var draft, out error)) { Finish(false, error); yield break; }
        foreach (string id in newIngredients.Concat(new[] { merluza }))
        {
            string package = id == merluza ? "box_3kg" : "pack_8ud";
            string supplierOffer = $"offer_{supplierId}_package_{id}_{package}";
            if (!purchase.TrySetDraftLine(draft.purchaseOrderId, supplierOffer, 1, out _, out error))
            { Finish(false, error); yield break; }
        }
        if (!purchase.TryConfirmOrder(draft.purchaseOrderId, out _, out error) ||
            !logistics.TryPlanConfirmedOrders(out _, out error) ||
            !logistics.TryGetPlanByOrder(draft.purchaseOrderId, out var plan))
        { Finish(false, "The replenishment could not be planned. " + error); yield break; }
        if (!ManagementCheck(finance.CurrentBalanceCents == beforePurchase && plan.plannedDeliveryGameDay <= 5 &&
            newIngredients.All(id => inventory.TryGetStockSnapshot(id, out var stock) && stock.OnHandCanonicalMilliUnits == 0),
            "Confirming supplies for day five does not debit cash or replenish stock early")) yield break;

        var orders = new List<BistroBuilderCanonicalOrder>();
        orderService.CopyOrderSnapshotsTo(orders);
        var previousOrders = new HashSet<string>(orders.Select(order => order.OrderId));
        var conclusions = new List<BistroBuilderEndOfDaySummary>();
        string receiptId = string.Empty;

        foreach (int day in new[] { 4, 5 })
        {
            report.phase = $"preparing day {day}";
            foreach (string employee in crew)
                if (!schedule.TrySetScheduled(employee, day, meal, true, out error)) { Finish(false, error); yield break; }

            if (day == 5)
            {
                report.phase = "receiving the physical supplier delivery";
                if (!market.TryAdvanceToGameDay(day, out error) || !logistics.TryAdvanceToGameDay(day, out error))
                { Finish(false, error); yield break; }
                BistroBuilderPurchaseOrderRecord received = null;
                deadline = Time.realtimeSinceStartup + 100f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    if (purchase.TryGetOrder(draft.purchaseOrderId, out received) &&
                        received.status == BistroBuilderPurchaseOrderStatus.Delivered) break;
                    yield return new WaitForSecondsRealtime(.15f);
                }
                if (!ManagementCheck(received?.status == BistroBuilderPurchaseOrderStatus.Delivered,
                    $"The order arrives through the supplier's physical delivery ({received?.status})")) yield break;
                receiptId = received.deliveryReceiptId;
                var receipts = new List<BistroBuilderInventoryWarehouseReceiptSnapshot>();
                if (!warehouse.CopyReceiptsTo(receipts, 500, out error)) { Finish(false, error); yield break; }
                var debit = finance.CreateSnapshot().transactions.Where(line =>
                    line.sourceSystemId == BistroBuilderSupplierPurchaseFinancePolicy.SourceSystemId &&
                    line.sourceReferenceId == draft.purchaseOrderId).ToArray();
                if (!ManagementCheck(receipts.Count(receipt => receipt.ReceiptId == receiptId) == 1 &&
                    debit.Length == 1 && debit[0].amountCents == received.totalCents &&
                    debit[0].kind == BistroBuilderFinanceTransactionKind.Debit &&
                    newIngredients.All(id => inventory.TryGetStockSnapshot(id, out var stock) &&
                        stock.OnHandCanonicalMilliUnits == received.confirmedLines.Where(line => line.ingredientId == id)
                            .Sum(line => line.totalNetQuantityMicrounits) / 1000L),
                    $"Receiving credits all eight ingredients once and charges {received.totalCents} cents once")) yield break;
            }

            var serviceDishes = day == 4 ? selectedDishes.Take(1).ToArray() : selectedDishes.Skip(1).ToArray();
            if (!EnableOnlyCycleDish(menu, serviceDishes[0].Id, out error)) { Finish(false, error); yield break; }
            if (!PressInterface("RestaurantServiceMenu")) yield break;
            yield return new WaitForSecondsRealtime(.3f);
            if (!PressInterface("OpenRestaurantService")) yield break;
            if (!ManagementCheck(calendar.DayIndex == day && service.AcceptsNewCustomers,
                $"Day {day} opens through the real service controls")) yield break;
            spawner.StopForRuntimeLoad();

            long daySales = 0L;
            int dishLines = 0;
            foreach (var selection in serviceDishes)
            {
                report.phase = $"serving {selection.Id} on day {day}";
                if (!EnableOnlyCycleDish(menu, selection.Id, out error) ||
                    !offer.TryEvaluateDish(selection.Id, meal, BistroBuilderServiceMode.TableService, out var available, out error) ||
                    !recipes.TryGetRecipeByDishId(selection.Id, out var recipe)) { Finish(false, error); yield break; }
                if (!ManagementCheck(available.IsOrderable, $"{selection.Id} is available from {(day == 4 ? "the leftover stock" : "the stocked kitchen")}")) yield break;
                var stockBefore = new Dictionary<string, long>();
                if (!TryMeasureCycleStock(inventory, recipe, stockBefore, out error) ||
                    !spawner.TrySpawnExternalTableServiceGroup(1, out var group, out error)) { Finish(false, error); yield break; }
                string customer = BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(group.GroupId);
                BistroBuilderFinanceTransactionRecord sale = null;
                BistroBuilderCanonicalOrder order = null;
                var stations = new HashSet<string>();
                deadline = Time.realtimeSinceStartup + 100f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    orderService.CopyOrderSnapshotsTo(orders);
                    order = orders.LastOrDefault(item => item.CustomerGroupReferenceId == customer && !previousOrders.Contains(item.OrderId));
                    if (order != null && kitchen.TryBuildSnapshot(out var current, out _))
                        foreach (var task in current.stations.SelectMany(station => station.tasks))
                            if (task.active && task.canonicalOrderId == order.OrderId) stations.Add(task.stationId);
                    if (order != null && finance.TryGetTransactionByOperationId("sale_table_" + order.OrderId, out sale)) break;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                if (!ManagementCheck(order != null && order.State == BistroBuilderCanonicalOrderState.Completed &&
                    order.Lines.Count > 0 && order.Lines.All(line => line.DishId == selection.Id && line.PortionCount == 1 &&
                        line.State == BistroBuilderCanonicalOrderLineState.Consumed) &&
                    stations.SetEquals(new[] { selection.Station, "station.plating" }) &&
                    sale?.dayIndex == day && sale.amountCents == (long)dishes[selection.Id].CurrentPriceCents * order.Lines.Count,
                    $"Day {day} cooks, plates, serves and charges {selection.Id} ({sale?.amountCents} cents). Stations: {string.Join(", ", stations)}")) yield break;
                foreach (var ingredient in recipe.Ingredients)
                {
                    if (!ingredient.TryGetCanonicalMilliUnits(out long quantity, out error)) { Finish(false, error); yield break; }
                    stockBefore[ingredient.Ingredient.IngredientId] -= quantity * order.Lines.Count;
                }
                if (!ManagementCheck(stockBefore.All(entry => inventory.TryGetStockSnapshot(entry.Key, out var stock) &&
                    stock.OnHandCanonicalMilliUnits == entry.Value), $"Stock deducts the exact recipe for {selection.Id}")) yield break;
                previousOrders.Add(order.OrderId);
                daySales += sale.amountCents;
                dishLines += order.Lines.Count;
                Debug.Log($"BB_CARTA_BATCH2|PAID|{day}|{selection.Id}|{sale.amountCents}");
            }

            report.phase = $"closing day {day}";
            if (!PressInterface("RestaurantServiceMenu")) yield break;
            yield return new WaitForSecondsRealtime(.25f);
            if (!PressInterface("OpenRestaurantServiceClosure")) yield break;
            yield return new WaitForSecondsRealtime(.30f);
            if (!PressInterface("INICIAR CIERRE")) yield break;
            deadline = Time.realtimeSinceStartup + 45f;
            while (closing.Phase != BistroBuilderEndOfDayPhase.SummaryReady && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!ManagementCheck(closing.TryGetSummary(day, out var summary) && summary.revenueCents == daySales &&
                summary.paidOrderCount == serviceDishes.Length && summary.consumedLineCount == dishLines &&
                summary.abandonedGroupCount == 0, $"Day {day} reconciles {serviceDishes.Length} bills and {daySales} cents")) yield break;
            conclusions.Add(summary);
            if (day == 4)
            {
                if (!PressInterface("SIGUIENTE DIA")) yield break;
                if (endScreen.IsOpen) endScreen.Hide();
                yield return new WaitForSecondsRealtime(.4f);
            }
        }

        report.phase = "saving and reloading both services and the expanded menu";
        long cash = finance.CurrentBalanceCents;
        int ledgerEntries = finance.TransactionCount;
        var stockAfter = newIngredients.ToDictionary(id => id, id =>
            inventory.TryGetStockSnapshot(id, out var stock) ? stock.OnHandCanonicalMilliUnits : -1L);
        if (!saves.TrySaveSlot(resultSlot, "Segunda tanda de Carta", out error)) { Finish(false, error); yield break; }
        deadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        if (saves.LastResult?.Succeeded != true || !saves.TryLoadSlot(resultSlot, out error))
        { Finish(false, "Could not save and reload the expanded menu. " + error); yield break; }
        deadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        if (!ManagementCheck(!saves.IsBusy && saves.LastResult?.Succeeded == true && calendar.DayIndex == 5 &&
            menu.ItemCount == 33 && finance.CurrentBalanceCents == cash && finance.TransactionCount == ledgerEntries &&
            selectedDishes.All(dish => menu.TryGetItemSnapshot(dish.Id, out _)) &&
            purchase.TryGetOrder(draft.purchaseOrderId, out var delivered) && delivered.deliveryReceiptId == receiptId &&
            stockAfter.All(entry => inventory.TryGetStockSnapshot(entry.Key, out var stock) && stock.OnHandCanonicalMilliUnits == entry.Value) &&
            conclusions.All(before => closing.TryGetSummary(before.dayIndex, out var after) && JsonUtility.ToJson(before) == JsonUtility.ToJson(after)),
            "Save/Load keeps the expanded menu, ingredient consumption, receipt, cash and both closings")) yield break;
        yield return Capture("tanda-2-cierre.png");
    }
}
