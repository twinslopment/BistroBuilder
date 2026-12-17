using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BistroBuilder.FurnitureFinishes;
using UnityEngine;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckDiningTables()
    {
        report.phase = "New dining tables in the live catalog";
        var panel = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var gallery = FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None).First(view => view.OwnsPresentation);
        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        var creation = FindFirstObjectByType<RestaurantPlaceableCreationService>();
        var registry = FindFirstObjectByType<RestaurantTableRegistry>();
        var placeables = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        if (!PressInterface("EditBuild") || !PressInterface("Category_Mesas")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        var items = panel.GalleryResults.Where(item => item.ItemId.StartsWith("bb_table_meshy_")).ToArray();
        if (!ManagementCheck(items.Length == 7, "Seven new entries in Mesas, found " + items.Length)) yield break;
        yield return Capture("catalogo-mesas.png");
        Vector3 center = placeables.RegisteredPlaceables.First(p => p.GetComponent<RestaurantTable>()).transform.position;
        var slots = new List<RestaurantTableSeatSlot>();
        var commit = typeof(RestaurantEditInteractionController).GetMethod("CommitActivePlacement",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        int surfaces = 0;
        foreach (var item in items)
        {
            interaction.ClearSelection();
            var photo = BistroBuilderInspectorFinishPhotography.EditorialCatalogProduct(item, out _);
            if (!ManagementCheck(photo && photo.texture.name.StartsWith("Catalog studio ") && item.CatalogIcon,
                "Real table photography · " + item.DisplayName)) yield break;
            if (!ManagementCheck(interaction.TryBeginPlaceableCreation(item), "Start placement · " + item.DisplayName)) yield break;
            var instance = creation.ActiveProvisionalPlaceable;
            var table = instance.GetComponent<RestaurantTable>();
            var seating = instance.GetComponent<RestaurantTableSeatingConfiguration>();
            string issue = "";
            if (!ManagementCheck(table && seating && seating.ValidateConfiguration(out issue) &&
                seating.WriteCurrentSlots(slots) == table.Capacity && table.Capacity >= 2 &&
                table.CustomerApproachPoint && table.WaiterServicePoint &&
                Mathf.Abs(item.HeightCentimeters - 75f) < .05f && !item.EditableDefinition.CanResize,
                "Usable seating slot layout and fixed 75 cm height · " + item.DisplayName + " · " + issue)) yield break;

            var profile = item.FinishProfile;
            var state = FurnitureFinishConfiguration.Default(profile);
            var renderer = instance.GetComponentInChildren<MeshRenderer>();
            var original = renderer.sharedMaterials;
            if (item.HasFixedOriginalAppearance)
            {
                if (!ManagementCheck(profile.Variants.Count == 1, "Original stone is the only finish")) yield break;
            }
            else
            {
                if (!ManagementCheck(profile.Variants.Count == 4 && profile.Variants.All(v => v.Thumbnail),
                    "Four finishes with thumbnails · " + item.DisplayName)) yield break;
                int tint = 1;
                foreach (var zone in profile.Zones)
                {
                    int slot = zone.Slots[0].MaterialIndex;
                    var before = renderer.sharedMaterials;
                    var selected = profile.Variants[tint++].FindFinish(zone.Id);
                    state.overrides.Add(new FurnitureFinishSelection(zone.Id, selected.FinishId));
                    bool set = interaction.TrySetInspectorFinish(item, instance, state);
                    var after = renderer.sharedMaterials;
                    if (!ManagementCheck(set && after[slot] == selected.Material && after[slot] != original[slot] &&
                        after.Where((material, index) => index != slot).SequenceEqual(before.Where((material, index) => index != slot)),
                        "Isolated finish change · " + item.DisplayName + " · " + zone.DisplayName)) yield break;
                    surfaces++;
                }
            }

            bool found = false;
            for (int x = -6; x <= 6 && !found; x++)
            for (int z = -6; z <= 6 && !found; z++)
            {
                var position = center + new Vector3(x * 1.12f, 0, z * 1.12f);
                if (!interaction.TryPreviewActivePlacementAtWorldPose(position, Quaternion.identity, out var validation, out _) ||
                    !validation.IsValid) continue;
                found = true;
            }
            if (found) commit.Invoke(interaction, null);
            if (!ManagementCheck(found && !creation.HasActiveCreation, "Commit purchased table · " + item.DisplayName)) yield break;
            yield return null;
            if (!ManagementCheck(registry.TryGetTableById(table.TableId, out var registered) && registered == table &&
                Mathf.Abs(instance.transform.position.y - center.y) < .02f &&
                (item.HasFixedOriginalAppearance || BistroBuilderFurnitureFinishEditing.Read(instance).Key == state.Normalized(profile).Key),
                "Functional table registry and finish after purchase · " + item.DisplayName)) yield break;
            if (!ManagementCheck(interaction.TryUndoLastPlacement(), "Undo table purchase · " + item.DisplayName)) yield break;
            yield return null;
        }
        if (!ManagementCheck(surfaces == 8, "Eight editable surfaces on six tables")) yield break;
        interaction.ClearSelection();
        var industrial = items.First(item => item.ItemId.EndsWith("mesamaderaacerorectangular"));
        gallery.GetComponent<RestaurantPlaceableInspectorPanel>().ShowForDefinition(industrial);
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("EditorialStyle")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        for (int i = 0; i < 2; i++)
        {
            if (!PressInterface("Material_" + i)) yield break;
            yield return new WaitForSecondsRealtime(.15f);
            var zone = industrial.FinishProfile.Zones[i];
            var finish = industrial.FinishProfile.Variants[i+1].FindFinish(zone.Id);
            if (!PressInterface("Finish_" + finish.FinishId)) yield break;
            yield return new WaitForSecondsRealtime(.2f);
        }
        if (!ManagementCheck(interaction.GetInspectorFinish(industrial).overrides.Count == 2,
            "Inspector retains individual top and steel frame finishes")) yield break;
        yield return Capture("mesa-acero-acabados.png");
    }
}

