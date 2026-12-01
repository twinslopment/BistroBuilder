using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckFiveDishesService()
    {
        const BistroBuilderMealServiceAvailability lunch = BistroBuilderMealServiceAvailability.Lunch;
        const string fideua = "fideua";
        const string croquetas = "croquetas_de_jamon";
        var testDishes = new[] { "arroz_negro_alioli", "arroz_senyoret", fideua, "arroz_con_leche", croquetas };
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        var menu = FindFirstObjectByType<BistroBuilderRestaurantMenuService>();
        var editor = FindFirstObjectByType<BistroBuilderMenuEditorService>();
        var composition = FindFirstObjectByType<BistroBuilderOrderCompositionService>();
        var canonical = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        var inventory = FindFirstObjectByType<BistroBuilderInventoryService>();
        var recipes = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var sales = FindFirstObjectByType<BistroBuilderSalesRevenueBridge>();
        var closing = FindFirstObjectByType<BistroBuilderEndOfDayService>();
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        var kitchenSpace = FindFirstObjectByType<BistroBuilderOperationalSpatialCoordinator>();
        var kitchenPermits = FindFirstObjectByType<BistroBuilderKitchenInteractionCoordinator>();
        report.phase = "checking the new dishes in the real starting menu";
        if (!ManagementCheck(service && menu && editor && composition && canonical && inventory && recipes &&
            finance && sales && closing && spawner && kitchenSpace && kitchenPermits,
            "Authorities for the full restaurant service are available"))
            yield break;

        if (!PressInterface("BBNav_Carta")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("Platos")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        var catalog = new List<BistroBuilderMenuEditorDishSnapshot>();
        if (!editor.TryBuildSnapshot(catalog, out _, out string error))
        {
            Finish(false, error);
            yield break;
        }
        if (!ManagementCheck(testDishes.All(id => catalog.Any(d => d.DishId == id && d.IsOrderable)),
            "All five new dishes are orderable from the opening stock: " +
            string.Join(", ", catalog.Where(d => testDishes.Contains(d.DishId))
                .Select(d => d.DishId + "=" + d.AvailablePortions)))) yield break;

        var carta = FindFirstObjectByType<BistroBuilderCartaView>();
        var search = carta.GetComponentsInChildren<TMP_InputField>().First(f => f.name == "Buscar plato");
        search.text = "Fideu";
        search.onEndEdit.Invoke(search.text);
        yield return new WaitForSecondsRealtime(.25f);
        if (!ManagementCheck(carta.GetComponentsInChildren<TMP_Text>().Any(t =>
                t.text.Contains("Para compartir") && t.text.Contains("2–6")),
            "Carta displays the actual sharing range for Fideuá")) yield break;
        yield return Capture("carta-fideua.png");
        carta.RequestClose();
        yield return null;
        if (carta.IsOpen) { Finish(false, "Could not return from Carta"); yield break; }

        bool UseMenu(params string[] active)
        {
            var items = new List<BistroBuilderMenuItemRuntimeState>();
            if (!menu.TryGetSnapshot(items, out string failure))
            {
                Finish(false, failure);
                return false;
            }
            foreach (var dish in items)
            {
                bool enable = active.Contains(dish.DishId);
                if (dish.Enabled == enable) continue;
                if (!enable && dish.SignatureDish)
                {
                    var signature = menu.TrySetSignatureDish(dish.DishId, false);
                    if (!signature.Succeeded) { Finish(false, signature.Message); return false; }
                }
                var update = menu.TrySetEnabled(dish.DishId, enable);
                if (!update.Succeeded) { Finish(false, update.Message); return false; }
            }
            return true;
        }

        bool Compose(int count, out BistroBuilderCanonicalOrderCreationRequest request, out string failure)
        {
            var guests = Enumerable.Range(1, count).Select(i => "qa_guest_" + i).ToArray();
            return composition.TryBuildCreationRequest("qa_order", "qa_table", "qa_party", guests,
                lunch, out request, out failure);
        }

        report.phase = "exercising sharing boundaries with the production composer";
        if (!UseMenu(fideua)) yield break;
        if (!ManagementCheck(!Compose(1, out _, out _), "One guest cannot order a shared Fideuá")) yield break;
        foreach (var example in new[] { new[] { 2 }, new[] { 6 }, new[] { 4, 3 } })
        {
            int guests = example.Sum();
            bool composed = Compose(guests, out var order, out error);
            if (!ManagementCheck(composed && order.lines.All(line => line.dishId == fideua) &&
                order.lines.Select(line => line.consumerCustomerIds.Count).SequenceEqual(example) &&
                order.lines.SelectMany(line => line.consumerCustomerIds).Distinct().Count() == guests,
                "Fideuá for " + guests + " guests creates preparations " + string.Join("+", example) + ". " + error))
                yield break;
        }
        if (!UseMenu(fideua, croquetas)) yield break;
        if (!ManagementCheck(Compose(1, out var solo, out error) && solo.lines.Count > 0 &&
            solo.lines.All(line => line.dishId == croquetas && line.consumerCustomerIds.Count == 1),
            "A solo guest can order the individual alternative. " + error)) yield break;

        if (!UseMenu(testDishes)) yield break;
        report.phase = "opening service from the normal HUD";
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        if (!ManagementCheck(service.AcceptsNewCustomers, "The real HUD opens service with all five dishes"))
            yield break;
        spawner.StopForRuntimeLoad();
        yield return Capture("servicio-abierto.png");

        report.phase = "exercising three simultaneous plating places";
        const string plating = "station.plating";
        var platingFaults = new List<string>();
        int initialPermits = kitchenPermits.ActiveProcessPermitCount;
        for (int slot = 0; slot < 3; slot++)
        {
            string lineId = "qa_plato_" + slot;
            if (!kitchenSpace.TryAcquireKitchenWork(plating, lineId, slot, out error))
                platingFaults.Add("Puesto " + (slot + 1) + ": " + error);
            else if (!kitchenPermits.TryAcquireProcessSlot(plating, lineId, 0, slot, 0))
                platingFaults.Add("Puesto " + (slot + 1) + ": permiso lógico denegado");
        }
        bool threeAtOnce = kitchenPermits.ActiveProcessPermitCount == initialPermits + 3;
        bool fourthDenied = !kitchenSpace.TryAcquireKitchenWork(plating, "qa_plato_extra", 3, out _);
        kitchenSpace.ReleaseKitchenWork("qa_plato_extra");
        for (int slot = 0; slot < 3; slot++)
        {
            string lineId = "qa_plato_" + slot;
            kitchenPermits.ReleaseProcessSlot(lineId);
            kitchenSpace.ReleaseKitchenWork(lineId);
        }
        if (!ManagementCheck(threeAtOnce && fourthDenied && platingFaults.Count == 0,
            "Emplatado: three simultaneous places and a fourth plate waits. " +
            string.Join(" / ", platingFaults))) yield break;
        const string recoveredLine = "qa_plato_0";
        bool recovered = kitchenSpace.TryAcquireKitchenWork(plating, recoveredLine, 0, out error) &&
            kitchenPermits.TryAcquireProcessSlot(plating, recoveredLine, 0, 0, 0);
        kitchenPermits.CompleteProcessSlot(recoveredLine);
        kitchenSpace.ReleaseKitchenWork(recoveredLine);
        if (!ManagementCheck(recovered, "Emplatado: a released station can be claimed again. " + error))
            yield break;

        long expectedRevenue = 0;
        int expectedPreparations = 0;
        var orderBuffer = new List<BistroBuilderCanonicalOrder>();
        for (int index = 0; index < testDishes.Length; index++)
        {
            string id = testDishes[index];
            int portions = index < 3 ? 2 : 1;
            report.phase = "serving and bringing the bill for " + id;
            Debug.Log("BB_SERVICE_QA|START|" + id);
            if (!UseMenu(id)) yield break;
            // The standard profile has a shared first course and an individual second
            // course. Croquetas are eligible for both when they are the sole menu entry.
            int preparations = id == croquetas ? 2 : 1;
            if (!recipes.TryGetRecipeByDishId(id, out var recipe) || recipe.YieldPortions != 1)
            {
                Finish(false, "Expected the one-portion recipe for " + id);
                yield break;
            }

            var expectedStock = new Dictionary<string, long>();
            foreach (var row in recipe.Ingredients)
            {
                string ingredientId = row.Ingredient.IngredientId;
                if (!row.TryGetCanonicalMilliUnits(out long quantity, out error))
                {
                    Finish(false, error);
                    yield break;
                }
                if (!expectedStock.ContainsKey(ingredientId))
                {
                    if (!inventory.TryGetStockSnapshot(ingredientId, out var stock))
                    {
                        Finish(false, "Missing opening stock for " + ingredientId);
                        yield break;
                    }
                    expectedStock.Add(ingredientId, stock.OnHandCanonicalMilliUnits);
                }
                expectedStock[ingredientId] -= quantity * portions * preparations;
            }

            if (!spawner.TrySpawnExternalTableServiceGroup(portions, out var group, out error))
            {
                Finish(false, error);
                yield break;
            }
            string groupRef = BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(group.GroupId);
            BistroBuilderCanonicalOrder order = null;
            BistroBuilderFinanceTransactionRecord sale = null;
            float until = Time.realtimeSinceStartup + 85f;
            while (Time.realtimeSinceStartup < until)
            {
                canonical.CopyOrderSnapshotsTo(orderBuffer);
                order = orderBuffer.FirstOrDefault(candidate => candidate.CustomerGroupReferenceId == groupRef);
                if (order != null && finance.TryGetTransactionByOperationId("sale_table_" + order.OrderId, out sale))
                    break;
                yield return new WaitForSecondsRealtime(.25f);
            }
            string customerState = group != null ? group.CurrentState.ToString() : "departed";
            string lineStates = order == null ? "" : string.Join(", ", order.Lines.Select(l => l.State));
            if (!ManagementCheck(order != null && sale != null &&
                order.State == BistroBuilderCanonicalOrderState.Completed &&
                order.Lines.Count == preparations && order.Lines.All(line => line.DishId == id &&
                    line.State == BistroBuilderCanonicalOrderLineState.Consumed &&
                    line.PortionCount == portions && line.ConsumerCustomerIds.Count == portions),
                id + ": ordered, cooked, served, consumed and paid for " + portions +
                " guest(s); states " + customerState + " / " + order?.State + " / " + lineStates))
                yield break;
            long basePrice = catalog.First(d => d.DishId == id).CurrentPriceCents * (long)portions * preparations;
            if (!ManagementCheck(order.CalculateTotalPriceCents() == basePrice &&
                sales.LastAdjustedOrderId == order.OrderId && sales.LastBaseAmountCents == basePrice &&
                sale.amountCents == sales.LastFinalAmountCents && sale.amountCents > 0 &&
                finance.CreateSnapshot().transactions.Count(tx => tx.operationId == sale.operationId) == 1,
                id + ": correct portion price and exactly one cash entry (" + sale.amountCents + " cents)"))
                yield break;
            if (!ManagementCheck(expectedStock.All(entry =>
                inventory.TryGetStockSnapshot(entry.Key, out var after) &&
                after.OnHandCanonicalMilliUnits == entry.Value),
                id + ": inventory deducted the exact recipe for " + (portions * preparations) + " portion(s)")) yield break;
            expectedRevenue += sale.amountCents;
            expectedPreparations += preparations;
            Debug.Log("BB_SERVICE_QA|PAID|" + id + "|" + sale.amountCents);
        }

        report.phase = "closing the service and reconciling its summary";
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!PressInterface("OpenRestaurantServiceClosure")) yield break;
        yield return new WaitForSecondsRealtime(.30f);
        if (!PressInterface("INICIAR CIERRE")) yield break;
        float closeDeadline = Time.realtimeSinceStartup + 35f;
        while (closing.Phase != BistroBuilderEndOfDayPhase.SummaryReady &&
            Time.realtimeSinceStartup < closeDeadline) yield return null;
        if (!ManagementCheck(closing.TryGetLatestSummary(out var summary) &&
            summary.paidOrderCount == testDishes.Length && summary.consumedLineCount == expectedPreparations &&
            summary.revenueCents == expectedRevenue && summary.abandonedGroupCount == 0,
            "Service summary reconciles five payments, " + expectedPreparations + " preparations and " + expectedRevenue +
            " cents, with no abandoned groups")) yield break;
        yield return Capture("servicio-resumen.png");
    }
}
