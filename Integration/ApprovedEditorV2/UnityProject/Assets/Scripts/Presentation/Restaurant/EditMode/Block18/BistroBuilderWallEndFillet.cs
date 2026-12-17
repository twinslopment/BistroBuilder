using System.Collections.Generic;
using UnityEngine;

/// <summary>A tangent return in the structural wall outline where the partition meets the perimeter.</summary>
internal sealed class BistroBuilderWallEndFillet
{
    private const float PreferredRadius = .18f;
    private const float MinimumRadius = .025f;
    private const float Clearance = .006f;
    private const int Segments = 16;

    internal readonly struct Arc
    {
        internal readonly Vector2 Corner, Center, HostNormal, WallNormal;
        internal readonly float Angle, Radius;
        internal float Length => Angle * Radius;

        internal Arc(Vector2 corner, Vector2 center, Vector2 hostNormal, Vector2 wallNormal, float radius)
        {
            Corner = corner;
            Center = center;
            HostNormal = hostNormal;
            WallNormal = wallNormal;
            Radius = radius;
            Angle = Mathf.Acos(Mathf.Clamp(Vector2.Dot(hostNormal, wallNormal), -1f, 1f));
        }

        internal Vector2 Normal(float t) =>
            (Mathf.Sin((1f - t) * Angle) * HostNormal + Mathf.Sin(t * Angle) * WallNormal) / Mathf.Sin(Angle);

        internal Vector2 Point(float t) => Center - Normal(t) * Radius;

        internal float DistanceFromHost(Vector2 point) =>
            Radius * Mathf.Clamp(Mathf.Acos(Mathf.Clamp(Vector2.Dot((Center - point).normalized, HostNormal),
                -1f, 1f)), 0f, Angle);
    }

    internal readonly bool AtStart;
    internal readonly float Bottom, Top;
    internal readonly Arc Left, Right;

    private BistroBuilderWallEndFillet(bool atStart, float bottom, float top, Arc left, Arc right)
    {
        AtStart = atStart;
        Bottom = bottom;
        Top = top;
        Left = left;
        Right = right;
    }

