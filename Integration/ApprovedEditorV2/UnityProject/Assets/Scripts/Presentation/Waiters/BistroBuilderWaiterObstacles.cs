using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que rodea a un camarero, en formas simples: tableros, pase, sillas, comensales sentados y lo que hay encima de las mesas.
/// Lo consultan los gestos para no atravesar nada y la prueba que mide los roces. Solo lectura: no cambia ninguna regla del juego.
/// </summary>
public static class BistroBuilderWaiterObstacles
{
    public enum Kind { Table, Counter, Chair, Diner, Item }
    public struct Shape
    {
        public Kind kind; public Vector3 center, half; public float radius; public bool round; public Object owner;
        public float Top => center.y + half.y; public float Bottom => center.y - half.y;
        /// <summary>Distancia con signo de un punto a la forma (negativa dentro). Los comensales tienen la cabeza redonda.</summary>
        public float Distance(Vector3 p)
        {
            Vector3 d = p - center;
            if (!round) { Vector3 q = new Vector3(Mathf.Abs(d.x) - half.x, Mathf.Abs(d.y) - half.y, Mathf.Abs(d.z) - half.z); return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(0f, Mathf.Max(q.x, Mathf.Max(q.y, q.z))); }
            float flat = new Vector2(d.x, d.z).magnitude;
            if (kind == Kind.Diner) { float core = Mathf.Max(0f, half.y - radius), y = d.y - Mathf.Clamp(d.y, -core, core); return new Vector2(flat, y).magnitude - radius; }
            float a = flat - radius, b = Mathf.Abs(d.y) - half.y;
            return new Vector2(Mathf.Max(a, 0f), Mathf.Max(b, 0f)).magnitude + Mathf.Min(0f, Mathf.Max(a, b));
        }
    }

    private static readonly List<Shape> still = new List<Shape>(), people = new List<Shape>(), items = new List<Shape>();
    private static float stillAt = -10f, peopleAt = -10f; private static int itemsFrame = -1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Reset() { still.Clear(); people.Clear(); items.Clear(); stillAt = peopleAt = -10f; itemsFrame = -1; }

