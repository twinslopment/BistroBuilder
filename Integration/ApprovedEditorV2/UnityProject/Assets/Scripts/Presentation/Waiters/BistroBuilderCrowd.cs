using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Una sola regla para que cualquiera que ande por el local (camareros y clientes) pase junto a los demás sin tocarse.
/// Cada persona mira a quién tiene cerca y hacia dónde va, y elige el paso que menos la desvía y no acaba en un choque; la maniobra se
/// reparte entre los dos. Si en un sitio estrecho no caben, el que tiene menos prisa se mete en un hueco y deja salir al otro, y el que
/// estuviera detrás de él también le hace sitio. El coste depende de cuántos hay cerca, no de cuántos hay en el local.
/// </summary>
public static class BistroBuilderCrowd
{
    public sealed class Body
    {
        public Object owner; public int index, party, id;      // party: los clientes del mismo grupo no se esquivan entre ellos
        public Vector3 at, velocity, wish, face; public float radius = .24f, tray; public bool going, guest, movable, steers; public int rank; public float seen = -10f;
        public List<Vector3> path; public int next; public Vector3 end;
        // lo que lleva entre manos
        public Vector3 v; public float heldSince = -1f, freeAt, yieldUntil = -1f, squeezeUntil = -1f, noYieldUntil = -1f; public Body yieldTo; public Vector3 refuge; public bool hasRefuge;
        private int floor; private object floorOf; private Vector3 floorAt;
        /// <summary>El suelo que pisa de verdad: mientras cruza el umbral de una puerta cuenta el lado del que viene, no el que le quede más cerca.</summary>
        internal int Floor(BistroBuilderNavigationService.FloorPlan plan)
        {
            int p = plan.Part(at, false); if (p > 0) { floor = p; floorAt = at; floorOf = plan; } else if (floorOf != plan || floor <= 0) { floor = plan.Part(floor > 0 && Flat(floorAt - at) < 1.5f ? floorAt : at); floorOf = plan; } return floor;
        }
        public Vector3 aside; public float asideAt = -1f; public Body asideFor; public bool wantsRoute, asked; public float aroundAfter; public float routeAfter;
        public readonly List<Vector3> trail = new List<Vector3>(24);
        public bool Yielding => yieldTo != null && Time.time < yieldUntil;
        /// <summary>Quien cede el paso lo hace con la prisa del otro: así el que tiene detrás también se aparta.</summary>
        public int Rank { get { int r = rank; Body o = this; for (int i = 0; i < 6 && o.Yielding; i++) { o = o.yieldTo; r = Mathf.Max(r, o.rank); } return r; } }
    }

    private static readonly List<Body> bodies = new List<Body>();
    private static readonly Dictionary<(Object, int), Body> known = new Dictionary<(Object, int), Body>();
    private static readonly Dictionary<int, BistroBuilderNavigationService.FloorPlan> plans = new Dictionary<int, BistroBuilderNavigationService.FloorPlan>();
    private static int lastId; private static float swept, furnitureAt; private static readonly List<Vector3> furnitureThen = new List<Vector3>();
    public static int Yields, Refuges, Squeezes, Replans, Detours, Arounds; private static int aroundFrame; private static readonly List<Vector3> crowdAhead = new List<Vector3>(); private static readonly List<Vector3> detour = new List<Vector3>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() { bodies.Clear(); known.Clear(); plans.Clear(); furnitureThen.Clear(); spots.Clear(); claims.Clear(); gates.Clear(); gatesOf = null; spotsRevision = -1; lastId = 0; swept = furnitureAt = 0f; Yields = Refuges = Squeezes = Replans = Detours = Arounds = aroundFrame = 0; }
    public static IReadOnlyList<Body> Bodies => bodies;

    /// <summary>Apunta dónde está alguien en este fotograma. Quien deja de apuntarse (se sienta, se va) deja de contar a la media décima.</summary>
    public static Body Report(Object owner, int index, Vector3 at, float radius)
    {
        if (!known.TryGetValue((owner, index), out Body b)) { b = new Body { owner = owner, index = index, id = ++lastId, at = at }; known[(owner, index)] = b; bodies.Add(b); }
        float now = Time.time, since = now - b.seen; at.y = 0f;
        if (since > 0f)
        {
            Vector3 d = at - b.at; d.y = 0f; Vector3 v = since < .5f && Time.deltaTime > 0f ? d / since : Vector3.zero; if (v.magnitude > 5f) v = Vector3.zero;
            b.velocity = b.steers ? b.v : Vector3.Lerp(b.velocity, v, 1f - Mathf.Exp(-14f * Time.deltaTime));
            if (since > 1f) { b.trail.Clear(); b.v = Vector3.zero; b.heldSince = -1f; b.yieldTo = null; }
        }
        b.at = at; b.seen = now; b.radius = radius;
        if (b.trail.Count == 0 || Flat(b.trail[b.trail.Count - 1] - at) > .20f) { b.trail.Add(at); if (b.trail.Count > 24) b.trail.RemoveAt(0); }
        if (now - swept > 2f)
        {
            swept = now;
            for (int i = bodies.Count - 1; i >= 0; i--) if (bodies[i].owner == null || now - bodies[i].seen > 4f) { known.Remove((bodies[i].owner, bodies[i].index)); bodies.RemoveAt(i); }
        }
        return b;
    }
    public static void Forget(Object owner, int index) { if (known.TryGetValue((owner, index), out Body b)) { b.seen = -10f; b.going = false; b.yieldTo = null; } }

    private static float Flat(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);
    private static Vector3 Level(Vector3 p) { p.y = 0f; return p; }

