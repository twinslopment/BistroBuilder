using UnityEngine;

[CreateAssetMenu(menuName = "Bistro Builder/Construction/Room area catalog")]
public sealed class BistroBuilderRoomAreaCatalog : ScriptableObject
{
    [SerializeField] private RestaurantAreaDefinition kitchen;
    [SerializeField] private RestaurantAreaDefinition bathroom;

    public RestaurantAreaDefinition DefinitionFor(BistroBuilderRoomUse use)
    {
        if (use == BistroBuilderRoomUse.Kitchen) return kitchen;
        return BistroBuilderRoomUses.IsBathroom(use) ? bathroom : null;
    }

    public static BistroBuilderRoomAreaCatalog Load() =>
        Resources.Load<BistroBuilderRoomAreaCatalog>("BistroBuilder/Construction/RoomAreaCatalog");
}
