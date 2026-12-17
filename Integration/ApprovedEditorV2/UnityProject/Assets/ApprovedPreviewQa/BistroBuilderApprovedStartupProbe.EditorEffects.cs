using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckEditorEffectsFromIvory()
    {
        report.phase = "Testing construction and furniture effects through the normal editor";
        if (!PressInterface("EditWalls")) yield break;
        var tool = FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        var runtime = FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        var history = FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();
        var registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        yield return new WaitForSecondsRealtime(.35f);
        var effects = tool.ConstructionEffects;
        if (!ManagementCheck(effects != null && effects.Ready && effects.EffectsEnabled &&
            BistroBuilderConstructionEffects.Styles[effects.SelectedIndex].Code == "K" &&
            effects.PlaybackRate == 1, "K2 is active at normal speed after Ivory and Construir")) yield break;

        if (!PressInterface("EditorialConstructionEffects")) yield break;
        yield return new WaitForEndOfFrame();
        if (!ManagementCheck(BistroBuilderConstructionEffects.Styles.All(style => FindButton("Effect_" + style.Code) != null),
            "The normal effects selector exposes all six styles")) yield break;
        if (!PressInterface("Effect_E")) yield break;
        if (!ManagementCheck(BistroBuilderConstructionEffects.Styles[effects.SelectedIndex].Code == "E", "The real selector changes style")) yield break;
        if (!PressInterface("Effect_K")) yield break;
        var selectedLabel = FindButton("Effect_K").GetComponentInChildren<TMPro.TMP_Text>();
        var enabledLabel = FindButton("EffectsEnabled").GetComponentInChildren<TMPro.TMP_Text>();
        if (!ManagementCheck(selectedLabel.color == BistroBuilderEditorEditorialArt.Paper &&
            enabledLabel.color == BistroBuilderEditorEditorialArt.Paper,
            "Active style and toggle use the light text of the approved editorial palette")) yield break;
        yield return Capture("construir-selector-efectos.png");
        if (finished || !PressInterface("EditorialConstructionEffects")) yield break;

        var bounds = registry.RegisteredPlaceables.Where(item => item != null)
            .SelectMany(item => item.GetComponentsInChildren<MeshRenderer>())
            .Where(renderer => renderer.enabled).Select(renderer => renderer.bounds).ToArray();
        var camera = tool.InteractionCamera;
        Rect viewport = camera.pixelRect;
        viewport.xMin += 45;
        viewport.xMax -= 45;
        viewport.yMin += 85;
        viewport.yMax -= 55;
        Vector2 start = default;
        bool found = false;
        for (int x = -9; x <= 7 && !found; x++)
        for (int z = -9; z <= 7 && !found; z++)
        {
            var candidate = new Bounds(new Vector3(x + 1.5f, 1.25f, z + 1.5f), new Vector3(3.2f, 2.5f, 3.2f));
            if (bounds.Any(b => b.Intersects(candidate))) continue;
            if (!viewport.Contains(camera.WorldToScreenPoint(new Vector3(x, 0, z))) ||
                !viewport.Contains(camera.WorldToScreenPoint(new Vector3(x + 3, 0, z))) ||
                !viewport.Contains(camera.WorldToScreenPoint(new Vector3(x + 3, 0, z + 3)))) continue;
            var point = new Vector2(x, z);
            if (!tool.TryPreviewRoomAtPlanPoints(point, point + Vector2.one * 3, "zone.dining", out _)) continue;
            start = point;
            found = true;
        }
        tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);
        if (!ManagementCheck(found, "Visible unobstructed floor for a real wall and room gesture")) yield break;

        var mouse = InputSystem.AddDevice<Mouse>();
        mouse.MakeCurrent();
        void Pointer(Vector2 position, bool pressed) => InputSystem.QueueStateEvent(mouse,
            new MouseState { position = position, buttons = (ushort)(pressed ? 1 : 0) });
        try
        {
            foreach (bool room in new[] { false, true })
            {
                string kind = room ? "habitacion" : "pared";
                if (!PressInterface(room ? "Tool_room" : "Tool_wall-interior")) yield break;
                yield return null;
                Vector2 a = camera.WorldToScreenPoint(new Vector3(start.x, 0, start.y));
                Vector2 b = camera.WorldToScreenPoint(new Vector3(start.x + 3, 0, start.y + (room ? 3 : 0)));
                int walls = runtime.Session.Draft.walls.Count;
                int undo = history.UndoCount;
                Pointer(a, false); yield return null;
                Pointer(a, true); yield return null;
                for (int sample = 1; sample <= 10; sample++)
                {
                    Pointer(Vector2.Lerp(a, b, sample / 10f), true);
                    yield return null;
                }
                if (!ManagementCheck(tool.HasActiveGesture && effects.ActiveVisualCount > 0, "K2 draws the actual " + kind + " preview")) yield break;
                yield return Capture("k2-" + kind + "-trazado.png");
                if (finished) yield break;
                Pointer(b, false); yield return null;
                if (room)
                {
                    if (!ManagementCheck(tool.IsRoomPurposePending && history.UndoCount == undo &&
                        FindButton("RoomPurpose_zone.kitchen") != null &&
                        FindButton("RoomPurpose_zone.bathroom.men") != null &&
                        FindButton("RoomPurpose_zone.bathroom.women") != null,
                        "A closed room asks for its use before mutating history")) yield break;
                    if (!PressInterface("RoomPurpose_zone.kitchen")) yield break;
                }
                if (!ManagementCheck(effects.IsPlaying && !effects.IsDemo && effects.HiddenRendererCount > 0 &&
                    runtime.Session.Draft.walls.Count > walls && history.UndoCount == undo + 1,
                    "K2 animates the committed " + kind + " immediately with one history entry")) yield break;
                while (effects.IsPlaying && effects.Progress < .28f) yield return null;
                yield return Capture("k2-" + kind + "-confirmacion.png");
                if (finished) yield break;
                while (effects.IsPlaying) yield return null;
                if (room)
                {
                    var roomCatalog = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
                    var zone = runtime.Session.Draft.zones.FirstOrDefault(z => z.bindToRoom && z.zoneDefinitionId == BistroBuilderRoomUses.Kitchen);
                    if (!ManagementCheck(zone != null && zone.roomIds.Count == 1, "The selected kitchen is stored with its enclosed room ID")) yield break;
                    var center = new Vector3(start.x + 1.5f, 0, start.y + 1.5f);
                    if (!ManagementCheck(tool.TryOpenRoomAtSurface(new Ray(center + Vector3.up * 10, Vector3.down)),
                        "Clicking the kitchen floor opens its edit context")) yield break;
                    if (!ManagementCheck(roomCatalog.ContextRoomId == zone.roomIds[0] &&
                        roomCatalog.GalleryResults.Count > 0 &&
                        roomCatalog.GalleryResults.All(definition => (definition.AllowedRoomUses & BistroBuilderRoomUse.Kitchen) != 0),
                        "The room context opens the filtered kitchen catalog")) yield break;
                    yield return null;
                    if (!PressInterface("RoomContextSurfaces")) yield break;
                    if (!ManagementCheck(!tool.TryGetWorkshopSurface("floor", "finish.floor.default", out _, out _, out _, out _) &&
                        tool.TryGetWorkshopSurface("floor", "finish.floor.pearlstone", out _, out _, out _, out _),
                        "The contextual workshop allows kitchen floor finishes and rejects a salon finish")) yield break;
                }
                if (!ManagementCheck(effects.HiddenRendererCount == 0 && effects.ActiveVisualCount == 0 &&
                    history.TryUndo(out _) && runtime.Session.Draft.walls.Count == walls,
                    "K2 returns control to the real geometry and undo restores the " + kind + " draft")) yield break;
            }
        }
        finally { InputSystem.RemoveDevice(mouse); }

        if (!PressInterface("EditBuild")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        var catalog = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var item = catalog.GalleryResults.First(definition => definition.Category == RestaurantPlaceableItemCategory.Seating);
        if (!ManagementCheck(interaction.TryBeginPlaceableCreation(item), "The normal placement controller starts a chair preview")) yield break;
        interaction.TryPreviewActivePlacementAtWorldPose(new Vector3(start.x + 1, 0, start.y + 1), Quaternion.identity, out _, out _);
        yield return new WaitForSecondsRealtime(.18f);
        var proxy = FindFirstObjectByType<BistroBuilderFurniturePreviewProxyRenderer>();
        var provisional = FindFirstObjectByType<RestaurantPlaceableCreationService>().ActiveProvisionalPlaceable;
        if (!ManagementCheck(provisional != null && proxy != null && proxy.HasRenderablePreviewFor(provisional) &&
            proxy.SubmittedDrawsLastFrame > 0, "Colocar draws the original furniture mesh using its lifted placement proxy")) yield break;
        yield return Capture("colocar-silla.png");
        if (finished || !ManagementCheck(interaction.CancelActivePlacement(), "Furniture preview cancels through the normal controller")) yield break;

        if (!PressInterface("EditSelect")) yield break;
        yield return null;
        var chair = registry.RegisteredPlaceables.First(placed => placed.ItemDefinition?.Category == RestaurantPlaceableItemCategory.Seating &&
            viewport.Contains(camera.WorldToScreenPoint(placed.transform.position)));
        if (!ManagementCheck(interaction.TrySelectPlaceable(chair), "The canonical selection accepts a visible chair")) yield break;
        yield return new WaitForSecondsRealtime(.28f);
        var envelope = FindFirstObjectByType<BistroBuilderEditorV2SelectionEnvelope>();
        if (!ManagementCheck(envelope != null && envelope.IsRendered(chair.transform), "The K5 silhouette renders on the selected chair")) yield break;
        var shift = envelope.CurrentMicroShift;
        yield return new WaitForSecondsRealtime(.18f);
        if (!ManagementCheck(envelope.IsRendered(chair.transform) && (shift - envelope.CurrentMicroShift).sqrMagnitude > .0001f,
            "K5 has the original subtle motion")) yield break;
        yield return Capture("seleccion-silla-k5.png");
        interaction.ClearSelection();
    }
}
