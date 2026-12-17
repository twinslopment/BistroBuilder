using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BistroBuilder.ConstructionAuthoring;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckEditorPolish()
    {
        report.phase = "checking same-family placement after right click and the readable toolbar";
        var catalog = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        if (!PressInterface("Category_Asientos")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        var cards = FindObjectsByType<RestaurantPlaceableCatalogItemView>(FindObjectsSortMode.None)
            .Where(item => item.GetComponent<BistroBuilderGalleryVivaCard>()?.Button?.IsInteractable() == true)
            .OrderBy(item => ((RectTransform)item.transform).anchoredPosition.y * -1)
            .ThenBy(item => ((RectTransform)item.transform).anchoredPosition.x).Take(3).ToArray();
        if (!ManagementCheck(cards.Length == 3 && cards.Select(card => card.Definition.ItemId).Distinct().Count() == 3,
                "The first gallery row contains distinct seating items")) yield break;

        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            var first = cards[0].Definition;
            var second = cards[1].Definition;
            var last = cards[2].Definition;
            if (!Click(cards[0].GetComponent<Button>(), out string error)) { Finish(false, error); yield break; }
            yield return null;
            if (!ManagementCheck(interaction.IsPlacingCatalogItem(first), "The first real card starts placement")) yield break;
            yield return RightClickWorld(mouse);
            if (!ManagementCheck(!interaction.HasActivePlacement, "Right click cancels the real provisional without leaving a live transaction")) yield break;
            if (!Click(cards[1].GetComponent<Button>(), out error)) { Finish(false, error); yield break; }
            yield return null;
            if (!ManagementCheck(interaction.IsPlacingCatalogItem(second), "Another chair or stool in the same family starts immediately after cancellation")) yield break;
            if (!Click(cards[2].GetComponent<Button>(), out error)) { Finish(false, error); yield break; }
            yield return null;
            if (!ManagementCheck(interaction.IsPlacingCatalogItem(last), "A different card safely exchanges an unconfirmed purchase")) yield break;
            yield return RightClickWorld(mouse);
            yield return new WaitForSecondsRealtime(.2f);
        }
        finally { InputSystem.RemoveDevice(mouse); }

        var inspectorAdd = FindButton("EditorialAdd");
        var tools = GameObject.Find("Barra de herramientas").transform;
        var fade = (RectTransform)tools.Find("IvorySceneFade");
        var corners = new Vector3[4];
        bool inInspector = inspectorAdd != null;
        if (inspectorAdd != null)
        {
            ((RectTransform)inspectorAdd.transform).GetWorldCorners(corners);
            float addX = RectTransformUtility.WorldToScreenPoint(null, corners[0]).x;
            fade.GetWorldCorners(corners);
            inInspector &= RectTransformUtility.WorldToScreenPoint(null, corners[2]).x <= addX + .5f;
        }
        if (!ManagementCheck(inInspector && !fade.GetComponent<Graphic>().raycastTarget, "The scene fade leaves the inspector Add button clear")) yield break;
        if (!ManagementCheck(FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .All(input => input.name != "EditorialPosition1"),
                "No editable height field is authored for the editorial inspector")) yield break;
        var worktable = FindFirstObjectByType<RestaurantPlaceableCatalogService>().AvailableItems
            .FirstOrDefault(item => item.Prefab != null && item.Prefab.GetComponent<RestaurantTable>() != null &&
                interaction.CanConfigureInspectorDimensions(item));
        if (!ManagementCheck(worktable != null &&
            !interaction.TrySetInspectorDimensions(worktable, null, worktable.DimensionsCentimeters + Vector3.up * 12),
            "Changing a table's height is rejected by the placement authority")) yield break;
        yield return Capture("editor-inspector-sin-velo.png");

        if (!PressInterface("Category_Baño")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        var doors = GameObject.Find("BathroomDoors").GetComponentsInChildren<Button>();
        if (!ManagementCheck(doors.Length == 4 && doors.All(button => button.transform.Find("DoorPlaque/Door") != null &&
                  button.transform.Find("Caption")?.GetComponent<TMP_Text>().text.Length > 0),
                "All four bathroom doors present compact named plaques")) yield break;
        yield return Capture("editor-puertas-bano.png");
        if (!Click(doors[0], out var doorError)) { Finish(false, doorError); yield break; }
        var tool = FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        if (!ManagementCheck(tool.Mode == BistroBuilderConstructionRuntimeMode.Door &&
                doors[0].name == "BathroomDoor_" + tool.DoorAssetId,
                "Door plaques open the matching real construction asset")) yield break;

        var items = FindFirstObjectByType<RestaurantPlaceableCatalogService>().AvailableItems;
        var fixedItems = items.Where(item => item.HasFixedOriginalAppearance).ToArray();
        var profileAssets = fixedItems.Select(item => item.FinishProfile.FindVariant(item.FinishProfile.DefaultVariantId)
            .FindFinish(item.FinishProfile.Zones[0].Id).Material).ToArray();
        if (!ManagementCheck(fixedItems.Count(item => item.OriginalAppearance == BistroBuilderOriginalAppearance.Textured &&
                 item.CatalogSubcategory == "storage" && item.AllowedRoomUses == (BistroBuilderRoomUse.Dining | BistroBuilderRoomUse.Bar)) == 2 &&
                 fixedItems.Count(item => item.OriginalAppearance == BistroBuilderOriginalAppearance.Mirror) == 1 &&
                 profileAssets.All(material => material != null && material.GetTexture("_BaseMap") != null),
                 "Wine coolers are auxiliary storage and all three models retain fixed original materials")) yield break;
        if (!ManagementCheck(items.Count(item => item.Prefab != null && item.Prefab.GetComponent<BistroBuilderBarSeatBinding>() != null) > 0 &&
                  items.Any(item => item.Prefab != null && item.Prefab.GetComponent<BistroBuilderBarPlaceableBinding>() != null),
                  "The actual catalog publishes bar-only stools and compatible native bar counters")) yield break;

        yield return CheckAdjacentRoomAndFinishes(tool);
    }

    private IEnumerator RightClickWorld(Mouse mouse)
    {
        Vector2 point = Camera.main.pixelRect.center;
        mouse.MakeCurrent();
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 2 });
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        yield return null;
    }

    private IEnumerator CheckAdjacentRoomAndFinishes(BistroBuilderConstructionAuthoringRuntimeTool tool)
    {
        report.phase = "checking attached rooms and separate surfaces";
        var runtime = FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        if (!runtime.HasSession) tool.TryPreviewRoomAtPlanPoints(Vector2.zero, Vector2.one * 2, "zone.dining", out _);
        var session = runtime.Session;
        if (!ManagementCheck(session != null && session.PremisesBoundaryWalls.Count == 4, "The approved scene exposes its structural perimeter")) yield break;
        tool.CancelCurrentGesture();
        var boundary = session.PremisesBoundaryWalls.Select(wall => wall.axisStart).ToArray();
        var low = new Vector2(boundary.Min(point => point.x), boundary.Min(point => point.y));
        var high = new Vector2(boundary.Max(point => point.x), boundary.Max(point => point.y));
        string zone = "zone.dining";
        var tariffs = Resources.Load<BistroBuilderEditFinanceTariffTable>("BistroBuilder/Finance/BB_EditMode_PlaytestTariffs");
        var definitions = ConstructionCatalogAdapter.FromTariffs(tariffs);
        var model = session.PremisesBoundaryWalls[0].DeepClone();
        model.wallDefinitionId = "wall.default";
        model.wallId = BistroBuilderEditId.NewId();
        var queries = new ArchitectureQueryCache();
        queries.Refresh(session);

        var rejected = new ConstructionGesture();
        if (!ManagementCheck(rejected.BeginRectangle(session, queries, low + Vector2.one, model, definitions, zone, 1, out _) &&
            !rejected.Update(low - Vector2.one) && rejected.Diagnostic == ConstructionGesture.RoomOutsidePremises,
            "An oversized room is rejected before changing the draft")) yield break;
        var corners = new[] {(low, Vector2.one), (high, -Vector2.one),
            (new Vector2(low.x, high.y), new Vector2(1,-1)), (new Vector2(high.x, low.y), new Vector2(-1,1))};
        BistroBuilderRoomProjection room = null;
        foreach (var (corner, inward) in corners)
        {
            var gesture = new ConstructionGesture();
            int wallCount = session.Draft.walls.Count;
            if (!gesture.BeginRectangle(session, queries, corner + inward * .14f, model, definitions, zone, 1, out _) ||
                !gesture.Update(corner + inward * 2.3f) ||
                !gesture.Confirm(runtime.TryExecute, out _)) continue;
            var center = corner + inward * 1.15f;
            room = session.RoomProjections.FirstOrDefault(candidate => candidate.area < 6 &&
                BistroBuilderRoomIdentityReconciler.PointInPolygon(center, candidate.boundary));
            if (room != null && session.Draft.walls.Count == wallCount + 2) break;
            room = null;
            runtime.TryUndo(out _);
            queries.Refresh(session);
        }
        if (!ManagementCheck(room != null, "A room snaps into a real corner and reuses both facade walls without adding exterior walls")) yield break;
        yield return Capture("editor-habitacion-perimetro.png");
        if (!PressInterface("EditSurfaces")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("Room_" + room.room.roomId.Value)) yield break;
        yield return new WaitForSecondsRealtime(.18f);
        if (!ManagementCheck(tool.SelectedKind == EntityKind.Room && tool.SelectedId == room.room.roomId,
            "The live Superficies panel can target the new room")) yield break;
        var library = BistroBuilderSurfaceLibrary.Load();
        var roles = new[] { "floor", "wall", "skirting" };
        foreach (var role in roles)
        {
            var baseId = new BistroBuilderEditId(role + "_finish_premises");
            string before = UnityEngine.JsonUtility.ToJson(session.Draft.surfaces.Find(patch => patch.surfacePatchId == baseId));
            var globalMaterial = session.Draft.surfaces.Find(patch => patch.surfacePatchId == baseId)?.finishDefinitionId;
            var finish = library.ForRole(role).FirstOrDefault(item => item.SupportsRoom(BistroBuilderRoomUse.Dining) &&
                item.id != globalMaterial && item.material != null);
            string error = "";
            if (!ManagementCheck(finish != null && tool.TryApplyWorkshopSurface(role, finish.id, out error) &&
                     session.Draft.surfaces.Count(patch => patch.surfacePatchId.Value == role + "_finish_" + room.room.roomId.Value &&
                         patch.finishDefinitionId == finish.id) == 1 &&
                     UnityEngine.JsonUtility.ToJson(session.Draft.surfaces.Find(patch => patch.surfacePatchId == baseId)) == before,
                     "Applies " + role + " only to the selected room and preserves the premises finish " + error)) yield break;
        }
        yield return new WaitForSecondsRealtime(.35f);
        yield return Capture("editor-acabados-por-habitacion.png");
        if (finished) yield break;
        tool.TryCancelDraft(out _);
        PressInterface("EditBuild");
        yield return new WaitForSecondsRealtime(.25f);
    }
}
