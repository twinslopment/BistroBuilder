using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static BistroBuilderWorkshopUI;

public sealed partial class RestaurantArchitectureCatalogPanel
{
    private RectTransform doorVariants;
    private readonly List<(string id, Button button)> doorVariantButtons = new();

    public void SelectPublishedDoor(string definitionId)
    {
        if (tool == null || !tool.SelectDoorAsset(definitionId)) return;
        selected = Array.Find(WallEntries, entry => entry.Mode == BistroBuilderConstructionRuntimeMode.Door);
        traceOpen = true;
        traceBody.gameObject.SetActive(true);
        notice = null;
        nextRefresh = 0;
        RefreshDoorVariants();
    }

    private void BuildDoorVariants()
    {
        doorVariants = Node("DoorVariants", traceBody);
        var heading = Text("DoorVariantsTitle", doorVariants, "Modelos de puerta", 12, true);
        At(heading.rectTransform, 0, 0, 428, 22);
        AddDoorVariant("door", "Predeterminada");
        var kit = BistroBuilderConstructionAssetKit.Load();
        if (kit != null)
            foreach (var door in kit.OpeningAssets)
                if (door != null && door.prefab && !string.IsNullOrEmpty(door.bathroomCatalogName))
                    AddDoorVariant(door.definitionId, door.bathroomCatalogName);
        Height(doorVariants, 24 + Mathf.CeilToInt(doorVariantButtons.Count / 3f) * 32);
        doorVariants.gameObject.SetActive(false);
    }

    private void AddDoorVariant(string definitionId, string caption)
    {
        int index = doorVariantButtons.Count;
        var button = Button("DoorVariant_" + definitionId, doorVariants, caption, () => SelectPublishedDoor(definitionId));
        At((RectTransform)button.transform, (index % 3) * 144, 24 + (index / 3) * 32, 137, 28);
        doorVariantButtons.Add((definitionId, button));
    }

    private void RefreshDoorVariants()
    {
        if (doorVariants == null) return;
        bool visible = tool.Mode == BistroBuilderConstructionRuntimeMode.Door;
        doorVariants.gameObject.SetActive(visible);
        if (visible)
            foreach (var (id, button) in doorVariantButtons)
                State(button, tool.DoorAssetId == id);
    }
}
