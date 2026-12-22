using System.Collections.Generic;
using UnityEngine;

/// <summary>Continues the premises finish along structurally connected interior walls.</summary>
internal static class BistroBuilderPerimeterFinishProjection
{
    internal static string WallSuffix(BistroBuilderEditId wallId) => "_Join_" + wallId.Value;

    private static Dictionary<BistroBuilderEditId, (BistroBuilderWallRecord Host, Vector2 Point)> ConnectedWalls(
        List<BistroBuilderWallRecord> perimeter, List<BistroBuilderWallRecord> partitions)
    {
        var links = new Dictionary<BistroBuilderEditId, (BistroBuilderWallRecord Host, Vector2 Point)>();
        var frontier = new Queue<BistroBuilderWallRecord>(perimeter);
        while (frontier.Count > 0)
        {
            var host = frontier.Dequeue();
            foreach (var wall in partitions)
            {
                if (host.wallId == wall.wallId || host.buildPlaneId != wall.buildPlaneId ||
                    links.ContainsKey(wall.wallId) ||
                    Mathf.Min(host.baseElevation + host.height, wall.baseElevation + wall.height) <=
                    Mathf.Max(host.baseElevation, wall.baseElevation) + .005f) continue;
                if (!TryConnect(host, wall, out Vector2 point)) continue;
                links.Add(wall.wallId, (host, point));
                frontier.Enqueue(wall);
            }
        }
        return links;

        static bool TryConnect(BistroBuilderWallRecord a, BistroBuilderWallRecord b, out Vector2 contact)
        {
            if (Touches(b.axisStart, a)) { contact = b.axisStart; return true; }
            if (Touches(b.axisEnd, a)) { contact = b.axisEnd; return true; }
            if (Touches(a.axisStart, b)) { contact = a.axisStart; return true; }
            contact = a.axisEnd;
            return Touches(contact, b);
        }

        static bool Touches(Vector2 point, BistroBuilderWallRecord wall)
        {
            Vector2 axis = wall.axisEnd - wall.axisStart;
            if (axis.sqrMagnitude < .000025f) return false;
            float t = Mathf.Clamp01(Vector2.Dot(point - wall.axisStart, axis) / axis.sqrMagnitude);
            return (point - (wall.axisStart + t * axis)).sqrMagnitude <= .005f * .005f;
        }
    }

