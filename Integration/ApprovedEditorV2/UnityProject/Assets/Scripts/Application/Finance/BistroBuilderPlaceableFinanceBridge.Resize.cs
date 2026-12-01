using System.Collections.Generic;

/// <summary>Resize uses the existing Finance authorization, ledger, popup and
/// history participant. A receipt stores the exact paid cents for Undo/Redo.</summary>
public sealed partial class BistroBuilderPlaceableFinanceBridge
{
    private FinancialPlan BuildResizePlan(RestaurantPlaceableObject item, long cents, bool refund, string description)
    {
        var requests = new List<BistroBuilderFinanceTransactionRequest>(1);
        int group = ResolveNextGroupOrdinal(item.InstanceId, "resize");
        if (cents > 0) requests.Add(BuildRequest(item, "resize", group, refund ? "refund" : "expansion",
            BistroBuilderPlaceableFinancePolicy.ResolvePurchaseCategory(item.ItemDefinition),
            refund ? BistroBuilderFinanceTransactionKind.Credit : BistroBuilderFinanceTransactionKind.Debit,
            cents, description));
        return new FinancialPlan("resize", group, requests);
    }

    public bool TryAuthorizeResize(RestaurantPlaceableObject item, long cents, out string error)
    {
        if (!isBound || !TryValidatePlaceable(item, out error))
        { error = "La ampliación necesita el servicio de Finanzas disponible."; return false; }
        if (cents < 0) { error = "El coste de ampliación no puede ser negativo."; return false; }
        return TryAuthorizePlan(BuildResizePlan(item, cents, false, "Ampliación de " + item.DisplayName), out error);
    }

    public bool TryCommitResize(RestaurantPlaceableObject item, long cents, out string error)
    {
        if (!TryAuthorizeResize(item, cents, out error)) return false;
        if (!TryPostPlan(BuildResizePlan(item, cents, false, "Ampliación de " + item.DisplayName), out error)) return false;
        if (cents > 0) ShowPopup(new PopupPayload(-cents, ResolveWorldPosition(item)));
        return true;
    }

    public bool TryRollbackResize(RestaurantPlaceableObject item, long cents, out string error) =>
        TryPostPlan(BuildResizePlan(item, cents, true, "Restaurar ampliación de " + item.DisplayName), out error);

    private bool TryAuthorizeResizeHistory(BistroBuilderResizeHistoryCommand command,
        RestaurantEditHistoryDirection direction, out string error)
    {
        if (!command.IsValid || !isBound)
        { error = "El cambio de dimensiones no está disponible."; return false; }
        var plan = BuildResizePlan(command.Placeable, command.PaidCents,
            direction == RestaurantEditHistoryDirection.Undo,
            (direction == RestaurantEditHistoryDirection.Undo ? "Deshacer " : "Rehacer ") + command.Description);
        if (!TryAuthorizePlan(plan, out error)) return false;
        pendingHistory[command] = new HistoryPlan(direction, plan, command.Placeable);
        return true;
    }

    private bool TryCommitResizeHistory(BistroBuilderResizeHistoryCommand command,
        RestaurantEditHistoryDirection direction, out string error)
    {
        if (!pendingHistory.TryGetValue(command, out var pending) || pending.Direction != direction)
        { error = "Falta la autorización económica del cambio de dimensiones."; return false; }
        if (!TryPostPlan(pending.Plan, out error)) return false;
        pendingHistory.Remove(command);
        if (pending.Plan.NetCashCents != 0)
            pendingHistoryPopups[command] = new PopupPayload(pending.Plan.NetCashCents, ResolveWorldPosition(command.Placeable));
        return true;
    }
}
