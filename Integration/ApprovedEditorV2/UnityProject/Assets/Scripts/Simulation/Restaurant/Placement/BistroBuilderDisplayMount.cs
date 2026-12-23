using UnityEngine;

// The transaction, area and save file all use the floor anchor. Only the
// visual and its selection collider follow the supporting surface.
[DisallowMultipleComponent]
public sealed class BistroBuilderDisplayMount : MonoBehaviour
{
    [SerializeField] Transform product;
    [SerializeField] float elevation;
    static RestaurantPlaceableRegistry registry;
    static RestaurantAreaRegistry areas;
    RestaurantPlacementFootprint footprint;
    Vector3 previousPosition;
    Quaternion previousRotation;
    float nextProbe;
    public bool Tabletop => elevation < 0f;
    public float MountedBottomHeight => product != null ? product.position.y : transform.position.y;

#if UNITY_EDITOR
    public void Configure(Transform model, float height)
    {
        product = model;
        elevation = height;
        product.localPosition = Vector3.up * Mathf.Max(0, elevation);
    }
#endif

    static bool IsSupport(RestaurantPlaceableObject obj)
    {
        if (!obj || !obj.isActiveAndEnabled || !obj.ItemDefinition) return false;
        string kind = obj.ItemDefinition.CatalogSubcategory;
        return obj.ItemDefinition.ProvidesTabletopSupport || obj.TryGetComponent<RestaurantTable>(out _) ||
            (kind == "bar" || kind == "counter") && !obj.TryGetComponent<BistroBuilderDisplayMount>(out _);
    }

    private RestaurantPlaceableItemDefinition MountedItem =>
        TryGetComponent<RestaurantPlaceableObject>(out var item) ? item.ItemDefinition : null;

    private static bool IsCompatibleSupport(RestaurantPlaceableObject support, RestaurantPlaceableItemDefinition item)
    {
        if (item == null || !item.RequiresKitchenWorkbench) return true;
        if ((support.ItemDefinition.KitchenEquipment & BistroBuilderKitchenEquipment.Workbench) == 0) return false;
        if (!areas) areas = FindFirstObjectByType<RestaurantAreaRegistry>();
        return areas && areas.TryFindAreaContainingPosition(support.transform.position, out var area, false) &&
            area.IsOperational && area.Definition != null && area.Definition.AreaTypeId == "kitchen";
    }

    private static float HalfExtent(RestaurantPlacementShape item, Vector3 axis) =>
        Mathf.Abs(Vector3.Dot(axis, item.RightAxis)) * item.HalfWidth +
        Mathf.Abs(Vector3.Dot(axis, item.ForwardAxis)) * item.HalfDepth;

    static bool Inside(RestaurantPlacementShape surface, RestaurantPlacementShape item)
    {
        Vector3 delta = item.Center - surface.Center;
        return Mathf.Abs(Vector3.Dot(delta, surface.RightAxis)) + HalfExtent(item, surface.RightAxis) <= surface.HalfWidth + .001f &&
            Mathf.Abs(Vector3.Dot(delta, surface.ForwardAxis)) + HalfExtent(item, surface.ForwardAxis) <= surface.HalfDepth + .001f;
    }

    private static bool FitOnSurface(RestaurantPlacementShape surface, RestaurantPlacementShape item, ref Vector3 position)
    {
        float width = surface.HalfWidth - HalfExtent(item, surface.RightAxis);
        float depth = surface.HalfDepth - HalfExtent(item, surface.ForwardAxis);
        if (width < 0f || depth < 0f) return false;
        Vector3 delta = item.Center - surface.Center;
        float x = Vector3.Dot(delta, surface.RightAxis);
        float z = Vector3.Dot(delta, surface.ForwardAxis);
        position += surface.RightAxis * (Mathf.Clamp(x, -width, width) - x) +
            surface.ForwardAxis * (Mathf.Clamp(z, -depth, depth) - z);
        return true;
    }

    public static bool HasTabletopSupport(RestaurantPlacementFootprint footprint, Vector3 position, Quaternion rotation) =>
        TryGetTabletopHeight(footprint, position, rotation, out _);

    internal static bool TryGetTabletopHeight(RestaurantPlacementFootprint footprint, Vector3 position,
        Quaternion rotation, out float height)
    {
        var definition = footprint.TryGetComponent<RestaurantPlaceableObject>(out var item) ? item.ItemDefinition : null;
        return TryFindSupport(footprint.BuildShapeAtPose(position, rotation), position.y, definition, out _, out height);
    }

    private static bool TryFindSupport(RestaurantPlacementShape item, float anchorHeight,
        RestaurantPlaceableItemDefinition definition, out RestaurantPlacementShape support, out float top)
    {
        if (!registry) registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        support = default;
        top = float.NegativeInfinity;
        if (!registry) return false;
        foreach (var obj in registry.RegisteredPlaceables)
        {
            if (!Surface(obj, out var surface, out float height) || height <= top ||
                Mathf.Abs(obj.transform.position.y - anchorHeight) > .05f || !Inside(surface, item) ||
                !IsCompatibleSupport(obj, definition)) continue;
            support = surface;
            top = height;
        }
        return top > float.NegativeInfinity;
    }

