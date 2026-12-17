using UnityEngine;

public sealed partial class BistroBuilderConstructionAuthoringRuntimeTool
{
    public bool TryOpenRoomAtSurface(Ray ray, float nearestObject = float.PositiveInfinity)
    {
        CacheDependencies();
        if (catalogPanel == null || IsRoomPurposePending || !EnsureSession(out _)) return false;
        var session = coordinator.Session;
        bool choosingFinish = catalogPanel.CurrentSection == RestaurantEditCatalogSection.Surfaces;
        if (!choosingFinish && session.Draft.zones.Count == 0) return false;
        RefreshQueries();
        var floor = new Plane(Vector3.up, Vector3.zero);
        bool hitsFloor = floor.Raycast(ray, out float floorDistance);
        if (TryPickWallSurface(ray, out var wallPoint, out _, out float distance, out var wall, true) &&
            distance < nearestObject && (!hitsFloor || distance <= floorDistance + .01f))
        {
            Vector2 tangent = (wall.axisEnd - wall.axisStart).normalized;
            Vector2 normal = new Vector2(-tangent.y, tangent.x);
            Vector2 view = new Vector2(ray.origin.x, ray.origin.z) - wallPoint;
            Vector2 inward = Vector2.Dot(view, normal) >= 0 ? normal : -normal;
            Vector2 offset = inward * Mathf.Max(.025f, wall.thickness * .5f + .01f);
            return OpenRoomAtPoint(session, wallPoint + offset) ||
                OpenRoomAtPoint(session, wallPoint - offset);
        }
        if (!hitsFloor || floorDistance >= nearestObject) return false;
        var onFloor = ray.GetPoint(floorDistance);
        return OpenRoomAtPoint(session, new Vector2(onFloor.x, onFloor.z));
    }

    private bool OpenRoomAtPoint(BistroBuilderEditSession session, Vector2 point)
    {
        BistroBuilderRoomProjection selectedRoom = null;
        string selectedZone = string.Empty;
        bool choosingFinish = catalogPanel.CurrentSection == RestaurantEditCatalogSection.Surfaces;
        foreach (var room in session.RoomProjections)
        {
            if (selectedRoom != null && selectedRoom.area <= room.area ||
                !BistroBuilderRoomIdentityReconciler.PointInPolygon(point, room.boundary)) continue;
            var zone = BistroBuilderRoomUses.ZoneForRoom(session.Draft, room)?.zoneDefinitionId;
            var use = BistroBuilderRoomUses.FromZone(zone);
            if (!choosingFinish && !BistroBuilderRoomUses.IsSpecialized(use)) continue;
            selectedRoom = room;
            selectedZone = zone;
        }
        if (selectedRoom == null) return false;
        if (choosingFinish)
        {
            if (!TrySelectArchitecture(BistroBuilder.ConstructionAuthoring.EntityKind.Room, selectedRoom.room.roomId, out _))
                return false;
            FindFirstObjectByType<BistroBuilderEditorEditorialView>()?.ExpandCatalogForRoom();
        }
        else catalogPanel.OpenRoomContext(selectedRoom.room.roomId, selectedZone);
        InputConsumedFrame = Time.frameCount;
        return true;
    }
}
