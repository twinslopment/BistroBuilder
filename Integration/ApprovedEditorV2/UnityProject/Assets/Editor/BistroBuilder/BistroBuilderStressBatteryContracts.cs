using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class BistroBuilderStressBatteryContracts
{
    private delegate bool Suite(out int passed, out int failed, out string report);

    // Batchmode regression: a queue advances, then customers leave before their
    // pending route to a waiting point is dequeued. No second player required.
    public static void CheckPendingDepartures()
    {
        var host = new GameObject("QA pending departures");
        try
        {
            var navigation = host.AddComponent<BistroBuilderNavigationService>();
            const int count = 24;
            Vector3 exit = new Vector3(3, 0, 0);
            for (int i = 1; i <= count; i++)
            {
                string id = "customer-group:" + i;
                if (!navigation.TryStartNavigation(new BistroBuilderNavigationRequest
                    { ownerId = id, origin = Vector3.zero, destination = Vector3.forward,
                      agentMask = BistroBuilderNavigationAgentMask.Customer }, out _, out _))
                    throw new InvalidOperationException("Request failed: " + id);
                foreach (Vector3 target in new[] { Vector3.left, exit })
                    if (navigation.TryReplanNavigation(id, Vector3.zero, target,
                        BistroBuilderNavigationReplanLevel.Steering, out var route) || route != null)
                        throw new InvalidOperationException("Unexpected synchronous route: " + id);
            }
            if (navigation.PendingPathQueryCount != count)
                throw new InvalidOperationException("Lost or duplicated requests.");
            var tick = typeof(BistroBuilderNavigationService).GetMethod("ProcessPendingRouteStartsV1",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (int i = 0; i < count && navigation.PendingPathQueryCount > 0; i++)
                tick.Invoke(navigation, null);
            for (int i = 1; i <= count; i++)
            {
                string id = "customer-group:" + i;
                if (!navigation.TryGetNavigationPlan(id, out var plan) || plan.route.points.Count == 0 ||
                    Vector3.Distance(plan.route.points.Last(), exit) > .01f)
                    throw new InvalidOperationException("Stale or missing destination: " + id);
            }
            Debug.Log("PENDING_DEPARTURES_PASS|groups=24|updates=48|destinations=24");
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
    }

    public static void CheckCancelledService()
    {
        var host = new GameObject("QA inventory rejects order");
        try
        {
            var table = host.AddComponent<RestaurantTable>();
            var group = host.AddComponent<CustomerGroup>();
            var waiter = host.AddComponent<Waiter>();
            if (!group.Initialize(1, 1) || !group.AssignTable(table))
                throw new InvalidOperationException("Could not seat the customer.");
            table.SetState(TableState.WaitingForWaiter);
            if (!waiter.AssignTable(table)) throw new InvalidOperationException("Waiter not assigned.");
            waiter.SetState(WaiterState.TakingOrder);
            table.SetState(TableState.TakingOrder);
            group.SetState(CustomerGroupState.Ordering);
            var order = new RestaurantOrder(1, table, group, waiter);
            var check = typeof(WaiterTableServiceFlow).GetMethod("RecoverIfCancelledOnCreation",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            bool Recovered() => (bool)check.Invoke(null, new object[] { order });
            if (Recovered() || waiter.IsAvailable || !order.TrySetState(OrderState.Cancelled) ||
                !Recovered() || !waiter.IsAvailable || table.CurrentState != TableState.WaitingForWaiter ||
                group.CurrentState != CustomerGroupState.WaitingForWaiter || order.CurrentState != OrderState.Cancelled ||
                !waiter.AssignTable(table))
                throw new InvalidOperationException("Waiter or table was stuck after cancellation.");
            Debug.Log("CANCELLED_SERVICE_PASS|cancelled=1|waiterReassigned=1");
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
    }

    public static void Run()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "--bb-contract-output");
        if (index < 0 || index + 1 == args.Length)
            throw new InvalidOperationException("Missing --bb-contract-output.");
        string output = args[index + 1];
        Directory.CreateDirectory(output);
        var suites = new (string id, Suite execute)[]
        {
            ("financiacion", BistroBuilderFinance3ISelfTest.Run),
            ("mejoras-catalogo", BistroBuilderProgression9ASelfTest.Run),
            ("mejoras-compra", BistroBuilderProgression9BSelfTest.Run),
            ("progresion-hitos", BistroBuilderProgression9CSelfTest.Run),
            ("progresion-efectos", BistroBuilderProgression9DSelfTest.Run),
            ("progresion-interfaz", BistroBuilderProgression9ESelfTest.Run),
            ("proveedores-acceso", CheckSupplierAccess),
            ("clientes-y-demanda", BistroBuilderAdvancedCustomers10BSelfTest.Run),
            ("clientes-y-eleccion", BistroBuilderAdvancedCustomers10DSelfTest.Run),
            ("entrada-sala-y-barra", BistroBuilderAdvancedFrontOfHouse14SelfTest.Run),
            ("comandas", BistroBuilderAdvancedOrders11SelfTest.Run),
            ("cocina", BistroBuilderAdvancedKitchen12SelfTest.Run),
            ("camareros", BistroBuilderAdvancedWaiters13SelfTest.Run),
            ("cierre", BistroBuilderEndOfDay15SelfTest.Run)
        };
        var totals = new System.Collections.Generic.List<string>();
        int totalFailed = 0;
        foreach (var suite in suites)
        {
            try
            {
                bool ok = suite.execute(out int pass, out int fail, out string report);
                File.WriteAllText(Path.Combine(output, suite.id + ".txt"), report);
                totals.Add($"{suite.id}\t{pass}\t{fail}\t{ok}");
                totalFailed += ok ? fail : Math.Max(1, fail);
            }
            catch (Exception problem)
            {
                File.WriteAllText(Path.Combine(output, suite.id + ".txt"), problem.ToString());
                totals.Add($"{suite.id}\t0\t1\tFalse");
                totalFailed++;
            }
        }
        File.WriteAllLines(Path.Combine(output, "resumen.tsv"), totals);
        EditorApplication.Exit(totalFailed == 0 ? 0 : 1);
    }

    private static bool CheckSupplierAccess(out int passed, out int failed, out string report)
    {
        var database = Resources.Load<BistroBuilderSupplierAuthoringDatabase>(
            BistroBuilderSupplierCommercialIntelligenceService.SupplierAuthoringResourcePath);
        if (database == null) throw new InvalidOperationException("No supplier authoring database.");
        var suppliers = database.Suppliers.Where(s => s != null && s.isActive).ToArray();
        int Unlocks(int days) => suppliers.Count(s => BistroBuilderSupplierProgressionEngine.Evaluate(
            s, new BistroBuilderSupplierProgressionFacts { currentGameDay = days + 1, daysOpen = days }).isUnlocked);
        int atStart = Unlocks(0);
        int atDay28 = Unlocks(27);
        int atDay29 = Unlocks(28);
        var checks = new[]
        {
            (atStart == 2, $"Día 1: {atStart}/{suppliers.Length} disponibles."),
            (atDay28 > atStart, $"Día 28 con 27 días abiertos: {atDay28}/{suppliers.Length} disponibles."),
            (atDay29 >= atDay28, $"Día 29 con 28 días abiertos: {atDay29}/{suppliers.Length} disponibles.")
        };
        passed = checks.Count(entry => entry.Item1);
        failed = checks.Length - passed;
        report = string.Join(Environment.NewLine, checks.Select(entry =>
            (entry.Item1 ? "[OK] " : "[FALLO] ") + entry.Item2));
        return failed == 0;
    }
}
