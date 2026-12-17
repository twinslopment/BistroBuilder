using UnityEngine;

// The transaction, area and save file all use the floor anchor. Only the
// visual and its selection collider follow the supporting surface.
[DisallowMultipleComponent]
public sealed class BistroBuilderDisplayMount : MonoBehaviour
{
    [SerializeField] Transform product;
    [SerializeField] float elevation;
    static RestaurantPlaceableRegistry registry;
    RestaurantPlacementFootprint footprint;
    Vector3 previousPosition;
    Quaternion previousRotation;
    float nextProbe;
    public bool Tabletop => elevation < 0f;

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

    static bool Inside(RestaurantPlacementShape surface, RestaurantPlacementShape item)
    {
        Vector3 delta = item.Center - surface.Center;
        return Fits(surface.RightAxis, surface.HalfWidth) && Fits(surface.ForwardAxis, surface.HalfDepth);
        bool Fits(Vector3 axis, float span) => Mathf.Abs(Vector3.Dot(delta,axis))
            + Mathf.Abs(Vector3.Dot(axis,item.RightAxis))*item.HalfWidth
            + Mathf.Abs(Vector3.Dot(axis,item.ForwardAxis))*item.HalfDepth <= span + .001f;
    }

    // Only the supported pair can overlap. Conflicts with other objects,
    // boundaries, walls, and items on the same level still apply.
    public static bool SeparateLevels(RestaurantPlacementFootprint a, RestaurantPlacementShape x,
        RestaurantPlacementFootprint b, RestaurantPlacementShape y)
    {
        bool ma = a.TryGetComponent<BistroBuilderDisplayMount>(out var left);
        bool mb = b.TryGetComponent<BistroBuilderDisplayMount>(out var right);
        if (!ma && !mb) return false;
        if (ma && mb && left.Tabletop == right.Tabletop) return false;
        if (ma && !left.Tabletop) return left.Clears(b);
        if (mb && !right.Tabletop) return right.Clears(a);
        return (ma ? b : a).TryGetComponent<RestaurantPlaceableObject>(out var support)
            && IsSupport(support) && (ma ? Inside(y,x) : Inside(x,y));
    }

    bool Clears(RestaurantPlacementFootprint other)
    {
        if (!other.TryGetComponent<RestaurantPlaceableObject>(out var obj) || !obj.ItemDefinition) return false;
        float height = obj.ItemDefinition.HeightCentimeters * .01f * Mathf.Abs(obj.transform.lossyScale.y);
        if (other.TryGetComponent<BistroBuilderDisplayMount>(out var prop) && prop.Tabletop)
            height += 1.25f;
        return height > 0 && height + .02f < elevation;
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
        if (!registry) registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        if (!registry || !Tabletop || Mathf.Abs(ray.direction.y)<.0001f) return false;
        if (!footprint) footprint = GetComponent<RestaurantPlacementFootprint>();
        float nearest = float.PositiveInfinity;
        foreach (var obj in registry.RegisteredPlaceables)
        {
            if (!Surface(obj, out var surface, out float height)) continue;
            float distance = (height-ray.origin.y)/ray.direction.y;
            if (distance <= 0 || distance >= nearest) continue;
            var point = ray.GetPoint(distance);
            point.y = obj.transform.position.y;
            if (step > 0)
            {
                point.x = Mathf.Round(point.x/step)*step;
                point.z = Mathf.Round(point.z/step)*step;
            }
            if (!Inside(surface,footprint.BuildShapeAtPose(point, rotation))) continue;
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
        float lift = 0;
        foreach (var obj in registry.RegisteredPlaceables)
            if (Surface(obj, out var surface, out float height) && Inside(surface,item))
                lift = Mathf.Max(lift,height - previousPosition.y);
        var target = Vector3.up * (lift / Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.y)));
        if (product.localPosition != target) product.localPosition = target;
    }
}