    // ───────── plano del local ─────────
    internal static BistroBuilderNavigationService.FloorPlan Plan(BistroBuilderNavigationService nav, BistroBuilderNavigationAgentMask agent)
    {
        if (nav == null) return null;
        var still = BistroBuilderWaiterObstacles.Still;
        if (Time.time - furnitureAt > 2f || furnitureAt <= 0f)
        {   // si han movido una silla o una mesa, el plano se vuelve a dibujar
            furnitureAt = Time.time; bool same = furnitureThen.Count == still.Count;
            for (int i = 0; same && i < still.Count; i++) same = (furnitureThen[i] - still[i].center).sqrMagnitude < .0025f;
            if (!same) { furnitureThen.Clear(); foreach (var s in still) furnitureThen.Add(s.center); plans.Clear(); }
        }
        if (plans.TryGetValue((int)agent, out var plan) && plan != null && plan.revision == nav.Revision) return plan;
        long __perf = BistroBuilderPerfProbe.Begin();
        try { plan = nav.DrawFloorPlan(agent, still); } finally { BistroBuilderPerfProbe.End("Cruces: plano del local", __perf); }
        plans[(int)agent] = plan; return plan;
    }
    private const float Slim = .17f;   // medio cuerpo de perfil: por debajo de esto toca el mueble

    /// <summary>El siguiente punto de su camino está dentro de un mueble en el que se trabaja (detrás de la barra) o fuera de las zonas (la calle): Navigation lo ha dado por bueno, así que ahí el plano no manda.</summary>
    private static bool Inside(BistroBuilderNavigationService.FloorPlan plan, Vector3 goal) => plan.Room(goal) < .10f;
    private static bool ClearLine(BistroBuilderNavigationService.FloorPlan plan, Vector3 a, Vector3 b, float room)
    {
        if (plan == null) return true; float length = Flat(b - a), start = plan.Room(a); int n = Mathf.Max(1, Mathf.CeilToInt(length / .12f));
        for (int i = 1; i <= n; i++) { float r = plan.Room(Vector3.Lerp(a, b, i / (float)n)); if (r < room && !(r >= start - .005f && i * length / n < .5f)) return false; start = Mathf.Max(start, Mathf.Min(r, room)); }
        return true;
    }
    internal static bool Walled(BistroBuilderNavigationService nav, BistroBuilderNavigationAgentMask agent, Vector3 a, Vector3 b, float reach)
    {
        var plan = Plan(nav, agent); if (plan == null || Inside(plan, b) || Inside(plan, a) || !plan.Joined(a, b)) return false; Vector3 d = Level(b - a); float length = d.magnitude; if (length < .25f) return false; d /= length;
        for (float m = .15f; m < Mathf.Min(reach, length - .12f); m += .10f) if (plan.Room(a + d * m) < .06f) return true;
        return false;
    }

    // ───────── el paso ─────────
    private static readonly List<Body> near = new List<Body>(24);
    private static readonly float[] Angles = { 0f, 14f, -14f, 28f, -28f, 45f, -45f, 65f, -65f, 90f, -90f, 125f, -125f, 180f };
    private static readonly float[] Speeds = { 1f, .62f, .3f };
    private const float Horizon = 2.2f, Elbow = .16f;

    /// <summary>
    /// Siguiente posición de alguien que quiere ir hacia goal a esa velocidad. rail: está saliendo de entre dos sillas (o entrando) y no puede abrirse, solo seguir o esperar.
    /// </summary>
    internal static Vector3 Step(BistroBuilderNavigationService nav, BistroBuilderNavigationAgentMask agent, Body me, Vector3 goal, float speed, bool rail, float dt)
    {
        long __perf = BistroBuilderPerfProbe.Begin();
        try
        {   // con el juego a tirones, varios pasos cortos en vez de uno largo: ni pierde tiempo ni se salta a nadie
            dt = Mathf.Clamp(dt, .001f, .3f); int n = Mathf.CeilToInt(dt / .07f); Vector3 first = me.at, to = first;
            for (int i = 0; i < n; i++) { to = StepCore(nav, agent, me, goal, speed, rail, dt / n); if (Flat(to - goal) < .01f) break; me.at = Level(to); }
            me.at = first; return to;
        }
        finally { BistroBuilderPerfProbe.End("Cruces: paso", __perf); }
    }

