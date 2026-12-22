using UnityEngine;

public sealed partial class RestaurantPlaceableCatalogPanel
{
    private bool changingRoomContextSection;
    private BistroBuilderEditId contextRoomId;
    private string contextZoneId;

    public BistroBuilderEditId ContextRoomId => contextRoomId;
    public string ContextRoomLabel => BistroBuilderRoomUses.Label(contextZoneId);

    public void OpenRoomContext(BistroBuilderEditId roomId, string zoneId)
    {
        bool sameRoom = contextRoomId == roomId;
        contextRoomId = roomId;
        contextZoneId = zoneId;
        if (sameRoom && CurrentSection == RestaurantEditCatalogSection.Build)
        {
            CacheDependenciesIfNeeded();
            interactionController?.ClearSelection();
            FindFirstObjectByType<BistroBuilderEditorEditorialView>()?.ExpandCatalogForRoom();
            return;
        }
        SelectRoomContextSection(CurrentSection == RestaurantEditCatalogSection.Surfaces
            ? RestaurantEditCatalogSection.Surfaces : RestaurantEditCatalogSection.Build);
    }

    public void SelectRoomContextSection(RestaurantEditCatalogSection section)
    {
        if (!contextRoomId.IsValid) return;
        changingRoomContextSection = true;
        try
        {
            if (section == RestaurantEditCatalogSection.Build)
                GetComponent<BistroBuilderGalleryViva>()?.ResetRoomContextFilters();
            SelectSection(section);
            if (section == RestaurantEditCatalogSection.Build &&
                BistroBuilderRoomUses.IsBathroom(BistroBuilderRoomUses.FromZone(contextZoneId)))
                SelectGalleryCategory(BistroBuilderEditorV2CatalogIndex.BathroomGalleryCategory);
            if (section == RestaurantEditCatalogSection.Surfaces)
            {
                var tool = FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
                tool?.TrySelectArchitecture(BistroBuilder.ConstructionAuthoring.EntityKind.Room, contextRoomId, out _);
            }
            FindFirstObjectByType<BistroBuilderEditorEditorialView>()?.ExpandCatalogForRoom();
        }
        finally { changingRoomContextSection = false; }
    }

    public bool CloseRoomContext()
    {
        if (!contextRoomId.IsValid) return false;
        SelectSection(CurrentSection);
        return true;
    }

    private void ClearRoomContextFields()
    {
        contextRoomId = default;
        contextZoneId = null;
    }
}
