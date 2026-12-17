using System.Collections.Generic;
using UnityEngine;

/// <summary>Frames identify real wall openings. Door passages remain unobstructed.</summary>
public static class BistroBuilderOpeningVisuals
{
    public static void Build(Transform parent, BistroBuilderWallRecord wall,
        IReadOnlyList<BistroBuilderOpeningRecord> openings, Material material)
    {
        var kit = BistroBuilderConstructionAssetKit.Load();
        foreach (var opening in openings)
        {
            bool window = opening.openingType == "window";
            GameObject prefab = null;
            Vector3 nominalSize = Vector3.one;
            bool authored = kit != null && !string.IsNullOrEmpty(opening.fillDefinitionId) &&
                opening.fillDefinitionId != opening.openingType &&
                kit.TryResolveOpening(opening.openingType, opening.fillDefinitionId, out prefab, out nominalSize);
            if (!authored && kit != null)
                kit.TryResolveOpening(opening.openingType, opening.openingType, out prefab, out nominalSize);
            if (prefab != null)
            {
                var fill = Object.Instantiate(prefab, parent, false);
                fill.transform.localPosition = new Vector3(wall.Length * opening.axisPosition01, opening.bottomElevation, 0);
                fill.transform.localScale = new Vector3(opening.width / nominalSize.x, opening.height / nominalSize.y,
                    authored ? 1f : Mathf.Max(1f, wall.thickness / nominalSize.z));
                if (opening.flipped) fill.transform.localRotation = Quaternion.Euler(0,180,0);
                continue;
            }
            float center = wall.Length * opening.axisPosition01;
            float left = center - opening.width * 0.5f;
            float right = center + opening.width * 0.5f;
            float bottom = opening.bottomElevation;
            float top = bottom + opening.height;
            float depth = wall.thickness + 0.04f;
            const float trim = 0.045f;
            Part(parent, "Jamba", new Vector3(left,bottom+opening.height/2,0), new Vector3(trim,opening.height,depth), material);
            Part(parent, "Jamba", new Vector3(right,bottom+opening.height/2,0), new Vector3(trim,opening.height,depth), material);
            Part(parent, "Dintel", new Vector3(center,top,0), new Vector3(opening.width+trim,trim,depth), material);
            if (opening.openingType == "window")
            {
                Part(parent, "Alféizar", new Vector3(center,bottom,0), new Vector3(opening.width+trim,trim,depth+0.08f), material);
                Part(parent, "Montante", new Vector3(center,bottom+opening.height/2,0), new Vector3(trim,opening.height,trim), material);
            }
        }
    }
    private static void Part(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
        go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = size;
        var collider = go.GetComponent<Collider>(); collider.enabled = false;
        if (Application.isPlaying) Object.Destroy(collider); else Object.DestroyImmediate(collider);
        go.GetComponent<Renderer>().sharedMaterial = material;
    }
}
