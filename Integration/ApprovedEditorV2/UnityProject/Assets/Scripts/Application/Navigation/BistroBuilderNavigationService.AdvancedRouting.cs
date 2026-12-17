using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Extensiones avanzadas de Navegacion 17 para aproximaciones operativas,
/// rutas hibridas y validacion dinamica sin duplicar la geometria del NavMesh.
/// </summary>
public sealed partial class BistroBuilderNavigationService
{
    private readonly struct DockCandidate
    {
        public readonly Vector3 point;
        public readonly float bound;
        public readonly int ordinal;

        public DockCandidate(Vector3 point, float bound, int ordinal)
        {
            this.point = point;
            this.bound = bound;
            this.ordinal = ordinal;
        }
    }

    // Owned by one pending trip. Geometry samples are never retained across
    // frames. A topology or destination change invalidates all prior work.
    private sealed class DockSearch
    {
        public Vector3 origin, destination;
        public float radius, score = float.PositiveInfinity;
        public BistroBuilderNavigationAgentMask agent;
        public int revision, cursor, winningOrdinal = int.MaxValue;
        public bool isolated;
        public readonly List<DockCandidate> candidates = new(80);
        public readonly List<Vector3> trial = new(48);
        public readonly List<Vector3> best = new(48);

        public bool Matches(Vector3 from, Vector3 to, float r, BistroBuilderNavigationAgentMask mask, int version)
            => revision == version && origin.Equals(from) && destination.Equals(to) && radius == r && agent == mask;
    }

    private bool TryBuildOperationalDockRoute(
        string requesterId,
        BistroBuilderNavigationAgentMask agent,
        Vector3 origin,
        Vector3 destination,
        float mobilityRadius,
        List<Vector3> points,
        out float length, NavigationTripRuntime pending)
    {
        length = 0f;
        var search = pending?.dock ?? new DockSearch
        {
            origin = origin, destination = destination, radius = mobilityRadius,
            agent = agent, revision = Revision, isolated = isolatedGoal
        };
        isolatedGoal = search.isolated;
        if (pending != null) pending.dock = null;
        var candidateRoute = search.trial;
        var bestRoute = search.best;
        float bestScore = search.score;
        const int angularSamples = 16;
        float[] rings = { 0.55f, 0.8f, 1.05f, 1.3f, 1.6f };
#if UNITY_EDITOR
        bool legacy = B11UseLegacyDockForQA;
#else
        const bool legacy = false;
#endif
        if (!legacy) BeginDockStructuralCache();
        try
        {
        // Search promising docks first. Every admissible lower bound is
        // ordered before A*; an incumbent can rule out all remaining
        // candidates without changing which route minimizes the full score.
        // Original order is the tie-breaker to keep the historical result.
        var candidates = search.candidates;
        if (candidates.Count == 0)
        {
            B11DockCalls++;
            int ordinal = 0;
            for (int ring = 0; ring < rings.Length; ring++)
            {
                float distance = rings[ring];
                for (int sample = 0; sample < angularSamples; sample++)
                {
                    float angle = sample * Mathf.PI * 2f / angularSamples;
                    Vector3 candidate = destination +
                        new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                    float bound = Vector3.Distance(origin, candidate) +
                        Vector3.Distance(candidate, destination) * 0.35f;
                    candidates.Add(new DockCandidate(candidate, bound, ordinal++));
                }
            }
            if (!legacy)
                candidates.Sort((left, right) =>
                {
                    int byBound = left.bound.CompareTo(right.bound);
                    return byBound != 0 ? byBound : left.ordinal.CompareTo(right.ordinal);
                });

        }

        int winningOrdinal = search.winningOrdinal;
        for (int index = search.cursor; index < candidates.Count; index++)
        {
            DockCandidate option = candidates[index];
            if (!legacy && option.bound > bestScore) break;
            if (option.bound == bestScore &&
                option.ordinal >= winningOrdinal) continue;

            // Bound the number of alternative A* queries per scheduled slice.
            // Requeue unfinished work without publishing a partial route.
            if (pending != null && index - search.cursor >= 6)
            {
                search.cursor = index;
                search.score = bestScore;
                search.winningOrdinal = winningOrdinal;
                search.isolated = isolatedGoal;
                pending.dock = search;
                return false;
            }

            Vector3 candidate = option.point;
            candidateRoute.Clear();
            bool routeOk = TryBuildNavMeshRoute(
                requesterId, agent, origin, candidate, mobilityRadius,
                candidateRoute, out float routeMeters, out float routeCongestion);
            if (!routeOk)
            {
                candidateRoute.Clear();
                routeOk = TryBuildGridRoute(
                    requesterId, agent, origin, candidate, mobilityRadius,
                    candidateRoute, out routeMeters, out routeCongestion);
            }
            if (!routeOk) continue;

            float score = routeMeters +
                Vector3.Distance(candidate, destination) * 0.35f +
                routeCongestion * congestionWeight;
            if (score > bestScore ||
                (score == bestScore && option.ordinal >= winningOrdinal))
                continue;

            bestScore = score;
            winningOrdinal = option.ordinal;
            bestRoute.Clear();
            bestRoute.AddRange(candidateRoute);
            if (bestRoute.Count == 0 ||
                (bestRoute[bestRoute.Count - 1] - candidate).sqrMagnitude > 0.001f)
                bestRoute.Add(candidate);
        }

        if (bestRoute.Count == 0)
            return false;

        points.Clear();
        points.AddRange(bestRoute);
        if ((points[points.Count - 1] - destination).sqrMagnitude > 0.001f)
            points.Add(destination);

        Vector3 previous = origin;
        for (int i = 0; i < points.Count; i++)
        {
            length += Vector3.Distance(previous, points[i]);
            previous = points[i];
        }
        return true;
        }
        finally
        {
            if (!legacy) EndDockStructuralCache();
        }
    }

