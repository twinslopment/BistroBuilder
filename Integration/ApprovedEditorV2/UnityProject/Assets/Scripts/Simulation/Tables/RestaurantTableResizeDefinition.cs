using UnityEngine;

public enum RestaurantTableSupportLayout { CentralPedestal, TwinTrestle, FourLegs }

/// <summary>Authored dimensions, construction zones and seating comfort. Shared
/// source meshes/materials are never edited and no rule depends on an asset name.</summary>
[CreateAssetMenu(menuName = "Bistro Builder/Restaurant/Table Resize Definition")]
public sealed class RestaurantTableResizeDefinition : ScriptableObject
{
    [SerializeField] private Bounds referenceBounds;
    [SerializeField] private Vector3 referenceScale = Vector3.one;
    [SerializeField] private RestaurantTableSupportLayout supportLayout;
    [SerializeField] private Vector3 minimumCentimeters = new Vector3(80, 68, 60);
    [SerializeField] private Vector3 maximumCentimeters = new Vector3(220, 90, 130);
    [SerializeField, Min(.01f)] private float horizontalStretchHalfSpan = .12f;
    [SerializeField, Min(.01f)] private float footPreservationHeight = .17f;
    [SerializeField, Min(.005f)] private float topPreservationHeight = .06f;
    [SerializeField, Min(.01f)] private float tabletopUndersideHeight = .70f;
    [SerializeField, Min(.001f)] private float mountingBlendHeight = .025f;
    [SerializeField, Min(.1f)] private float comfortableSpacePerCustomer = .60f;
    [SerializeField, Min(0)] private float cornerReservation = .30f;
    [SerializeField, Range(2, 32)] private int maximumCustomers = 16;

    public Bounds ReferenceBounds => referenceBounds;
    public Vector3 ReferenceScale => referenceScale;
    public RestaurantTableSupportLayout SupportLayout => supportLayout;
    public Vector3 MinimumCentimeters => minimumCentimeters;
    public Vector3 MaximumCentimeters => maximumCentimeters;

    public bool ValidateDimensions(Vector3 dimensions, out string error)
    {
        for (int axis = 0; axis < 3; axis++)
            if (float.IsNaN(dimensions[axis]) || float.IsInfinity(dimensions[axis]) ||
                dimensions[axis] < minimumCentimeters[axis] - .01f || dimensions[axis] > maximumCentimeters[axis] + .01f)
            {
                string label = axis == 0 ? "Ancho" : axis == 1 ? "Altura" : "Profundidad";
                error = label + ": admite " + minimumCentimeters[axis].ToString("0.#") + "–" + maximumCentimeters[axis].ToString("0.#") + " cm para conservar su construcción.";
                return false;
            }
        error = ""; return true;
    }

    public RestaurantTableResizeLayout ResolveLayout(float width, float depth, RestaurantTableSeatingConfigurationDefinition seating)
    {
        if (seating == null || !float.IsFinite(width) || !float.IsFinite(depth)) return default;
        float pitch = Mathf.Max(seating.MinimumSpacePerCustomer, comfortableSpacePerCustomer);
        if (seating.Shape == RestaurantTableSeatingShape.Round)
            return new RestaurantTableResizeLayout(Mathf.Min(maximumCustomers, Mathf.FloorToInt(Mathf.PI * Mathf.Min(width, depth) / pitch + .0001f)));
        int alongX = Mathf.Max(0, Mathf.FloorToInt((width - 2 * seating.SideEndInset) / pitch + .0001f));
        // Head places reserve the two corner zones occupied by diners on the long sides.
        int alongZ = Mathf.Max(0, Mathf.FloorToInt((depth - 2 * seating.SideEndInset - 2 * cornerReservation) / pitch + .0001f));
        alongX = Mathf.Min(maximumCustomers / 2, alongX);
        alongZ = Mathf.Min((maximumCustomers - 2 * alongX) / 2, alongZ);
        return new RestaurantTableResizeLayout(alongX, alongZ);
    }

    public Vector3 Deform(Vector3 point, Vector3 ratio)
        => DeformWithJacobian(point, ratio, out _, out _);

    public Vector3 DeformWithJacobian(Vector3 point, Vector3 ratio, out Vector3 diagonal, out Vector2 shearY)
    {
        Vector3 center = referenceBounds.center, size = referenceBounds.size;
        float deltaX = size.x * (ratio.x - 1), deltaY = size.y * (ratio.y - 1), deltaZ = size.z * (ratio.z - 1);
        float y = point.y - referenceBounds.min.y;
        float t = Mathf.Clamp01((y - tabletopUndersideHeight + mountingBlendHeight) / mountingBlendHeight);
        float board = t * t * (3 - 2 * t), boardDerivative = 6 * t * (1 - t) / mountingBlendHeight;
        Vector3 result = point;
        float xWeight = supportLayout == RestaurantTableSupportLayout.CentralPedestal ? board : 1;
        float zWeight = supportLayout == RestaurantTableSupportLayout.FourLegs ? 1 : board;
        float u = (point.x - center.x) / horizontalStretchHalfSpan;
        result.x += .5f * deltaX * Mathf.Clamp(u, -1, 1) * xWeight;
        float zCore = supportLayout == RestaurantTableSupportLayout.FourLegs ? horizontalStretchHalfSpan : Mathf.Max(.02f, referenceBounds.extents.z - .035f);
        float v = (point.z - center.z) / zCore;
        result.z += .5f * deltaZ * Mathf.Clamp(v, -1, 1) * zWeight;
        // Preserve the whole foot and the thickness of the tabletop. Only the shaft grows vertically.
        float shaft = Mathf.Max(.01f, size.y - topPreservationHeight - footPreservationHeight);
        float w = (y - footPreservationHeight) / shaft;
        result.y += deltaY * Mathf.Clamp01(w);
        diagonal = new Vector3(1 + (Mathf.Abs(u) < 1 ? .5f * deltaX * xWeight / horizontalStretchHalfSpan : 0),
            1 + (w > 0 && w < 1 ? deltaY / shaft : 0),
            1 + (Mathf.Abs(v) < 1 ? .5f * deltaZ * zWeight / zCore : 0));
        shearY = new Vector2(supportLayout == RestaurantTableSupportLayout.CentralPedestal ? .5f * deltaX * Mathf.Clamp(u, -1, 1) * boardDerivative : 0,
            supportLayout != RestaurantTableSupportLayout.FourLegs ? .5f * deltaZ * Mathf.Clamp(v, -1, 1) * boardDerivative : 0);
        return result;
    }
}

public readonly struct RestaurantTableResizeLayout
{
    public readonly int AlongX, AlongZ, Round;
    public int Capacity => Round > 0 ? Round : 2 * (AlongX + AlongZ);
    public RestaurantTableResizeLayout(int alongX, int alongZ) { AlongX = alongX; AlongZ = alongZ; Round = 0; }
    public RestaurantTableResizeLayout(int round) { AlongX = AlongZ = 0; Round = round; }
}
