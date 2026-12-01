using System.Collections.Generic;
using UnityEngine;

public sealed partial class BistroBuilderMenuPortfolioService
{
    private RestaurantServiceStateService restaurantService;
    public bool CanEdit
    {
        get
        {
            if (restaurantService == null) restaurantService = FindFirstObjectByType<RestaurantServiceStateService>();
            return restaurantService == null || restaurantService.IsClosed;
        }
    }

    internal bool TryCommitMenuItems(string menuId, List<BistroBuilderMenuItemRuntimeState> items,
        int expectedRevision, out int revision, out string error)
    {
        revision = expectedRevision;
        if (!CanEdit) { error = "La carta se puede guardar cuando el restaurante esté cerrado."; return false; }
        if (!EnsureInitialized(out error)) return false;
        if (editSessionService == null || !editSessionService.HasOpenSession ||
            editSessionService.SessionMenuId != menuId ||
            editSessionService.SessionRestaurantId != collectionService.ActiveRestaurantId)
        { error = "La sesión no pertenece a esta carta."; return false; }
        if (!byRestaurantId.TryGetValue(collectionService.ActiveRestaurantId, out var current) ||
            !current.TryGetMenu(menuId, out var original) || original.Revision != expectedRevision)
        { error = "La carta cambió fuera de la sesión."; return false; }
        var candidate = current.Clone();
        candidate.TryGetMenu(menuId, out var edited);
        edited.ReplaceItems(items, ToList(original.UnresolvedItems), true);
        if (!TryReconcilePortfolio(candidate, out error) || !candidate.TryValidate(catalogService, out error)) return false;
        int listIndex=portfolios.IndexOf(current);
        if(listIndex<0){error="El índice del portfolio es incoherente.";return false;}
        if (current.ActiveMenuId == menuId && !ApplyOperationalMenu(candidate, edited, out error)) return false;
        portfolios[listIndex]=candidate;
        byRestaurantId[candidate.RestaurantId]=candidate;
        revision = edited.Revision;
        PortfolioChanged?.Invoke();
        error=string.Empty;
        return true;
    }
}