    private static Vector3 StepCore(BistroBuilderNavigationService nav, BistroBuilderNavigationAgentMask agent, Body me, Vector3 goal, float speed, bool rail, float dt)
    {
        float now = Time.time; Vector3 here = me.at; goal.y = 0f; var plan = Plan(nav, agent); if (rail) me.yieldTo = null;
        if (me.yieldTo != null && (now >= me.yieldUntil || !Alive(me.yieldTo) || !me.yieldTo.going || Passed(me.yieldTo, here))) { me.yieldTo = null; me.hasRefuge = false; me.noYieldUntil = now + .5f; me.heldSince = -1f; }
        bool yielding = me.yieldTo != null;
        Vector3 to = (yielding ? (me.hasRefuge ? me.refuge : here) : goal) - here; float left = to.magnitude;
        if (yielding) speed = Mathf.Min(1.15f, Mathf.Max(speed, .9f));
        Vector3 dir = left > .001f ? to / left : Vector3.zero, want = dir * Mathf.Min(speed, left / dt);
        me.wish = yielding && left < .05f ? Vector3.zero : dir * Mathf.Max(.6f, speed);

        near.Clear();
        foreach (Body b in bodies)
        {
            if (b == me || !Alive(b) || (me.party != 0 && b.party == me.party)) continue; Vector3 d = b.at - here;
            if (Mathf.Abs(d.x) > 3f || Mathf.Abs(d.z) > 3f || d.sqrMagnitude > 9f) continue; near.Add(b);
        }
        bool squeezed = now < me.squeezeUntil; float slim = squeezed ? .72f : 1f;
        Vector3 best = want;
        // Cerca de su sitio se admite el hueco que haya en ese sitio, aunque sea justo.
        float tight = Slim; if (plan != null) { float r = plan.Room(here); tight = Mathf.Min(tight, Mathf.Max(r, .02f)); float end = Flat(me.end - here); if (end < 1.1f) tight = Mathf.Min(tight, Mathf.Max(.02f, plan.Room(me.end) - .02f)); if (!yielding && (Inside(plan, goal) || me.Floor(plan) != plan.Part(goal))) tight = -1f; }
        if (near.Count > 0)
        {
            float low = float.PositiveInfinity; Vector3 axis = dir != Vector3.zero ? dir : (me.v.sqrMagnitude > .01f ? me.v.normalized : Vector3.forward);
            bool still = want.sqrMagnitude < .0004f; float pace = still ? .7f : Mathf.Max(want.magnitude, Mathf.Min(speed, .45f));
            Consider(me, plan, want, want, pace, tight, slim, rail, dt, ref low, ref best);
            // Quedarse quieto sale más caro cuanto más lleva parado: acaba buscando la vuelta.
            float patience = me.heldSince >= 0f && !yielding && !rail ? Mathf.Clamp(now - me.heldSince - 1f, 0f, 2f) * .5f : 0f;
            if (patience < .05f) Consider(me, plan, Vector3.zero, want, pace, tight, slim, rail, dt, ref low, ref best);
            else { float was = low; Vector3 other = best; low = float.PositiveInfinity; Consider(me, plan, Vector3.zero, want, pace, tight, slim, rail, dt, ref low, ref best); low += patience; if (low >= was) { low = was; best = other; } }
            if (rail) { Consider(me, plan, want * .5f, want, pace, tight, slim, true, dt, ref low, ref best); }
            else
            {
                foreach (float a in Angles)
                {
                    float r = a * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); var turned = new Vector3(axis.x * c + axis.z * s, 0f, -axis.x * s + axis.z * c);
                    foreach (float k in Speeds) Consider(me, plan, turned * (pace * k), want, pace, tight, slim, false, dt, ref low, ref best);
                }
                if (me.v.sqrMagnitude > .01f) Consider(me, plan, me.v, want, pace, tight, slim, false, dt, ref low, ref best);
            }
        }
        // Cambia de rumbo como una persona, no de golpe.
        me.v = near.Count == 0 && !rail ? Vector3.MoveTowards(me.v, best, 9f * dt) : Vector3.MoveTowards(me.v, best, (best.sqrMagnitude < me.v.sqrMagnitude ? 8f : 6f) * dt);
        if (rail) me.v = dir * Mathf.Clamp(Vector3.Dot(me.v, dir), 0f, speed);
        Vector3 step = me.v * dt; if (step.magnitude >= left && Vector3.Dot(step, dir) > .7f * step.magnitude) step = to;

        // Y nunca ocupa el sitio de otro ni el de un mueble, venga de donde venga.
        foreach (Body b in near)
        {
            Vector3 d = here - b.at; float apart = d.magnitude, least = (me.radius + b.radius) * slim - .03f; if (apart > least + .4f) continue;
            Vector3 off = apart > .01f ? d / apart : (me.id < b.id ? Vector3.right : Vector3.left); float after = Flat(here + step - b.at);
            if (after < least && after < apart) step += off * Mathf.Max(0f, -Vector3.Dot(step, off));
            if (apart < least - .03f && !rail && !squeezed) step += off * Mathf.Min(.55f * dt, least - apart);
        }
        if (plan != null && step.sqrMagnitude > 0f && !(rail && !yielding))
        {
            float a = plan.Room(here), b = plan.Room(here + step);
            if (b < tight - .001f && b < a - .0005f)
            {   // resbala a lo largo del borde
                Vector3 slope = Slope(plan, here + step); Vector3 slid = step - slope * Mathf.Min(0f, Vector3.Dot(step, slope)); float c = plan.Room(here + slid);
                step = c >= Mathf.Min(tight, a) - .004f ? slid : Vector3.zero; me.v = step / dt;
            }
            else if (a < Slim - .03f && near.Count == 0 && Flat(me.end - here) > 1.1f) step += Slope(plan, here) * (.25f * dt);
        }