    internal static BistroBuilderWallEndFillet Resolve(BistroBuilderWallRecord wall,
        IReadOnlyList<BistroBuilderOpeningRecord> wallOpenings, IReadOnlyList<BistroBuilderWallRecord> premises,
        IReadOnlyList<BistroBuilderOpeningRecord> premisesOpenings, bool atStart, float coat)
    {
        if (!BistroBuilderWallJoins.TryGetPremisesCut(wall, premises, atStart, 0,
            out var host, out float slope, out float cut)) return null;

        float bottom = Mathf.Max(0f, host.baseElevation - wall.baseElevation);
        float top = Mathf.Min(wall.height, host.baseElevation + host.height - wall.baseElevation);
        if (top - bottom <= Clearance) return null;

        Vector2 axis = (wall.axisEnd - wall.axisStart).normalized;
        Vector2 cross = new Vector2(-axis.y, axis.x);
        Vector2 hostAxis = (host.axisEnd - host.axisStart).normalized;
        Vector2 front = new Vector2(-hostAxis.y, hostAxis.x);
        if (Vector2.Dot(front, atStart ? axis : -axis) < 0f) front = -front;
        Vector2 hostNormal = new Vector2(Vector2.Dot(front, axis), Vector2.Dot(front, cross));
        float half = wall.thickness * .5f;
        float endpoint = (atStart ? 0f : wall.Length) + cut;
        Vector2 left = new Vector2(endpoint - slope * half, -half);
        Vector2 right = new Vector2(endpoint + slope * half, half);
        float run = wall.Length * .49f;
        if (wallOpenings != null)
            foreach (var opening in wallOpenings)
            {
                if (opening.hostWallId != wall.wallId || opening.width <= 0f || opening.height <= 0f) continue;
                float fromEnd = (atStart ? opening.axisPosition01 : 1f - opening.axisPosition01) * wall.Length;
                run = Mathf.Min(run, fromEnd - opening.width * .5f);
            }

        float alongLeft = AlongHost(left), alongRight = AlongHost(right);
        float occupiedMin = Mathf.Min(alongLeft, alongRight), occupiedMax = Mathf.Max(alongLeft, alongRight);
        if (premisesOpenings != null)
            foreach (var opening in premisesOpenings)
            {
                if (!HostOpening(opening)) continue;
                float center = opening.axisPosition01 * host.Length;
                if (center + opening.width * .5f > occupiedMin && center - opening.width * .5f < occupiedMax)
                    return null;
            }

        float radius = PreferredRadius;
        if (!Limit(left, -1f) || !Limit(right, 1f) || radius - coat < MinimumRadius) return null;
        return new BistroBuilderWallEndFillet(atStart, bottom, top, Make(left, -1f), Make(right, 1f));

        float AlongHost(Vector2 point) =>
            Vector2.Dot(wall.axisStart + axis * point.x + cross * point.y - host.axisStart, hostAxis);

        bool HostOpening(BistroBuilderOpeningRecord opening) =>
            opening.hostWallId == host.wallId && opening.width > 0f && opening.height > 0f &&
            host.baseElevation + opening.bottomElevation < wall.baseElevation + top &&
            host.baseElevation + opening.bottomElevation + opening.height > wall.baseElevation + bottom;

        Vector2 CenterPerMetre(Vector2 side) => (hostNormal + side) / (1f + Vector2.Dot(hostNormal, side));

        bool Limit(Vector2 corner, float side)
        {
            var normal = new Vector2(0f, side);
            if (Mathf.Abs(Vector2.Dot(normal, hostNormal)) > .95f) return false;
            Vector2 center = CenterPerMetre(normal);
            Vector2 onHost = center - hostNormal;
            float onWall = (center - normal).x * (atStart ? 1f : -1f);
            float cornerFromEnd = atStart ? corner.x : wall.Length - corner.x;
            if (onWall <= .001f) return false;
            radius = Mathf.Min(radius, (run - cornerFromEnd - Clearance) / onWall);

            float at = AlongHost(corner);
            float travel = Vector2.Dot(axis * onHost.x + cross * onHost.y, hostAxis);
            float free = travel > 0f ? host.Length - at : at;
            if (premisesOpenings != null)
                foreach (var opening in premisesOpenings)
                {
                    if (!HostOpening(opening)) continue;
                    float edge = opening.axisPosition01 * host.Length - Mathf.Sign(travel) * opening.width * .5f;
                    float distance = (edge - at) * Mathf.Sign(travel);
                    if (distance >= 0f) free = Mathf.Min(free, distance);
                }
            radius = Mathf.Min(radius, (free - Clearance) / Mathf.Max(.001f, Mathf.Abs(travel)));
            return true;
        }

        Arc Make(Vector2 corner, float side)
        {
            var normal = new Vector2(0f, side);
            Vector2 unitCenter = CenterPerMetre(normal);
            return new Arc(corner + unitCenter * coat, corner + unitCenter * radius, hostNormal, normal, radius - coat);
        }
    }

    internal bool Covers(float low, float high) => low >= Bottom - .0001f && high <= Top + .0001f;

    internal bool Matches(Vector3 left, Vector3 right) =>
        (new Vector2(left.x, left.z) - Left.Corner).sqrMagnitude < .000001f &&
        (new Vector2(right.x, right.z) - Right.Corner).sqrMagnitude < .000001f;

    internal bool TryGetArc(Vector2 point, out Arc arc)
    {
        arc = point.y < 0f ? Left : Right;
        Vector2 normal = (arc.Center - point).normalized;
        return Mathf.Abs((arc.Center - point).magnitude - arc.Radius) < .001f &&
            Mathf.Abs(Vector2.Dot(normal, arc.HostNormal) - Mathf.Cos(arc.DistanceFromHost(point) / arc.Radius)) < .001f &&
            Vector2.Dot(normal, arc.WallNormal) >= Vector2.Dot(arc.HostNormal, arc.WallNormal) - .001f;
    }

