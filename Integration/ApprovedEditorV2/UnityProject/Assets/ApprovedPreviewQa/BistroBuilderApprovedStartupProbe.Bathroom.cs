using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private bool CheckPlacementMark(BistroBuilderUniversalPreviewService preview, BistroBuilderPreviewDomain domain,
        BistroBuilderPreviewValidity validity, bool snapped, string description)
    {
        var state = preview.Current;
        var color = preview.GetComponentsInChildren<LineRenderer>()
            .FirstOrDefault(line => line.enabled && line.name == "Candidate_00")?.startColor ?? Color.clear;
        bool matches = snapped ? color.b > color.g && color.g > color.r :
            validity == BistroBuilderPreviewValidity.Invalid ? color.r > color.g && color.g > color.b :
            color.g > color.b && color.b > color.r;
        return ManagementCheck(state.IsVisible && state.Domain == domain && state.Validity == validity &&
            state.HasSnapPoint == snapped && state.CandidateSegments.Count >= 2 && color.a > .8f && matches, description);
    }

    private IEnumerator CheckBathroomFromIvory()
    {
        report.phase = "checking the bathroom catalog and room purpose";
        var catalog = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var tool = FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        var runtime = FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        var creation = FindFirstObjectByType<RestaurantPlaceableCreationService>();
        var registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var rule = FindFirstObjectByType<BistroBuilderRoomUsePlacementRule>();
        var preview = FindFirstObjectByType<BistroBuilderUniversalPreviewService>();
        if (!PressInterface("EditBuild")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!ManagementCheck(catalog.GalleryResults.Count > 10 && catalog.GalleryResults.All(item =>
            item.Prefab != null && item.Prefab.TryGetComponent<RestaurantPlacementFootprint>(out _)),
            "The unfiltered catalog shares the canonical placement footprint for every published model"))
            yield break;
        var kitchen = FindButton("Category_Cocina");
        var bathroom = FindButton("Category_Baño");
        if (!ManagementCheck(kitchen && bathroom && kitchen.transform.localPosition.y > bathroom.transform.localPosition.y,
            "The live gallery shows Baño directly below Cocina") ||
            !PressInterface("Category_Muebles auxiliares"))
            yield break;
        yield return null;
        if (!PressInterface("Category_Almacenamiento"))
            yield break;
        if (!ManagementCheck(catalog.GalleryResults.All(x => !x.IsBathroomFixture), "Storage excludes bathroom fixtures") ||
            !PressInterface("Category_Baño"))
            yield break;
        yield return new WaitForSecondsRealtime(.35f);
        var items = catalog.GalleryResults.ToArray();
        if (!ManagementCheck(items.Count(x => x.ItemId.StartsWith("bb_bathroom_", StringComparison.Ordinal)) == 5 &&
            items.All(x => x.IsBathroomFixture) && items.Count(x => x.RequiresBathroomWall) == 4,
            "Baño contains the dedicated fixtures including four wall-mounted models"))
            yield break;
        var fixtures = items.Where(x => x.RequiresBathroomWall).ToArray();
        var kit = BistroBuilderConstructionAssetKit.Load();
        var men = kit.OpeningAssets.Single(x => x.bathroomCatalogName == "Puerta Hombres");
        var women = kit.OpeningAssets.Single(x => x.bathroomCatalogName == "Puerta Mujeres");
        if (!ManagementCheck(FindButton("BathroomDoor_" + men.definitionId) && FindButton("BathroomDoor_" + women.definitionId),
            "Baño exposes the separate Hombres and Mujeres door buttons"))
            yield break;
        yield return Capture("catalogo-bano.png"); if (finished) yield break;
        if (!ManagementCheck(!interaction.TryBeginPlaceableCreation(fixtures[0]), "A wall fixture cannot start free placement without a bathroom") ||
            !PressInterface("EditWalls"))
            yield break;
        yield return new WaitForSecondsRealtime(.35f);

        const float side = 3.2f;
        var camera = tool.InteractionCamera;
        var viewport = camera.pixelRect;
        viewport.xMin += 48; viewport.xMax -= 48; viewport.yMin += 90; viewport.yMax -= 65;
        var occupied = registry.RegisteredPlaceables.Where(x => x).SelectMany(x => x.GetComponentsInChildren<MeshRenderer>())
            .Select(renderer => renderer.bounds).ToArray();
        Vector2 start = default;
        bool found = false;
        for (int x = -8; x <= 5 && !found; x++)
        for (int z = -8; z <= 5 && !found; z++)
        {
            var candidate = new Bounds(new Vector3(x + side * .5f, 1, z + side * .5f), new Vector3(side + .3f, 3f, side + .3f));
            if (occupied.Any(bound => bound.Intersects(candidate))) continue;
            if (!viewport.Contains(camera.WorldToScreenPoint(new Vector3(x, 0, z))) ||
                !viewport.Contains(camera.WorldToScreenPoint(new Vector3(x + side, 0, z + side)))) continue;
            start = new Vector2(x, z);
            found = tool.TryPreviewRoomAtPlanPoints(start, start + Vector2.one * side, BistroBuilderRoomUses.Men, out _);
        }
        tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);
        if (!ManagementCheck(found, "There is clear floor for constructing a real bathroom") || !PressInterface("Tool_room"))
            yield break;
        yield return null;
        var mouse = InputSystem.AddDevice<Mouse>();
        mouse.MakeCurrent();
        void Pointer(Vector2 position, bool pressed) => InputSystem.QueueStateEvent(mouse,
            new MouseState { position = position, buttons = (ushort)(pressed ? 1 : 0) });
        try
        {
            Vector2 a = camera.WorldToScreenPoint(new Vector3(start.x, 0, start.y));
            Vector2 b = camera.WorldToScreenPoint(new Vector3(start.x + side, 0, start.y + side));
            Pointer(a, false); yield return null;
            Pointer(a, true); yield return null;
            for (int sample = 1; sample <= 10; sample++) { Pointer(Vector2.Lerp(a, b, sample / 10f), true); yield return null; }
            if (!CheckPlacementMark(preview, BistroBuilderPreviewDomain.Room, BistroBuilderPreviewValidity.Valid,
                preview.Current.HasSnapPoint, "The room outline remains visible with K2 active")) yield break;
            Pointer(b, false); yield return null;
            float purposeDeadline = Time.realtimeSinceStartup + 2f;
            while ((!tool.IsRoomPurposePending || FindButton("RoomPurpose_" + BistroBuilderRoomUses.Men) == null) &&
                Time.realtimeSinceStartup < purposeDeadline) yield return null;
            if (!ManagementCheck(tool.IsRoomPurposePending &&
                FindButton("RoomPurpose_" + BistroBuilderRoomUses.Kitchen) &&
                FindButton("RoomPurpose_" + BistroBuilderRoomUses.Men) &&
                FindButton("RoomPurpose_" + BistroBuilderRoomUses.Women),
                "Closing a room via the real gesture asks whether it is Cocina, Baño Hombres or Baño Mujeres"))
                yield break;
            yield return Capture("tipo-habitacion.png"); if (finished) yield break;
            if (!PressInterface("RoomPurpose_" + BistroBuilderRoomUses.Men)) yield break;
            while (tool.ConstructionEffects.IsPlaying) yield return null;

            var bath = runtime.Session.RoomProjections.FirstOrDefault(room =>
                BistroBuilderRoomUses.ZoneForRoom(runtime.Session.Draft, room)?.zoneDefinitionId == BistroBuilderRoomUses.Men);
            if (!ManagementCheck(bath != null, "The selected purpose is stored on the enclosed room")) yield break;
            var center = new Vector3(bath.centroid.x, 0, bath.centroid.y);
            var walls = runtime.Session.Draft.walls.Where(wall =>
                bath.boundary.Any(corner => Vector2.Distance(corner, wall.axisStart) < .02f) &&
                bath.boundary.Any(corner => Vector2.Distance(corner, wall.axisEnd) < .02f)).ToArray();
            if (!ManagementCheck(walls.Length >= 4, "The bathroom has genuine constructed walls")) yield break;

            report.phase = "placing both signed door variants through the construction tools";
            if (!PressInterface("EditBuild")) yield break;
            yield return null;
            if (!PressInterface("Category_Baño")) yield break;
            yield return new WaitForSecondsRealtime(.2f);
            if (!PressInterface("BathroomDoor_" + men.definitionId)) yield break;
            yield return new WaitForSecondsRealtime(.25f);
            if (!ManagementCheck(tool.DoorAssetId == men.definitionId && tool.Mode == BistroBuilderConstructionRuntimeMode.Door,
                "The Baño shortcut activates the selected native door tool"))
                yield break;
            var doorVariants = new[] { men, women };
            // A ray to the bathroom's floor can still hit the front face of its wall.
            for (int x = -6; x <= 6 && preview.Current.Validity != BistroBuilderPreviewValidity.Invalid; x += 2)
            for (int z = -4; z <= 4 && preview.Current.Validity != BistroBuilderPreviewValidity.Invalid; z += 2)
            {
                var screen = camera.WorldToScreenPoint(new Vector3(x, 0, z));
                if (!viewport.Contains(screen)) continue;
                Pointer(screen, false);
                yield return null;
                yield return null;
            }
            if (!CheckPlacementMark(preview, BistroBuilderPreviewDomain.Opening, BistroBuilderPreviewValidity.Invalid,
                false, "The door shows orange away from a compatible wall")) yield break;
            yield return Capture("marca-puerta-naranja.png"); if (finished) yield break;
            for (int i = 0; i < doorVariants.Length; i++)
            {
                var door = doorVariants[i];
                if (i > 0 && !PressInterface("DoorVariant_" + door.definitionId)) yield break;
                var host = walls[i];
                Vector2 midpoint = (host.axisStart + host.axisEnd) * .5f;
                Vector2 pointer = camera.WorldToScreenPoint(new Vector3(midpoint.x, 0, midpoint.y));
                Pointer(pointer, false); yield return null; yield return null;
                if (!CheckPlacementMark(preview, BistroBuilderPreviewDomain.Opening, BistroBuilderPreviewValidity.Valid,
                    true, "The signed door has a blue outline on a compatible wall: " + door.bathroomCatalogName))
                    yield break;
                if (i == 0) { yield return Capture("marca-puerta-azul.png"); if (finished) yield break; }
                Pointer(pointer, true); yield return null;
                Pointer(pointer, false); yield return new WaitForSecondsRealtime(.18f);
                var placed = runtime.Session.Draft.openings.FirstOrDefault(x => x.fillDefinitionId == door.definitionId);
                if (!ManagementCheck(placed != null && Mathf.Abs(placed.width - door.nominalSizeMeters.x) < .001f,
                    "The native construction gesture stores the selected door identity and its width: " + door.bathroomCatalogName))
                    yield break;
            }
            var signedModels = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            if (!ManagementCheck(doorVariants.All(door => signedModels.Any(x => x.name.StartsWith(door.prefab.name, StringComparison.Ordinal))),
                "Real work-in-progress wall geometry uses both signed model prefabs"))
                yield break;
            yield return Capture("puertas-bano.png"); if (finished) yield break;
            if (!ManagementCheck(tool.TryCommitDraft(out var commitError), "The two signed doors can be purchased and committed: " + commitError))
                yield break;

            report.phase = "validating mounted fixtures near the finished bathroom";
            if (!PressInterface("EditBuild")) yield break;
            yield return new WaitForSecondsRealtime(.25f);
            var chair = registry.RegisteredPlaceables.Where(placed =>
                    placed.ItemDefinition?.Category == RestaurantPlaceableItemCategory.Seating)
                .OrderByDescending(placed => (placed.transform.position - center).sqrMagnitude).First();
            if (!ManagementCheck(interaction.TryBeginPlaceableCreation(chair.ItemDefinition), "A catalog chair enters the shared placement flow"))
                yield break;
            interaction.TryPreviewActivePlacementAtWorldPose(chair.transform.position, chair.transform.rotation, out _, out _);
            if (!CheckPlacementMark(preview, BistroBuilderPreviewDomain.Furniture, BistroBuilderPreviewValidity.Invalid,
                false, "An overlapping floor item has an orange footprint")) yield break;
            if (!ManagementCheck(interaction.CancelActivePlacement() && !preview.Current.IsVisible,
                "Cancelling removes the provisional furniture mark")) yield break;
            Pointer(new Vector2(150, 300), false); yield return null;
            var chairPose = new Pose(chair.transform.position, chair.transform.rotation);
            if (!ManagementCheck(interaction.TrySelectPlaceable(chair) && interaction.TryBeginMoveSelected(),
                "An existing chair can be repositioned through the real move tool")) yield break;
            if (!ManagementCheck(interaction.TryPreviewActivePlacementAtWorldPose(chairPose.position, chairPose.rotation,
                out var chairResult, out var chairFailure) && chairResult.IsValid,
                "The installed chair's floor pose remains valid during a move: " + chairResult.Status + " " + chairFailure) ||
                !CheckPlacementMark(preview, BistroBuilderPreviewDomain.Furniture, BistroBuilderPreviewValidity.Valid,
                    false, "A valid free floor item has a green footprint")) yield break;
            yield return Capture("marca-mobiliario.png");
            if (finished || !ManagementCheck(interaction.CancelActivePlacement() && !preview.Current.IsVisible,
                "Cancelling a move clears the marker and retains the original item")) yield break;

            for (int i = 0; i < fixtures.Length; i++)
            {
                var item = fixtures[i];
                if (!ManagementCheck(interaction.TryBeginPlaceableCreation(item), "The published fixture starts with a real wall target: " + item.DisplayName))
                    yield break;
                var instance = creation.ActiveProvisionalPlaceable;
                interaction.TryPreviewActivePlacementAtWorldPose(center + Vector3.up * .5f, Quaternion.identity, out var floating, out _);
                if (!ManagementCheck(!floating.IsValid && !creation.TryCommitActiveCreation(out _), "BBSIS rejects a floating " + item.DisplayName))
                    yield break;
                if (!CheckPlacementMark(preview, BistroBuilderPreviewDomain.Furniture, BistroBuilderPreviewValidity.Invalid,
                    false, "The unsupported fixture shows an orange outline: " + item.DisplayName)) yield break;
                var wall = walls[(i + 2) % walls.Length];
                var point = Vector2.Lerp(wall.axisStart, wall.axisEnd, .30f + i * .12f);
                var look = new Vector3(point.x, item.WallMountBottomMeters + .1f, point.y);
                var origin = new Vector3(center.x, look.y, center.z);
                var ray = new Ray(origin, (look - origin).normalized);
                bool picked = rule.TryPickWallFixture(item, ray, 20f, out var mounted);
                if (!picked) picked = rule.TryFindWallFixturePose(item, look, true, out mounted);
                if (!ManagementCheck(picked && rule.HasWallSupport(item, mounted.position, mounted.rotation),
                    "The fixture resolves a supported pose on an inward bathroom face: " + item.DisplayName))
                    yield break;
                interaction.TryPreviewActivePlacementAtWorldPose(mounted.position, mounted.rotation, out var supported, out _);
                if (!CheckPlacementMark(preview, BistroBuilderPreviewDomain.Furniture, BistroBuilderPreviewValidity.Valid,
                    true, "The mounted fixture shows a blue outline: " + item.DisplayName) ||
                    !ManagementCheck(preview.Current.CandidateSegments.Min(point => point.y) >= item.WallMountBottomMeters - .03f &&
                        preview.Current.CandidateSegments.Max(point => point.y) > item.WallMountBottomMeters + .1f,
                        "The outline follows the height of the actual wall fixture: " + item.DisplayName)) yield break;
                if (!ManagementCheck(supported.IsValid && creation.TryCommitActiveCreation(out _),
                    "The fixture commits flush to the wall at its original mounting height: " + item.DisplayName + " " + supported.UserMessage))
                    yield break;
                if (i == fixtures.Length - 1)
                {
                    interaction.TrySelectPlaceable(instance);
                    yield return Capture("accesorio-mural.png");
                }
                yield return null;
            }

            var mountedFixtures = registry.RegisteredPlaceables.Where(x => x.ItemDefinition.RequiresBathroomWall)
                .ToDictionary(x => x.InstanceId, x => new Pose(x.transform.position, x.transform.rotation));
            report.phase = "applying the bathroom design and testing SaveGame";
            var renovation = FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>();
            var editMode = FindFirstObjectByType<RestaurantEditModeService>();
            if (!ManagementCheck(renovation.TryApplyChanges(out var applyError),
                "The standard Apply Changes action finalizes the installed fixtures " + applyError) ||
                !ManagementCheck(editMode.TryExitEditMode(false, out var exitError),
                    "Edit Mode closes cleanly after applying the bathroom " + exitError))
                yield break;
            var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
            if (!ManagementCheck(saves.TrySaveSlot(907, "Baño de prueba", out var saveError),
                "The main SaveGame service saves the completed bathroom " + saveError))
                yield break;
            float saveDeadline = Time.realtimeSinceStartup + 40f;
            while (saves.IsBusy && Time.realtimeSinceStartup < saveDeadline) yield return null;
            if (!ManagementCheck(!saves.IsBusy && saves.LastResult?.Succeeded == true, "The fixture and door save completed"))
                yield break;
            // In InitialSetup the successful slot write can resume the
            // editor. Its clean architectural session must close before load.
            if (editMode.IsEditModeActive && !ManagementCheck(editMode.TryExitEditMode(false, out var resumeError),
                "The automatically resumed editor closes before loading " + resumeError))
                yield break;
            if (
                !ManagementCheck(saves.TryLoadSlot(saves.LastResult.SlotIndex, out var loadError),
                    "The normal game loads the completed bathroom " + loadError))
                yield break;
            float loadDeadline = Time.realtimeSinceStartup + 40f;
            while (saves.IsBusy && Time.realtimeSinceStartup < loadDeadline) yield return null;
            var document = FindFirstObjectByType<BistroBuilderEditDocumentRuntimeService>().GetCommittedSnapshot();
            if (!ManagementCheck(saves.LastResult?.Succeeded == true &&
                mountedFixtures.All(previous => registry.TryGetByInstanceId(previous.Key, out var item) &&
                    (item.transform.position - previous.Value.position).sqrMagnitude < .000001f &&
                    Quaternion.Angle(item.transform.rotation, previous.Value.rotation) < .01f &&
                    rule.HasWallSupport(item.ItemDefinition, item.transform.position, item.transform.rotation)) &&
                doorVariants.All(door => document.openings.Any(x => x.fillDefinitionId == door.definitionId)),
                "Save and Load preserve the four wall poses and the two signed doors"))
                yield break;
        }
        finally { InputSystem.RemoveDevice(mouse); }
    }
}
