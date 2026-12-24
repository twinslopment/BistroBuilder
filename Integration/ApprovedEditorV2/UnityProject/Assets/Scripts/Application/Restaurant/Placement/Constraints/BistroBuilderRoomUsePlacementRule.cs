using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed partial class BistroBuilderRoomUsePlacementRule : MonoBehaviour, IRestaurantPlacementConstraintRule
{
    private readonly List<TypedRoom> rooms = new List<TypedRoom>();
    private BistroBuilderEditRuntimeCoordinator coordinator;
    private BistroBuilderEditDocumentRuntimeService documents;
    private RestaurantAreaRegistry areaRegistry;
    private BistroBuilderRoomAreaCatalog areaCatalog;
    private readonly Dictionary<BistroBuilderEditId, RestaurantArea> projectedAreas =
        new Dictionary<BistroBuilderEditId, RestaurantArea>();
    private readonly HashSet<BistroBuilderEditId> activeAreaIds = new HashSet<BistroBuilderEditId>();
    private readonly List<BistroBuilderEditId> retiredAreaIds = new List<BistroBuilderEditId>();
    private readonly List<RestaurantArea> areasToRegister = new List<RestaurantArea>();
    private BistroBuilderEditSession cachedSession;
    private long cachedRevision = long.MinValue;

    private sealed class TypedRoom
    {
        public BistroBuilderRoomProjection Room;
        public string ZoneId;
        public BistroBuilderRoomUse Use;
        public RestaurantArea Area;
    }

    public static BistroBuilderRoomUsePlacementRule Install(RestaurantPlacementConstraintService service,
        BistroBuilderEditRuntimeCoordinator coordinator, BistroBuilderEditDocumentRuntimeService documents)
    {
        if (service == null || coordinator == null || documents == null) return null;
        var rule = service.GetComponent<BistroBuilderRoomUsePlacementRule>();
        if (rule == null) rule = service.gameObject.AddComponent<BistroBuilderRoomUsePlacementRule>();
        rule.coordinator = coordinator;
        rule.areaCatalog = BistroBuilderRoomAreaCatalog.Load();
        rule.areaRegistry = FindFirstObjectByType<RestaurantAreaRegistry>();
        rule.areaRegistry?.SetRoomAreaSource(rule);
        if (rule.documents != documents)
        {
            if (rule.documents != null) rule.documents.DocumentPublished -= rule.OnDocumentPublished;
            rule.documents = documents;
            rule.documents.DocumentPublished += rule.OnDocumentPublished;
        }
        rule.cachedRevision = long.MinValue;
        service.RefreshRules();
        return rule;
    }

    private void OnDestroy()
    {
        if (documents != null) documents.DocumentPublished -= OnDocumentPublished;
    }

    private void OnDocumentPublished(BistroBuilderEditDocument _) => cachedRevision = long.MinValue;

    public bool TryResolveRoomArea(Vector3 point, bool operationalOnly, out RestaurantArea area)
    {
        RefreshRoomAreas();
        foreach (var room in rooms)
        {
            if (room.Area == null || operationalOnly && !room.Area.IsOperational || !room.Area.ContainsPosition(point)) continue;
            area = room.Area;
            return true;
        }
        area = null;
        return false;
    }

    public int Priority => 120;
    public bool IsConstraintEnabled => isActiveAndEnabled && documents != null;

    public RestaurantPlacementConstraintEvaluation Evaluate(RestaurantPlacementConstraintContext context)
    {
        if (context.Member == null || !context.Member.TryGetComponent(out RestaurantPlaceableObject placeable) ||
            placeable.ItemDefinition == null) return RestaurantPlacementConstraintEvaluation.Valid();
        RefreshRoomAreas();
        var item = placeable.ItemDefinition;
        bool legacyPose = (item.RequiresWallSupport || item.RequiresTabletopSupport) &&
            IsRestoringPreviouslyPlacedFixture(context.Member, context.CandidateRootPosition, context.CandidateRootRotation);
        if (!legacyPose && item.RequiresWallSupport &&
            !HasWallSupport(item, context.CandidateRootPosition, context.CandidateRootRotation))
            return RestaurantPlacementConstraintEvaluation.Invalid("wall-support",
                WallSupportHint(item), "The pose requires a compatible wall face.", shouldOverrideGenericConflicts: true);
        if (!legacyPose && item.RequiresTabletopSupport && (context.CandidateFootprint == null ||
            !BistroBuilderDisplayMount.HasTabletopSupport(context.CandidateFootprint,
                context.CandidateRootPosition, context.CandidateRootRotation)))
            return RestaurantPlacementConstraintEvaluation.Invalid("tabletop-support",
                TabletopSupportHint(item),
                "The full tabletop footprint must fit on a compatible supporting surface.", shouldOverrideGenericConflicts: true);
        var shape = context.CandidateFootprint == null ? (RestaurantPlacementShape?)null :
            context.CandidateFootprint.BuildShapeAtPose(context.CandidateRootPosition, context.CandidateRootRotation);
        if (shape.HasValue && context.Member != restoringSavedMember &&
            IntersectsWall(item, context.CandidateFootprint, shape.Value, context.CandidateRootPosition, context.CandidateRootRotation))
            return RestaurantPlacementConstraintEvaluation.Invalid("wall-overlap", WallOverlapMessage(placeable),
                "The candidate intersects the solid volume of a wall.", shouldOverrideGenericConflicts: true);
        if (shape.HasValue && context.Member != restoringSavedMember && FrontIsWalled(placeable, shape.Value, context.CandidateRootPosition))
            return RestaurantPlacementConstraintEvaluation.Invalid("front-access",
                "Deja sitio delante de «" + placeable.DisplayName + "» para trabajar: la pared está demasiado cerca.",
                "The working side of the equipment faces a wall.", shouldOverrideGenericConflicts: true);
        foreach (var room in rooms)
        {
            if (!BistroBuilderRoomUses.Overlaps(room.Room.boundary, context.CandidateRootPosition, shape, out bool contained))
                continue;
            if (!contained) return Rejection(room.ZoneId, "El artículo debe quedar entero dentro del espacio.");
            if ((placeable.ItemDefinition.AllowedRoomUses & room.Use) == 0)
                return Rejection(room.ZoneId, "Este artículo no está permitido en " + BistroBuilderRoomUses.Label(room.ZoneId) + ".");
            break;
        }
        return RestaurantPlacementConstraintEvaluation.Valid();
    }


    public static string TabletopSupportHint(RestaurantPlaceableItemDefinition item) =>
        item.RequiresKitchenWorkbench ? "Coloca la freidora sobre una mesa de trabajo dentro de Cocina." :
            "Coloca el equipo sobre una encimera, mesa o barra con espacio suficiente.";

    public static string WallSupportHint(RestaurantPlaceableItemDefinition item) =>
        item.WallMountFromCenteredRoot ? "Coloca el equipo junto a una pared libre de la cocina o zona compatible." :
            "Coloca este accesorio en una pared interior del baño.";

    private static RestaurantPlacementConstraintEvaluation Rejection(string id, string message) =>
        RestaurantPlacementConstraintEvaluation.Invalid("room-use", message, "Incompatible placement in " + id,
            shouldOverrideGenericConflicts: true);

    public void RefreshRoomAreas()
    {
        if (documents == null) return;
        var draft = coordinator != null && coordinator.HasSession ? coordinator.Session : null;
        long revision = draft == null ? documents.Revision : draft.DraftRevision;
        if (cachedSession == draft && cachedRevision == revision) return;
        cachedSession = draft;
        cachedRevision = revision;
        rooms.Clear();
        if (draft == null)
            draft = documents.CreateSession();
        if (draft != null && draft.Draft.zones.Count != 0)
        {
            foreach (var room in draft.RoomProjections)
            {
                var zone = BistroBuilderRoomUses.ZoneForRoom(draft.Draft, room);
                if (zone != null)
                    rooms.Add(new TypedRoom { Room = room, ZoneId = zone.zoneDefinitionId, Use = BistroBuilderRoomUses.FromZone(zone.zoneDefinitionId) });
            }
        }
        rooms.Sort((a, b) => a.Room.area.CompareTo(b.Room.area));
        RefreshRoomWalls(draft);
        SyncProjectedAreas();
    }

    private void SyncProjectedAreas()
    {
        if (areaRegistry == null || areaCatalog == null) return;
        activeAreaIds.Clear();
        areasToRegister.Clear();
        foreach (var room in rooms)
        {
            var definition = areaCatalog.DefinitionFor(room.Use);
            if (definition == null) continue;
            var id = room.Room.room.roomId;
            if (!activeAreaIds.Add(id)) continue;
            if (!projectedAreas.TryGetValue(id, out var area))
            {
                var host = new GameObject("RoomArea_" + id.Value);
                host.SetActive(false);
                host.transform.SetParent(transform, false);
                area = host.AddComponent<RestaurantArea>();
                area.SetRoomBoundary("built_room_" + id.Value, definition, room.Room.boundary);
                room.Area = area;
                host.SetActive(true);
                projectedAreas.Add(id, area);
                areasToRegister.Add(area);
            }
            else
            {
                bool typeChanged = area.Definition != definition;
                if (typeChanged) areaRegistry.UnregisterArea(area);
                area.SetRoomBoundary(area.AreaId, definition, room.Room.boundary);
                room.Area = area;
                if (typeChanged) areasToRegister.Add(area);
            }
        }
        retiredAreaIds.Clear();
        foreach (var area in projectedAreas)
            if (!activeAreaIds.Contains(area.Key)) retiredAreaIds.Add(area.Key);
        foreach (var id in retiredAreaIds)
        {
            var area = projectedAreas[id];
            areaRegistry.UnregisterArea(area);
            area.gameObject.SetActive(false);
            Destroy(area.gameObject);
            projectedAreas.Remove(id);
        }
        foreach (var area in areasToRegister) areaRegistry.RegisterArea(area);
    }
}