    internal static void Apply(BistroBuilderWallEndFillet start, BistroBuilderWallEndFillet end,
        List<Vector3> vertices, List<Vector3> normals, List<Vector2> uv, List<int> indices)
    {
        int baseVertexCount = vertices.Count;
        indices.Clear();
        for (int i = 0; i < baseVertexCount; i += 24)
        {
            float low = vertices[i].y, high = vertices[i + 2].y;
            bool startRounded = start != null && start.Covers(low, high) && start.Matches(vertices[i + 5], vertices[i]);
            bool endRounded = end != null && end.Covers(low, high) && end.Matches(vertices[i + 4], vertices[i + 1]);

            if (startRounded) ReplaceEnd(start, 5, 6, 0, 3);
            if (endRounded) ReplaceEnd(end, 4, 7, 1, 2);

            for (int side = 0; side < 6; side++)
            {
                // The curved return opens into the perimeter solid, so there is no coincident end cap.
                if (side == 2 && startRounded || side == 3 && endRounded) continue;
                int first = i + side * 4;
                Vector3 normal = Vector3.Cross(vertices[first + 1] - vertices[first],
                    vertices[first + 2] - vertices[first]).normalized;
                if (normal.sqrMagnitude > .5f)
                    for (int j = first; j < first + 4; j++) normals[j] = normal;
                AddIndices(first, false, false);
            }

            void ReplaceEnd(BistroBuilderWallEndFillet profile, int leftLo, int leftHi, int rightLo, int rightHi)
            {
                Side(profile.Left, i + leftLo, i + leftHi);
                Side(profile.Right, i + rightLo, i + rightHi);
            }

            void Side(Arc arc, int loIndex, int hiIndex)
            {
                vertices[loIndex] = Position(arc.Point(1f), low);
                vertices[hiIndex] = Position(arc.Point(1f), high);
                for (int segment = 0; segment < Segments; segment++)
                {
                    float t0 = segment / (float)Segments, t1 = (segment + 1) / (float)Segments;
                    Vector2 a = arc.Point(t0), b = arc.Point(t1);
                    Vector3 na = Position(arc.Normal(t0), 0f), nb = Position(arc.Normal(t1), 0f);
                    AddFace(Position(a, low), Position(b, low), Position(b, high), Position(a, high),
                        na, nb, arc.Length * t0, arc.Length * t1, false);
                    AddFace(Position(arc.Corner, high), Position(a, high), Position(b, high), Position(b, high),
                        Vector3.up, Vector3.up, 0, 0, true);
                    AddFace(Position(arc.Corner, low), Position(a, low), Position(b, low), Position(b, low),
                        Vector3.down, Vector3.down, 0, 0, true);
                }
            }
        }

        void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb,
            float u0, float u1, bool triangle)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            normals.Add(na); normals.Add(nb); normals.Add(nb); normals.Add(na);
            uv.Add(new Vector2(u0, a.y)); uv.Add(new Vector2(u1, b.y));
            uv.Add(new Vector2(u1, c.y)); uv.Add(new Vector2(u0, d.y));
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb) < 0f;
            AddIndices(i, flip, triangle);
        }

        void AddIndices(int i, bool flip, bool triangle)
        {
            indices.Add(i); indices.Add(i + (flip ? 2 : 1)); indices.Add(i + (flip ? 1 : 2));
            if (triangle) return;
            indices.Add(i); indices.Add(i + (flip ? 3 : 2)); indices.Add(i + (flip ? 2 : 3));
        }
    }

    private static Vector3 Position(Vector2 xz, float y) => new Vector3(xz.x, y, xz.y);
}
