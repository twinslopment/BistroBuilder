using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private static string BatteryCase()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "--bb-battery-case");
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : "";
    }

    private IEnumerator RunBatteryCase(string scenario, RectTransform header)
    {
        report.phase = scenario;
        IEnumerator run = scenario switch
        {
            "personal" => CheckPersonal(header),
            "cartas" => CheckCarta(header),
            "economia" => CheckEconomia(header),
            "marketing" => CheckMarketing(header),
            "reputacion" => CheckReputacion(header),
            "actividad" => CheckActividad(header),
            "opciones" => CheckOpciones(header),
            "inventario" => CheckInventoryNative(header),
            "proveedores" => CheckSuppliersNative(header),
            "reservas" => CheckReservationsNative(header),
            "presion-ui" => CheckMenuPressure(header),
            "tres-dias" => CheckThreeDayCycle(),
            "cocina" => CheckServicePressure(),
            "plantilla-minima" => CheckCrowd(1, 1),
            "plantilla-amplia" => CheckCrowd(8, 3),
            "plantilla-parejas" => CheckCrowd(8, 3, 36, 2),
            "plantilla-extrema" => CheckCrowd(8, 3, 48, 3),
            "sin-caja" => CheckCashAndDebt(),
            "cuota-normal" => CheckNormalLoan(),
            "autoguardado-normal" => CheckNormalAutosave(false),
            "autoguardado-inicio" => CheckNormalAutosave(false, true),
            "autoguardado-amplia" => CheckNormalAutosave(true),
            "progresion" => CheckProgressionLimits(),
            _ => null
        };
        if (run == null) { Finish(false, "Caso desconocido: " + scenario); yield break; }
        yield return run;
    }

    private IEnumerator ScheduleCrowd(int waiters, int cooks)
    {
        var staff = FindFirstObjectByType<BistroBuilderStaffService>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var meal = FindFirstObjectByType<BistroBuilderMenuOfferService>().CurrentMealService;
        var roster = staff.CreateSnapshot().employees
            .Where(item => item.employmentStatus == BistroBuilderEmploymentStatus.Active).ToList();
        foreach (var target in new[] { (role: "waiter", count: waiters), (role: "cook", count: cooks),
            (role: BistroBuilderStaffRoleIds.KitchenPorter, count: 1) })
        {
            var crew = roster.Where(item => item.roleId == target.role).ToList();
            if (!ManagementCheck(crew.Count > 0, "Hay un empleado base de " + target.role)) yield break;
            while (crew.Count < target.count)
            {
                var request = new BistroBuilderEmployeeCreateRequest
                {
                    firstName = "Prueba",
                    lastName = target.role + " " + crew.Count,
                    roleId = target.role,
                    salaryCentsPerService = crew[0].salaryCentsPerService,
                    hiredDayIndex = 1
                };
                if (!staff.TryCreateEmployee(request, out var hired, out string error))
                { Finish(false, error); yield break; }
                crew.Add(hired);
            }
            for (int i = 0; i < crew.Count; i++)
                if (!schedule.TrySetScheduled(crew[i].employeeId, 1, meal, i < target.count, out string error))
                { Finish(false, error); yield break; }
        }

    }

    private IEnumerator CheckCrowd(int waiters, int cooks, int groupCount = 24, int partySize = 3)
    {
        const string dish = "arroz_con_leche";
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        var staff = FindFirstObjectByType<BistroBuilderStaffService>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var staffSession = FindFirstObjectByType<BistroBuilderStaffSessionService>();
        var offers = FindFirstObjectByType<BistroBuilderMenuOfferService>();
        var menu = FindFirstObjectByType<BistroBuilderRestaurantMenuService>();
        var recipes = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
        var inventory = FindFirstObjectByType<BistroBuilderInventoryService>();
        var orders = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var kitchen = FindFirstObjectByType<BistroBuilderAdvancedKitchenService>();
        var assignment = FindFirstObjectByType<TableAssignmentSystem>();
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        if (!ManagementCheck(spawner && staff && schedule && staffSession && offers && menu && recipes &&
            inventory && orders && finance && kitchen && assignment && service, "Autoridades de sala, personal, cocina y comandas presentes")) yield break;

        report.phase = "preparar plantilla y recorrido de carga";
        var meal = offers.CurrentMealService;
        yield return ScheduleCrowd(waiters, cooks);
        if (finished) yield break;

        var menuItems = new List<BistroBuilderMenuItemRuntimeState>();
        if (!menu.TryGetSnapshot(menuItems, out string issue) || !recipes.TryGetRecipeByDishId(dish, out var recipe))
        { Finish(false, "Carta de carga: " + issue); yield break; }
        foreach (var item in menuItems)
        {
            bool enable = item.DishId == dish;
            if (!enable && item.SignatureDish)
            {
                var clear = menu.TrySetSignatureDish(item.DishId, false);
                if (!clear.Succeeded) { Finish(false, clear.Message); yield break; }
            }
            if (item.Enabled == enable) continue;
            var change = menu.TrySetEnabled(item.DishId, enable);
            if (!change.Succeeded) { Finish(false, change.Message); yield break; }
        }
        foreach (var ingredient in recipe.Ingredients)
        {
            string id = ingredient.Ingredient.IngredientId;
            if (!ingredient.TryGetCanonicalMilliUnits(out long serving, out issue) ||
                !inventory.TryCorrectOnHand("qa_crowd_" + id, "qa_crowd", id, serving * Math.Max(120, groupCount * partySize),
                    "Existencias de la prueba de carga", out issue))
            { Finish(false, issue); yield break; }
        }
        if (!ManagementCheck(schedule.TryBuildCoverage(1, meal, out var coverage, out issue) &&
            coverage.scheduledWaiters == waiters && coverage.scheduledCooks == cooks,
            $"Turno verificado: {waiters} camareros y {cooks} cocineros · {issue}")) yield break;

        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.32f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        if (!ManagementCheck(service.AcceptsNewCustomers && staffSession.CreateSessionSnapshot().bindings.Count == waiters,
            "Apertura real desde el HUD con todos los camareros del turno vinculados")) yield break;
        // The deterministic crowd substitutes its own wave for the default arrivals.
        FindFirstObjectByType<BistroBuilderOptionsScreen>().SetToggle("Autosave", false);
        spawner.StopForRuntimeLoad();
        var agents = FindObjectsByType<Waiter>(FindObjectsSortMode.None).Where(w => w.IsStaffServiceEligible).ToArray();
        if (!ManagementCheck(agents.Length == waiters && agents.Select(w => w.WaiterId).Distinct().Count() == waiters &&
            agents.All(w => w.GetComponent<WaiterMovementView>().isActiveAndEnabled &&
                w.GetComponent<WaiterTableServiceFlow>().isActiveAndEnabled &&
                w.GetComponent<FoodDeliveryServiceFlow>().isActiveAndEnabled &&
                w.GetComponent<BillServiceFlow>().isActiveAndEnabled && w.GetComponent<TableCleaningServiceFlow>().isActiveAndEnabled),
            $"{agents.Length} agentes distintos habilitados con servicio completo")) yield break;
        var working = new HashSet<int>();
        int tableCount = assignment.RegisteredTableCount;
        var groups = new List<CustomerGroup>();
        report.phase = $"{groupCount * partySize} clientes por el generador real";
        for (int i = 0; i < groupCount; i++)
        {
            if (!spawner.TrySpawnExternalTableServiceGroup(partySize, out var group, out issue))
            { Finish(false, $"Grupo {i + 1}: {issue}"); yield break; }
            groups.Add(group);
            if (i % 4 == 3) yield return new WaitForSecondsRealtime(.55f);
        }
        if (!ManagementCheck(groups.Sum(item => item.GroupSize) == groupCount * partySize &&
            groups.Select(item => item.GroupId).Distinct().Count() == groupCount,
            $"{groupCount * partySize} clientes admitidos en {groupCount} grupos de {partySize}; {tableCount} mesas registradas")) yield break;

        var groupReferences = groups.Select(g => BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(g.GroupId)).ToHashSet();
        var snapshots = new List<BistroBuilderCanonicalOrder>();
        var frameTimes = new List<double>(12000);
        int queueMax = 0, seatedMax = 0, kitchenMax = 0, orderCount = 0, paidCount = 0;
        int seatingCollisions = 0, invalidPayments = 0;
        long sales = 0;
        float sampleAt = 0;
        yield return Capture($"oleada-{groupCount * partySize}-clientes.png");
        double previousFrame = Time.realtimeSinceStartupAsDouble;
        float until = Time.realtimeSinceStartup + 75f;
        int peakPresent = 0, lowestPresent = groupCount * partySize;
        double fullLoadStart = previousFrame;
        int fullFrames = 0;
        double fullDuration = 0;
        BistroBuilderPerfProbe.Enabled = true;
        yield return null;
        while (true)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now > previousFrame) frameTimes.Add(now - previousFrame);
            previousFrame = now;
            if (now >= until) break;
            if (now >= sampleAt)
            {
                sampleAt = (float)now + .25f;
                int present = groups.Where(g => g != null && g.CurrentState != CustomerGroupState.Finished).Sum(g => g.GroupSize);
                if (present == groupCount * partySize && lowestPresent == present)
                {
                    fullDuration = now - fullLoadStart;
                    fullFrames = frameTimes.Count;
                }
                peakPresent = Math.Max(peakPresent, present);
                lowestPresent = Math.Min(lowestPresent, present);
                foreach (var agent in agents)
                    if (agent.CurrentState != WaiterState.Idle) working.Add(agent.WaiterId);
                var seated = groups.Where(group => group != null && group.HasAssignedTable &&
                    group.CurrentState != CustomerGroupState.Leaving &&
                    group.CurrentState != CustomerGroupState.Finished).ToArray();
                seatedMax = Math.Max(seatedMax, seated.Length);
                queueMax = Math.Max(queueMax, groups.Count(group => group != null &&
                    group.CurrentState == CustomerGroupState.WaitingForTable));
                seatingCollisions = Math.Max(seatingCollisions, seated.Length -
                    seated.Select(group => group.AssignedTable).Distinct().Count());
                if (kitchen.TryBuildSnapshot(out var load, out _))
                    kitchenMax = Math.Max(kitchenMax, load.stations.Sum(station => station.queuedCount));
                orders.CopyOrderSnapshotsTo(snapshots);
                var active = snapshots.Where(order => groupReferences.Contains(order.CustomerGroupReferenceId)).ToArray();
                orderCount = Math.Max(orderCount, active.Length);
                var posted = finance.CreateSnapshot().transactions.Where(entry =>
                    active.Any(order => entry.operationId == "sale_table_" + order.OrderId)).ToArray();
                paidCount = Math.Max(paidCount, posted.Length);
                sales = Math.Max(sales, posted.Sum(entry => entry.amountCents));
                invalidPayments = Math.Max(invalidPayments, posted.Length -
                    posted.Select(entry => entry.operationId).Distinct().Count());
            }
            yield return null;
        }
        BistroBuilderPerfProbe.Enabled = false;
        report.checks.Add("PERF|" + BistroBuilderPerfProbe.DrainReport(frameTimes.Count));
        report.checks.Add("Agentes observados en tareas: " + string.Join(", ", working.OrderBy(id => id)));
        frameTimes.Sort();
        double fps = frameTimes.Count == 0 ? 0 : frameTimes.Count / frameTimes.Sum();
        double p95 = frameTimes.Count == 0 ? 0 : frameTimes[(int)((frameTimes.Count - 1) * .95)] * 1000;
        report.checks.Add(FormattableString.Invariant(
            $"CROWD|waiters={waiters}|cooks={cooks}|groups={groupCount}|guests={groupCount * partySize}|tables={tableCount}|peakSeated={seatedMax}|peakWaiting={queueMax}|peakKitchenQueue={kitchenMax}|orders={orderCount}|paid={paidCount}|salesCents={sales}|fps={fps:F1}|p95ms={p95:F1}|samples={frameTimes.Count}|p99ms={frameTimes[(int)((frameTimes.Count - 1) * .99)] * 1000:F1}|worstMs={frameTimes.Last() * 1000:F1}|over50ms={frameTimes.Count(t => t > .05)}|over100ms={frameTimes.Count(t => t > .1)}|minGuests={lowestPresent}|peakGuests={peakPresent}|working={working.Count}|fullSeconds={fullDuration:F1}|fullFps={(fullDuration > 0 ? fullFrames / fullDuration : 0):F1}"));
        yield return Capture("carga-tras-75-segundos.png");
        if (!ManagementCheck(seatingCollisions == 0 && invalidPayments == 0,
            $"Integridad bajo carga: {seatingCollisions} mesas compartidas por error, {invalidPayments} cobros duplicados")) yield break;
        if (paidCount == 0)
        {
            float limit = until + 105f;
            while (Time.realtimeSinceStartup < limit && paidCount == 0)
            {
                yield return new WaitForSecondsRealtime(.5f);
                orders.CopyOrderSnapshotsTo(snapshots);
                paidCount = finance.CreateSnapshot().transactions.Count(entry => snapshots.Any(order =>
                    groupReferences.Contains(order.CustomerGroupReferenceId) && entry.operationId == "sale_table_" + order.OrderId));
            }
            report.checks.Add($"Muestra extendida a {75f + Time.realtimeSinceStartup - until:F1} s: {paidCount} pagos");
        }
        ManagementCheck(seatedMax > 0 && queueMax > 0 && paidCount > 0,
            $"La oleada tiene servicio y cola reales: {seatedMax} grupos sentados, {queueMax} esperando, {paidCount} pagos");
    }

    private IEnumerator CheckCashAndDebt()
    {
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var debt = FindFirstObjectByType<BistroBuilderFinancingService>();
        var date = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var marketing = FindFirstObjectByType<BistroBuilderMarketingService>();
        var orders = FindFirstObjectByType<BistroBuilderSupplierPurchaseOrderService>();
        var unlocks = FindFirstObjectByType<BistroBuilderSupplierProgressionService>();
        var commercial = FindFirstObjectByType<BistroBuilderSupplierCommercialIntelligenceService>();
        var database = Resources.Load<BistroBuilderSupplierAuthoringDatabase>(BistroBuilderSupplierCommercialIntelligenceService.SupplierAuthoringResourcePath);
        if (!ManagementCheck(finance && debt && date && marketing && orders && unlocks && commercial && database,
            "Autoridades de caja, deuda, marketing y proveedores presentes")) yield break;

        var offers = new List<BistroBuilderFinancingOfferView>();
        if (!debt.TryGetOfferViews(offers, out string issue)) { Finish(false, issue); yield break; }
        var offer = offers.FirstOrDefault(candidate => candidate.eligible);
        if (!ManagementCheck(offer != null, "Existe una oferta de financiación elegible")) yield break;
        long originalCash = finance.CurrentBalanceCents;
        if (!debt.TryAcceptOffer(offer.offerId, "qa_debt", out var loan, out issue))
        { Finish(false, issue); yield break; }
        if (!ManagementCheck(debt.TryAcceptOffer(offer.offerId, "qa_debt", out var replay, out issue) &&
            replay.loanId == loan.loanId && finance.CurrentBalanceCents == originalCash + loan.principalCents,
            $"Préstamo {loan.principalCents} céntimos en {loan.installments.Count} cuotas; reintento sin doble abono · {issue}")) yield break;

        var product = database.Suppliers.Where(s => s != null && s.isActive && unlocks.IsSupplierUnlocked(s.SupplierId))
            .SelectMany(s => s.baseOffers.Where(o => o != null && o.isActive).Select(o => new { s, o }))
            .FirstOrDefault(entry => commercial.TryGetCommercialQuote(entry.o.SupplierOfferId, out var q) &&
                q.availableForNewOrders && q.effectivePriceCents > 0);
        if (!ManagementCheck(product != null, "Oferta de proveedor verificable")) yield break;
        commercial.TryGetCommercialQuote(product.o.SupplierOfferId, out var quote);
        long minimum = Math.Max(1, product.o.minimumPackageCount), step = Math.Max(1, product.o.orderIncrement);
        long required = (product.s.minimumOrderValueCents + quote.effectivePriceCents - 1) / quote.effectivePriceCents;
        int packages = (int)(minimum + Math.Max(0, (required - minimum + step - 1) / step) * step);
        if (!orders.TryCreateDraft(product.s.SupplierId, out var draft, out issue) ||
            !orders.TrySetDraftLine(draft.purchaseOrderId, product.o.SupplierOfferId, packages, out _, out issue) ||
            !orders.TryBuildConfirmationPreview(draft.purchaseOrderId, out _, out issue))
        { Finish(false, "Pedido preparado antes de agotar caja: " + issue); yield break; }
        var drain = new BistroBuilderFinanceTransactionRequest
        {
            operationId = "qa_cash_zero", sourceSystemId = "qa.battery", sourceReferenceId = "cash_zero",
            categoryId = "expense.operating.qa", kind = BistroBuilderFinanceTransactionKind.Debit,
            amountCents = finance.CurrentBalanceCents, dayIndex = date.DayIndex, minuteOfDay = 600,
            description = "Gasto extraordinario de la prueba"
        };
        if (!ManagementCheck(finance.TryPostTransaction(drain, out _, out issue) && finance.CurrentBalanceCents == 0,
            "Gasto contabilizado por el ledger deja la caja en 0,00 € · " + issue)) yield break;
        int ledgerSize = finance.CreateSnapshot().transactions.Count;
        bool bought = orders.TryConfirmOrder(draft.purchaseOrderId, out _, out var purchaseReason);
        bool booked = marketing.TryStartCampaign("marketing.local.flyers", out _, out var marketingReason);
        if (!ManagementCheck(!bought && !booked && finance.CurrentBalanceCents == 0 &&
            finance.CreateSnapshot().transactions.Count == ledgerSize &&
            orders.TryGetOrder(draft.purchaseOrderId, out var after) && after.IsEditable,
            $"Sin caja: pedido aceptado={bought}, campaña aceptada={booked}, pedido: {purchaseReason}, campaña: {marketingReason}")) yield break;

        int due = loan.installments[0].dueDayIndex;
        var firstDate = new DateTime(date.CalendarYear, date.CalendarMonth, date.CalendarDay);
        var dueDate = firstDate.AddDays(due - date.DayIndex);
        if (!date.TrySetCalendar(due, dueDate.Year, dueDate.Month, dueDate.Day) ||
            !debt.TryProcessDuePayments(due, out _, out issue))
        { Finish(false, "Vencimiento con caja cero: " + issue); yield break; }
        var unpaid = debt.CreateSnapshot().loans.Single(item => item.loanId == loan.loanId);
        if (!ManagementCheck(unpaid.installments[0].status == BistroBuilderLoanInstallmentStatus.Overdue &&
            !finance.CreateSnapshot().transactions.Skip(ledgerSize).Any(t =>
                t.categoryId == BistroBuilderFinancingEngine.PrincipalRepaymentCategoryId ||
                t.categoryId == BistroBuilderFinancingEngine.InterestExpenseCategoryId) &&
            debt.TryValidateLedgerConsistency(out issue),
            $"Cuota del día {due}: {unpaid.installments[0].status}, saldo {finance.CurrentBalanceCents} céntimos tras otros gastos, sin cargo parcial · {issue}")) yield break;
        var credit = new BistroBuilderFinanceTransactionRequest
        {
            operationId = "qa_cash_recovery", sourceSystemId = "qa.battery", sourceReferenceId = "cash_recovery",
            categoryId = "income.other.qa", kind = BistroBuilderFinanceTransactionKind.Credit,
            amountCents = unpaid.installments[0].TotalCents - finance.CurrentBalanceCents, dayIndex = due, minuteOfDay = 601,
            description = "Ingreso de recuperación de la prueba"
        };
        if (!finance.TryPostTransaction(credit, out _, out issue) ||
            !debt.TryProcessDuePayments(due, out _, out issue))
        { Finish(false, "Recuperación tras vencimiento: " + issue); yield break; }
        var paid = debt.CreateSnapshot().loans.Single(item => item.loanId == loan.loanId);
        if (!ManagementCheck(paid.installments[0].status == BistroBuilderLoanInstallmentStatus.Paid &&
            finance.CurrentBalanceCents == 0 && debt.TryValidateLedgerConsistency(out issue),
            $"Ingreso de {credit.amountCents} céntimos cubre la cuota exacta; deuda y ledger conciliados · {issue}")) yield break;
        if (!PressInterface("BBNav_Economia")) yield break;
        yield return new WaitForSecondsRealtime(.4f);
        yield return Capture("economia-caja-cero.png");
    }

    private IEnumerator CheckNormalLoan()
    {
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var debt = FindFirstObjectByType<BistroBuilderFinancingService>();
        var calendar = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var closing = FindFirstObjectByType<BistroBuilderEndOfDayService>();
        var screen = FindFirstObjectByType<BistroBuilderEndOfDayPlayerScreen>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var meal = FindFirstObjectByType<BistroBuilderMenuOfferService>();
        var opening = FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        var offers = new List<BistroBuilderFinancingOfferView>();
        if (!debt.TryGetOfferViews(offers, out var issue)) { Finish(false, issue); yield break; }
        var offer = offers.FirstOrDefault(o => o.eligible);
        if (offer == null || !debt.TryAcceptOffer(offer.offerId, "qa_normal_loan", out var loan, out issue))
        { Finish(false, "Financiación: " + issue); yield break; }
        var first = loan.installments[0];
        string principal = BistroBuilderFinancingEngine.BuildPrincipalOperationId(loan.loanId, first.installmentNumber);
        string interest = BistroBuilderFinancingEngine.BuildInterestOperationId(loan.loanId, first.installmentNumber);
        for (int day = 1; day < first.dueDayIndex; day++)
        {
            report.phase = "Cierre normal del día " + day;
            if (day > 1 && !schedule.TryCompleteMinimumPlan(day, meal.CurrentMealService, out issue))
            { Finish(false, "Turno: " + issue); yield break; }
            if (!opening.TryOpenFromManagement(out issue)) { Finish(false, "Apertura: " + issue); yield break; }
            yield return null;
            if (!ManagementCheck(spawner.HasInitializedSpawnSchedule && calendar.DayIndex == day &&
                !finance.TryGetTransactionByOperationId(principal, out _) &&
                !finance.TryGetTransactionByOperationId(interest, out _),
                $"Día {day}: turno abierto con llegadas normales, sin cargo anticipado")) yield break;
            if (!closing.TryBeginEndOfService(out issue)) { Finish(false, issue); yield break; }
            float deadline = Time.realtimeSinceStartup + 180f;
            while (closing.Phase != BistroBuilderEndOfDayPhase.SummaryReady && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!closing.TryAdvanceToNextDay(out issue)) { Finish(false, "Avance: " + issue); yield break; }
            if (screen.IsOpen) screen.Hide();
            yield return new WaitForSecondsRealtime(.3f);
        }
        var paid = debt.CreateSnapshot().loans.Single(l => l.loanId == loan.loanId).installments[0];
        var charges = finance.CreateSnapshot().transactions.Where(t => t.operationId == principal || t.operationId == interest).ToArray();
        if (!ManagementCheck(calendar.DayIndex == first.dueDayIndex && paid.status == BistroBuilderLoanInstallmentStatus.Paid &&
            paid.paidDayIndex == first.dueDayIndex && charges.All(t => t.dayIndex == first.dueDayIndex &&
                t.kind == BistroBuilderFinanceTransactionKind.Debit) && charges.Count(t => t.operationId == principal) == 1 &&
            charges.Count(t => t.operationId == interest) == (first.interestCents > 0 ? 1 : 0) &&
            charges.Sum(t => t.amountCents) == first.TotalCents && debt.TryValidateLedgerConsistency(out issue),
            $"Día {calendar.DayIndex}: {paid.status}, préstamo {loan.principalCents}, amortización {first.principalCents}, " +
            $"interés {first.interestCents}, cargo {charges.Sum(t => t.amountCents)} céntimos · {issue}")) yield break;
        long balance = finance.CurrentBalanceCents;
        int count = finance.TransactionCount;
        if (!ManagementCheck(debt.TryProcessDuePayments(calendar.DayIndex, out _, out issue) &&
            finance.CurrentBalanceCents == balance && finance.TransactionCount == count, "Sin doble cargo al reintentar")) yield break;
        yield return Capture("cuota-vencida.png");
        yield return VerifyAutoSlot(true, false, 0);
        if (finished) yield break;
        ManagementCheck(finance.CurrentBalanceCents == balance && finance.TransactionCount == count &&
            debt.CreateSnapshot().loans.Single(l => l.loanId == loan.loanId).installments[0].status ==
                BistroBuilderLoanInstallmentStatus.Paid && debt.TryValidateLedgerConsistency(out issue),
            "La cuota pagada sigue conciliada al cargar la partida del día de vencimiento");
    }

    private IEnumerator CheckNormalAutosave(bool large, bool early = false)
    {
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        FindFirstObjectByType<BistroBuilderOptionsScreen>().SetToggle("Autosave", false);
        if (large) yield return ScheduleCrowd(8, 3);
        if (finished || !PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.32f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        yield return new WaitForSecondsRealtime(1f);
        if (!ManagementCheck(service.AcceptsNewCustomers && spawner.HasInitializedSpawnSchedule,
            "Servicio abierto desde Gestión con el calendario real de llegadas")) yield break;
        yield return VerifyAutoSlot(large || early, true, large ? 8 : 1);
    }

    private IEnumerator VerifyAutoSlot(bool expireTimer, bool open, int count)
    {
        report.phase = "Autoguardado y recarga";
        var options = FindFirstObjectByType<BistroBuilderOptionsScreen>();
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var session = FindFirstObjectByType<BistroBuilderStaffSessionService>();
        var clock = FindFirstObjectByType<GameClock>();
        var day = FindFirstObjectByType<BistroBuilderGeneralGameStateService>().DayIndex;
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        var prior = saves.LastResult;
        bool old = options.Autosave;
        options.SetToggle("Autosave", true);
        if (expireTimer)
            typeof(BistroBuilderOptionsScreen).GetField("nextAutosave",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(options, Time.unscaledTime - 1f);
        float deadline = Time.realtimeSinceStartup + 355f;
        while (saves.LastResult == prior && !saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        options.SetToggle("Autosave", old);
        if (!ManagementCheck(saves.LastResult != prior && saves.LastResult?.Succeeded == true &&
            saves.LastResult.SlotIndex == 999 && saves.SlotExists(999),
            $"Autoguardado 999 a los {Time.unscaledTime:F1} s, temporizador adelantado={expireTimer} · {saves.LastResult?.Message}")) yield break;
        var bindings = session.CreateSessionSnapshot().bindings.Select(b => b.employeeId + ":" + b.waiterId).OrderBy(id => id).ToArray();
        var balance = finance.CurrentBalanceCents;
        clock.SetPaused(true);
        yield return Capture("autoguardado.png");
        if (!saves.TryLoadSlot(999, out var issue)) { Finish(false, issue); yield break; }
        deadline = Time.realtimeSinceStartup + 65f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        var restored = session.CreateSessionSnapshot().bindings.Select(b => b.employeeId + ":" + b.waiterId).OrderBy(id => id).ToArray();
        if (!ManagementCheck(saves.LastResult?.Succeeded == true && saves.LastResult.SlotIndex == 999 &&
            saves.LastResult.OperationKind == BistroBuilderSaveOperationKind.Load && finance.CurrentBalanceCents == balance &&
            FindFirstObjectByType<BistroBuilderGeneralGameStateService>().DayIndex == day &&
            (!open || (service.AcceptsNewCustomers && spawner.HasInitializedSpawnSchedule && bindings.Length == count &&
                restored.SequenceEqual(bindings))),
            $"Carga 999: día {day}, saldo {finance.CurrentBalanceCents}/{balance}, turno {restored.Length}/{bindings.Length}, " +
            $"servicio {service.CurrentState}, llegadas={spawner.HasInitializedSpawnSchedule} · {saves.LastResult?.Message}")) yield break;
        yield return Capture("autoguardado-restaurado.png");
    }

    private IEnumerator CheckProgressionLimits()
    {
        var date = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var unlocks = FindFirstObjectByType<BistroBuilderSupplierProgressionService>();
        var milestones = FindFirstObjectByType<BistroBuilderProgressionMilestoneService>();
        var marketing = FindFirstObjectByType<BistroBuilderMarketingService>();
        var database = Resources.Load<BistroBuilderSupplierAuthoringDatabase>(BistroBuilderSupplierCommercialIntelligenceService.SupplierAuthoringResourcePath);
        if (!ManagementCheck(date && unlocks && marketing && database && milestones,
            "Progresión, catálogo y desbloqueos presentes")) yield break;
        var suppliers = database.Suppliers.Where(supplier => supplier != null && supplier.isActive).ToArray();
        int dayOne = suppliers.Count(supplier => unlocks.IsSupplierUnlocked(supplier.SupplierId));
        bool evaluated = milestones.TryAdvanceProgression(out var blockedReason);
        bool campaignEarly = marketing.TryStartCampaign("marketing.local.city", out _, out var campaignReason);
        if (!ManagementCheck(evaluated && !campaignEarly && date.ProgressionLevel == 1 &&
            dayOne > 0 && dayOne < suppliers.Length,
            $"Día 1: {dayOne}/{suppliers.Length} proveedores abiertos; nivel 1 sin ascenso y campaña de nivel alto rechazada · {blockedReason} · {campaignReason}")) yield break;
        var lastDay = new DateTime(date.CalendarYear, date.CalendarMonth, date.CalendarDay).AddDays(27);
        if (!ManagementCheck(date.TrySetCalendar(28, lastDay.Year, lastDay.Month, lastDay.Day),
            "Calendario desplazado al día 28 como condición de prueba")) yield break;
        int dayLater = suppliers.Count(supplier => unlocks.IsSupplierUnlocked(supplier.SupplierId));
        if (!ManagementCheck(dayLater > dayOne,
            $"Día 28: {dayLater}/{suppliers.Length} proveedores desbloqueados por calendario")) yield break;
        if (!PressInterface("BBNav_Proveedores")) yield break;
        yield return new WaitForSecondsRealtime(.4f);
        yield return Capture("proveedores-dia-28.png");
    }
}
