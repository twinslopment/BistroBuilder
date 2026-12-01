using System.Collections.Generic;
using UnityEngine;

/// <summary>Rebuilds a per-instance visual from immutable bind vertices. Root
/// scale remains the canonical persisted size used by footprints and seating.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-150)]
public sealed class BistroBuilderTableParametricGeometry : MonoBehaviour
{
    private sealed class Part
    {
        public MeshFilter Filter;
        public Mesh Original, Working;
        public Vector3[] Bind, Output, Normals, DeformedNormals, RootVertices, RootNormals, RootTangents;
        public Vector4[] Tangents, DeformedTangents;
        public Matrix4x4 RootFromMesh, MeshFromRoot;
    }
    private readonly List<Part> parts = new List<Part>();
    private RestaurantTableResizeDefinition definition;
    private Vector3 appliedRatio = Vector3.one * float.MinValue;
    private bool initialized;
    public int RebuildCount { get; private set; }
    public RestaurantTableResizeDefinition Definition => definition;

    private void Awake() => RefreshGeometry();
    private void OnEnable() => RefreshGeometry();
    private void LateUpdate() => RefreshGeometry();
    public static void Refresh(GameObject target)
    { if (target != null && target.TryGetComponent<BistroBuilderTableParametricGeometry>(out var geometry)) geometry.RefreshGeometry(); }

    private void Initialize()
    {
        if (initialized) return;
        var configuration = GetComponent<RestaurantTableSeatingConfiguration>();
        definition = configuration != null ? configuration.ResizeDefinition : null;
        if (definition == null) return;
        foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || filter.GetComponentInParent<RestaurantPlaceableObject>() != GetComponent<RestaurantPlaceableObject>()) continue;
            var original = filter.sharedMesh;
            if (!original.isReadable) { Debug.LogError("La mesa paramétrica necesita una malla legible: " + original.name, this); continue; }
            var matrix = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            // Published render LODs have identical bind vertices and LOD0 geometry.
            // Deform every bind vertex with the existing solver, retaining all visual index levels.
            var renderLibrary=Resources.Load<BistroBuilderFurnitureRenderLibrary>("BistroBuilder/Rendering/FurnitureRenderLibrary");
            var renderSource=renderLibrary!=null?renderLibrary.Find(original):null;
            var part = new Part { Filter = filter, Original = original, Working = Instantiate(renderSource!=null?renderSource:original),
                RootFromMesh = matrix, MeshFromRoot = matrix.inverse, Bind = original.vertices, Normals = original.normals, Tangents = original.tangents };
            part.Output = new Vector3[part.Bind.Length]; part.DeformedNormals = new Vector3[part.Bind.Length];
            part.RootVertices = new Vector3[part.Bind.Length]; part.RootNormals = new Vector3[part.Normals.Length];
            part.RootTangents = new Vector3[part.Tangents.Length];
            var normalToRoot = matrix.inverse.transpose;
            for (int i = 0; i < part.Bind.Length; i++)
            {
                part.RootVertices[i] = matrix.MultiplyPoint3x4(part.Bind[i]);
                if (part.Normals.Length == part.Bind.Length) part.RootNormals[i] = normalToRoot.MultiplyVector(part.Normals[i]);
                if (part.Tangents.Length == part.Bind.Length) part.RootTangents[i] = matrix.MultiplyVector(part.Tangents[i]);
            }
            part.DeformedTangents = new Vector4[part.Tangents.Length];
            part.Working.name = original.name + " · table instance"; part.Working.MarkDynamic();
            part.Working.hideFlags = HideFlags.DontSave;
            filter.sharedMesh = part.Working; parts.Add(part);
        }
        initialized = true;
    }

    public void RefreshGeometry()
    {
        if (definition == null) definition = GetComponent<RestaurantTableSeatingConfiguration>()?.ResizeDefinition;
        if (definition == null) return;
        Vector3 scale = transform.lossyScale, baseline = definition.ReferenceScale;
        var ratio = new Vector3(scale.x / baseline.x, scale.y / baseline.y, scale.z / baseline.z);
        if ((ratio - appliedRatio).sqrMagnitude < 1e-12f || ratio.x <= 0 || ratio.y <= 0 || ratio.z <= 0) return;
        if (!initialized && (ratio - Vector3.one).sqrMagnitude < 1e-12f) { appliedRatio = ratio; return; }
        Initialize();
        foreach (var part in parts)
        {
            for (int i = 0; i < part.Bind.Length; i++)
            {
                Vector3 p = part.RootVertices[i];
                Vector3 deformed = definition.DeformWithJacobian(p, ratio, out Vector3 diagonal, out Vector2 shear);
                part.Output[i] = part.MeshFromRoot.MultiplyPoint3x4(Divide(deformed, ratio));
                // Transform the original shading basis by the local deformation's
                // Jacobian, preserving authored smooth normals and UV seams.
                if (part.Normals.Length == part.Bind.Length)
                {
                    Vector3 n = part.RootNormals[i];
                    n.x /= diagonal.x; n.z /= diagonal.z;
                    n.y = (n.y - shear.x * n.x - shear.y * n.z) / diagonal.y;
                    part.DeformedNormals[i] = part.RootFromMesh.transpose.MultiplyVector(Vector3.Scale(n, ratio)).normalized;
                    if (part.Tangents.Length == part.Bind.Length)
                    {
                        Vector3 t = part.RootTangents[i];
                        t = new Vector3(diagonal.x * t.x + shear.x * t.y, diagonal.y * t.y, diagonal.z * t.z + shear.y * t.y);
                        t = part.MeshFromRoot.MultiplyVector(Divide(t, ratio)).normalized;
                        part.DeformedTangents[i] = new Vector4(t.x, t.y, t.z, part.Tangents[i].w);
                    }
                }
            }
            part.Working.vertices = part.Output;
            if (part.Normals.Length == part.Bind.Length) part.Working.normals = part.DeformedNormals;
            if (part.Tangents.Length == part.Bind.Length) part.Working.tangents = part.DeformedTangents;
            part.Working.RecalculateBounds();
        }
        appliedRatio = ratio; RebuildCount++;
    }

    private void OnDestroy()
    {
        foreach (var part in parts)
        {
            if (part.Filter != null && part.Filter.sharedMesh == part.Working) part.Filter.sharedMesh = part.Original;
            if (part.Working != null) Destroy(part.Working);
        }
        parts.Clear();
    }
    private static Vector3 Divide(Vector3 a, Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);
}
