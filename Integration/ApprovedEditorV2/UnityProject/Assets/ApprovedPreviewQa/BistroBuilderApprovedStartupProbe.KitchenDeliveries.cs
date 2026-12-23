using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BistroBuilder.CameraSystem;
using TMPro;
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
        var serviceState = FindFirstObjectByType<RestaurantServiceStateService>();
        var menuOffer = FindFirstObjectByType<BistroBuilderMenuOfferService>();
        var installedKitchen = serviceState != null ? serviceState.InstalledKitchen : null;
        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        var creation = FindFirstObjectByType<RestaurantPlaceableCreationService>();
        var commit = typeof(RestaurantEditInteractionController).GetMethod("CommitActivePlacement",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (!ManagementCheck(tool && runtime && panel && registry && interaction && creation && commit != null,
            "The live architecture, gallery, registry and placement transaction are available") ||
            !PressInterface("EditWalls")) yield break;
        yield return new WaitForSecondsRealtime(.35f);

        if (!ManagementCheck(installedKitchen && menuOffer && !serviceState.TryOpenService(out string missingKitchen) &&
            missingKitchen.Contains("mesa de trabajo") && missingKitchen.Contains("nevera"),
            "The live service refuses to open with missing basic kitchen equipment")) yield break;

        const float side = 3.6f;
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
        if (!ManagementCheck(found, "There is space to close a normal kitchen")) yield break;
        float roomToolDeadline = Time.realtimeSinceStartup + 4f;
        while (FindButton("Tool_room") == null && Time.realtimeSinceStartup < roomToolDeadline) yield return null;
        if (!PressInterface("Tool_room")) yield break;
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
        var rangeItem = panel.GalleryResults.FirstOrDefault(item =>
            item.ItemId == "bb_kitchenequipment_1c05567d4dbd4ec3991f58326e6f0310");
        if (!ManagementCheck(tableItem && fryerItem && rangeItem &&
            rangeItem.KitchenEquipment == BistroBuilderKitchenEquipment.Range &&
            new[] { tableItem, fryerItem, rangeItem }.All(item => item.CatalogIcon && item.HasValidPrefab &&
                item.AllowedRoomUses == BistroBuilderRoomUse.Kitchen),
            "Cocina lists the workbench, fryer and professional gas range with their real catalog models")) yield break;

        Vector3 center = new Vector3(kitchen.centroid.x, 0, kitchen.centroid.y);
        if (!ManagementCheck(Place(tableItem, center, out var table), "The workbench can be purchased and placed in the kitchen")) yield break;
        yield return null;
        if (!ManagementCheck(interaction.TryBeginPlaceableCreation(fryerItem),
            "Selecting the fryer starts a live placement preview")) yield break;
        var fryer = creation.ActiveProvisionalPlaceable;
        var mount = fryer.GetComponent<BistroBuilderDisplayMount>();
        var diningTable = registry.RegisteredPlaceables.FirstOrDefault(item =>
            item && item.TryGetComponent<RestaurantTable>(out _) && item.TryGetComponent<RestaurantPlacementFootprint>(out _));
        if (!ManagementCheck(diningTable, "A real dining table is available for the negative placement test")) yield break;
        Vector3 diningPoint = diningTable.GetComponent<RestaurantPlacementFootprint>().BuildCurrentShape().Center;
        diningPoint.y = diningTable.transform.position.y;
        if (!ManagementCheck(!mount.Pick(new Ray(diningPoint + Vector3.up * 3f, Vector3.down), Quaternion.identity, .1f, out _) &&
            !BistroBuilderDisplayMount.HasTabletopSupport(fryer.GetComponent<RestaurantPlacementFootprint>(),
                diningPoint, Quaternion.identity),
            "The fryer's pointer snap and placement rule both reject an ordinary dining table")) yield break;
        Vector3 aim = center + Vector3.right * .44f + Vector3.up * (tableItem.HeightCentimeters * .01f);
        Ray fryerPointer = sceneCamera.ScreenPointToRay(sceneCamera.WorldToScreenPoint(aim));
        if (!ManagementCheck(mount.Pick(fryerPointer, Quaternion.identity, .1f, out var snapped) &&
            interaction.TryPreviewActivePlacementAtWorldPose(snapped, Quaternion.identity, out var fryerVerdict, out _) &&
            fryerVerdict.IsValid,
            "The in-game pointer ray snaps the fryer to a workbench in Cocina")) yield break;
        commit.Invoke(interaction, null);
        if (!ManagementCheck(!creation.HasActiveCreation && registry.ContainsPlaceable(fryer),
            "The fryer can be purchased at the snapped position")) yield break;
        yield return new WaitForSecondsRealtime(.45f);
        var controls = fryer.GetComponentInChildren<BBFreidora01Controls>();
        var drawers = table.GetComponentInChildren<BBMesaTrabajo01Drawers>();
        if (!ManagementCheck(controls && drawers &&
            Mathf.Abs(fryer.transform.GetChild(0).position.y - table.transform.position.y - tableItem.HeightCentimeters * .01f) < .02f,
            "The fryer rests on the actual worktop and both models have their authored controls")) yield break;

        Bounds allowedColliderBounds = CombinedBounds(fryer);
        allowedColliderBounds.Expand(.12f);
        var oversizedCollider = fryer.GetComponentsInChildren<Collider>().FirstOrDefault(collider => collider.enabled &&
            (!allowedColliderBounds.Contains(collider.bounds.min) || !allowedColliderBounds.Contains(collider.bounds.max)));
        if (!ManagementCheck(!oversizedCollider,
            "The fryer's colliders fit its visible geometry" + (oversizedCollider ? $" ({oversizedCollider.name}: {oversizedCollider.bounds})" : "")))
            yield break;
        var selection = FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>();
        var inspector = panel.GetComponent<BistroBuilderEditorV2SelectionInspector>();
        if (!ManagementCheck(selection && inspector && !interaction.HasSelection,
            "Completing the purchase leaves the fryer placed without selecting it")) yield break;
        panel.OpenRoomContext(kitchen.room.roomId, BistroBuilderRoomUses.Kitchen);
        yield return null;
        if (!ManagementCheck(interaction.TrySelectPlaceable(fryer), "The placed fryer can still be selected deliberately")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        var cameraController = FindFirstObjectByType<BistroBuilderCameraInspectionService>()?.Controller;
        if (!ManagementCheck(cameraController, "The editor camera can frame the kitchen floor")) yield break;
        var previousView = cameraController.CurrentState;
        cameraController.SetTargetState(new BistroBuilderCameraNavigationState(center + Vector3.up * .25f, previousView.Yaw, 65f, 6f), true);
        yield return new WaitForSecondsRealtime(.25f);
        if (!PressInterface("EditorialProperties")) yield break;
        yield return null;
        var properties = FindButton("EditorialProperties").transform.parent;
        var measures = properties.Find("EditorialFixedDimensions");
        if (!ManagementCheck(inspector.IsShowing && measures && measures.gameObject.activeInHierarchy &&
            !properties.Find("Width").gameObject.activeInHierarchy && !properties.Find("Depth").gameObject.activeInHierarchy &&
            !properties.Find("DimensionRatio").gameObject.activeInHierarchy && !interaction.CanConfigureInspectorDimensions(fryerItem),
            "The fixed fryer shows read-only measures without dimension controls")) yield break;
        yield return Capture("03-freidora-medidas-fijas.png");

        var floorMouse = InputSystem.AddDevice<Mouse>();
        try
        {
            floorMouse.MakeCurrent();
            var clickCamera = cameraController.ControlledCamera;
            for (int click = 0; click < 2; click++)
            {
                int previousRoomClick = BistroBuilderConstructionAuthoringRuntimeTool.InputConsumedFrame;
                var floorPlane = new Plane(Vector3.up, Vector3.zero);
                Vector2 pointer = default;
                for (float x = .44f; x < .77f && pointer == Vector2.zero; x += .025f)
                for (float y = .37f; y < .64f; y += .035f)
                {
                    Vector2 candidate = new Vector2(x * Screen.width, y * Screen.height);
                    Ray ray = clickCamera.ScreenPointToRay(candidate);
                    if (!floorPlane.Raycast(ray, out float distance)) continue;
                    Vector3 ground = ray.GetPoint(distance);
                    if (Mathf.Abs(ground.x - center.x) > 1.25f || Mathf.Abs(ground.z - center.z) > 1.25f) continue;
                    if (Physics.RaycastAll(ray, distance, ~0, QueryTriggerInteraction.Ignore)
                        .Any(hit => hit.collider.GetComponentInParent<RestaurantPlaceableObject>() != null)) continue;
                    pointer = candidate;
                    break;
                }
                if (!ManagementCheck(pointer != Vector2.zero,
                    $"The click targets visible empty kitchen floor ({clickCamera.name}, {clickCamera.pixelRect}, center {center})")) yield break;
                InputSystem.QueueStateEvent(floorMouse, new MouseState { position = pointer });
                yield return null;
                InputSystem.QueueStateEvent(floorMouse, new MouseState { position = pointer, buttons = 1 });
                yield return null;
                InputSystem.QueueStateEvent(floorMouse, new MouseState { position = pointer });
                yield return new WaitForSecondsRealtime(.2f);
                if (!ManagementCheck(BistroBuilderConstructionAuthoringRuntimeTool.InputConsumedFrame > previousRoomClick &&
                    panel.ContextRoomId == kitchen.room.roomId && !interaction.HasSelection && selection.SelectionCount == 0 &&
                    !inspector.IsShowing && fryer.isActiveAndEnabled && !creation.HasActiveCreation,
                    $"Floor click {click + 1} keeps the kitchen context and clears the fryer actions " +
                    $"(room hit: {BistroBuilderConstructionAuthoringRuntimeTool.InputConsumedFrame > previousRoomClick}, " +
                    $"selection: {selection.SelectionCount}, inspector: {inspector.IsShowing})")) yield break;
            }
        }
        finally { InputSystem.RemoveDevice(floorMouse); }
        yield return Capture("04-cocina-freidora-deseleccionada.png");
        cameraController.SetTargetState(previousView, true);
        panel.SelectGalleryCategory((int)RestaurantPlaceableItemCategory.KitchenEquipment);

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
        yield return CaptureKitchenDetail(sceneCamera, center, front, "01-freidora-y-mesa-de-trabajo.png", 1.48f, .74f);
        if (finished) yield break;
        var gallery = FindFirstObjectByType<BistroBuilderGalleryViva>();
        var chooseFeatured = typeof(BistroBuilderGalleryViva).GetMethod("ChooseFeatured", BindingFlags.Instance | BindingFlags.NonPublic);
        if (!ManagementCheck(gallery && chooseFeatured != null, "The live gallery can display the fryer's product card")) yield break;
        chooseFeatured.Invoke(gallery, new object[] { System.Array.IndexOf(panel.GalleryResults.ToArray(), fryerItem) });
        yield return Capture("02-equipamiento-de-cocina-en-el-editor.png");

        var roomMounts = FindFirstObjectByType<BistroBuilderRoomUsePlacementRule>();
        var coffeeItem = panel.GalleryResults.FirstOrDefault(item => item.ItemId == "bb_dining_cafetera");
        var sinkItem = panel.GalleryResults.FirstOrDefault(item => item.ItemId == "bb_dining_fregadero");
        var compactHood = panel.GalleryResults.FirstOrDefault(item => item.ItemId == "bb_dining_campanaextractora");
        var industrialHood = panel.GalleryResults.FirstOrDefault(item =>
            item.ItemId == "bb_kitchenequipment_f6a9de165fed4865abe5f5348b9265b7");
        var objectsLabel = FindButton("RoomContextObjects")?.GetComponentInChildren<TMP_Text>();
        if (!ManagementCheck(roomMounts && coffeeItem && sinkItem && compactHood && industrialHood &&
            industrialHood.DisplayName == "Campana extractora industrial" && objectsLabel && objectsLabel.color.grayscale > .8f,
            "The live kitchen shows the Spanish hood name and the active Objetos label has high contrast")) yield break;
        if (!ManagementCheck(Place(coffeeItem, center - Vector3.right * .44f, out var coffee),
            "The coffee machine can be installed on the workbench")) yield break;
        yield return null;
        if (!ManagementCheck(interaction.TrySelectPlaceable(coffee) &&
            !interaction.TrySetInspectorRotation(coffeeItem, coffee, Vector3.up * 90f) &&
            Quaternion.Angle(coffee.transform.rotation, Quaternion.identity) < 1f,
            "A rotation too large for the worktop keeps the original pose")) yield break;
        yield return new WaitForSecondsRealtime(.42f);
        var coffeeMount = coffee.GetComponent<BistroBuilderDisplayMount>();
        bool fitsHalfTurn = coffeeMount.TryRotateOnSupport(Quaternion.Euler(0, 180f, 0), out _);
        bool rotated = BistroBuilderEditorEditorialView.InvokeCommand("EditRotate");
        if (!ManagementCheck(rotated && Mathf.Abs(Mathf.DeltaAngle(coffee.transform.eulerAngles.y, 180f)) < 1f &&
            !interaction.HasActivePlacement, "The Rotate command turns to a fitting orientation without opening a move " +
            $"(command: {rotated}, fit: {fitsHalfTurn}, angle: {coffee.transform.eulerAngles.y}, " +
            $"selection: {selection.Current.kind}, message: {interaction.InspectorTransformMessage})")) yield break;
        yield return null;
        if (!ManagementCheck(coffee.transform.GetChild(0).position.y > .8f &&
            interaction.TryBeginMoveSelected(), "The rotated coffee machine stays on the worktop and can be moved")) yield break;
        interaction.SetWorldInputSuppressed(true);
        cameraController.SetTargetState(new BistroBuilderCameraNavigationState(center + Vector3.up * .55f,
            previousView.Yaw, 65f, 6.8f), true);
        var unsupported = center + Vector3.forward;
        interaction.TryPreviewActivePlacementAtWorldPose(unsupported, coffee.transform.rotation, out var floorVerdict, out _);
        if (!ManagementCheck(!floorVerdict.IsValid && floorVerdict.UserMessage.Contains("encimera"),
            "The coffee machine cannot be placed on the kitchen floor")) yield break;
        yield return null;
        var rejection = GameObject.Find("PlacementRejectionText")?.GetComponent<TMP_Text>();
        if (!ManagementCheck(rejection && rejection.text == floorVerdict.UserMessage,
            "The actual editor shows why the placement was rejected")) yield break;
        yield return Capture("05-cafetera-suelo-rechazado.png");
        interaction.CancelActivePlacement();

        foreach (var fixture in new[] { sinkItem, compactHood, industrialHood })
        {
            interaction.ClearSelection();
            if (!ManagementCheck(interaction.TryBeginPlaceableCreation(fixture), fixture.DisplayName + " starts placement")) yield break;
            interaction.TryPreviewActivePlacementAtWorldPose(center + Vector3.forward * .9f, Quaternion.identity, out var free, out _);
            if (!ManagementCheck(!free.IsValid && free.UserMessage.Contains("pared"),
                fixture.DisplayName + " requires a wall")) yield break;
            // The compact hood has less clearance than the tall sink tap at this wall height.
            Vector3 direction = fixture == compactHood ? Vector3.back : Vector3.forward;
            var ray = new Ray(center + Vector3.up * 1.2f, direction);
            if (!ManagementCheck(roomMounts.TryPickWallFixture(fixture, ray, 4f, out var wallPose),
                fixture.DisplayName + " snaps to the real kitchen wall")) yield break;
            interaction.TryPreviewActivePlacementAtWorldPose(wallPose.position, wallPose.rotation, out var wallVerdict, out _);
            if (!ManagementCheck(wallVerdict.IsValid, fixture.DisplayName + " fits against the wall " +
                wallVerdict.Status + " · " + wallVerdict.UserMessage)) yield break;
            if (fixture == compactHood) interaction.CancelActivePlacement();
            else
            {
                var pending = creation.ActiveProvisionalPlaceable;
                commit.Invoke(interaction, null);
                if (!ManagementCheck(!creation.HasActiveCreation && pending && registry.ContainsPlaceable(pending),
                    fixture.DisplayName + " is confirmed on the wall · " + interaction.PlacementRejectionMessage)) yield break;
            }
        }
        interaction.SetWorldInputSuppressed(false);
        const string fridgeId = "bb_kitchenequipment_d741de3aee924562a2198358397f159d";
        var fridgeItem = panel.GalleryResults.FirstOrDefault(item => item.ItemId == fridgeId);
        if (!ManagementCheck(fridgeItem && fridgeItem.CatalogIcon && fridgeItem.HasValidPrefab &&
            fridgeItem.AllowedRoomUses == BistroBuilderRoomUse.Kitchen,
            "Cocina lists the refrigerator with its portrait and placement rules")) yield break;
        float fridgeClearance = side * .5f - fridgeItem.DepthCentimeters * .005f - .11f;
        Vector3 fridgePosition = center + Vector3.back * fridgeClearance;
        if (!ManagementCheck(interaction.TryBeginPlaceableCreation(fridgeItem),
            "The refrigerator can be previewed against a draft wall")) yield break;
        interaction.SetWorldInputSuppressed(true);
        var fridgeFootprint = creation.ActiveProvisionalPlaceable.GetComponent<RestaurantPlacementFootprint>();
        var fridgeShape = fridgeFootprint.BuildShapeAtPose(fridgePosition, Quaternion.identity);
        float backOfFridge = fridgeShape.Center.z - fridgeShape.CalculateProjectionRadius(Vector3.forward);
        float insideWallAxis = kitchen.boundary.Min(point => point.y) + tool.WallThickness * .25f;
        Vector3 penetratingPose = fridgePosition + Vector3.forward * (insideWallAxis - backOfFridge);
        interaction.TryPreviewActivePlacementAtWorldPose(penetratingPose, Quaternion.identity, out var fridgeWallVerdict, out _);
        if (!ManagementCheck(!fridgeWallVerdict.IsValid && fridgeWallVerdict.ConstraintEvaluation.RuleId == "wall-overlap",
            "A fridge partially inside a newly drawn wall is rejected · " + fridgeWallVerdict.UserMessage)) yield break;
        cameraController.SetTargetState(new BistroBuilderCameraNavigationState(
            fridgePosition + Vector3.up * .75f, previousView.Yaw, 62f, 4.4f), true);
        yield return new WaitForSecondsRealtime(.32f);
        yield return Capture("10-frigorifico-dentro-del-muro-rechazado.png");
        if (finished) yield break;
        interaction.CancelActivePlacement();
        interaction.SetWorldInputSuppressed(false);
        cameraController.SetTargetState(previousView, true);
        if (!ManagementCheck(Place(fridgeItem, fridgePosition, out var fridge) && registry.ContainsPlaceable(fridge),
            "The refrigerator can be purchased and placed in the assigned kitchen · " + interaction.PlacementRejectionMessage))
            yield break;
        yield return CaptureKitchenDetail(sceneCamera, fridge.transform.position, fridge.transform.forward,
            "07-frigorifico-en-la-cocina.png", 1.95f, .97f);
        if (!ManagementCheck(!installedKitchen.TryCheckBasics(out string missingBin) &&
            missingBin.Contains("cubo") && !missingBin.Contains("nevera") && !missingBin.Contains("fregadero"),
            "The three installed basics count and the missing bin is reported · " + missingBin)) yield break;
        if (!PressInterface("EditorialReturnToGame")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!ManagementCheck(FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(label =>
            label.name == "PlacementRejectionText" && label.text == missingBin && VisibleForAudit(label.transform)),
            "Validar y continuar shows the actual missing-bin reason in the editor")) yield break;
        yield return Capture("11-validar-falta-el-cubo.png");
        if (finished) yield break;
        var binItem = panel.GalleryResults.FirstOrDefault(item =>
            item.KitchenEquipment == BistroBuilderKitchenEquipment.Bin);
        Vector3 binPosition = center + Vector3.right * 1.15f + Vector3.back * .58f;
        if (!ManagementCheck(binItem && Place(binItem, binPosition, out var bin) && registry.ContainsPlaceable(bin),
            "The bin can be installed in the kitchen · " + interaction.PlacementRejectionMessage)) yield break;
        if (!ManagementCheck(installedKitchen.TryCheckBasics(out string basicsError),
            "The actual placed workbench, sink, refrigerator and bin satisfy the kitchen check · " + basicsError)) yield break;
        if (!ManagementCheck(menuOffer.CatalogService.TryGetDefinition("salmorejo_cordobes", out var coldDish) &&
            installedKitchen.CanPrepare(coldDish, out _),
            "A cold dish can be prepared using the installed workbench")) yield break;
        if (!ManagementCheck(menuOffer.CatalogService.TryGetDefinition("croquetas_de_jamon", out var friedDish) &&
            !installedKitchen.CanPrepare(friedDish, out var fryerReason) && fryerReason.Contains("campana"),
            "A confirmed fryer and an extractor installed over the sink do not permit fried recipes")) yield break;
        if (!ManagementCheck(menuOffer.TryEvaluateDish("dish_merluza_plancha", menuOffer.CurrentMealService,
                BistroBuilderServiceMode.TableService, out var blockedDish, out _) &&
            (blockedDish.BlockFlags & BistroBuilderMenuOfferBlockFlags.MissingKitchenEquipment) != 0 &&
            !blockedDish.IsOrderable && blockedDish.RejectionMessage.Contains("plancha"),
            "The menu blocks a griddled dish with a specific equipment explanation")) yield break;
        if (!ManagementCheck(menuOffer.CatalogService.TryGetDefinition("gambas_al_ajillo", out var rangeDish) &&
            !installedKitchen.CanPrepare(rangeDish, out var rangeReason) && rangeReason.Contains("fogones"),
            "A stove recipe is blocked until a range is installed")) yield break;
        Vector3 rangePosition = center - Vector3.right * 1.22f - Vector3.forward;
        if (!ManagementCheck(Place(rangeItem, rangePosition, out var range) && registry.ContainsPlaceable(range),
            "The professional gas range can be installed in Cocina · " + interaction.PlacementRejectionMessage))
            yield break;
        yield return null;
        if (!ManagementCheck(installedKitchen.CanPrepare(rangeDish, out var rangeError),
            "Installing the range unlocks its recipe · " + rangeError)) yield break;
        yield return CaptureKitchenDetail(sceneCamera, range.transform.position, range.transform.forward,
            "08-fogones-en-la-cocina.png", 1.45f, .59f);
        var liveOffer = new List<BistroBuilderMenuOfferItemSnapshot>();
        if (!ManagementCheck(menuOffer.TryGetCurrentOffer(BistroBuilderServiceMode.TableService, false, liveOffer, out string offerError) &&
            liveOffer.Any(item => item.Course != BistroBuilderDishCourse.Beverage) &&
            liveOffer.All(item => menuOffer.CatalogService.TryGetDefinition(item.DishId, out var dish) &&
                installedKitchen.CanPrepare(dish, out _)),
            "The current tabletop offer contains only dishes supported by the installed equipment · " + offerError))
            yield break;
        cameraController.SetTargetState(new BistroBuilderCameraNavigationState(center + Vector3.up * .8f, previousView.Yaw, 61f, 6.8f), true);
        yield return new WaitForSecondsRealtime(2.4f);
        yield return Capture("06-cocina-con-equipos-anclados.png");
        cameraController.SetTargetState(previousView, true);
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
        var restoredCoffee = placed.SingleOrDefault(item => item.ItemDefinition == coffeeItem);
        var restoredSink = placed.SingleOrDefault(item => item.ItemDefinition == sinkItem);
        var restoredHood = placed.SingleOrDefault(item => item.ItemDefinition == industrialHood);
        var restoredFridge = placed.SingleOrDefault(item => item.ItemDefinition == fridgeItem);
        var restoredRange = placed.SingleOrDefault(item => item.ItemDefinition == rangeItem);
        if (!ManagementCheck(saves.LastResult?.Succeeded == true && restoredCoffee && restoredSink && restoredHood && restoredFridge &&
            restoredRange && Vector3.Distance(restoredRange.transform.position, rangePosition) < .02f &&
            Vector3.Distance(restoredFridge.transform.position, fridgePosition) < .02f &&
            restoredCoffee.transform.GetChild(0).position.y > .8f &&
            roomMounts.HasWallSupport(sinkItem, restoredSink.transform.position, restoredSink.transform.rotation) &&
            roomMounts.HasWallSupport(industrialHood, restoredHood.transform.position, restoredHood.transform.rotation) &&
            restoredFryer && restoredTable &&
            restoredFryer.GetComponentInChildren<BBFreidora01Controls>() && restoredTable.GetComponentInChildren<BBMesaTrabajo01Drawers>() &&
            Mathf.Abs(restoredFryer.transform.GetChild(0).position.y - restoredTable.transform.position.y - tableItem.HeightCentimeters * .01f) < .02f,
            "Loading restores the refrigerator, worktop equipment and both wall-mounted items")) yield break;
        if (!ManagementCheck(serviceState.TryOpenService(out string openingError) && serviceState.AcceptsNewCustomers,
            "The restored kitchen opens with all four basics and food it can prepare · " + openingError)) yield break;
        serviceState.TryCloseServiceImmediately();

        report.phase = "Discarding furniture, finishes and a pending placement from the visible editor";
        if (!ManagementCheck(interaction.TryEnterEditMode(), "The saved restaurant can enter renovation again")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        var documents = FindFirstObjectByType<BistroBuilderEditDocumentRuntimeService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var deletion = FindFirstObjectByType<RestaurantPlaceableDeletionService>();
        var committedArchitecture = documents.GetCommittedSnapshot().ComputeFingerprint();
        var originalDraft = runtime.Session.Draft.ComputeFingerprint();
        var originalFinance = finance.CreateSnapshot();
        var originalCount = registry.RegisteredPlaceableCount;
        var rangeInstanceId = restoredRange.InstanceId;
        if (!ManagementCheck(tool.TryApplyWorkshopSurface("wall", "finish.wall.limewash", out error) &&
            runtime.Session.Draft.ComputeFingerprint() != originalDraft &&
            deletion.TryDelete(restoredRange, out _) && !registry.TryGetByInstanceId(rangeInstanceId, out _),
            "A finish change and furniture removal are pending together · " + error)) yield break;
        if (!ManagementCheck(tool.TryUndo(out error) && registry.TryGetByInstanceId(rangeInstanceId, out _) &&
            tool.TryRedo(out error) && !registry.TryGetByInstanceId(rangeInstanceId, out _),
            "Construction history controls keep the shared furniture and architecture chronology · " + error)) yield break;
        if (!ManagementCheck(runtime.TryReview(out _) && interaction.TryBeginPlaceableCreation(binItem),
            "The mixed renovation can be discarded even after review and with an unplaced preview")) yield break;
        if (!PressInterface("EditOptions")) yield break;
        yield return new WaitForEndOfFrame();
        if (!ManagementCheck(renovation.HasPendingChanges && FindButton("EditDiscard")?.IsInteractable() == true,
            "The live Actions menu enables Discard immediately after an edit")) yield break;
        if (!PressInterface("EditDiscard")) yield break;
        yield return new WaitForSecondsRealtime(.18f);
        var confirmDiscard = FindButton("EditV2Secondary");
        if (!ManagementCheck(confirmDiscard && renovation.HasPendingChanges &&
            confirmDiscard.transform.Find("Label").GetComponent<TMP_Text>().text == "Sí, descartar",
            "Descartar reforma opens an explicit confirmation before rolling back")) yield break;
        yield return Capture("09-confirmacion-descartar-reforma.png");
        if (finished || !PressInterface("EditV2Secondary")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        var finalFinance = finance.CreateSnapshot();
        if (!ManagementCheck(!renovation.HasPendingChanges && !creation.HasActiveCreation && !runtime.IsDirty &&
            renovation.IsActive && runtime.Session.Draft.ComputeFingerprint() == originalDraft &&
            documents.GetCommittedSnapshot().ComputeFingerprint() == committedArchitecture &&
            registry.RegisteredPlaceableCount == originalCount && registry.TryGetByInstanceId(rangeInstanceId, out var keptRange) &&
            Vector3.Distance(keptRange.transform.position, rangePosition) < .02f &&
            finalFinance.currentBalanceCents == originalFinance.currentBalanceCents &&
            finalFinance.transactions.Count == originalFinance.transactions.Count && !FindButton("EditV2Secondary"),
            "Confirming Discard restores the furnishings, finishes and ledger and clears the preview · " + renovation.LastError)) yield break;
        var opening = FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
        if (!PressInterface("EditorialReturnToGame")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!ManagementCheck(opening.Phase == BistroBuilderNewGamePhase.Briefing,
            "With the complete legal kitchen, Validar y continuar advances to the opening briefing · " +
            FindFirstObjectByType<BistroBuilderUiShell>()?.InitialDesignRejection)) yield break;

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

    private IEnumerator CaptureKitchenDetail(Camera source, Vector3 center, Vector3 front,
        string filename, float distance, float focusHeight)
    {
        yield return new WaitForEndOfFrame();
        const int width = 1680, height = 1050;
        var detail = new GameObject("Camera_KitchenDeliveries").AddComponent<Camera>();
        try
        {
            detail.CopyFrom(source);
            detail.enabled = false;
            detail.rect = new Rect(0, 0, 1, 1);
            detail.aspect = width / (float)height;
            detail.orthographic = false;
            detail.nearClipPlane = .05f;
            detail.fieldOfView = 59f;
            Vector3 right = Vector3.Cross(Vector3.up, front);
            Vector3 eye = center + front * distance + right * .35f + Vector3.up * 1.58f;
            Vector3 focus = center + Vector3.up * focusHeight;
            detail.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
            SaveDetailedCloseUp(detail, source, width, height, filename);
        }
        finally
        {
            Destroy(detail.gameObject);
        }
    }
}