    internal static void Build(Transform parent, BistroBuilderEditDocument document,
        BistroBuilderSurfaceFinishPatchRecord patch, Material material, float layer, bool continuous,
        BistroBuilderSurfaceLibrary.Finish finish)
    {
        var perimeter = document.walls.FindAll(w => BistroBuilderPremisesBoundaryRuntimeProvider.IsBoundaryWall(w.wallId));
        if (perimeter.Count == 0) return;

        bool baseFinish = BistroBuilderSurfaceCoverage.IsPremises(patch);
        bool skirting = patch.surfaceRole == "skirting";
        float coat = (skirting ? (baseFinish ? .008f : .012f) : (baseFinish ? .004f : .006f)) + layer;
        float winding = 0f;
        var boundary = patch.fallbackBoundary;
        for (int i = 0; i < boundary.Count; i++)
        {
            Vector2 a = boundary[i], b = boundary[(i + 1) % boundary.Count];
            winding += a.x * b.y - a.y * b.x;
        }

        var partitions = document.walls.FindAll(w => w.buildPlaneId == patch.buildPlaneId &&
            !BistroBuilderPremisesBoundaryRuntimeProvider.IsBoundaryWall(w.wallId));
        var connections = baseFinish ? ConnectedWalls(perimeter, partitions) : null;
        foreach (var wall in partitions)
        {

            Vector2 direction = (wall.axisEnd - wall.axisStart).normalized;
            bool start = FindContact(true, out var host, out var origin, out var textureDirection,
                out float slope, out float offset, out float facing);
            if (!start && !FindContact(false, out host, out origin, out textureDirection, out slope, out offset, out facing))
            {
                if (!baseFinish || !connections.TryGetValue(wall.wallId, out var link)) continue;
                host = link.Host;
                origin = host.axisStart;
                textureDirection = (host.axisEnd - host.axisStart).normalized;
                start = (link.Point - wall.axisStart).sqrMagnitude <= (link.Point - wall.axisEnd).sqrMagnitude;
                offset = Vector2.Dot(link.Point - (start ? wall.axisStart : wall.axisEnd), direction);
            }
            bool finishStart = start;
            bool finishEnd = !start || !baseFinish && FindContact(false, out _, out _, out _, out _, out _, out _);

            var section = wall.DeepClone();
            if (skirting)
            {
                section.baseElevation = baseFinish ? Mathf.Max(wall.baseElevation, host.baseElevation) : wall.baseElevation;
                float trimTop = baseFinish ? host.baseElevation + Mathf.Min(patch.SkirtingHeight, host.height) : wall.baseElevation + patch.SkirtingHeight;
                section.height = Mathf.Min(wall.baseElevation + wall.height, trimTop) - section.baseElevation;
                if (section.height < .001f) continue;
            }
            else section.height += .002f;

            var openings = new List<BistroBuilderOpeningRecord>();
            foreach (var opening in document.openings)
            {
                if (opening.hostWallId != wall.wallId) continue;
                var copy = opening.DeepClone();
                copy.bottomElevation += wall.baseElevation - section.baseElevation;
                openings.Add(copy);
            }

            var filletStart = BistroBuilderWallEndFillet.Resolve(section, openings, perimeter, document.openings, true, coat);
            var filletEnd = BistroBuilderWallEndFillet.Resolve(section, openings, perimeter, document.openings, false, coat);
            var primary = start ? filletStart : filletEnd;
            if (!baseFinish && primary == null && (finishStart ? filletEnd : filletStart) == null) continue;
            var mesh = BistroBuilderWallGeometryBuilder.Build(section, openings, document.walls, perimeter, coat, document.openings);
            Vector2 side = new Vector2(-direction.y, direction.x);
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            float clip = (start ? 0f : wall.Length) + offset;
            float half = wall.thickness * .5f + coat;
            var visibleCurves = baseFinish ? null : new HashSet<int>();
            var profileFaces = !skirting && finish != null && finish.HasFlutes ? new HashSet<int>() : null;
            for (int face = 0; face < vertices.Length; face += 4)
            {
                Vector3 normal = normals[face];
                bool lateral = Mathf.Abs(normal.z) > .999f;
                bool horizontal = Mathf.Abs(normal.y) > .999f;
                float outerZ = 0f;
                for (int i = face; i < face + 4; i++)
                    if (Mathf.Abs(vertices[i].z) > Mathf.Abs(outerZ)) outerZ = vertices[i].z;
                var pointOnCurve = new Vector2(vertices[face + 1].x, vertices[face + 1].z);
                bool rounded = !horizontal && Mathf.Abs(outerZ) > half + .0002f;
                BistroBuilderWallEndFillet active = null;
                BistroBuilderWallEndFillet.Arc arc = default;
                if (rounded)
                {
                    if (filletStart != null && filletStart.TryGetArc(pointOnCurve, out arc)) active = filletStart;
                    else if (filletEnd != null && filletEnd.TryGetArc(pointOnCurve, out arc)) active = filletEnd;
                }

                if (lateral || active != null) profileFaces?.Add(face / 4);
                float sign = lateral && normal.z < 0f || active != null && outerZ < 0f ? -1f : 1f;
                float z = sign * half;
                float join = clip + slope * z;
                float uAtJoin = Vector2.Dot(wall.axisStart + direction * join + side * z - origin, textureDirection);
                if (baseFinish && primary != null && (lateral || active != null))
                {
                    var mainArc = sign < 0f ? primary.Left : primary.Right;
                    Vector2 tangent = mainArc.Point(0f);
                    uAtJoin = Vector2.Dot(wall.axisStart + direction * tangent.x + side * tangent.y - origin, textureDirection) +
                        (primary.AtStart ? 1f : -1f) * sign * mainArc.Length;
                    join = mainArc.Point(1f).x;
                }
                if (!baseFinish && active != null && sign == facing &&
                    (active.AtStart ? finishStart : finishEnd))
                    visibleCurves.Add(face / 4);

                for (int i = face; i < face + 4; i++)
                {
                    Vector3 point = vertices[i];
                    float u = !baseFinish
                        ? Vector2.Dot(wall.axisStart + direction * point.x - origin, textureDirection)
                        : uAtJoin + (point.x - join) * sign;
                    if (active != null)
                    {
                        float run = (arc.DistanceFromHost(new Vector2(point.x, point.z)) - arc.Length) *
                            (active.AtStart ? 1f : -1f);
                        if (baseFinish) u = uAtJoin + (arc.Point(1f).x - join + run) * sign;
                        else
                        {
                            float orientation = Vector2.Dot(direction, textureDirection);
                            u += (arc.Point(1f).x - point.x + run) * orientation;
                            if (!continuous) u -= Vector2.Dot(wall.axisStart - origin, textureDirection);
                        }
                    }
                    float heightOrigin = baseFinish ? host.baseElevation : wall.baseElevation;
                    float v = point.y + section.baseElevation - heightOrigin;
                    if (horizontal) v += point.z - z;
                    else if (!lateral && active == null) u += point.z - z;
                    uv[i] = new Vector2(u, v);
                    Vector2 flat = wall.axisStart + direction * point.x + side * point.z;
                    vertices[i] = new Vector3(flat.x, section.baseElevation + point.y, flat.y);
                    Vector3 local = normals[i];
                    normals[i] = new Vector3(direction.x * local.x + side.x * local.z, local.y,
                        direction.y * local.x + side.y * local.z);
                }
            }

            if (!baseFinish)
            {
                if (visibleCurves.Count == 0)
                {
                    if (Application.isPlaying) Object.Destroy(mesh);
                    else Object.DestroyImmediate(mesh);
                    continue;
                }
                var sourceIndices = mesh.triangles;
                var indices = new List<int>();
                for (int i = 0; i < sourceIndices.Length; i += 3)
                {
                    if (!visibleCurves.Contains(sourceIndices[i] / 4)) continue;
                    indices.Add(sourceIndices[i]); indices.Add(sourceIndices[i + 1]); indices.Add(sourceIndices[i + 2]);
                }
                mesh.SetTriangles(indices, 0);
            }
            mesh.name = "BB_Surface_" + patch.surfaceRole + WallSuffix(wall.wallId);
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            if (profileFaces != null) BistroBuilderWallFinishRelief.Apply(mesh, finish.flutePitchMeters, finish.fluteDepthMeters, profileFaces);
            BistroBuilderSurfaceFinishVisuals.CreateRenderer(parent, parent.name + WallSuffix(wall.wallId), mesh, material);

            bool FindContact(bool atStart, out BistroBuilderWallRecord source, out Vector2 textureOrigin,
                out Vector2 textureAxis, out float faceSlope, out float faceOffset, out float roomSide)
            {
                roomSide = 0f;
                textureOrigin = textureAxis = default;
                if (!BistroBuilderWallJoins.TryGetPremisesCut(wall, perimeter, atStart, coat,
                    out source, out faceSlope, out faceOffset)) return false;

                Vector2 endpoint = atStart ? wall.axisStart : wall.axisEnd;
                Vector2 towardInterior = atStart ? direction : -direction;
                for (int i = 0; i < boundary.Count; i++)
                {
                    Vector2 a = boundary[i], edge = boundary[(i + 1) % boundary.Count] - a;
                    float length = edge.magnitude;
                    if (length < .001f) continue;
                    Vector2 tangent = edge / length;
                    float order = winding >= 0f ? 1f : -1f;
                    Vector2 inward = new Vector2(-tangent.y, tangent.x) * order;
                    float along = Vector2.Dot(endpoint - a, tangent);
                    if (along < -.005f || along > length + .005f) continue;
                    if (baseFinish)
                    {
                        if (Mathf.Abs(Vector2.Dot(source.axisStart - a, inward)) > .005f ||
                            Mathf.Abs(Vector2.Dot(source.axisEnd - a, inward)) > .005f ||
                            Vector2.Dot(towardInterior, inward) <= .005f) continue;
                    }
                    else
                    {
                        if (Mathf.Abs(Vector2.Dot(wall.axisStart - a, inward)) > .005f ||
                            Mathf.Abs(Vector2.Dot(wall.axisEnd - a, inward)) > .005f) continue;
                        roomSide = Mathf.Sign(Vector2.Dot(new Vector2(-direction.y, direction.x), inward));
                    }
                    textureOrigin = a;
                    textureAxis = tangent * order;
                    return true;
                }
                return false;
            }
        }
    }
}
