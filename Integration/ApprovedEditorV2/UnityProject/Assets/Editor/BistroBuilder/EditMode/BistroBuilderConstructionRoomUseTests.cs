using System;
using System.Collections.Generic;
using BistroBuilder.ConstructionAuthoring;
using UnityEngine;

public static partial class BistroBuilderConstructionAuthoringSelfTest
{
    private static void AssignedRooms()
    {
        var session = Session(Wall("a", 0, 0, 3, 0), Wall("b", 3, 0, 3, 2), Wall("c", 3, 2, 0, 2));
        var before = session.Draft.ComputeFingerprint();
        var openWall = new BistroBuilderAtomicEditCommand("Pared abierta", new BistroBuilderCreateWallCommand(Wall("d", 0, 2, 0, 1)));
        Check(session.PreviewEnclosedRooms(openWall).Count == 0, "an open wall does not create a room");

        var closure = Wall("d", 0, 2, 0, 0);
        var trial = new BistroBuilderAtomicEditCommand("Cerrar con módulo", new BistroBuilderCreateWallCommand(closure));
        var preview = session.PreviewEnclosedRooms(trial);
        Check(preview.Count == 1 && session.Draft.ComputeFingerprint() == before && !session.CanUndo,
            "closing wall or module previews one real room without changing Draft");

        var zone = new BistroBuilderFunctionalZoneRecord
        {
            zoneId = new BistroBuilderEditId("test-kitchen"), zoneDefinitionId = BistroBuilderRoomUses.Kitchen, bindToRoom = true
        };
        zone.explicitRegion.AddRange(preview[0].boundary);
        Check(BistroBuilderRoomUses.CheckMinimum(zone.zoneDefinitionId, zone.explicitRegion, out _),
            "six square metres and two metres wide is a valid kitchen");
        Check(session.TryExecute(new BistroBuilderAtomicEditCommand("Cerrar y asignar",
            new BistroBuilderCreateWallCommand(closure), new BistroBuilderSetFunctionalZoneCommand(zone)), out _, out _),
            "closure and assignment use one history operation");
        var stored = session.Draft.zones[0];
        Check(stored.roomIds.Count == 1 && stored.roomIds[0] == session.RoomProjections[0].room.roomId &&
            session.UndoCount == 1, "the zone binds to the generated room identity");
        var fingerprint = session.Draft.ComputeFingerprint();
        Check(session.TryUndo(out _) && session.Draft.ComputeFingerprint() == before &&
            session.TryRedo(out _) && session.Draft.ComputeFingerprint() == fingerprint,
            "undo and redo restore the walls and the same zone and room IDs");

        var loaded = new BistroBuilderEditSession(JsonUtility.FromJson<BistroBuilderEditDocument>(JsonUtility.ToJson(session.Draft)));
        Check(loaded.Draft.ComputeFingerprint() == fingerprint &&
            BistroBuilderRoomUses.ZoneForRoom(loaded.Draft, loaded.RoomProjections[0])?.zoneDefinitionId == BistroBuilderRoomUses.Kitchen,
            "serializing and restoring the room preserves its functional identity");

        var outer = Session(Wall("outer-a", -5, -5, 5, -5), Wall("outer-b", 5, -5, 5, 5),
            Wall("outer-c", 5, 5, -5, 5), Wall("outer-d", -5, 5, -5, -5));
        var outerId = outer.RoomProjections[0].room.roomId;
        var nestedGesture = new ConstructionGesture();
        Check(nestedGesture.BeginRectangle(outer, Cache(outer), new Vector2(-1.5f, -1), Wall("template", 0, 0, 1, 0),
            definitions, "zone.dining", 1f, out _) && nestedGesture.Update(new Vector2(1.5f, 1)), "preview a room nested around the original room anchor");
        Check(nestedGesture.TryBuildCommand(Array.Empty<BistroBuilderFunctionalZoneRecord>(), out var nestedTrial, out _) &&
            outer.PreviewEnclosedRooms(nestedTrial).Count == 1, "an enclosed room inside the premises has one proposed purpose");
        var nested = new BistroBuilderFunctionalZoneRecord
        {
            zoneId = new BistroBuilderEditId("test-bath"), zoneDefinitionId = BistroBuilderRoomUses.Women, bindToRoom = true
        };
        nested.explicitRegion.AddRange(new[] { new Vector2(-1.5f, -1), new Vector2(1.5f, -1),
            new Vector2(1.5f, 1), new Vector2(-1.5f, 1) });
        Check(nestedGesture.Confirm(outer.TryExecute, out _, new[] { nested }) &&
            outer.Draft.zones[0].roomIds.Count == 1 && outer.Draft.zones[0].roomIds[0] != outerId,
            "a nested room cannot reuse the premises room ID");
        var restoredOuter = new BistroBuilderEditSession(
            JsonUtility.FromJson<BistroBuilderEditDocument>(JsonUtility.ToJson(outer.Draft)));
        Check(restoredOuter.Draft.ComputeFingerprint() == outer.Draft.ComputeFingerprint(), "nested identities survive a save and reload");

        var rectangle = Session();
        var gesture = new ConstructionGesture();
        Check(gesture.BeginRectangle(rectangle, Cache(rectangle), Vector2.zero, Wall("template", 0, 0, 1, 0),
            definitions, "zone.dining", 1f, out _) && gesture.Update(new Vector2(3, 2)), "preview a rectangle");
        Check(gesture.TryBuildCommand(Array.Empty<BistroBuilderFunctionalZoneRecord>(), out var rectangleTrial, out _) &&
            rectangle.PreviewEnclosedRooms(rectangleTrial).Count == 1 && !rectangle.CanUndo, "the same enclosure check serves Habitación");
    }

