using System;
using System.Collections.Generic;
using UnityEngine;

namespace BistroBuilder.FurnitureFinishes
{
    public static class FurnitureFinishMaterialProperties
    {
        public static string ColorProperty(Material material)
        {
            if (material == null) return null;
            foreach (string name in new[] { "_BaseColor", "_Color", "baseColorFactor", "_BaseColorFactor" })
                if (material.HasProperty(name)) return name;
            return null;
        }
        public static Color ReadColor(Material material)
        { string property = ColorProperty(material); return property != null ? material.GetColor(property) : Color.white; }
        public static Texture ReadTexture(Material material)
        { return material == null ? null : material.HasProperty("baseColorTexture") ? material.GetTexture("baseColorTexture") : material.mainTexture; }
    }
    [Serializable]
    public sealed class FurnitureFinishSelection
    {
        public string zoneId = "";
        public string finishId = "";
        public FurnitureFinishSelection(string zone, string finish) { zoneId = zone; finishId = finish; }
    }

    /// <summary>Only stable content IDs, shared by drafts, history and Structure persistence.</summary>
    [Serializable]
    public sealed class FurnitureFinishConfiguration
    {
        public string variantId = "";
        public List<FurnitureFinishSelection> overrides = new List<FurnitureFinishSelection>();
        public FurnitureFinishConfiguration Clone()
        {
            var copy = new FurnitureFinishConfiguration { variantId = variantId };
            foreach (var entry in overrides ?? new List<FurnitureFinishSelection>())
                if (entry != null) copy.overrides.Add(new FurnitureFinishSelection(entry.zoneId, entry.finishId));
            return copy;
        }
        public string Key => (variantId ?? "") + "|" + string.Join(";", (overrides ?? new List<FurnitureFinishSelection>())
            .ConvertAll(e => e == null ? "?" : e.zoneId + "=" + e.finishId).ToArray());
        public FurnitureFinishConfiguration Normalized(FurnitureFinishProfile profile)
        {
            var state = Clone();
            state.overrides.RemoveAll(e => profile.FindVariant(variantId)?.FindFinish(e.zoneId)?.FinishId == e.finishId);
            state.overrides.Sort((a,b) => string.CompareOrdinal(a.zoneId,b.zoneId));
            return state;
        }
        public static FurnitureFinishConfiguration Default(FurnitureFinishProfile profile) =>
            new FurnitureFinishConfiguration { variantId = profile != null ? profile.DefaultVariantId : "" };

        public FurnitureFinishDefinition Resolve(FurnitureFinishProfile profile, string zoneId)
        {
            foreach (var entry in overrides ?? new List<FurnitureFinishSelection>())
                if (entry != null && entry.zoneId == zoneId) return profile.FindFinish(entry.finishId);
            return profile.FindVariant(variantId)?.FindFinish(zoneId);
        }

        public bool Validate(FurnitureFinishProfile profile, out string error)
        {
            error = "";
            if (profile == null || profile.FindVariant(variantId) == null)
            { error = "La variante no pertenece a este mueble."; return false; }
            var seen = new HashSet<string>();
            foreach (var entry in overrides ?? new List<FurnitureFinishSelection>())
            {
                var zone = entry != null ? profile.FindZone(entry.zoneId) : null;
                var finish = entry != null ? profile.FindFinish(entry.finishId) : null;
                if (zone == null || finish == null || finish.Material == null || !seen.Add(entry.zoneId) || !zone.AllowsFinish(finish))
                { error = "Acabado incompatible o zona de mobiliario desconocida."; return false; }
            }
            foreach (var zone in profile.Zones)
                if (zone == null || Resolve(profile, zone.Id)?.Material == null)
                { error = "El acabado contiene referencias incompletas."; return false; }
            return true;
        }

        /// <summary>Preflight every binding before writing any renderer. Never edits a shared Material.</summary>
        public bool TryApply(GameObject instance, FurnitureFinishProfile profile, out string error)
        {
            if (!Validate(profile, out error) || instance == null) return false;
            var changes = new Dictionary<Renderer, Material[]>();
            foreach (var zone in profile.Zones)
                foreach (var slot in zone.Slots)
                {
                    var node = string.IsNullOrEmpty(slot.RendererPath) ? instance.transform : instance.transform.Find(slot.RendererPath);
                    var renderer = node != null ? node.GetComponent<Renderer>() : null;
                    if (renderer == null || slot.MaterialIndex < 0 || slot.MaterialIndex >= renderer.sharedMaterials.Length)
                    { error = "No se encuentra la superficie publicada del mueble."; return false; }
                    if (!changes.TryGetValue(renderer, out var materials)) changes[renderer] = materials = renderer.sharedMaterials;
                    materials[slot.MaterialIndex] = Resolve(profile, zone.Id).Material;
                }
            foreach (var entry in changes) entry.Key.sharedMaterials = entry.Value;
            return true;
        }
    }
}