    private bool SegmentAllowedForNavMesh(
        Vector3 a,
        Vector3 b,
        float radius,
        BistroBuilderNavigationAgentMask agent,
        string requesterId,
        Vector3 routeStart,
        Vector3 routeEnd)
    {
        float distance = Vector3.Distance(a, b);
        int samples = Mathf.Max(1, Mathf.CeilToInt(
            distance / Mathf.Max(0.15f, gridCellSize * 0.45f)));
        for (int i = 1; i <= samples; i++)
        {
            Vector3 point = Vector3.Lerp(a, b, i / (float)samples);
            if (!IsPointStructurallyTraversableForRoute(
                    point, radius, agent, routeStart, routeEnd))
                return false;
        }
        return true;
    }

    private bool IsPointStructurallyTraversableForRoute(
        Vector3 point,
        float radius,
        BistroBuilderNavigationAgentMask agent,
        Vector3 routeStart,
        Vector3 routeEnd)
    {
        float endpointToleranceSquared =
            interactionEndpointTolerance * interactionEndpointTolerance;
        bool nearEndpoint =
            HorizontalDistanceSquared(point, routeStart) < endpointToleranceSquared ||
            HorizontalDistanceSquared(point, routeEnd) < endpointToleranceSquared;

        if (nearEndpoint) return true;

        // This part of the predicate is *exactly* independent of the
        // destination. Candidate docking trials share many sampling points.
        if (TryGetDockStructuralCached(point, radius, agent, out bool cached))
            return cached;

        bool allowed = areas.Count == 0 || IsInsideAllowedArea(point, agent);
        if (allowed)
        {
            float clearance = Mathf.Max(0.05f, radius) + staticClearance;
            allowed = !OverlapsObstacle(point, clearance);
        }
        RememberDockStructural(point, radius, agent, allowed);
        if (!allowed) return false;

        // Dynamic Sweeps, Mobility/Carry leases y otros NPC no invalidan
        // topología global: los resuelve el solver local y Traffic Coordinator.
        return true;
    }
}