    private static void RoomUseMinimumAndPermissions()
    {
        Check(definitions.ContainsZone(BistroBuilderRoomUses.Kitchen) && definitions.ContainsZone(BistroBuilderRoomUses.Men) &&
            definitions.ContainsZone(BistroBuilderRoomUses.Women), "all popup choices are published in Finance");
        Vector2[] narrow =
        {
            Vector2.zero, new Vector2(7, 0), new Vector2(7, 1), Vector2.up
        };
        Check(!BistroBuilderRoomUses.CheckMinimum(BistroBuilderRoomUses.Kitchen, narrow, out var error) && !string.IsNullOrEmpty(error),
            "the kitchen must meet the width threshold even when the area is sufficient");
        Vector2[] small =
        {
            Vector2.zero, new Vector2(1.5f, 0), new Vector2(1.5f, 1.5f), new Vector2(0, 1.5f)
        };
        Check(!BistroBuilderRoomUses.CheckMinimum(BistroBuilderRoomUses.Men, small, out _) &&
            !BistroBuilderRoomUses.CheckMinimum(BistroBuilderRoomUses.Women, small, out _),
            "both sanitary rooms use the same area requirements");
        var men = BistroBuilderRoomUses.FromZone(BistroBuilderRoomUses.Men);
        var women = BistroBuilderRoomUses.FromZone(BistroBuilderRoomUses.Women);
        Check((men & women) == BistroBuilderRoomUse.Bathroom &&
            (men & BistroBuilderRoomUse.MensBathroom) != 0 && (women & BistroBuilderRoomUse.MensBathroom) == 0,
            "catalog definitions can opt into both bathrooms or just one");
        Vector2[] corridor =
        {
            Vector2.zero, new Vector2(8, 0), new Vector2(8, 1), new Vector2(1, 1),
            new Vector2(1, 8), new Vector2(0, 8)
        };
        Check(!BistroBuilderRoomUses.CheckMinimum(BistroBuilderRoomUses.Kitchen, corridor, out _),
            "an L-shaped corridor with sufficient total area does not fit the minimum continuous width");
        Vector2[] valid =
        {
            Vector2.zero, new Vector2(3, 0), new Vector2(3, 2), new Vector2(0, 2)
        };
        var position = new Vector3(1.5f, 0, 1f);
        var fits = new RestaurantPlacementShape(position, Vector3.right, Vector3.forward, Vector2.one * .25f, 0);
        var crosses = new RestaurantPlacementShape(position, Vector3.right, Vector3.forward, new Vector2(2, .5f), 0);
        Check(BistroBuilderRoomUses.Overlaps(valid, position, fits, out bool contained) && contained &&
            BistroBuilderRoomUses.Overlaps(valid, position, crosses, out contained) && !contained,
            "an article that extends beyond the room is detected even if its pivot is inside");
        var finishes = BistroBuilderSurfaceLibrary.Load();
        Check(finishes != null && finishes.Find("finish.floor.pearlstone").SupportsRoom(BistroBuilderRoomUse.Kitchen) &&
            !finishes.Find("finish.floor.pearlstone").SupportsRoom(BistroBuilderRoomUse.Dining) &&
            finishes.Find("finish.floor.mosaic").SupportsRoom(BistroBuilderRoomUse.Bathroom) &&
            !finishes.Find("finish.wall.walnut").SupportsRoom(BistroBuilderRoomUse.Kitchen),
            "published salon, kitchen and sanitary finishes are distinct");
        var areas = BistroBuilderRoomAreaCatalog.Load();
        var production = UnityEditor.AssetDatabase.LoadAssetAtPath<RestaurantAreaCapabilityDefinition>(
            "Assets/Data/Restaurant/AreaCapabilities/AreaCapability_FoodProduction.asset");
        Check(areas != null && production != null &&
            areas.DefinitionFor(BistroBuilderRoomUse.Kitchen).SupportsCapability(production) &&
            !areas.DefinitionFor(BistroBuilderRoomUse.Bathroom).SupportsCapability(production),
            "built kitchens use the canonical FoodProduction capability and sanitary rooms do not inherit it");
    }
}
