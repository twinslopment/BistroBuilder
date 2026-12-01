using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Published architectural finishes. Prices remain in the Finance tariff table.</summary>
[CreateAssetMenu(menuName="Bistro Builder/Construction/Surface library")]
public sealed class BistroBuilderSurfaceLibrary : ScriptableObject
{
    [Serializable] public sealed class Finish
    {
        public string id, label, description;
        public string[] roles;
        public Material material;
        public Sprite swatch;
        public bool Supports(string role) => roles != null && Array.IndexOf(roles, role) >= 0;
    }
    public List<Finish> finishes = new List<Finish>();
    public static BistroBuilderSurfaceLibrary Load() => Resources.Load<BistroBuilderSurfaceLibrary>("BistroBuilder/Construction/WorkshopD/SurfaceLibrary");
    public Finish Find(string id) => finishes.Find(f => f != null && f.id == id);
    public IEnumerable<Finish> ForRole(string role) => finishes.FindAll(f => f != null && f.Supports(role));
    public bool ValidateDocument(BistroBuilderEditDocument document,out string error)
    {
        error=string.Empty;var ids=new HashSet<string>(StringComparer.Ordinal);
        foreach(var patch in document.surfaces)
        {
            if(patch==null || !patch.surfacePatchId.IsValid || !ids.Add(patch.surfacePatchId.Value) || patch.fallbackBoundary==null || patch.fallbackBoundary.Count<3)
            {error="El guardado contiene una superficie sin identidad o contorno válidos.";return false;}
            var finish=Find(patch.finishDefinitionId);
            if(finish==null || finish.material==null || !finish.Supports(patch.surfaceRole))
            {error="El guardado contiene un acabado de superficie no publicado o incompatible.";return false;}
            foreach(var point in patch.fallbackBoundary)
                if(float.IsNaN(point.x)||float.IsNaN(point.y)||float.IsInfinity(point.x)||float.IsInfinity(point.y))
                {error="El contorno de una superficie contiene medidas no válidas.";return false;}
            if(BistroBuilderSurfaceCoverage.PolygonArea(patch.fallbackBoundary)<=.0001f){error="Una superficie no tiene área válida.";return false;}
        }
        return true;
    }
}
