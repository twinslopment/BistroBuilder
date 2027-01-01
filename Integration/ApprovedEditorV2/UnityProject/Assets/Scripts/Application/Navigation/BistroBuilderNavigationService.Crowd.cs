using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Plano del local para cruzarse con otras personas: a cuánto queda cada punto del suelo de la pared, del mueble o del límite
/// de zona más cercano. Se dibuja una vez por cambio de distribución y consultarlo cuesta lo mismo haya 4 personas o 60.
/// </summary>
public sealed partial class BistroBuilderNavigationService
{
    internal sealed class FloorPlan
    {
        public float cell; public Vector3 origin; public int nx, nz; public float[] room; public int revision;
        /// <summary>Camino por el suelo libre del plano, con aire a los lados. Para cuando el de Navigation atraviesa una pared (por ejemplo al entrar desde la calle).</summary>
        // people: gente parada que hay que rodear (x, z y a cuánto pasar).
        public bool Path(Vector3 from, Vector3 to, List<Vector3> points, List<Vector3> people = null)
        {
            around = people; points.Clear(); int k = Mathf.Max(1, Mathf.RoundToInt(.20f / cell)), w = nx / k, h = nz / k; if (w < 2 || h < 2) return false; float s = cell * k;
            Vector3 At(int i) => new Vector3(origin.x + (i % w + .5f) * s, from.y, origin.z + (i / w + .5f) * s);
            int Near(Vector3 p)
            {
                int cx = Mathf.FloorToInt((p.x - origin.x) / s), cz = Mathf.FloorToInt((p.z - origin.z) / s), pick = -1; float best = 9f;
                for (int z = Mathf.Max(0, cz - 4); z <= Mathf.Min(h - 1, cz + 4); z++) for (int x = Mathf.Max(0, cx - 4); x <= Mathf.Min(w - 1, cx + 4); x++)
                { int i = z * w + x; Vector3 q = At(i); float d = new Vector2(q.x - p.x, q.z - p.z).magnitude; if (d < best && Room(q) >= Walkable && Clear(p, q, .04f)) { best = d; pick = i; } }
                return pick;
            }
            int a = Near(from), b = Near(to); if (a < 0 || b < 0) return false;
            var cost = new float[w * h]; var back = new int[w * h]; for (int i = 0; i < cost.Length; i++) { cost[i] = float.PositiveInfinity; back[i] = -1; }
            var open = new SortedSet<(float, int)>(); Vector3 end = At(b); float Left(int i) { Vector3 q = At(i); return new Vector2(q.x - end.x, q.z - end.z).magnitude; }
            cost[a] = 0f; open.Add((Left(a), a));
            while (open.Count > 0)
            {
                var top = open.Min; open.Remove(top); int i = top.Item2; if (i == b) break; int x = i % w, z = i / w;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    int ax = x + dx, az = z + dz; if ((dx == 0 && dz == 0) || ax < 0 || az < 0 || ax >= w || az >= h) continue; int o = az * w + ax; Vector3 q = At(o); float free = Room(q); if (free < Walkable || Occupied(q)) continue;
                    float c = cost[i] + s * (dx != 0 && dz != 0 ? 1.414f : 1f) * (1f + 1.5f * Mathf.Max(0f, .5f - free)); if (c >= cost[o] - 1e-4f) continue;
                    if (!float.IsPositiveInfinity(cost[o])) open.Remove((cost[o] + Left(o), o)); cost[o] = c; back[o] = i; open.Add((c + Left(o), o));
                }
            }
            if (b != a && back[b] < 0) return false;
            var cells = new List<Vector3>(); for (int i = b; i >= 0; i = back[i]) { cells.Add(At(i)); if (i == a) break; } cells.Reverse(); cells.Add(new Vector3(to.x, from.y, to.z));
            // en línea recta mientras haya sitio
            Vector3 here = from; int next = 0;
            while (next < cells.Count) { int far = next; for (int i = cells.Count - 1; i > next; i--) if (Clear(here, cells[i], i == cells.Count - 1 ? .12f : .26f)) { far = i; break; } points.Add(cells[far]); here = cells[far]; next = far + 1; }
            points[points.Count - 1] = to; return true;
        }
        private List<Vector3> around;
        private bool Occupied(Vector3 p)
        {
            if (around != null) for (int i = 0; i < around.Count; i++) { float x = p.x - around[i].x, z = p.z - around[i].y; if (x * x + z * z < around[i].z * around[i].z) return true; }
            return false;
        }
        private bool Clear(Vector3 a, Vector3 b, float free)
        {
            float length = new Vector2(b.x - a.x, b.z - a.z).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(length / .10f));
            for (int i = 1; i < n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n); if (Room(p) < free || Occupied(p)) return false; } return true;
        }
        private int[] part; private const float Walkable = .20f;
        /// <summary>¿Se puede llegar andando de un sitio al otro? (la calle, al otro lado de la pared, no cuenta aunque esté cerca).</summary>
        public bool Joined(Vector3 from, Vector3 to) { int a = Part(from); return a > 0 && a == Part(to); }
        /// <summary>En qué trozo de suelo está (0: en ninguno). loose: si está pegado a algo, el trozo más cercano.</summary>
        public int Part(Vector3 p, bool loose = true)
        {
            if (part == null) Split();
            int px = Mathf.FloorToInt((p.x - origin.x) / cell), pz = Mathf.FloorToInt((p.z - origin.z) / cell); if (px < 0 || pz < 0 || px >= nx || pz >= nz) return 0;
            int here = part[pz * nx + px]; if (here > 0 || !loose) return here;
            // pegado a un mueble: el suelo libre más cercano
            int reach = Mathf.CeilToInt(.7f / cell), best = int.MaxValue;
            for (int z = Mathf.Max(0, pz - reach); z <= Mathf.Min(nz - 1, pz + reach); z++) for (int x = Mathf.Max(0, px - reach); x <= Mathf.Min(nx - 1, px + reach); x++)
            { int d = (x - px) * (x - px) + (z - pz) * (z - pz); if (d < best && part[z * nx + x] > 0) { best = d; here = part[z * nx + x]; } }
            return here;
        }
        private void Split()
        {
            part = new int[room.Length]; int count = 0; var next = new Queue<int>();
            for (int s = 0; s < room.Length; s++)
            {
                if (part[s] != 0 || room[s] < Walkable) continue; count++; part[s] = count; next.Enqueue(s);
                while (next.Count > 0)
                {
                    int i = next.Dequeue(), x = i % nx, z = i / nx;
                    for (int k = 0; k < 4; k++)
                    {
                        int ax = x + (k == 0 ? 1 : k == 1 ? -1 : 0), az = z + (k == 2 ? 1 : k == 3 ? -1 : 0); if (ax < 0 || az < 0 || ax >= nx || az >= nz) continue;
                        int o = az * nx + ax; if (part[o] == 0 && room[o] >= Walkable) { part[o] = count; next.Enqueue(o); }
                    }
                }
            }
        }
        /// <summary>Metros libres alrededor de ese punto (0 o menos: dentro de algo).</summary>
        public float Room(Vector3 p)
        {
            float x = (p.x - origin.x) / cell - .5f, z = (p.z - origin.z) / cell - .5f;
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z); if (ix < 0 || iz < 0 || ix >= nx - 1 || iz >= nz - 1) return 1f;
            x -= ix; z -= iz; int i = iz * nx + ix;
            return Mathf.Lerp(Mathf.Lerp(room[i], room[i + 1], x), Mathf.Lerp(room[i + nx], room[i + nx + 1], x), z);
        }
    }

    private bool InTheStreet(Vector3 p)
    {
        for (int i = 0; i < areas.Count; i++) { RestaurantArea area = areas[i]; if (area != null && area.IsOperational && (area.ContainsPosition(p) || IsNearAreaBoundary(area, p, areaBoundaryTolerance))) return false; }
        return true;
    }

    internal FloorPlan DrawFloorPlan(BistroBuilderNavigationAgentMask agent, List<BistroBuilderWaiterObstacles.Shape> furniture)
    {
        if (navMeshBaseSources.Count == 0) CollectNavMeshBaseSources(out _, out _);
        bool any = false; Bounds b = default;
        void Grow(Vector3 p) { if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); }
        foreach (var s in staticShapes) Grow(s.Center);
        foreach (var s in furniture) Grow(s.center);
        if (!any) return null;
        bool guests = agent == BistroBuilderNavigationAgentMask.Customer; b.Expand(guests ? 14f : 7f);   // el de clientes llega hasta la calle
        var plan = new FloorPlan { cell = guests ? .10f : .08f, revision = Revision };
        while (b.size.x / plan.cell * (b.size.z / plan.cell) > 260000f) plan.cell *= 1.25f;
        plan.origin = new Vector3(b.min.x, 0f, b.min.z); plan.nx = Mathf.CeilToInt(b.size.x / plan.cell); plan.nz = Mathf.CeilToInt(b.size.z / plan.cell);
        int nx = plan.nx, nz = plan.nz; var full = new bool[nx * nz]; float cell = plan.cell;

        void Block(Vector3 centre, Vector3 right, Vector3 forward, float hw, float hd)
        {
            right.y = forward.y = 0f; right.Normalize(); forward.Normalize(); hw = Mathf.Max(hw, cell * .51f); hd = Mathf.Max(hd, cell * .51f);
            float ex = Mathf.Abs(right.x) * hw + Mathf.Abs(forward.x) * hd, ez = Mathf.Abs(right.z) * hw + Mathf.Abs(forward.z) * hd;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((centre.x - ex - plan.origin.x) / cell)), x1 = Mathf.Min(nx - 1, Mathf.FloorToInt((centre.x + ex - plan.origin.x) / cell));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((centre.z - ez - plan.origin.z) / cell)), z1 = Mathf.Min(nz - 1, Mathf.FloorToInt((centre.z + ez - plan.origin.z) / cell));
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            {
                float dx = plan.origin.x + (x + .5f) * cell - centre.x, dz = plan.origin.z + (z + .5f) * cell - centre.z;
                if (Mathf.Abs(dx * right.x + dz * right.z) <= hw && Mathf.Abs(dx * forward.x + dz * forward.z) <= hd) full[z * nx + x] = true;
            }
        }
        foreach (var s in staticShapes) Block(s.Center, s.RightAxis, s.ForwardAxis, s.HalfWidth, s.HalfDepth);
        foreach (var s in furniture) Block(s.center, Vector3.right, Vector3.forward, s.half.x, s.half.z);
        foreach (var source in navMeshBaseSources)
        {
            if (source.area != NotWalkableArea) continue;
            Matrix4x4 m = source.transform; Vector3 centre = m.GetColumn(3), half; Vector3 lx = m.GetColumn(0), ly = m.GetColumn(1), lz = m.GetColumn(2);
            if (source.shape == NavMeshBuildSourceShape.Box) half = source.size * .5f;
            else if (source.shape == NavMeshBuildSourceShape.Mesh && source.sourceObject is Mesh mesh) { centre = m.MultiplyPoint3x4(mesh.bounds.center); half = mesh.bounds.extents; }
            else continue;
            float hx = half.x * lx.magnitude, hy = half.y * ly.magnitude, hz = half.z * lz.magnitude;
            // Solo cajas de pie (paredes y armarios); lo que queda por encima de la cabeza no estorba.
            if (Mathf.Abs(ly.normalized.y) < .9f || centre.y - hy > navMeshFloorY + 1.8f || centre.y + hy < navMeshFloorY + .1f) continue;
            Block(centre, lx, lz, hx, hz);
        }
        if (areas.Count > 0)
        {   // fuera de las zonas donde puede estar
            const int step = 3;
            for (int z = 0; z < nz; z += step) for (int x = 0; x < nx; x += step)
            {
                var p = new Vector3(plan.origin.x + (x + step * .5f) * cell, navMeshFloorY, plan.origin.z + (z + step * .5f) * cell);
                if (IsInsideAllowedArea(p, agent) || agent == BistroBuilderNavigationAgentMask.Customer && InTheStreet(p)) continue;   // el cliente viene de la calle y vuelve a ella: ahí lo que frena es la pared
                for (int k = z; k < Mathf.Min(nz, z + step); k++) for (int i = x; i < Mathf.Min(nx, x + step); i++) full[k * nx + i] = true;
            }
        }

        // distancia exacta al lleno más cercano, primero por columnas y luego por filas
        const float Far = 1e6f; var d = new float[nx * nz]; int n = Mathf.Max(nx, nz); var f = new float[n]; var g = new float[n]; var v = new int[n]; var edge = new float[n + 1];
        for (int i = 0; i < d.Length; i++) d[i] = full[i] ? 0f : Far;
        void Line(int length)
        {
            int k = 0; v[0] = 0; edge[0] = float.NegativeInfinity; edge[1] = float.PositiveInfinity;
            for (int q = 1; q < length; q++)
            {
                float s;
                while (true) { int r = v[k]; s = (f[q] + (float)q * q - f[r] - (float)r * r) / (2f * (q - r)); if (s <= edge[k] && k > 0) k--; else break; }
                if (s <= edge[k]) { v[k] = q; edge[k + 1] = float.PositiveInfinity; continue; }
                k++; v[k] = q; edge[k] = s; edge[k + 1] = float.PositiveInfinity;
            }
            k = 0; for (int q = 0; q < length; q++) { while (edge[k + 1] < q) k++; int r = v[k]; g[q] = (float)(q - r) * (q - r) + f[r]; }
        }
        for (int x = 0; x < nx; x++) { for (int z = 0; z < nz; z++) f[z] = d[z * nx + x]; Line(nz); for (int z = 0; z < nz; z++) d[z * nx + x] = g[z]; }
        for (int z = 0; z < nz; z++) { for (int x = 0; x < nx; x++) f[x] = d[z * nx + x]; Line(nx); for (int x = 0; x < nx; x++) d[z * nx + x] = g[x]; }
        plan.room = d; for (int i = 0; i < d.Length; i++) d[i] = Mathf.Min(3f, Mathf.Sqrt(d[i]) * cell - cell * .5f);
        return plan;
    }
}