    /// <summary>Mesas, pase y sillas (cada 2 s: casi nunca se mueven).</summary>
    public static List<Shape> Still
    {
        get
        {
            if (Time.unscaledTime - stillAt < 2f) return still;
            stillAt = Time.unscaledTime; still.Clear();
            foreach (var table in Object.FindObjectsByType<RestaurantTable>(FindObjectsSortMode.None))
            {
                var r = BistroBuilderWaiterServiceProps.TableTop(table); if (r == null || !BistroBuilderWaiterServiceProps.TryResolveSurface(table.gameObject, out Transform surface)) continue;
                Bounds b = r.bounds; still.Add(Box(Kind.Table, new Vector3(b.center.x, surface.position.y - .022f, b.center.z), new Vector3(b.extents.x, .022f, b.extents.z), table));
            }
            foreach (var kitchen in Object.FindObjectsByType<KitchenSystem>(FindObjectsSortMode.None))
            {
                if (!BistroBuilderWaiterServiceProps.TryResolveSurface(kitchen.gameObject, out Transform surface)) continue;
                var r = surface.GetComponentInParent<Renderer>(); if (r == null) continue;
                Bounds b = r.bounds; float low = b.min.y - .9f; still.Add(Box(Kind.Counter, new Vector3(b.center.x, (surface.position.y + low) * .5f, b.center.z), new Vector3(b.extents.x, (surface.position.y - low) * .5f, b.extents.z), kitchen));
            }
            foreach (var seat in Object.FindObjectsByType<RestaurantSeat>(FindObjectsSortMode.None))
            {
                var rs = seat.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds; for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                if (b.size.y > 1.6f || b.size.x > 1f || b.size.z > 1f) continue;
                Vector3 back = seat.IsAssociated && seat.AssociatedTable != null && seat.AssociatedTable.Table != null ? b.center - seat.AssociatedTable.Table.transform.position : -seat.transform.forward;
                float pan = Mathf.Min(b.min.y + .47f, b.max.y);
                still.Add(Box(Kind.Chair, new Vector3(b.center.x, (b.min.y + pan) * .5f, b.center.z), new Vector3(b.extents.x - .015f, (pan - b.min.y) * .5f, b.extents.z - .015f), seat));
                if (b.max.y - pan < .15f) continue;
                Vector3 c = new Vector3(b.center.x, (pan + b.max.y) * .5f, b.center.z), h = new Vector3(b.extents.x - .015f, (b.max.y - pan) * .5f, b.extents.z - .015f); const float thick = .03f;
                back.y = 0f;
                // El respaldo está en el lado contrario a la mesa (la silla mira a uno de sus lados).
                Vector3 seatBack = seat.AssociatedTable != null && seat.AssociatedTable.Table != null ? AwayFrom(b.center, seat.AssociatedTable.Table) : back;
                if (Mathf.Abs(seatBack.x) > Mathf.Abs(seatBack.z)) { c.x = seatBack.x > 0f ? b.max.x - thick - .01f : b.min.x + thick + .01f; h.x = thick; }
                else { c.z = seatBack.z > 0f ? b.max.z - thick - .01f : b.min.z + thick + .01f; h.z = thick; }
                still.Add(Box(Kind.Chair, c, h, seat));
            }
            return still;
        }
    }
    private static Vector3 AwayFrom(Vector3 point, RestaurantTable table)
    {
        var r = BistroBuilderWaiterServiceProps.TableTop(table); if (r == null) return point - table.transform.position;
        Vector3 edge = r.bounds.ClosestPoint(new Vector3(point.x, r.bounds.center.y, point.z)), d = new Vector3(point.x - edge.x, 0f, point.z - edge.z);
        return d.sqrMagnitude > .0004f ? d : new Vector3(point.x - r.bounds.center.x, 0f, point.z - r.bounds.center.z);
    }
    /// <summary>Distancia en planta de un punto al borde de la forma (0 dentro si es una caja, negativa dentro si es redonda).</summary>
    public static float Flat(Shape s, Vector3 p)
    {
        float x = Mathf.Abs(p.x - s.center.x), z = Mathf.Abs(p.z - s.center.z);
        if (s.round) return new Vector2(x, z).magnitude - s.radius;
        x -= s.half.x; z -= s.half.z; return x < 0f && z < 0f ? Mathf.Max(x, z) : new Vector2(Mathf.Max(0f, x), Mathf.Max(0f, z)).magnitude;
    }
    /// <summary>Hueco que queda en planta entre un cuerpo de ese radio y la silla o el comensal más cercano (negativo: se meten).</summary>
    public static float Room(Vector3 p, float radius)
    {
        float room = 9f;
        foreach (var s in Still) if (s.kind == Kind.Chair) room = Mathf.Min(room, Flat(s, p) - radius);
        foreach (var s in People) room = Mathf.Min(room, Flat(s, p) - radius);
        return room;
    }
    public const float Body = .165f;
    /// <summary>Sitios limpios para trabajar en un lado de la mesa: el centro de cada hueco entre sillas y los extremos. along va de min a max de ese lado.</summary>
    public static void Gaps(Object table, Vector3 normal, List<float> along)
    {
        along.Clear(); Shape top = default; bool found = false;
        foreach (var s in Still) if (s.kind == Kind.Table && s.owner == table) { top = s; found = true; }
        if (!found) return;
        bool onX = Mathf.Abs(normal.x) > .5f; float edge = onX ? top.center.x + Mathf.Sign(normal.x) * top.half.x : top.center.z + Mathf.Sign(normal.z) * top.half.z, sign = Mathf.Sign(onX ? normal.x : normal.z);
        float from = onX ? top.center.z - top.half.z : top.center.x - top.half.x, to = onX ? top.center.z + top.half.z : top.center.x + top.half.x;
        var taken = new List<Vector2>();
        foreach (var s in Still)
        {
            if (s.kind != Kind.Chair) continue;
            float outward = ((onX ? s.center.x : s.center.z) - edge) * sign, side = onX ? s.center.z : s.center.x, half = onX ? s.half.z : s.half.x;
            if (outward < -.1f || outward > .75f || side + half < from - .1f || side - half > to + .1f) continue;
            taken.Add(new Vector2(side - half, side + half));
        }
        if (taken.Count == 0) return;
        taken.Sort((a, b) => a.x.CompareTo(b.x)); float cursor = taken[0].x;
        along.Add(Mathf.Max(from + .02f, taken[0].x - Body - .03f));
        for (int i = 0; i < taken.Count; i++) { if (taken[i].x - cursor > Body * 2f) along.Add((taken[i].x + cursor) * .5f); cursor = Mathf.Max(cursor, taken[i].y); }
        along.Add(Mathf.Min(to - .02f, cursor + Body + .03f));
    }
    /// <summary>Si ese punto está junto a una mesa y entre sillas, por dónde se entra y se sale sin atravesarlas: en línea recta hasta detrás de los respaldos.</summary>
    public static bool TryGetDoor(Vector3 p, out Vector3 door)
    {
        door = p;
        foreach (var s in Still)
        {
            if (s.kind != Kind.Table) continue;
            float dx = Mathf.Abs(p.x - s.center.x) - s.half.x, dz = Mathf.Abs(p.z - s.center.z) - s.half.z; float away = Mathf.Max(dx, dz);
            if (away < 0f || away > .80f || Mathf.Min(dx, dz) > .30f) continue;
            bool onX = dx > dz; Vector3 n = onX ? new Vector3(Mathf.Sign(p.x - s.center.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(p.z - s.center.z));
            bool beside = false;
            foreach (var c in Still)
            {
                if (c.kind != Kind.Chair) continue; Vector3 d = c.center - p; float outward = Vector3.Dot(d, n) + away, lateral = Mathf.Abs(onX ? d.z : d.x) - (onX ? c.half.z : c.half.x);
                if (outward > 0f && outward < .75f && lateral < .34f) { beside = true; break; }
            }
            if (!beside) continue;
            door = p + n * (.82f - away); return true;
        }
        return false;
    }
    /// <summary>Hacia dónde y cuánto hay que apartar un cuerpo de ese radio para que no toque sillas, comensales sentados ni (si se pide) mesas y pase.</summary>
    public static Vector3 Push(Vector3 p, float radius, bool furniture)
    {
        Vector3 start = p;
        for (int pass = 0; pass < 5; pass++)
        {
            bool touched = false;
            void Out(Shape s)
            {
                float room = Flat(s, p) - radius; if (room >= 0f) return;
                touched = true; Vector3 d = p - s.center; d.y = 0f;
                if (s.round) { p += (d.sqrMagnitude > 1e-5f ? d.normalized : Vector3.forward) * -room; return; }
                Vector3 near = new Vector3(Mathf.Clamp(p.x, s.center.x - s.half.x, s.center.x + s.half.x), p.y, Mathf.Clamp(p.z, s.center.z - s.half.z, s.center.z + s.half.z)), away = p - near; away.y = 0f;
                if (away.sqrMagnitude > 1e-6f) { p = near + away.normalized * radius; return; }
                float ox = s.half.x - Mathf.Abs(d.x), oz = s.half.z - Mathf.Abs(d.z);
                if (ox < oz) p.x = s.center.x + (d.x < 0f ? -1f : 1f) * (s.half.x + radius); else p.z = s.center.z + (d.z < 0f ? -1f : 1f) * (s.half.z + radius);
            }
            foreach (var s in Still) if (s.kind == Kind.Chair || (furniture && (s.kind == Kind.Table || s.kind == Kind.Counter))) Out(s);
            foreach (var s in People) if (Seated(s)) Out(s);
            if (!touched) break;
        }
        return p - start;
    }
    /// <summary>Clientes que van andando, con lo que se mueven.</summary>
    public struct Walking { public Vector3 at, velocity; }
    private static readonly List<Walking> walkers = new List<Walking>(); private static readonly Dictionary<Object, Vector3> lastSeen = new Dictionary<Object, Vector3>(); private static float walkersAt;
    /// <summary>El grupo de clientes que anda cerca: centro, velocidad y cuánto ocupa a lo ancho visto en esa dirección.</summary>
    public static bool WalkingGroup(Vector3 p, Vector3 across, float within, out Vector3 centre, out Vector3 velocity, out float spread)
    {
        centre = velocity = Vector3.zero; spread = 0f; int n = 0; if (People == null) return false; float late = Time.time - walkersAt;
        foreach (var w in walkers) { Vector3 at = w.at + w.velocity * late; if (new Vector2(at.x - p.x, at.z - p.z).magnitude > within) continue; centre += at; velocity += w.velocity; n++; }
        if (n == 0) return false;
        centre /= n; velocity /= n; centre.y = p.y;
        foreach (var w in walkers) { Vector3 at = w.at + w.velocity * late - centre; at.y = 0f; if (at.magnitude < 2f) spread = Mathf.Max(spread, Mathf.Abs(Vector3.Dot(at, across))); }
        return true;
    }
    /// <summary>El cliente de pie más cercano (llegando o marchándose), si hay alguno a menos de esa distancia.</summary>
    public static bool Walker(Vector3 p, float within, out Vector3 at)
    {
        at = p; bool found = false;
        foreach (var s in People)
        {
            float d = new Vector2(s.center.x - p.x, s.center.z - p.z).magnitude;
            if (d < within && !Seated(s)) { within = d; at = new Vector3(s.center.x, p.y, s.center.z); found = true; }
        }
        return found;
    }
    private static bool Seated(Shape person)
    {
        foreach (var s in Still) if (s.kind == Kind.Chair && Mathf.Abs(s.center.x - person.center.x) < .35f && Mathf.Abs(s.center.z - person.center.z) < .35f) return true;
        return false;
    }
    private static readonly List<Vector3> dense = new List<Vector3>();
    /// <summary>Goma elástica: separa un camino de los muebles y de los que están sentados y lo deja en curva, con el principio y el final en su sitio.</summary>
    public static void Loosen(List<Vector3> path, Vector3 from, float radius)
    {
        dense.Clear(); dense.Add(from);
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 a = dense[dense.Count - 1], b = path[i]; float length = Vector3.Distance(a, b); int n = Mathf.Max(1, Mathf.CeilToInt(length / .18f));
            for (int k = 1; k <= n; k++) dense.Add(Vector3.Lerp(a, b, k / (float)n));
        }
        if (dense.Count < 3) return;
        bool dirty = false;
        for (int i = 1; i < dense.Count - 1 && !dirty; i++) dirty = Push(dense[i], radius, true).sqrMagnitude > .0001f;
        if (!dirty) return;
        for (int pass = 0; pass < 14; pass++)
        {
            for (int i = 1; i < dense.Count - 1; i++) dense[i] = Vector3.Lerp(dense[i], (dense[i - 1] + dense[i + 1]) * .5f, .45f);
            for (int i = 1; i < dense.Count - 1; i++) dense[i] += Push(dense[i], radius, true);
        }
        path.Clear();
        for (int i = 1; i < dense.Count - 1; i++)
        {   // solo los puntos donde el camino cambia de dirección
            Vector3 last = path.Count > 0 ? path[path.Count - 1] : from;
            if (Vector3.Distance(last, dense[i]) > .55f || Vector3.Angle(dense[i] - last, dense[i + 1] - dense[i]) > 9f && Vector3.Distance(last, dense[i]) > .16f) path.Add(dense[i]);
        }
        path.Add(dense[dense.Count - 1]);
    }
    /// <summary>¿El camino pisa algún mueble? Devuelve también por qué mesa pasa.</summary>
    public static bool Crosses(Vector3 from, List<Vector3> path, out Shape table)
    {
        table = default; Vector3 a = from;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 b = path[i]; float length = Vector3.Distance(a, b); int n = Mathf.Max(1, Mathf.CeilToInt(length / .10f));
            for (int k = 1; k <= n; k++) if (!(i == path.Count - 1 && k == n) && Blocked(Vector3.Lerp(a, b, k / (float)n), out table)) return true;
            a = b;
        }
        return false;
    }
    private static bool Blocked(Vector3 p, out Shape table)
    {
        table = default; bool hit = false; float near = 9f;
        foreach (var s in Still) if (s.kind != Kind.Table && s.kind != Kind.Counter ? s.kind == Kind.Chair && Flat(s, p) < .09f : Flat(s, p) < .09f) { hit = true; break; }
        if (!hit) return false;
        foreach (var s in Still) if (s.kind == Kind.Table || s.kind == Kind.Counter) { float d = Flat(s, p); if (d < near) { near = d; table = s; } }
        return true;
    }
    /// <summary>¿Para ir en línea recta de un sitio a otro habría que pasar por encima de una mesa o del pase?</summary>
    public static bool AcrossFurniture(Vector3 a, Vector3 b)
    {
        foreach (var s in Still)
        {
            if (s.kind != Kind.Table && s.kind != Kind.Counter) continue;
            for (int k = 1; k < 14; k++) if (Flat(s, Vector3.Lerp(a, b, k / 14f)) < .02f) return true;
        }
        return false;
    }
    /// <summary>Las cuatro esquinas por las que se rodea una mesa con sus sillas.</summary>
    public static void Corners(Shape table, float margin, List<Vector3> corners)
    {
        corners.Clear(); float x0 = table.center.x - table.half.x, x1 = table.center.x + table.half.x, z0 = table.center.z - table.half.z, z1 = table.center.z + table.half.z;
        foreach (var s in Still) if (s.kind == Kind.Chair && Flat(table, s.center) < .5f)
        { x0 = Mathf.Min(x0, s.center.x - s.half.x); x1 = Mathf.Max(x1, s.center.x + s.half.x); z0 = Mathf.Min(z0, s.center.z - s.half.z); z1 = Mathf.Max(z1, s.center.z + s.half.z); }
        corners.Add(new Vector3(x0 - margin, 0f, z0 - margin)); corners.Add(new Vector3(x1 + margin, 0f, z0 - margin)); corners.Add(new Vector3(x1 + margin, 0f, z1 + margin)); corners.Add(new Vector3(x0 - margin, 0f, z1 + margin));
    }
    /// <summary>Un pie no se mete en el pase ni en las patas de una silla.</summary>
    public static Vector3 PushFoot(Vector3 p, float radius)
    {
        foreach (var s in Still)
        {
            if (s.kind == Kind.Table || s.Bottom > p.y + .2f || Mathf.Abs(p.x - s.center.x) > s.half.x + radius || Mathf.Abs(p.z - s.center.z) > s.half.z + radius) continue;
            float ox = s.half.x + radius - Mathf.Abs(p.x - s.center.x), oz = s.half.z + radius - Mathf.Abs(p.z - s.center.z);
            if (Mathf.Min(ox, oz) > .26f) continue;
            if (ox < oz) p.x += (p.x < s.center.x ? -ox : ox); else p.z += (p.z < s.center.z ? -oz : oz);
        }
        return p;
    }
    private static Shape Box(Kind kind, Vector3 center, Vector3 half, Object owner) => new Shape { kind = kind, center = center, half = half, owner = owner };

    /// <summary>Clientes (cinco veces por segundo).</summary>
    public static List<Shape> People
    {
        get
        {
            if (Time.unscaledTime - peopleAt < .2f) return people;
            peopleAt = Time.unscaledTime; people.Clear(); walkers.Clear(); float since = Time.time - walkersAt; walkersAt = Time.time;
            foreach (var group in Object.FindObjectsByType<BistroBuilderAdvancedCustomerMemberVisualGroup>(FindObjectsSortMode.None))
                foreach (var r in group.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!r.enabled) continue; Bounds b = r.bounds; if (b.size.y < .5f || b.size.x > .9f) continue;
                    people.Add(new Shape { kind = Kind.Diner, round = true, center = b.center, half = b.extents, radius = Mathf.Min(b.extents.x, b.extents.z), owner = r });
                    Vector3 v = lastSeen.TryGetValue(r, out Vector3 old) && since > .02f && since < 1f ? (b.center - old) / since : Vector3.zero; v.y = 0f; lastSeen[r] = b.center;
                    if (v.sqrMagnitude > .06f && v.magnitude < 4f) walkers.Add(new Walking { at = b.center, velocity = v });
                }
            return people;
        }
    }

    /// <summary>Platos y vasos de todo el local (llevados o no), en el sitio de este fotograma.</summary>
    public static List<Shape> Items
    {
        get
        {
            if (itemsFrame == Time.frameCount) return items;
            itemsFrame = Time.frameCount; items.Clear();
            foreach (var item in Object.FindObjectsByType<BistroBuilderWaiterServiceItemVisual>(FindObjectsSortMode.None))
                items.Add(new Shape { kind = Kind.Item, round = true, center = item.transform.position + Vector3.up * (item.Height * .5f), half = new Vector3(item.Radius, item.Height * .5f, item.Radius), radius = item.Radius, owner = item });
            return items;
        }
    }
}
