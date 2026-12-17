using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

[Flags]
public enum BistroBuilderRoomUse
{
    None = 0,
    Dining = 1,
    Kitchen = 2,
    Bathroom = 4,
    Bar = 8,
    Terrace = 16,
    MensBathroom = 32,
    WomensBathroom = 64,
    All = Dining | Kitchen | Bathroom | Bar | Terrace | MensBathroom | WomensBathroom
}

public static class BistroBuilderRoomUses
{
    public const string Kitchen = "zone.kitchen";
    public const string Men = "zone.bathroom.men";
    public const string Women = "zone.bathroom.women";

    public static BistroBuilderRoomUse FromZone(string id)
    {
        switch (id)
        {
            case "dining":
            case "zone.dining": return BistroBuilderRoomUse.Dining;
            case "kitchen":
            case Kitchen: return BistroBuilderRoomUse.Kitchen;
            case "bathroom":
            case "zone.bathroom": return BistroBuilderRoomUse.Bathroom;
            case Men: return BistroBuilderRoomUse.Bathroom | BistroBuilderRoomUse.MensBathroom;
            case Women: return BistroBuilderRoomUse.Bathroom | BistroBuilderRoomUse.WomensBathroom;
            case "bar":
            case "zone.bar": return BistroBuilderRoomUse.Bar;
            case "terrace":
            case "zone.terrace": return BistroBuilderRoomUse.Terrace;
            default: return BistroBuilderRoomUse.None;
        }
    }

    public static bool IsBathroom(BistroBuilderRoomUse use) => (use & BistroBuilderRoomUse.Bathroom) != 0;
    public static bool IsSpecialized(BistroBuilderRoomUse use) => use == BistroBuilderRoomUse.Kitchen || IsBathroom(use);

    public static string Label(string id)
    {
        switch (id)
        {
            case Men: return "Baño Hombres";
            case Women: return "Baño Mujeres";
        }
        switch (FromZone(id))
        {
            case BistroBuilderRoomUse.Dining: return "Salón";
            case BistroBuilderRoomUse.Kitchen: return "Cocina";
            case BistroBuilderRoomUse.Bathroom: return "Baño";
            case BistroBuilderRoomUse.Bar: return "Barra";
            case BistroBuilderRoomUse.Terrace: return "Terraza";
            default: return string.Empty;
        }
    }

    public static BistroBuilderFunctionalZoneRecord ZoneForRoom(
        BistroBuilderEditDocument document, BistroBuilderRoomProjection room)
    {
        BistroBuilderFunctionalZoneRecord legacy = null;
        for (int i = document.zones.Count - 1; i >= 0; i--)
        {
            var zone = document.zones[i];
            if (zone == null || FromZone(zone.zoneDefinitionId) == BistroBuilderRoomUse.None) continue;
            if (zone.roomIds.Contains(room.room.roomId)) return zone;
            if (legacy == null && zone.roomIds.Count == 0 && SameBoundary(zone.explicitRegion, room.boundary))
                legacy = zone;
        }
        return legacy;
    }

    public static bool CheckMinimum(string zoneId, IReadOnlyList<Vector2> boundary, out string message)
    {
        message = string.Empty;
        var use = FromZone(zoneId);
        if (!IsSpecialized(use)) return true;
        float minArea = use == BistroBuilderRoomUse.Kitchen ? 6f : 3f;
        float minWidth = use == BistroBuilderRoomUse.Kitchen ? 2f : 1.4f;
        float area = BistroBuilderSurfaceCoverage.PolygonArea(boundary);
        float width = MinimumWidth(boundary);
        var culture = CultureInfo.CurrentCulture;
        if (area + .001f >= minArea && width + .001f >= minWidth)
        {
            if (HasContinuousWidth(boundary, minWidth)) return true;
            message = string.Format(culture,
                "{0} necesita una zona continua de {1:0.##} × {1:0.##} m. Amplía la parte estrecha del recinto.",
                Label(zoneId), minWidth);
            return false;
        }
        message = string.Format(culture,
            "{0} requiere al menos {1:0.##} m² y {2:0.##} m de ancho mínimo. Este espacio tiene {3:0.##} m² y {4:0.##} m.",
            Label(zoneId), minArea, minWidth, area, width);
        return false;
    }

    private static bool HasContinuousWidth(IReadOnlyList<Vector2> boundary, float width)
    {
        Vector2 right = Vector2.zero;
        for (int i = 0; i < boundary.Count && right == Vector2.zero; i++)
            right = (boundary[(i + 1) % boundary.Count] - boundary[i]).normalized;
        Vector2 forward = new Vector2(-right.y, right.x);
        float half = width * .5f;
        var x = new HashSet<float>();
        var y = new HashSet<float>();
        for (int i = 0; i < boundary.Count; i++)
        {
            var edge = (boundary[(i + 1) % boundary.Count] - boundary[i]).normalized;
            // Orthogonal plans can be checked exactly at the coordinates where a square touches a wall.
            if (Mathf.Abs(Vector2.Dot(edge, right)) > .001f && Mathf.Abs(Vector2.Dot(edge, forward)) > .001f)
                return true;
            float along = Vector2.Dot(boundary[i], right);
            float across = Vector2.Dot(boundary[i], forward);
            x.Add(along - half); x.Add(along + half);
            y.Add(across - half); y.Add(across + half);
        }
        foreach (float along in x)
        foreach (float across in y)
        {
            Vector2 point = right * along + forward * across;
            Vector3 center = new Vector3(point.x, 0, point.y);
            var footprint = new RestaurantPlacementShape(center, new Vector3(right.x, 0, right.y),
                new Vector3(forward.x, 0, forward.y), Vector2.one * half, 0);
            if (Overlaps(boundary, center, footprint, out bool contained) && contained) return true;
        }
        return false;
    }

