using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckKitchenDeliveries()
    {
        report.phase = "Placing the workbench and deep fryer in the live kitchen";
        var tool = FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        var runtime = FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        var panel = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        var creation = FindFirstObjectByType<RestaurantPlaceableCreationService>();
        var commit = typeof(RestaurantEditInteractionController).GetMethod("CommitActivePlacement",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (!ManagementCheck(tool && runtime && panel && registry && interaction && creation && commit != null,
            "The live architecture, gallery, registry and placement transaction are available") ||
            !PressInterface("EditWalls")) yield break;
        yield return new WaitForSecondsRealtime(.35f);

        const float side = 3.2f;
        var sceneCamera = tool.InteractionCamera;
        var viewport = sceneCamera.pixelRect;
        viewport.xMin += 48; viewport.xMax -= 48; viewport.yMin += 90; viewport.yMax -= 65;
        var occupied = registry.RegisteredPlaceables.Where(item => item)
            .SelectMany(item => item.GetComponentsInChildren<MeshRenderer>()).Select(renderer => renderer.bounds).ToArray();
        Vector2 start = default;
        bool found = false;
        for (int x = -8; x <= 5 && !found; x++)
        for (int z = -8; z <= 5 && !found; z++)
        {
            var candidate = new Bounds(new Vector3(x + side * .5f, 1, z + side * .5f), new Vector3(side + .3f, 3f, side + .3f));
            if (occupied.Any(bound => bound.Intersects(candidate))) continue;
            if (!viewport.Contains(sceneCamera.WorldToScreenPoint(new Vector3(x, 0, z))) ||
                !viewport.Contains(sceneCamera.WorldToScreenPoint(new Vector3(x + side, 0, z + side)))) continue;
            start = new Vector2(x, z);
            found = tool.TryPreviewRoomAtPlanPoints(start, start + Vector2.one * side, BistroBuilderRoomUses.Kitchen, out _);
        }
        tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);
        if (!ManagementCheck(found, "There is space to close a normal kitchen") || !PressInterface("Tool_room")) yield break;
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            mouse.MakeCurrent();
            Vector2 a = sceneCamera.WorldToScreenPoint(new Vector3(start.x, 0, start.y));
            Vector2 b = sceneCamera.WorldToScreenPoint(new Vector3(start.x + side, 0, start.y + side));
            Point(a, false); yield return null;
            Point(a, true); yield return null;
            for (int sample = 1; sample <= 10; sample++) { Point(Vector2.Lerp(a, b, sample / 10f), true); yield return null; }
            Point(b, false);
            float deadline = Time.realtimeSinceStartup + 4f;
            while (FindButton("RoomPurpose_" + BistroBuilderRoomUses.Kitchen) == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!PressInterface("RoomPurpose_" + BistroBuilderRoomUses.Kitchen)) yield break;
            while (tool.ConstructionEffects.IsPlaying && Time.realtimeSinceStartup < deadline + 6f) yield return null;
            void Point(Vector2 position, bool pressed) => InputSystem.QueueStateEvent(mouse,
                new MouseState { position = position, buttons = (ushort)(pressed ? 1 : 0) });
        }
        finally { InputSystem.RemoveDevice(mouse); }

        var kitchen = runtime.Session.RoomProjections.FirstOrDefault(room =>
            BistroBuilderRoomUses.ZoneForRoom(runtime.Session.Draft, room)?.zoneDefinitionId == BistroBuilderRoomUses.Kitchen);
        if (!ManagementCheck(kitchen != null, "The new room is assigned Cocina") || !PressInterface("EditBuild")) yield break;
        panel.SelectGalleryCategory((int)RestaurantPlaceableItemCategory.KitchenEquipment);
        yield return new WaitForSecondsRealtime(.35f);

        const string tableId = "bb_kitchen_mesa_trabajo_01";
        const string fryerId = "bb_kitchen_freidora_01";
        var tableItem = panel.GalleryResults.FirstOrDefault(item => item.ItemId == tableId);
        var fryerItem = panel.GalleryResults.FirstOrDefault(item => item.ItemId == fryerId);
        if (!ManagementCheck(tableItem && fryerItem &&
            new[] { tableItem, fryerItem }.All(item => item.CatalogIcon && item.HasValidPrefab &&
                item.AllowedRoomUses == BistroBuilderRoomUse.Kitchen),
            "Cocina lists both real assets with product images and the kitchen room use")) yield break;

        Vector3 center = new Vector3(kitchen.centroid.x, 0, kitchen.centroid.y);
        if (!ManagementCheck(Place(tableItem, center, out var table), "The workbench can be purchased and placed in the kitchen")) yield break;
        yield return null;
        if (!ManagementCheck(Place(fryerItem, center + Vector3.right * .44f, out var fryer),
            "The fryer can be purchased over the workbench using the canonical support overlap")) yield break;
        yield return new WaitForSecondsRealtime(.45f);
        var controls = fryer.GetComponentInChildren<BBFreidora01Controls>();
        var drawers = table.GetComponentInChildren<BBMesaTrabajo01Drawers>();
        if (!ManagementCheck(controls && drawers &&
            Mathf.Abs(fryer.transform.GetChild(0).position.y - table.transform.position.y - tableItem.HeightCentimeters * .01f) < .02f,
            "The fryer rests on the actual worktop and both models have their authored controls")) yield break;

        Vector3 closed = CombinedBounds(table).center;
        drawers.SetOpen(0, true);
        drawers.SetOpen(2, true);
        drawers.Advance(1f);
        controls.LiftBasket(true);
        controls.SetThermostat(1f);
        controls.Advance(1f);
        controls.SetDrain(true);
        controls.Advance(1f);
        if (!ManagementCheck(drawers.Openness(0) > .99f && drawers.Openness(2) > .99f && drawers.Openness(1) < .01f &&
            controls.BasketLift > .99f && controls.DrainOpening > .99f && controls.Thermostat < .01f && !controls.CanHeat,
            "The drawers and basket animate, and the open valve releases the thermostat")) yield break;
        Vector3 front = Vector3.ProjectOnPlane(CombinedBounds(table).center - closed, Vector3.up).normalized;
        if (front.sqrMagnitude < .1f) front = table.transform.forward;
        interaction.ClearSelection();
        yield return new WaitForSecondsRealtime(3f);
        yield return CaptureKitchenDeliveries(sceneCamera, center, front);
        if (finished) yield break;
        var gallery = FindFirstObjectByType<BistroBuilderGalleryViva>();
        var chooseFeatured = typeof(BistroBuilderGalleryViva).GetMethod("ChooseFeatured", BindingFlags.Instance | BindingFlags.NonPublic);
        if (!ManagementCheck(gallery && chooseFeatured != null, "The live gallery can display the fryer's product card")) yield break;
        chooseFeatured.Invoke(gallery, new object[] { System.Array.IndexOf(panel.GalleryResults.ToArray(), fryerItem) });
        yield return Capture("02-equipamiento-de-cocina-en-el-editor.png");

        var renovation = FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>();
        if (!ManagementCheck(renovation.TryApplyChanges(out var error), "Apply publishes the kitchen and both assets: " + error)) yield break;
        var editMode = FindFirstObjectByType<RestaurantEditModeService>();
        if (editMode.IsEditModeActive && !ManagementCheck(editMode.TryExitEditMode(false, out var exitReason), "The editor exits cleanly: " + exitReason))
            yield break;
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        const int slot = 953;
        if (!ManagementCheck(saves.TrySaveSlot(slot, "Equipamiento de cocina", out error), "Save accepts the kitchen assets: " + error))
            yield break;
        while (saves.IsBusy) yield return null;
        if (!ManagementCheck(saves.LastResult?.Succeeded == true, "The isolated kitchen save completes")) yield break;
        if (editMode.IsEditModeActive && !ManagementCheck(editMode.TryExitEditMode(false, out var resumedExitReason), "Close resumed editor: " + resumedExitReason))
            yield break;
        if (!ManagementCheck(saves.TryLoadSlot(slot, out error), "Load opens the same kitchen: " + error)) yield break;
        while (saves.IsBusy) yield return null;
        yield return new WaitForSecondsRealtime(.45f);
        var placed = registry.RegisteredPlaceables.Where(item => item && item.ItemDefinition).ToArray();
        var restoredFryer = placed.SingleOrDefault(item => item.ItemDefinition.ItemId == fryerId);
        var restoredTable = placed.SingleOrDefault(item => item.ItemDefinition.ItemId == tableId);
        ManagementCheck(saves.LastResult?.Succeeded == true && restoredFryer && restoredTable &&
            restoredFryer.GetComponentInChildren<BBFreidora01Controls>() && restoredTable.GetComponentInChildren<BBMesaTrabajo01Drawers>() &&
            Mathf.Abs(restoredFryer.transform.GetChild(0).position.y - restoredTable.transform.position.y - tableItem.HeightCentimeters * .01f) < .02f,
            "Loading restores both placeables, their controls and the fryer's position on the worktop");

        bool Place(RestaurantPlaceableItemDefinition item, Vector3 position, out RestaurantPlaceableObject instance)
        {
            instance = null;
            interaction.ClearSelection();
            if (!interaction.TryBeginPlaceableCreation(item)) return false;
            instance = creation.ActiveProvisionalPlaceable;
            if (!interaction.TryPreviewActivePlacementAtWorldPose(position, Quaternion.identity, out var verdict, out _) ||
                !verdict.IsValid)
            {
                report.checks.Add("Placement details: " + item.DisplayName + " · " + verdict.UserMessage);
                return false;
            }
            commit.Invoke(interaction, null);
            return instance && !creation.HasActiveCreation;
        }
    }

    private static Bounds CombinedBounds(RestaurantPlaceableObject item)
    {
        var lod = item.GetComponentsInChildren<LODGroup>().First(group => group.lodCount == 3);
        var renderers = lod.GetLODs()[0].renderers;
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private IEnumerator CaptureKitchenDeliveries(Camera source, Vector3 center, Vector3 front)
    {
        yield return new WaitForEndOfFrame();
        const int width = 1680, height = 1050;
        var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        var detail = new GameObject("Camera_KitchenDeliveries").AddComponent<Camera>();
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            detail.CopyFrom(source);
            detail.enabled = false;
            detail.targetTexture = target;
            detail.rect = new Rect(0, 0, 1, 1);
            detail.aspect = width / (float)height;
            detail.orthographic = false;
            detail.nearClipPlane = .05f;
            detail.fieldOfView = 59f;
            Vector3 right = Vector3.Cross(Vector3.up, front);
            Vector3 eye = center + front * 1.48f + right * .35f + Vector3.up * 1.58f;
            Vector3 focus = center + Vector3.up * .74f;
            detail.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
            var sourceSettings = source.GetUniversalAdditionalCameraData();
            var settings = detail.GetUniversalAdditionalCameraData();
            settings.renderPostProcessing = sourceSettings.renderPostProcessing;
            settings.renderShadows = sourceSettings.renderShadows;
            settings.volumeLayerMask = sourceSettings.volumeLayerMask;
            detail.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            const string filename = "01-freidora-y-mesa-de-trabajo.png";
            File.WriteAllBytes(Path.Combine(output, filename), pixels.EncodeToPNG());
            report.frames.Add(filename);
        }
        finally
        {
            detail.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(pixels);
            Destroy(detail.gameObject);
        }
    }
}