    public bool TryRotateOnSupport(Quaternion rotation, out Vector3 position)
    {
        position = transform.position;
        if (!footprint) footprint = GetComponent<RestaurantPlacementFootprint>();
        return TryFindSupport(footprint.BuildCurrentShape(), position.y, MountedItem, out var surface, out _) &&
            FitOnSurface(surface, footprint.BuildShapeAtPose(position, rotation), ref position);
    }

    // Only the supported pair can overlap. Conflicts with other objects,
    // boundaries, walls, and items on the same level still apply.
    public static bool SeparateLevels(RestaurantPlacementFootprint a, RestaurantPlacementShape x,
        RestaurantPlacementFootprint b, RestaurantPlacementShape y)
    {
        bool ma = a.TryGetComponent<BistroBuilderDisplayMount>(out var left);
        bool mb = b.TryGetComponent<BistroBuilderDisplayMount>(out var right);
        float leftElevation = Elevation(a, left);
        float rightElevation = Elevation(b, right);
        if (leftElevation > 0f || rightElevation > 0f)
            return leftElevation > rightElevation ? Clears(b, rightElevation, leftElevation) :
                Clears(a, leftElevation, rightElevation);
        if (ma == mb) return false;
        return (ma ? b : a).TryGetComponent<RestaurantPlaceableObject>(out var support)
            && IsSupport(support) && (ma ? Inside(y,x) : Inside(x,y));
    }

    private static float Elevation(RestaurantPlacementFootprint footprint, BistroBuilderDisplayMount mount)
    {
        if (mount) return mount.elevation;
        return footprint.TryGetComponent<RestaurantPlaceableObject>(out var obj) &&
            obj.ItemDefinition && obj.ItemDefinition.WallMountFromCenteredRoot ? obj.ItemDefinition.WallMountBottomMeters : 0f;
    }

    private static bool Clears(RestaurantPlacementFootprint other, float otherElevation, float elevation)
    {
        if (!other.TryGetComponent<RestaurantPlaceableObject>(out var obj) || !obj.ItemDefinition) return false;
        float height = obj.ItemDefinition.HeightCentimeters * .01f * Mathf.Abs(obj.transform.lossyScale.y);
        return height > 0 && height + (otherElevation < 0f ? 1.25f : otherElevation) + .02f < elevation;
    }

    static bool Surface(RestaurantPlaceableObject obj, out RestaurantPlacementShape shape, out float top)
    {
        shape = default;
        top = 0;
        if (!IsSupport(obj) || !obj.TryGetComponent<RestaurantPlacementFootprint>(out var f)) return false;
        shape = f.BuildCurrentShape();
        // Published table meshes include their real tabletop. Exclude seats,
        // placement markers and other transient child objects.
        float h = obj.ItemDefinition.HeightCentimeters * .01f * Mathf.Abs(obj.transform.lossyScale.y);
        top = obj.transform.position.y + h;
        return h >= .35f && h <= 1.6f;
    }

    public bool Pick(Ray ray, Quaternion rotation, float step, out Vector3 position)
    {
        position = default;
        var definition = MountedItem;
        bool fitToEdges = definition != null && definition.RequiresTabletopSupport;
        if (!registry) registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        if (!registry || !Tabletop || Mathf.Abs(ray.direction.y)<.0001f) return false;
        if (!footprint) footprint = GetComponent<RestaurantPlacementFootprint>();
        float nearest = float.PositiveInfinity;
        foreach (var obj in registry.RegisteredPlaceables)
        {
            if (!Surface(obj, out var surface, out float height) || !IsCompatibleSupport(obj, definition)) continue;
            float distance = (height-ray.origin.y)/ray.direction.y;
            if (distance <= 0 || distance >= nearest) continue;
            var point = ray.GetPoint(distance);
            Vector3 hitOffset = point - surface.Center;
            if (fitToEdges && (Mathf.Abs(Vector3.Dot(hitOffset, surface.RightAxis)) > surface.HalfWidth ||
                Mathf.Abs(Vector3.Dot(hitOffset, surface.ForwardAxis)) > surface.HalfDepth)) continue;
            point.y = obj.transform.position.y;
            if (step > 0)
            {
                point.x = Mathf.Round(point.x/step)*step;
                point.z = Mathf.Round(point.z/step)*step;
            }
            var item = footprint.BuildShapeAtPose(point, rotation);
            if (fitToEdges ? !FitOnSurface(surface, item, ref point) : !Inside(surface, item)) continue;
            nearest = distance;
            position = point;
        }
        return nearest < float.PositiveInfinity;
    }

    void OnEnable() => nextProbe = -1;
    void LateUpdate()
    {
        if (!Tabletop || !product) return;
        if (Time.unscaledTime < nextProbe && previousPosition == transform.position &&
            previousRotation == transform.rotation) return;
        previousPosition = transform.position;
        previousRotation = transform.rotation;
        nextProbe = Time.unscaledTime + .3f;
        if (!registry) registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        if (!registry) return;
        if (!footprint) footprint = GetComponent<RestaurantPlacementFootprint>();
        var item = footprint.BuildCurrentShape();
        // Saved fixtures can keep their original visual height at a legacy pose.
        float lift = TryFindSupport(item, previousPosition.y, null, out _, out float height) ?
            Mathf.Max(0f, height - previousPosition.y) : 0f;
        var target = Vector3.up * (lift / Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.y)));
        if (product.localPosition == target) return;
        product.localPosition = target;
        Physics.SyncTransforms();
    }
}
