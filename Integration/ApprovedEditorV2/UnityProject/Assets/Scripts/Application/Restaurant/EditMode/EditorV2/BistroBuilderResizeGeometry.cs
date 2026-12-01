using UnityEngine;

/// <summary>Read-only rendered bounds, in the selected asset's local space.
/// These bounds position controls; Placement/BBSIS alone decides validity.</summary>
public static class BistroBuilderResizeGeometry
{
    public static Bounds LocalBounds(RestaurantPlaceableObject target)
    {
        var bounds = new Bounds(); bool found = false;
        foreach (var mesh in target.GetComponentsInChildren<MeshFilter>())
        {
            if (mesh.sharedMesh == null || !mesh.TryGetComponent(out Renderer renderer) || !renderer.enabled) continue;
            var owner = mesh.GetComponentInParent<RestaurantPlaceableObject>();
            if (owner != target) continue;
            Matrix4x4 matrix = target.transform.worldToLocalMatrix * mesh.transform.localToWorldMatrix;
            Bounds local = mesh.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = local.center + Vector3.Scale(local.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                p = matrix.MultiplyPoint3x4(p);
                if (!found) { bounds = new Bounds(p, Vector3.zero); found = true; } else bounds.Encapsulate(p);
            }
        }
        if (!found)
        {
            Vector3 size = target.ItemDefinition.DimensionsCentimeters * .01f;
            bounds = new Bounds(new Vector3(0, size.y * .5f, 0), size);
        }
        return bounds;
    }
    public static Vector3 Point(Bounds bounds, int axis, int side)
    {
        var p = bounds.center;
        p.y = bounds.max.y;
        p[axis] = side > 0 ? bounds.max[axis] : bounds.min[axis];
        return p;
    }
}
