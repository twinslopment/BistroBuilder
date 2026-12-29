using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hace aparecer y desaparecer un objeto con suavidad, sin saltos. Con opacidad 1 usa sus materiales de siempre;
/// solo mientras cambia lleva copias transparentes propias.
/// </summary>
public sealed class BistroBuilderSoftProp
{
    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly List<Material[]> solid = new List<Material[]>(), soft = new List<Material[]>();
    private readonly List<Color[]> tint = new List<Color[]>();
    private readonly List<UnityEngine.Rendering.ShadowCastingMode> shadow = new List<UnityEngine.Rendering.ShadowCastingMode>();
    private bool made, isSoft;
    public float Alpha { get; private set; } = 1f;

    public BistroBuilderSoftProp(GameObject prop) { foreach (var r in prop.GetComponentsInChildren<MeshRenderer>(true)) { renderers.Add(r); solid.Add(r.sharedMaterials); shadow.Add(r.shadowCastingMode); } }

    public void Set(float alpha)
    {
        alpha = Mathf.Clamp01(alpha); if (Mathf.Approximately(alpha, Alpha) && (alpha < 1f) == isSoft) return;
        Alpha = alpha; bool wanted = alpha < 1f;
        if (wanted && !made)
        {
            made = true;
            foreach (var group in solid)
            {
                var copies = new Material[group.Length]; var colors = new Color[group.Length];
                for (int i = 0; i < group.Length; i++)
                {
                    if (group[i] == null) continue;
                    copies[i] = new Material(group[i]); int id = BistroBuilderTableItemsFade.ColorOf(copies[i]); colors[i] = id >= 0 ? copies[i].GetColor(id) : Color.white; BistroBuilderTableItemsFade.MakeTransparent(copies[i], true);
                }
                soft.Add(copies); tint.Add(colors);
            }
        }
        for (int k = 0; k < renderers.Count; k++)
        {
            var r = renderers[k]; if (r == null) continue;
            if (wanted != isSoft) r.sharedMaterials = wanted ? soft[k] : solid[k];
            r.shadowCastingMode = alpha > .5f ? shadow[k] : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!wanted) continue;
            for (int i = 0; i < soft[k].Length; i++)
            {
                if (soft[k][i] == null) continue; int id = BistroBuilderTableItemsFade.ColorOf(soft[k][i]); if (id < 0) continue;
                Color c = tint[k][i]; c.a *= alpha; soft[k][i].SetColor(id, c);
            }
        }
        isSoft = wanted;
    }
}