        // ¿Avanza?
        if (yielding) me.heldSince = -1f;
        else if (speed > .2f && left > .06f && Vector3.Dot(me.v, dir) < .22f * Mathf.Min(speed, 1.2f)) { if (me.heldSince < 0f) me.heldSince = now; }
        else if (me.heldSince >= 0f && Vector3.Dot(me.v, dir) > .45f * Mathf.Min(speed, 1.2f)) me.heldSince = -1f;
        if (me.heldSince >= 0f && !squeezed) Unblock(nav, plan, me, dir, now, rail);
        return here + step;
    }

    private static bool Alive(Body b) => b != null && b.owner != null && Time.time - b.seen < Mathf.Max(.35f, Time.deltaTime * 3f);
    private static Vector3 Slope(BistroBuilderNavigationService.FloorPlan plan, Vector3 p)
    {
        const float e = .08f; var g = new Vector3(plan.Room(p + Vector3.right * e) - plan.Room(p + Vector3.left * e), 0f, plan.Room(p + Vector3.forward * e) - plan.Room(p + Vector3.back * e));
        return g.sqrMagnitude > 1e-6f ? g.normalized : Vector3.zero;
    }

    private static void Consider(Body me, BistroBuilderNavigationService.FloorPlan plan, Vector3 v, Vector3 want, float pace, float tight, float slim, bool rail, float dt, ref float low, ref Vector3 best)
    {
        float cost = (v - want).magnitude / pace + .28f * (v - me.v).magnitude / pace; if (cost >= low) return;
        if (plan != null && !rail && v.sqrMagnitude > .0001f)
        {
            float here = plan.Room(me.at), soon = plan.Room(me.at + v * .16f), later = plan.Room(me.at + v * .42f);
            if (soon < tight && soon < here - .002f) cost += 1.6f + 4f * (tight - soon);
            else if (later < tight && later < here - .002f) cost += .7f + 2f * (tight - later);
            else if (later < .27f && later < here - .01f) cost += .8f * (.27f - later);
            if (cost >= low) return;
        }
        foreach (Body b in near)
        {
            Vector3 rel = b.at - me.at; float apart = rel.magnitude, reach = (me.radius + b.radius) * slim;
            // La bandeja va levantada a la izquierda: por ese lado hace falta algo más de sitio.
            Vector3 face = me.wish.sqrMagnitude > .01f ? me.wish.normalized : v.normalized; float side = face.z * rel.x - face.x * rel.z;
            if (me.tray > 0f && side < 0f) reach += me.tray; if (b.tray > 0f && Vector3.Dot(Vector3.Cross(b.face, Vector3.up), rel) < 0f) reach += b.tray;
            if (me.tray > 0f && b.tray > 0f) reach += .09f + (!b.going && Flat(b.at - me.end) < .5f ? .28f : b.going && Vector3.Dot(b.wish, me.wish) > .4f * b.wish.magnitude * me.wish.magnitude ? .20f : 0f);   // dos bandejas cargadas: si espera su sitio, un paso más atrás; si van juntos, separados
            // Reparto: si el otro también puede apartarse, cada uno hace su parte; si no, la hace entera.
            int mine = me.Rank, theirs = b.Rank; float share = !b.going ? 1f : mine == theirs ? .5f : mine > theirs ? .35f : .75f;
            Vector3 w = me.v + (v - me.v) / share - (b.going || b.velocity.sqrMagnitude > .02f ? b.velocity : Vector3.zero);
            if (apart < reach)
            {   // ya están pegados: lo único que vale es separarse
                float closing = Vector3.Dot(w, rel) / Mathf.Max(.05f, apart); cost += closing > -.02f ? 1.2f + 1.2f * Mathf.Clamp01(closing) + 2f * (1f - apart / reach) : .3f;
                if (cost >= low) return; continue;
            }
            float a = w.sqrMagnitude, k = Vector3.Dot(rel, w); if (a < 1e-5f || k <= 0f) continue;
            float t = Mathf.Min(k / a, Horizon), close = (rel - w * t).magnitude;
            if (close < reach)
            {
                float hit = (k - Mathf.Sqrt(Mathf.Max(0f, k * k - a * (apart * apart - reach * reach)))) / a;
                if (hit < Horizon) { float u = 1f - hit / Horizon; cost += .35f + 2.6f * u * u; }
            }
            else if (close < reach + Elbow) { float u = 1f - t / Horizon; cost += .55f * (1f - (close - reach) / Elbow) * u; }
            // De frente, los dos por su izquierda: las bandejas quedan por fuera y nadie duda.
            if (b.going && share < 1f && Vector3.Dot(b.wish, me.wish) < -.3f * b.wish.magnitude * me.wish.magnitude && Mathf.Abs(side) < .30f && v.sqrMagnitude > .01f)
                cost += .16f * Mathf.Clamp01((face.z * v.x - face.x * v.z) / pace) * (1f - Mathf.Clamp01((apart - 1f) / 2f));
            if (cost >= low) return;
        }
        low = cost; best = v;
    }

    // ───────── gente parada en el camino ─────────
    /// <summary>
    /// Navigation no cuenta con la gente. Si alguien trabaja o espera justo donde va a pasar, cambia ese trozo de camino con tiempo y lo rodea
    /// (por el otro lado de la mesa si hace falta), en vez de llegar hasta él y buscarse la vida. keep: puntos finales que no se tocan (la entrada entre dos sillas).
    /// </summary>
    internal static bool Around(BistroBuilderNavigationService nav, BistroBuilderNavigationAgentMask agent, Body me, List<Vector3> path, int next, int keep)
    {
        float now = Time.time; int last = path.Count - 1 - keep; if (me == null || last < next || now < me.aroundAfter || aroundFrame == Time.frameCount || me.Yielding) return false;
        me.aroundAfter = now + .35f; Vector3 end = Level(path[last]), a = me.at; float ahead = 3.4f; bool blocked = false;
        for (int i = next; i <= last && ahead > 0f && !blocked; i++)
        {
            Vector3 c = Level(path[i]); float length = Flat(c - a); if (length > ahead) c = Vector3.Lerp(a, c, ahead / length);
            foreach (Body b in bodies)
                if (b != me && !b.going && Alive(b) && (me.party == 0 || b.party != me.party) && Flat(b.at - end) > .5f && Away(b.at, a, c) < me.radius + b.radius + (me.tray > 0f ? .08f : .02f)) { blocked = true; break; }
            ahead -= length; a = c;
        }
        if (!blocked) return false;
        var plan = Plan(nav, agent); if (plan == null) return false; crowdAhead.Clear();
        foreach (Body b in bodies)
        {
            if (b == me || b.going || !Alive(b) || me.party != 0 && b.party == me.party) continue; float far = Flat(b.at - me.at); if (far > 7f) continue;
            float wide = Mathf.Min(me.radius + b.radius + .10f + (me.tray > 0f ? .10f : 0f), Mathf.Min(far, Flat(b.at - end)) - .05f); if (wide > .1f) crowdAhead.Add(new Vector3(b.at.x, b.at.z, wide));
        }
        aroundFrame = Time.frameCount; Vector3 from = me.at; from.y = path[last].y; me.aroundAfter = now + 1.1f;
        long __perf = BistroBuilderPerfProbe.Begin(); bool found = plan.Path(from, path[last], detour, crowdAhead); BistroBuilderPerfProbe.End("Cruces: rodeo", __perf);
        if (!found) return false;
        float was = 0f, will = 0f; a = me.at; for (int i = next; i <= last; i++) { was += Flat(path[i] - a); a = path[i]; } a = me.at; foreach (Vector3 p in detour) { will += Flat(p - a); a = p; }
        if (will > was + 4.5f) return false;
        path.RemoveRange(next, last - next + 1); path.InsertRange(next, detour); Arounds++; return true;
    }

    // ───────── cuando no caben ─────────
    private static bool Passed(Body other, Vector3 me)
    {
        Vector3 d = me - other.at; float far = d.magnitude; if (far > 2.6f) return true;
        Vector3 along = other.wish.sqrMagnitude > .01f ? other.wish.normalized : Vector3.zero;
        return along != Vector3.zero && far > .5f && Vector3.Dot(d, along) < -.25f && AwayFromPath(other, me) > .30f;
    }
    /// <summary>Lo que queda de ese punto al camino que le falta al otro en los próximos metros.</summary>
    private static float AwayFromPath(Body b, Vector3 p, float ahead = 3.5f)
    {
        float best = Flat(p - b.at); Vector3 a = b.at;
        if (b.Yielding) return b.hasRefuge ? Mathf.Min(best, Away(p, b.at, b.refuge)) : best;
        if (b.path != null) for (int i = Mathf.Max(0, b.next); i < b.path.Count && ahead > 0f; i++)
        {
            Vector3 c = Level(b.path[i]); float length = Flat(c - a); if (length > ahead) c = Vector3.Lerp(a, c, ahead / length);
            best = Mathf.Min(best, Away(p, a, c)); ahead -= length; a = c;
        }
        return best;
    }
    private static float Away(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 d = b - a; float l = d.x * d.x + d.z * d.z, t = l > 1e-6f ? Mathf.Clamp01(((p.x - a.x) * d.x + (p.z - a.z) * d.z) / l) : 0f; return Flat(p - (a + d * t));
    }

    private static void Unblock(BistroBuilderNavigationService nav, BistroBuilderNavigationService.FloorPlan plan, Body me, Vector3 dir, float now, bool rail)
    {
        float held = now - me.heldSince; if (held < .45f) return;
        Body foe = null; float worst = 1.6f; bool facing = false;
        foreach (Body b in near)
        {
            Vector3 rel = b.at - me.at; float far = rel.magnitude; if (far > worst || Vector3.Dot(rel, dir) < -.15f * far) continue;
            bool against = b.going && Vector3.Dot(b.wish, rel) < -.1f * far * b.wish.magnitude && !(b.yieldTo == me);
            if (!against && !(b.movable && !b.going)) continue;
            worst = far; foe = b; facing = against;
        }
        if (foe != null && !facing)
        {   // alguien de pie que podría moverse: se le pide paso
            if (now > foe.asideAt) { foe.asideAt = now + 2.5f; if (Refuge(plan, foe, me, out Vector3 r)) { foe.aside = r; foe.asideFor = me; } }
        }
        else if (foe != null && !rail && now > me.noYieldUntil)
        {
            int mine = me.Rank, theirs = foe.Rank; bool less = mine < theirs || (mine == theirs && me.id > foe.id);
            // El que tiene preferencia también acaba cediendo si el otro no tiene dónde meterse.
            if (less || held > 1.8f + (me.id % 7) * .12f && !foe.Yielding)
            {
                bool found = Refuge(plan, me, foe, out Vector3 r);
                if (found || less) { me.yieldTo = foe; me.yieldUntil = now + (found ? 4.5f : 1.2f); me.refuge = r; me.hasRefuge = found; me.heldSince = -1f; Yields++; if (found) Refuges++; return; }
            }
        }
        if (held > 2.6f && now > me.routeAfter) { me.routeAfter = now + 4f; me.wantsRoute = true; Replans++; }
        if (held > 6.5f)
        {   // último recurso: de perfil, pasito a pasito
            me.squeezeUntil = now + 2f; me.heldSince = now; Squeezes++;
            Debug.Log("[CRUCES] " + (me.owner != null ? me.owner.name : "?") + " llevaba " + held.ToString("0.0") + " s sin poder pasar en " + me.at.ToString("0.00") + "; pasa de perfil. " + Describe(plan, me));
        }
    }

    private static string Describe(BistroBuilderNavigationService.FloorPlan plan, Body me)
    {
        string w = "va a " + me.end.ToString("0.00") + ", paso " + (me.path != null && me.next < me.path.Count ? me.path[me.next].ToString("0.00") + " (" + me.next + "/" + me.path.Count + ")" : "-") + ", hueco " + (plan != null ? plan.Room(me.at).ToString("0.00") + "/" + plan.Room(me.end).ToString("0.00") : "?") + ", v " + me.v.ToString("0.00") + "; cerca:";
        foreach (Body b in near) if (Flat(b.at - me.at) < 1.6f) w += " " + b.owner.name + "." + b.index + (b.going ? " anda" : " quieto") + (b.movable ? "*" : "") + " " + b.at.ToString("0.00"); return w;
    }

    /// <summary>Un hueco cercano donde meterse sin estorbar el camino del otro.</summary>
    private static bool Refuge(BistroBuilderNavigationService.FloorPlan plan, Body me, Body other, out Vector3 refuge)
    {
        refuge = me.at; float best = float.PositiveInfinity, need = me.radius + other.radius + .08f, from = Flat(me.at - other.at);
        void Try(Vector3 p, float extra)
        {
            float far = Flat(p - me.at); if (far + extra >= best) return;
            if (AwayFromPath(other, p) < need || plan != null && plan.Room(p) < Slim + .02f) return;
            foreach (Body b in bodies) if (b != me && b != other && Alive(b) && Flat(b.at - p) < me.radius + b.radius + .04f) return;
            if (Away(other.at, me.at, p) < Mathf.Min(from, me.radius + other.radius) - .05f || !ClearLine(plan, me.at, p, Slim)) return;
            best = far + extra;
            refugeFound = p;
        }
        refugeFound = me.at; Try(me.at, 0f);
        for (int k = 0; k < 16; k++)
        {
            float a = k * Mathf.PI / 8f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            foreach (float m in Reaches) Try(me.at + d * m, .15f);
        }
        // Volviendo por donde vino.
        float back = 0f; Vector3 last = me.at;
        for (int i = me.trail.Count - 1; i >= 0 && back < 4f; i--)
        {
            back += Flat(me.trail[i] - last); last = me.trail[i]; if (!float.IsPositiveInfinity(best) && back > best + .5f) break;
            if (AwayFromPath(other, last) >= need && ClearLine(plan, me.at, last, Slim)) Try(last, .3f);
            for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; Vector3 p = last + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * .7f; if (ClearLine(plan, last, p, Slim)) Try(p, .4f); }
        }
        refuge = refugeFound; return !float.IsPositiveInfinity(best);
    }
    private static Vector3 refugeFound; private static readonly float[] Reaches = { .35f, .6f, .9f, 1.3f, 1.8f };

    // ───────── detrás de la barra ─────────
    private static readonly Dictionary<Vector2Int, Vector3> gates = new Dictionary<Vector2Int, Vector3>(); private static object gatesOf;
    /// <summary>
    /// Si ese punto está metido en un mueble en el que se trabaja por dentro (la barra), por dónde se entra y se sale: por el lado contrario a los taburetes,
    /// no por encima del mostrador. Navigation no sabe salir de ahí y el camarero se quedaba dentro para siempre.
    /// </summary>
    internal static bool Gate(BistroBuilderNavigationService nav, Vector3 p, out Vector3 gate)
    {
        gate = p; var plan = Plan(nav, BistroBuilderNavigationAgentMask.Waiter); if (plan == null || plan.Part(p) != 0) return false;
        if (gatesOf != plan) { gatesOf = plan; gates.Clear(); }
        var key = new Vector2Int(Mathf.RoundToInt(p.x * 5f), Mathf.RoundToInt(p.z * 5f)); if (gates.TryGetValue(key, out Vector3 kept)) { gate = new Vector3(kept.x, p.y, kept.z); return kept.y > 0f; }
        var stools = new List<Vector3>(); foreach (var spot in Object.FindObjectsByType<BistroBuilderBarServiceSpot>(FindObjectsSortMode.None)) { Vector3 d = Level(spot.CustomerPoint.position - p); if (d.magnitude > .3f && d.magnitude < 4.5f) stools.Add(d.normalized); }
        float best = float.NegativeInfinity; Vector3 pick = default;
        for (int i = 0; i < 24; i++)
        {
            float a = i * Mathf.PI / 12f, length = .2f; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); while (length < 5f && plan.Room(p + dir * length) < .34f) length += .08f;
            if (length >= 5f || plan.Part(p + dir * length) == 0) continue;
            float open = 180f; foreach (Vector3 s in stools) open = Mathf.Min(open, Vector3.Angle(dir, s)); float score = open - length * 12f; if (score > best) { best = score; pick = p + dir * length; }
        }
        bool found = !float.IsNegativeInfinity(best); gates[key] = new Vector3(pick.x, found ? 1f : -1f, pick.z); if (!found) return false;
        gate = new Vector3(pick.x, p.y, pick.z); Debug.Log("[CRUCES] A " + p.ToString("0.00") + " se entra por " + gate.ToString("0.00") + "."); return true;
    }
    internal static bool Route(BistroBuilderNavigationService nav, Vector3 from, Vector3 to, List<Vector3> points) { var plan = Plan(nav, BistroBuilderNavigationAgentMask.Waiter); return plan != null && plan.Path(from, to, points); }

    // ───────── sitios tranquilos ─────────
    public sealed class Spot { public Vector3 at; public float pass, busy, room; public bool bad; }
    private static readonly List<Spot> spots = new List<Spot>(); private static readonly Dictionary<Object, Spot> claims = new Dictionary<Object, Spot>(); private static int spotsRevision = -1;
    private static readonly List<Vector3> route = new List<Vector3>();

    /// <summary>Busca en el plano los rincones donde se puede estar de pie sin estorbar: con sitio alrededor y fuera de los caminos entre la cocina, las mesas y la puerta.</summary>
    private static void FindSpots(BistroBuilderNavigationService nav, Vector3 pass, float radius)
    {
        var plan = Plan(nav, BistroBuilderNavigationAgentMask.Waiter); if (plan == null || spotsRevision == nav.Revision) return;
        long __perf = BistroBuilderPerfProbe.Begin(); spotsRevision = nav.Revision; spots.Clear(); claims.Clear(); pass.y = 0f;
        var ways = new List<Vector3>(); GameObject door = GameObject.Find("RestaurantEntrancePoint");
        void Way(BistroBuilderNavigationAgentMask who, Vector3 a, Vector3 b)
        {
            route.Clear(); if (!nav.TryBuildRoute("crowd:probe", who, a, b, radius, route, out _, out _)) return;
            Vector3 last = Level(a); foreach (Vector3 p in route) { ways.Add(last); ways.Add(Level(p)); last = Level(p); }
        }
        foreach (var table in Object.FindObjectsByType<RestaurantTable>(FindObjectsSortMode.None))
        {
            if (table.WaiterServicePoint != null) Way(BistroBuilderNavigationAgentMask.Waiter, pass + Vector3.up * table.WaiterServicePoint.position.y, table.WaiterServicePoint.position);
            if (door != null && table.CustomerApproachPoint != null) Way(BistroBuilderNavigationAgentMask.Customer, door.transform.position, table.CustomerApproachPoint.position);
        }
        // Se espera del lado de la sala: detrás del pase trabajan los cocineros.
        Vector3 toRoom = Vector3.zero; foreach (Vector3 w in ways) toRoom += w - pass; toRoom = toRoom.sqrMagnitude > .01f ? toRoom.normalized : Vector3.zero;
        for (float x = .5f; x < plan.nx * plan.cell; x += .35f) for (float z = .5f; z < plan.nz * plan.cell; z += .35f)
        {
            Vector3 p = plan.origin + new Vector3(x, 0f, z); float far = Flat(p - pass); if (far < 1.25f || Vector3.Dot(p - pass, toRoom) < -.25f) continue;
            float room = plan.Room(p); if (room < .42f || !plan.Joined(pass, p)) continue;
            float busy = 3f; for (int i = 0; i < ways.Count && busy > .35f; i += 2) busy = Mathf.Min(busy, Away(p, ways[i], ways[i + 1])); if (busy <= .35f) continue;
            if (door != null && Flat(p - Level(door.transform.position)) < 1.8f) continue;
            spots.Add(new Spot { at = p, pass = far, busy = busy, room = room });
        }
        BistroBuilderPerfProbe.End("Cruces: sitios tranquilos", __perf);
        Debug.Log("[CRUCES] " + spots.Count + " sitios tranquilos para esperar; caminos " + ways.Count / 2 + " tramos.");
    }

    /// <summary>Reserva para un camarero el mejor sitio donde esperar. fromPass: a partir de qué distancia del pase (los que hacen cola, cerca; los libres, dejándoles hueco).</summary>
    internal static bool Claim(BistroBuilderNavigationService nav, Object who, Vector3 from, Vector3 pass, float height, float radius, float fromPass, out Vector3 at)
    {
        at = from; FindSpots(nav, pass, radius); claims.TryGetValue(who, out Spot old); claims.Remove(who);
        Tidy();
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Spot pick = null; float low = float.PositiveInfinity;
            foreach (var s in spots)
            {
                if (s.bad) continue; float score = s.pass * .55f + Flat(s.at - Level(from)) * .22f + 2.4f * Mathf.Max(0f, .85f - s.busy) + .5f * Mathf.Min(1f, Mathf.Max(0f, s.room - .5f)) + (s.pass < fromPass ? 3f + (fromPass - s.pass) : 0f) - (s == old ? .6f : 0f);
                if (score >= low) continue; bool free = true;
                foreach (var c in claims.Values) if (Flat(c.at - s.at) < .95f) { free = false; break; }
                if (free) foreach (Body b in bodies) if (b.owner != who && !b.going && Alive(b) && Flat(b.at - s.at) < (b.guest ? 1.1f : .8f)) { free = false; break; }
                if (free) { low = score; pick = s; }
            }
            if (pick == null) return false;
            at = new Vector3(pick.at.x, height, pick.at.z); route.Clear();
            if (!nav.TryBuildRoute("crowd:probe", BistroBuilderNavigationAgentMask.Waiter, new Vector3(pass.x, height, pass.z), at, radius, route, out _, out _)) { pick.bad = true; continue; }
            claims[who] = pick; return true;
        }
        return false;
    }
    private static void Tidy()
    {
        foreach (var who in new List<Object>(claims.Keys)) if (who == null || who is CustomerGroup g && (g.CurrentState != CustomerGroupState.WaitingForTable || g.IsOccupyingBar)) claims.Remove(who);
    }
    /// <summary>Un grupo que espera mesa cuando ya no quedan sitios de espera: a un rincón cerca de la entrada, en vez de quedarse en el umbral tapando la puerta.</summary>
    public static void WaitAside(CustomerGroup group)
    {
        if (group == null || claims.ContainsKey(group)) return; var view = group.GetComponent<CustomerMovementView>(); var nav = Object.FindFirstObjectByType<BistroBuilderNavigationService>(); if (view == null || nav == null) return;
        if (spotsRevision != nav.Revision) { var kitchen = Object.FindFirstObjectByType<KitchenSystem>(); if (kitchen == null || kitchen.PickupPoint == null) return; FindSpots(nav, kitchen.PickupPoint.position, .28f); }
        var plan = Plan(nav, BistroBuilderNavigationAgentMask.Customer); if (plan == null) return; Tidy();
        Vector3 here = group.transform.position; float wide = group.GroupSize > 1 ? .75f : .5f;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Spot pick = null; float low = float.PositiveInfinity;
            foreach (var s in spots)
            {
                if (s.bad || s.pass < 3.5f || plan.Room(s.at) < wide || !plan.Joined(here, s.at)) continue; float score = Flat(s.at - Level(here)) + 3f * Mathf.Max(0f, wide + .35f - s.busy); if (score >= low) continue; bool free = true;
                foreach (var c in claims) if (Flat(c.Value.at - s.at) < (c.Key is CustomerGroup ? 1.5f : 1.2f)) { free = false; break; }
                if (free) foreach (Body b in bodies) if (b.owner != group && !b.going && Alive(b) && Flat(b.at - s.at) < wide + .5f) { free = false; break; }
                if (free) { low = score; pick = s; }
            }
            if (pick == null) return;
            var at = new Vector3(pick.at.x, here.y, pick.at.z); route.Clear();
            if (!nav.TryBuildRoute("crowd:probe", BistroBuilderNavigationAgentMask.Customer, here, at, .32f, route, out _, out _)) { pick.bad = true; continue; }
            claims[group] = pick; var point = new GameObject("BB_GroupCorner").transform; point.position = at; Object.Destroy(point.gameObject, 240f);
            view.MoveToWaitingPoint(point); return;
        }
    }
    /// <summary>¿Hay alguien de pie en ese sitio?</summary>
    public static bool Taken(Body me, Vector3 p, float within)
    {
        foreach (Body b in bodies) if (b != me && !b.going && Alive(b) && Flat(b.at - p) < within) return true; return false;
    }
    public static void Release(Object who) { if (who != null) claims.Remove(who); }

    // ───────── clientes ─────────
    private static float lastEntry; private static Vector3 lastDoor;
    /// <summary>¿Puede entrar ya otro grupo por esa puerta? De uno en uno: cuando nadie está justo en el umbral.</summary>
    public static bool MayEnter(Object who, Vector3 door)
    {
        door.y = 0f; if (Time.time < lastEntry) lastEntry = 0f;
        if (lastEntry > 0f && Time.time - lastEntry < .8f && Flat(door - lastDoor) < 2f) return false;
        foreach (Body b in bodies) if (b.owner != who && Alive(b) && Flat(b.at - door) < 1.05f) return false;
        lastEntry = Time.time; lastDoor = door; return true;
    }
    /// <summary>El que abre camino en un grupo de clientes; los demás van detrás, en fila (BistroBuilderGuestFile).</summary>
    internal static Vector3 StepGuest(BistroBuilderNavigationService nav, CustomerMovementView view, CustomerGroup group, Vector3 target, float speed, List<Vector3> path, int next, Vector3 end, out bool newRoute)
    {
        Vector3 at = view.transform.position; Body me = Report(group, 0, at, .23f); me.guest = true; me.party = group.GetInstanceID(); me.rank = 3; me.going = me.steers = true; me.movable = false; me.path = path; me.next = next; me.end = Level(end);
        float left = Flat(end - at), pace = Mathf.Min(speed, Mathf.Max(.25f, Mathf.Sqrt(2f * 3f * left))); pace = Mathf.Min(pace, me.v.magnitude + .25f + 3.5f * Time.deltaTime);
        var ground = Plan(nav, BistroBuilderNavigationAgentMask.Customer);
        if (ground != null && me.Floor(ground) == ground.Part(target) && Walled(nav, BistroBuilderNavigationAgentMask.Customer, at, target, .8f)) 
        {
            if (Time.time > me.routeAfter)
            {   // primero se le vuelve a pedir el camino a Navigation; si insiste en atravesar la pared, por el plano
                me.routeAfter = Time.time + (me.asked ? 2f : .3f);
                if (!me.asked) { me.asked = true; me.wantsRoute = true; }
                else if (next < path.Count && ground.Path(at, end, detour)) { path.RemoveRange(next, path.Count - next); path.AddRange(detour); target = path[next]; me.asked = false; Detours++; }
            }
        }
        if (ground != null && me.Floor(ground) == ground.Part(end) && Around(nav, BistroBuilderNavigationAgentMask.Customer, me, path, next, 0)) target = path[next];
        Vector3 to = Step(nav, BistroBuilderNavigationAgentMask.Customer, me, target, pace, false, Time.deltaTime);
        newRoute = me.wantsRoute; me.wantsRoute = false;
        // Ya está junto a su mesa y un camarero trabaja en ese lado: no espera a que se quite, se va sentando.
        if (left < 1f && me.heldSince >= 0f && Time.time - me.heldSince > .5f && Taken(me, me.end, .55f)) return end;
        to.y = Mathf.MoveTowards(at.y, target.y, speed * Time.deltaTime); return to;
    }
    /// <summary>Quien está de pie esperando se aparta un paso cuando alguien pasa por donde está, y luego vuelve a su sitio.</summary>
    public static Vector3 MakeRoom(int party, Vector3 me, Vector3 place, Vector3 centre)
    {
        Vector3 total = Vector3.zero;
        foreach (Body b in bodies)
        {
            if (!b.going || b.party == party || !Alive(b)) continue; Vector3 d = me - b.at; float far = Flat(d); if (far > 1.25f || b.wish.sqrMagnitude < .01f) continue;
            Vector3 way = b.wish.normalized; float ahead = d.x * way.x + d.z * way.z; if (ahead < -.25f) continue;
            // Lo que le falta a su sitio (no a donde ya se ha apartado) para dejar libre el camino.
            Vector3 e = place - b.at; Vector3 aside = Level(e - way * (e.x * way.x + e.z * way.z)); float off = aside.magnitude, need = .60f + b.tray; if (off >= need) continue;
            if (off < .10f) { Vector3 left = Vector3.Cross(way, Vector3.up); aside = Vector3.Dot(place - centre, left) >= 0f ? left : -left; } else aside /= off;
            Vector3 push = aside * ((need - off) * Mathf.InverseLerp(1.25f, .85f, far)); if (push.sqrMagnitude > total.sqrMagnitude) total = push;
        }
        if (total == Vector3.zero) return place; Vector3 to = place + Vector3.ClampMagnitude(total, .6f); return to + BistroBuilderWaiterObstacles.Push(to, .2f, true);
    }
    /// <summary>¿Con ese paso se mete en alguien que no es de su grupo? Entre dos filas de clientes cede solo una.</summary>
    public static bool Bumps(int party, Vector3 from, Vector3 to)
    {
        foreach (Body b in bodies)
        {
            if (b.party == party || !Alive(b) || b.guest && b.going && b.party > party) continue; float then = Flat(b.at - to); if (then < .44f && then < Flat(b.at - from) - .0005f) return true;
        }
        return false;
    }
    /// <summary>Camino por el plano para un grupo al que Navigation no se lo encuentra (por ejemplo, si estaba esperando en la calle).</summary>
    internal static bool GuestRoute(BistroBuilderNavigationService nav, Vector3 from, Vector3 to, List<Vector3> points)
    {
        var plan = Plan(nav, BistroBuilderNavigationAgentMask.Customer); if (plan == null || !plan.Path(from, to, detour)) return false;
        points.Clear(); points.AddRange(detour); Detours++; return true;
    }
    /// <summary>¿Ya puede ir al siguiente punto de su camino? No hace falta pisar cada esquina.</summary>
    public static bool Reached(Vector3 at, List<Vector3> path, int next, float exact)
    {
        if (next >= path.Count - 1) return false; Vector3 off = Level(at - path[next]), on = Level(path[next + 1] - path[next]); float far = off.magnitude;
        return far <= Mathf.Max(exact, .12f) || far < .8f && Vector3.Dot(off, on) > 0f || far < 1.8f && Taken(null, Level(path[next]), .55f);   // si hay alguien parado justo ahí, lo rodea
    }
}
