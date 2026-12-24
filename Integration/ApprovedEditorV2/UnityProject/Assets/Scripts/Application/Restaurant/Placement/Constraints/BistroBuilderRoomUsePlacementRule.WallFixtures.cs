using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public sealed partial class BistroBuilderRoomUsePlacementRule
{
    private const float FaceClearance = .002f;
    private const float FitClearance = .015f;
    private const float PoseTolerance = .012f;
    private readonly List<RoomWallFace> roomWalls = new();
    private readonly List<RestaurantPlacementShape> wallVolumes = new();
    private RestaurantAreaMember restoringSavedMember;
    private readonly ConditionalWeakTable<RestaurantAreaMember, RestoredFixturePose> legacyWallFixtures = new();

    private sealed class RestoredFixturePose
    {
        public Vector3 Position;
        public Quaternion Rotation;
    }

    private sealed class RoomWallFace
    {
        public BistroBuilderWallRecord Wall;
        public IReadOnlyList<Vector2> RoomBoundary;
        public BistroBuilderRoomUse Use;
        public Vector2 Tangent;
        public Vector2 Inward;
        public float Start;
        public float End;
        public List<BistroBuilderOpeningRecord> Openings;

        public Vector2 SurfaceStart => Wall.axisStart + Inward * (Wall.thickness * .5f + FaceClearance);

        public Vector3 RootAt(RestaurantPlaceableItemDefinition item, float distance)
        {
            float inset = item.WallMountFromCenteredRoot ? item.DepthCentimeters * .005f + FitClearance : 0f;
            Vector2 point = SurfaceStart + Tangent * distance + Inward * inset;
            return new Vector3(point.x, Wall.baseElevation, point.y);
        }

        public Quaternion Rotation => Quaternion.LookRotation(new Vector3(Inward.x, 0, Inward.y));

        public bool Fits(RestaurantPlaceableItemDefinition item, float distance)
        {
            if ((item.AllowedRoomUses & Use) == 0) return false;
            float halfWidth = item.WidthCentimeters * .005f + FitClearance;
            float bottom = item.WallMountBottomMeters;
            float top = bottom + item.HeightCentimeters * .01f;
            if (distance - halfWidth < Start || distance + halfWidth > End || top > Wall.height)
                return false;
            if (Openings != null)
                foreach (var opening in Openings)
                    if (Mathf.Abs(opening.axisPosition01 * Wall.Length - distance) < opening.width * .5f + halfWidth &&
                        bottom < opening.bottomElevation + opening.height && top > opening.bottomElevation)
                        return false;
            return true;
        }
    }

    private void RefreshRoomWalls(BistroBuilderEditSession session)
    {
        roomWalls.Clear();
        wallVolumes.Clear();
        if (session == null) return;
        var openingsByWall = new Dictionary<BistroBuilderEditId, List<BistroBuilderOpeningRecord>>();
        IndexOpenings(session.PremisesBoundaryOpenings, openingsByWall);
        IndexOpenings(session.Draft.openings, openingsByWall);
        AddWallVolumes(session.PremisesBoundaryWalls, openingsByWall);
        AddWallVolumes(session.Draft.walls, openingsByWall);
        foreach (var room in rooms)
        {
            AddWallFaces(room.Room.boundary, room.Use, session.PremisesBoundaryWalls, openingsByWall);
            AddWallFaces(room.Room.boundary, room.Use, session.Draft.walls, openingsByWall);
        }
    }

    private void AddWallVolumes(IReadOnlyList<BistroBuilderWallRecord> walls,
        Dictionary<BistroBuilderEditId, List<BistroBuilderOpeningRecord>> openingsByWall)
    {
        foreach (var wall in walls)
        {
            if (wall == null || wall.Length <= .001f || wall.thickness <= 0f) continue;
            Vector2 tangent = (wall.axisEnd - wall.axisStart).normalized;
            var axis = new Vector3(tangent.x, 0f, tangent.y);
            var origin = new Vector3(wall.axisStart.x, wall.baseElevation, wall.axisStart.y);
            openingsByWall.TryGetValue(wall.wallId, out var openings);
            BistroBuilderWallGeometryBuilder.VisitSolidSections(wall, openings, (x0, x1, bottom, top) =>
                wallVolumes.Add(new RestaurantPlacementShape(origin + axis * ((x0 + x1) * .5f),
                    axis, Vector3.Cross(axis, Vector3.up), new Vector2((x1 - x0) * .5f, wall.thickness * .5f),
                    0f, BistroBuilderSpatialHeightRange.Between(origin.y + bottom, origin.y + top))));
        }
    }

    private bool IntersectsWall(RestaurantPlaceableItemDefinition item, RestaurantPlacementFootprint footprint,
        RestaurantPlacementShape shape, Vector3 position, Quaternion rotation)
    {
        float bottom = position.y + (item.WallMountFromCenteredRoot ? item.WallMountBottomMeters : 0f);
        if (item.RequiresTabletopSupport &&
            BistroBuilderDisplayMount.TryGetTabletopHeight(footprint, position, rotation, out float tabletop))
            bottom = tabletop;
        float height = item.HeightCentimeters * .01f * Mathf.Abs(footprint.transform.lossyScale.y);
        // Keep tilted equipment conservative when checking openings.
        var range = height > 0f && (rotation * Vector3.up).y > .99999f
            ? BistroBuilderSpatialHeightRange.Between(bottom, bottom + height) : default;
        var volume = new RestaurantPlacementShape(shape.Center, shape.RightAxis, shape.ForwardAxis,
            shape.HalfExtents, 0f, range);
        foreach (var wall in wallVolumes)
            if (RestaurantPlacementCollisionUtility.HasPhysicalOverlap(volume, wall)) return true;
        return false;
    }

    private bool FrontIsWalled(RestaurantPlaceableObject item, RestaurantPlacementShape shape, Vector3 position)
    {
        var access = item.GetComponentInChildren<IBistroBuilderFrontAccess>();
        if (access == null || access.FrontAccessMeters <= 0f) return false;
        float half = access.FrontAccessMeters * .5f;
        var zone = new RestaurantPlacementShape(shape.Center + shape.ForwardAxis * (shape.HalfDepth + half),
            shape.RightAxis, shape.ForwardAxis, new Vector2(shape.HalfWidth * .8f, half), 0f,
            BistroBuilderSpatialHeightRange.Between(position.y, position.y + 1.7f));
        foreach (var wall in wallVolumes)
            if (RestaurantPlacementCollisionUtility.HasPhysicalOverlap(zone, wall)) return true;
        return false;
    }

    private static string WallOverlapMessage(RestaurantPlaceableObject item) =>
        "Separa «" + item.DisplayName + "» de la pared. El objeto invade el muro.";

    public bool ValidateWallIntersections(IEnumerable<RestaurantPlaceableObject> items, out string error)
    {
        RefreshRoomAreas();
        foreach (var item in items)
        {
            if (item == null || item.ItemDefinition == null ||
                !item.TryGetComponent<RestaurantPlacementFootprint>(out var footprint) ||
                !IntersectsWall(item.ItemDefinition, footprint, footprint.BuildCurrentShape(),
                    item.transform.position, item.transform.rotation)) continue;
            error = WallOverlapMessage(item);
            return false;
        }
        error = string.Empty;
        return true;
    }

    private static void IndexOpenings(IReadOnlyList<BistroBuilderOpeningRecord> openings,
        Dictionary<BistroBuilderEditId, List<BistroBuilderOpeningRecord>> index)
    {
        foreach (var opening in openings)
        {
            if (opening == null) continue;
            if (!index.TryGetValue(opening.hostWallId, out var hostOpenings))
            {
                hostOpenings = new List<BistroBuilderOpeningRecord>();
                index.Add(opening.hostWallId, hostOpenings);
            }
            hostOpenings.Add(opening);
        }
    }

    private void AddWallFaces(IReadOnlyList<Vector2> boundary, BistroBuilderRoomUse use, IReadOnlyList<BistroBuilderWallRecord> walls,
        Dictionary<BistroBuilderEditId, List<BistroBuilderOpeningRecord>> openingsByWall)
    {
        for (int i = 0; i < boundary.Count; i++)
        {
            Vector2 start = boundary[i], end = boundary[(i + 1) % boundary.Count];
            Vector2 edge = end - start;
            if (edge.sqrMagnitude < .0001f) continue;
            Vector2 inward = new Vector2(-edge.y, edge.x).normalized;
            if (!BistroBuilderRoomUses.ContainsPoint(boundary, (start + end) * .5f + inward * .025f))
                inward = -inward;
            foreach (var wall in walls)
            {
                if (wall == null || wall.Length < .01f ||
                    Mathf.Abs(Vector2.Dot(wall.axisStart - start, inward)) > .01f ||
                    Mathf.Abs(Vector2.Dot(wall.axisEnd - start, inward)) > .01f)
                    continue;
                Vector2 tangent = (wall.axisEnd - wall.axisStart).normalized;
                float a = Vector2.Dot(start - wall.axisStart, tangent);
                float b = Vector2.Dot(end - wall.axisStart, tangent);
                float first = Mathf.Max(0, Mathf.Min(a, b));
                float last = Mathf.Min(wall.Length, Mathf.Max(a, b));
                if (last - first < .025f) continue;
                openingsByWall.TryGetValue(wall.wallId, out var openings);
                roomWalls.Add(new RoomWallFace
                {
                    Wall = wall, Tangent = tangent, Inward = inward,
                    RoomBoundary = boundary, Use = use, Start = first, End = last, Openings = openings
                });
            }
        }
    }

    public bool TryPickWallFixture(RestaurantPlaceableItemDefinition item, Ray ray, float maximumDistance, out Pose pose)
    {
        RefreshRoomAreas();
        pose = default;
        float nearest = maximumDistance;
        bool found = false;
        foreach (var wall in roomWalls)
        {
            Vector3 normal = new Vector3(wall.Inward.x, 0, wall.Inward.y);
            if (Vector3.Dot(ray.direction, normal) >= -.0001f) continue;
            var plane = new Plane(normal, new Vector3(wall.SurfaceStart.x, wall.Wall.baseElevation, wall.SurfaceStart.y));
            if (!plane.Raycast(ray, out float distance) || distance >= nearest) continue;
            Vector3 hit = ray.GetPoint(distance);
            float along = AlongWall(wall, hit);
            if (hit.y < wall.Wall.baseElevation || hit.y > wall.Wall.baseElevation + wall.Wall.height ||
                !wall.Fits(item, along)) continue;
            nearest = distance;
            pose = new Pose(wall.RootAt(item, along), wall.Rotation);
            found = true;
        }
        return found;
    }

    public bool TryFindWallFixturePose(RestaurantPlaceableItemDefinition item, Vector3 near, bool sameRoomOnly, out Pose pose)
    {
        RefreshRoomAreas();
        float nearest = float.PositiveInfinity;
        pose = default;
        bool found = false;
        foreach (var wall in roomWalls)
        {
            if (sameRoomOnly && !BistroBuilderRoomUses.ContainsPoint(wall.RoomBoundary, new Vector2(near.x, near.z))) continue;
            float inset = item.DimensionsCentimeters.x * .005f + FitClearance * 2f;
            float first = wall.Start + inset, last = wall.End - inset;
            if (first > last) continue;
            float center = Mathf.Clamp(AlongWall(wall, near), first, last);
            ConsiderMount(wall, item, near, center, ref nearest, ref found, ref pose);
            ConsiderMount(wall, item, near, first, ref nearest, ref found, ref pose);
            ConsiderMount(wall, item, near, last, ref nearest, ref found, ref pose);
            if (wall.Openings == null) continue;
            foreach (var opening in wall.Openings)
            {
                float axis = opening.axisPosition01 * wall.Wall.Length;
                float clearance = opening.width * .5f + inset;
                ConsiderMount(wall, item, near, axis - clearance, ref nearest, ref found, ref pose);
                ConsiderMount(wall, item, near, axis + clearance, ref nearest, ref found, ref pose);
            }
        }
        return found;
    }

    private static void ConsiderMount(RoomWallFace wall, RestaurantPlaceableItemDefinition item, Vector3 near,
        float distance, ref float nearest, ref bool found, ref Pose pose)
    {
        if (!wall.Fits(item, distance)) return;
        var position = wall.RootAt(item, distance);
        float squareDistance = (position - near).sqrMagnitude;
        if (squareDistance >= nearest) return;
        nearest = squareDistance;
        pose = new Pose(position, wall.Rotation);
        found = true;
    }

    public bool HasWallSupport(RestaurantPlaceableItemDefinition item, Vector3 position, Quaternion rotation)
    {
        RefreshRoomAreas();
        foreach (var wall in roomWalls)
        {
            float along = AlongWall(wall, position);
            if (wall.Fits(item, along) && (position - wall.RootAt(item, along)).sqrMagnitude <= PoseTolerance * PoseTolerance &&
                Quaternion.Angle(rotation, wall.Rotation) <= 1f)
                return true;
        }
        return false;
    }

    private static float AlongWall(RoomWallFace wall, Vector3 point) =>
        Vector2.Dot(new Vector2(point.x, point.z) - wall.SurfaceStart, wall.Tangent);

    public RestaurantPlacementValidationResult ValidateRestoredPlaceable(RestaurantPlacementValidationService validator,
        RestaurantAreaMember member, RestaurantPlaceableItemDefinition item)
    {
        // An existing save can be opened and corrected even if an old build allowed a wall intersection.
        restoringSavedMember = member;
        try
        {
            return item.RequiresWallSupport || item.RequiresTabletopSupport
                ? ValidateRestoredSupportedItem(validator, member, item)
                : validator.ValidateCurrentPlacement(member);
        }
        finally { restoringSavedMember = null; }
    }

    private RestaurantPlacementValidationResult ValidateRestoredSupportedItem(RestaurantPlacementValidationService validator,
        RestaurantAreaMember member, RestaurantPlaceableItemDefinition item)
    {
        var initial = validator.ValidateCurrentPlacement(member);
        if (initial.IsValid) return initial;

        // Older saves could contain an unsupported fixture. Repair wall mounts
        // inside their room and preserve the original pose if no mount is available.
        var transform = member.transform;
        var original = new Pose(transform.position, transform.rotation);
        if (item.RequiresWallSupport && TryFindWallFixturePose(item, original.position, true, out var repaired))
        {
            transform.SetPositionAndRotation(repaired.position, repaired.rotation);
            Physics.SyncTransforms();
            var validated = validator.ValidateCurrentPlacement(member);
            if (validated.IsValid) return validated;
            transform.SetPositionAndRotation(original.position, original.rotation);
            Physics.SyncTransforms();
        }
        legacyWallFixtures.Remove(member);
        legacyWallFixtures.Add(member, new RestoredFixturePose { Position = original.position, Rotation = original.rotation });
        return validator.ValidateCurrentPlacement(member);
    }

    private bool IsRestoringPreviouslyPlacedFixture(RestaurantAreaMember member, Vector3 position, Quaternion rotation) =>
        legacyWallFixtures.TryGetValue(member, out var pose) && (position - pose.Position).sqrMagnitude < .000001f &&
        Quaternion.Angle(rotation, pose.Rotation) < .1f;

    public bool ValidateWallFixturesInDraft(out string error)
    {
        error = string.Empty;
        var registry = FindFirstObjectByType<RestaurantPlaceableRegistry>();
        if (registry == null) return true;
        if (!ValidateWallIntersections(registry.RegisteredPlaceables, out error)) return false;
        foreach (var item in registry.RegisteredPlaceables)
        {
            if (item == null || item.ItemDefinition == null || !item.ItemDefinition.RequiresWallSupport ||
                !item.TryGetComponent(out RestaurantAreaMember member) ||
                IsRestoringPreviouslyPlacedFixture(member, item.transform.position, item.transform.rotation) ||
                HasWallSupport(item.ItemDefinition, item.transform.position, item.transform.rotation)) continue;
            error = "Reubica «" + item.DisplayName + "» en una pared compatible antes de aplicar estos cambios.";
            return false;
        }
        return true;
    }
}
