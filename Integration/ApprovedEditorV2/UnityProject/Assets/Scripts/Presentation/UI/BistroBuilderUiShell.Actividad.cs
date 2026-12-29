using UnityEngine;

public sealed partial class BistroBuilderUiShell
{
    internal bool NavigateApprovedActivity()
    {
        if (FindScene<RestaurantEditModeService>()?.IsEditModeActive == true) return false;
        bool managing = HasManagementScreenOpen;
        if (!TryCloseManagementScreensBeforeOpening("Actividad")) return false;
        activityVisible = managing || !activityVisible;
        selectedNavigation = activityVisible ? "Actividad" : string.Empty;
        RefreshReadModels(); RefreshActivityText(); RefreshIconNavigation();
        return true;
    }
    internal void OpenApprovedSuppliers() => OpenDirectNavigation("Proveedores");
    internal void ManageApprovedTable(RestaurantTable table) => HandleTableActivated(table);
    internal static string ApprovedTableState(TableState state) => TableStateLabel(state);
}