    private static float MinimumWidth(IReadOnlyList<Vector2> boundary)
    {
        float width = float.PositiveInfinity;
        for (int i = 0; i < boundary.Count; i++)
        {
            var edge = boundary[(i + 1) % boundary.Count] - boundary[i];
            if (edge.sqrMagnitude < 1e-8f) continue;
            Vector2 normal = new Vector2(-edge.y, edge.x).normalized;
            float low = Vector2.Dot(boundary[0], normal), high = low;
            for (int j = 1; j < boundary.Count; j++)
            {
                float projection = Vector2.Dot(boundary[j], normal);
                low = Mathf.Min(low, projection);
                high = Mathf.Max(high, projection);
            }
            width = Mathf.Min(width, high - low);
        }
        return float.IsPositiveInfinity(width) ? 0f : width;
    }

    // Consecutive walls may add collinear vertices without enclosing a different area.
    public static bool SameBoundary(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b)
    {
        if (a == null || b == null || a.Count < 3 || b.Count < 3) return false;
        for (int i = 0; i < a.Count; i++) if (!OnBoundary(a[i], b)) return false;
        for (int i = 0; i < b.Count; i++) if (!OnBoundary(b[i], a)) return false;
        return true;
    }

    private static bool OnBoundary(Vector2 point, IReadOnlyList<Vector2> polygon)
    {
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 start = polygon[i], edge = polygon[(i + 1) % polygon.Count] - start;
            float t = Mathf.Clamp01(Vector2.Dot(point - start, edge) / Mathf.Max(edge.sqrMagnitude, 1e-8f));
            if ((point - (start + edge * t)).sqrMagnitude <= 1e-6f) return true;
        }
        return false;
    }

    public static bool ContainsPoint(IReadOnlyList<Vector2> boundary, Vector2 point) =>
        BistroBuilderRoomIdentityReconciler.PointInPolygon(point, boundary) || OnBoundary(point, boundary);

    public static bool Overlaps(IReadOnlyList<Vector2> boundary, Vector3 position,
        RestaurantPlacementShape? footprint, out bool contained)
    {
        Vector2 root = new Vector2(position.x, position.z);
        if (!footprint.HasValue)
        {
            contained = BistroBuilderRoomIdentityReconciler.PointInPolygon(root, boundary);
            return contained;
        }
        var shape = footprint.Value;
        Vector2 center = new Vector2(shape.Center.x, shape.Center.z);
        // Use the physical footprint with a sub-centimetre inset so touching a wall is stable.
        float width = Mathf.Max(.0005f, shape.HalfWidth - .001f);
        float depth = Mathf.Max(.0005f, shape.HalfDepth - .001f);
        Vector2 right = new Vector2(shape.RightAxis.x, shape.RightAxis.z).normalized;
        Vector2 forward = new Vector2(shape.ForwardAxis.x, shape.ForwardAxis.z).normalized;
        Vector2 a = center - right * width - forward * depth, b = center + right * width - forward * depth;
        Vector2 c = center + right * width + forward * depth, d = center - right * width + forward * depth;
        bool ia = BistroBuilderRoomIdentityReconciler.PointInPolygon(a, boundary);
        bool ib = BistroBuilderRoomIdentityReconciler.PointInPolygon(b, boundary);
        bool ic = BistroBuilderRoomIdentityReconciler.PointInPolygon(c, boundary);
        bool id = BistroBuilderRoomIdentityReconciler.PointInPolygon(d, boundary);
        bool crosses = false, includesVertex = false;
        for (int i = 0; i < boundary.Count; i++)
        {
            Vector2 start = boundary[i], end = boundary[(i + 1) % boundary.Count], delta = start - center;
            includesVertex |= Mathf.Abs(Vector2.Dot(delta, right)) < width &&
                Mathf.Abs(Vector2.Dot(delta, forward)) < depth;
            crosses |= Crosses(a, b, start, end) || Crosses(b, c, start, end) ||
                Crosses(c, d, start, end) || Crosses(d, a, start, end);
        }
        contained = ia && ib && ic && id && !crosses;
        return ia || ib || ic || id || crosses || includesVertex ||
            BistroBuilderRoomIdentityReconciler.PointInPolygon(center, boundary);
    }

    private static bool Crosses(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        float abC = Cross(b - a, c - a), abD = Cross(b - a, d - a);
        float cdA = Cross(d - c, a - c), cdB = Cross(d - c, b - c);
        return Opposite(abC, abD) && Opposite(cdA, cdB);
    }

    private static bool Opposite(float a, float b) => a > 1e-6f && b < -1e-6f || a < -1e-6f && b > 1e-6f;
    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
}
