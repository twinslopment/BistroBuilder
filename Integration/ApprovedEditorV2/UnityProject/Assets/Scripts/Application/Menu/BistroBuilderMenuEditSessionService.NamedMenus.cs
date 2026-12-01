using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class BistroBuilderMenuEditSessionService
{
    private string sessionMenuId = string.Empty;
    private BistroBuilderMenuPortfolioService portfolio;
    private RestaurantServiceStateService restaurantService;
    public string SessionMenuId => sessionMenuId;
    public bool CanEdit
    {
        get
        {
            if (restaurantService == null) restaurantService = FindFirstObjectByType<RestaurantServiceStateService>();
            return restaurantService == null || restaurantService.IsClosed;
        }
    }

    public bool TryBeginMenuSession(string menuId, out string error)
    {
        if (sessionOpen) { error = "Ya existe una sesión de edición abierta."; return false; }
        if (!ValidateConfiguration(out error)) return false;
        if (portfolio == null) portfolio = FindFirstObjectByType<BistroBuilderMenuPortfolioService>();
        if (portfolio == null ||
            !portfolio.TryGetActivePortfolioSnapshot(out var current, out error))
        { error = "No se puede consultar el portfolio de cartas."; return false; }
        if (!current.TryGetMenu(menuId, out var menu))
        { error = "La carta seleccionada ya no existe."; return false; }
        var snapshot = new BistroBuilderRestaurantMenuRuntimeState(current.RestaurantId, menu.Revision,
            new List<BistroBuilderMenuItemRuntimeState>(menu.Items),
            new List<BistroBuilderMenuItemRuntimeState>(menu.UnresolvedItems));
        return InitializeDraft(snapshot, menu.MenuId, out error);
    }

    private bool TryCommitNamed(out BistroBuilderMenuEditCommitResult result, out string error)
    {
        result = default;
        if (portfolio == null || !TryValidateDraft(out error)) { error = "No se puede validar la carta."; return false; }
        if (!string.Equals(collectionService.ActiveRestaurantId, sessionRestaurantId, StringComparison.Ordinal) ||
            !portfolio.TryGetActivePortfolioSnapshot(out var current, out error) ||
            !current.TryGetMenu(sessionMenuId, out var menu) || menu.Revision != baseRestaurantRevision)
            return FailConflict("La carta seleccionada cambió fuera del editor. Recarga el borrador.", out result, out error);
        int revision = menu.Revision;
        if (dirty && !portfolio.TryCommitMenuItems(sessionMenuId, draftItems, baseRestaurantRevision, out revision, out error))
            return false;
        result = new BistroBuilderMenuEditCommitResult(true, dirty, sessionRestaurantId,
            baseRestaurantRevision, revision, draftChangeCount, "Cambios guardados en la carta seleccionada.");
        CloseSession(BistroBuilderMenuEditSessionState.Committed, BistroBuilderMenuDraftChangeType.SessionCommitted);
        error = string.Empty;
        return true;
    }
}
