using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>SOLO BUILD DE PRUEBA ("-aforo:camareros,clientes"). Llena el local y apunta, sin intervenir, cuánto se tocan las personas al andar,
/// cuánto tiempo pierden esperando y dónde. Escribe Cruces.txt (resumen) y Cruces_mapa.txt (posición de todos diez veces por segundo).</summary>
[DefaultExecutionOrder(2100)]
public sealed class BistroBuilderCrowdProbe : MonoBehaviour
{
    public static readonly int Waiters, Diners;
    static BistroBuilderCrowdProbe()
    {
        foreach (string a in System.Environment.GetCommandLineArgs())
            if (a.StartsWith("-aforo:")) { var p = a.Substring(7).Split(','); if (p.Length == 2 && int.TryParse(p[0], out int w) && int.TryParse(p[1], out int c)) { Waiters = w; Diners = c; } }
    }
    public static bool Requested => Waiters > 0;

    private sealed class Person { public string id; public int group; public bool waiter; public Transform at; public WaiterMovementView view; public BistroBuilderWaiterServicePresentation look; public Vector3 last, here; public float slow, worst, walked, moving, speed; public bool logged; }
    private readonly Dictionary<Object, Person> people = new Dictionary<Object, Person>(); private readonly List<Person> now = new List<Person>();
    private sealed class Pair { public float seconds, closest = 9f, since, at; public Vector3 where; public bool counted; }
    private readonly Dictionary<string, Pair> open = new Dictionary<string, Pair>();
    private readonly Dictionary<string, float[]> kinds = new Dictionary<string, float[]>();   // tipo -> segundos tocándose, veces, máximo metido, segundos muy metidos
    private readonly List<string> events = new List<string>();
    private float nextFind, nextMap, started, walkSeconds, waitSeconds, longest; private int longWaits; private StreamWriter map; private int most;
    private const float Touch = .40f, Deep = .30f;

    private void Refresh()
    {
        foreach (var w in WaiterMovementView.OnDuty)
            if (w != null && !people.ContainsKey(w)) { var waiter = w.GetComponent<Waiter>(); people[w] = new Person { id = "c" + (waiter != null ? waiter.WaiterId : 0), waiter = true, group = -1, at = w.transform, view = w, look = w.GetComponent<BistroBuilderWaiterServicePresentation>(), last = w.transform.position }; }
        foreach (var g in FindObjectsByType<BistroBuilderAdvancedCustomerMemberVisualGroup>(FindObjectsSortMode.None))
        {
            int n = 0; var group = g.GetComponentInParent<CustomerGroup>(); int id = group != null ? group.GroupId : g.GetInstanceID();
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.bounds.size.y < .5f || r.bounds.size.x > .9f) continue; n++;
                if (!people.ContainsKey(r)) people[r] = new Person { id = "g" + id + "." + n, group = id, at = r.transform, last = r.transform.position };
            }
        }
    }

    private void LateUpdate()
    {
        float t = BistroBuilderWaiterClock.Now, dt = Time.deltaTime; if (dt <= 0f) return;
        if (t >= nextFind) { nextFind = t + .5f; Refresh(); }
        if (started <= 0f) started = t;
        now.Clear();
        foreach (var key in people.Keys.ToList())
        {
            var p = people[key]; if (key == null || p.at == null || !p.at.gameObject.activeInHierarchy) { people.Remove(key); continue; }
            p.here = p.at.position; Vector3 d = p.here - p.last; d.y = p.here.y = 0f; p.last = p.at.position; float v = Mathf.Min(d.magnitude / dt, 4f);
            p.speed = Mathf.Lerp(p.speed, v, 1f - Mathf.Exp(-dt * 6f));
            if (p.waiter)
            {
                bool busy = p.look != null && p.look.IsBusy, going = p.view.IsMoving && !p.view.IsQueued && !busy;
                if (going) { walkSeconds += dt; p.moving += dt; p.walked += d.magnitude; if (p.speed < .12f) { p.slow += dt; if (p.slow > .6f) waitSeconds += dt; } else { Close(p, t); } }
                else Close(p, t);
                if (p.slow > longest) longest = p.slow;
                if (p.slow > 4f && !p.logged) { p.logged = true; longWaits++; events.Add(F(t) + " " + p.id + " lleva 4 s sin avanzar en " + P(p.here)); }
            }
            else if (Seated(p)) continue;
            now.Add(p);
        }
        most = Mathf.Max(most, now.Count);
        for (int i = 0; i < now.Count; i++)
            for (int k = i + 1; k < now.Count; k++)
            {
                var a = now[i]; var b = now[k]; if (!a.waiter && !b.waiter && a.group == b.group) continue;
                float x = a.here.x - b.here.x, z = a.here.z - b.here.z; if (x > 1f || x < -1f || z > 1f || z < -1f) continue;
                float gap = Mathf.Sqrt(x * x + z * z); string kind = a.waiter && b.waiter ? "camarero-camarero" : a.waiter || b.waiter ? "camarero-cliente" : "cliente-cliente";
                Note(kind, a, b, gap, Touch, Deep, dt, t);
                Vector3 ta = default, tb = default; bool ha = a.waiter && Raised(a, out ta), hb = b.waiter && Raised(b, out tb);
                if (ha) Note("bandeja-cuerpo", a, b, Flat(ta - b.here), .37f, .28f, dt, t);
                if (hb) Note("bandeja-cuerpo", b, a, Flat(tb - a.here), .37f, .28f, dt, t);
                if (ha && hb) Note("bandeja-bandeja", a, b, Mathf.Abs(ta.y - tb.y) < .10f ? Flat(ta - tb) : 9f, .42f, .33f, dt, t);
            }
        if (t < nextMap) return; nextMap = t + .1f;
        if (map == null) { map = new StreamWriter(Path.Combine(Application.persistentDataPath, "Cruces_mapa.txt"), false); foreach (var s in BistroBuilderWaiterObstacles.Still) map.WriteLine("# " + s.kind + " " + F(s.center.x) + " " + F(s.center.z) + " " + F(s.half.x) + " " + F(s.half.z)); }
        foreach (var p in now) map.WriteLine(F(t) + " " + p.id + " " + F(p.here.x) + " " + F(p.here.z) + " " + (p.waiter ? (p.view.CarriesTray ? "B" : "-") + (p.view.IsMoving ? "m" : "q") + (p.view.IsQueued ? "c" : "") : "w"));
    }

    private void Close(Person p, float t) { p.slow = 0f; p.logged = false; }
    private static bool Seated(Person p)
    {
        foreach (var s in BistroBuilderWaiterObstacles.Still) if (s.kind == BistroBuilderWaiterObstacles.Kind.Chair && Mathf.Abs(s.center.x - p.here.x) < .35f && Mathf.Abs(s.center.z - p.here.z) < .35f) return true;
        return false;
    }
    private static bool Raised(Person p, out Vector3 at) { at = default; var props = p.look != null ? p.look.Props : null; if (props == null || !props.HasTray || props.Tray == null || props.TrayUnderArm) return false; at = props.Tray.position; return true; }
    private static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;
    private static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    private static string P(Vector3 p) => "(" + F(p.x) + ", " + F(p.z) + ")";

    private void Note(string kind, Person a, Person b, float gap, float touch, float deep, float dt, float t)
    {
        string key = kind + "|" + a.id + "|" + b.id; open.TryGetValue(key, out var pair);
        if (gap >= touch)
        {
            if (pair == null || t - pair.at < .5f) return;
            open.Remove(key); if (events.Count < 4000) events.Add(F(pair.since) + " " + kind + " " + a.id + " " + b.id + " " + F(pair.seconds) + " s, a " + F(pair.closest) + " m en " + P(pair.where)); return;
        }
        if (pair == null) open[key] = pair = new Pair { since = t };
        pair.at = t; pair.seconds += dt; if (gap < pair.closest) { pair.closest = gap; pair.where = a.here; }
        if (!kinds.TryGetValue(kind, out var row)) kinds[kind] = row = new float[4];
        row[0] += dt; if (!pair.counted) { pair.counted = true; row[1]++; } row[2] = Mathf.Max(row[2], touch - gap); if (gap < deep) row[3] += dt;
    }

    private bool saved;
    private void OnDisable() { Save(); }
    private void OnApplicationQuit() { Save(); }
    private void Save()
    {
        if (saved) return; saved = true; map?.Dispose(); float t = BistroBuilderWaiterClock.Now;
        using (var o = new StreamWriter(Path.Combine(Application.persistentDataPath, "Cruces.txt"), false))
        {
            o.WriteLine("camareros " + Waiters + " clientes " + Diners + " | duración " + F(t - started) + " s | de pie a la vez " + most);
            o.WriteLine("andando " + F(walkSeconds) + " s-camarero | parados en el camino " + F(waitSeconds) + " s (" + F(100f * waitSeconds / Mathf.Max(1f, walkSeconds)) + " %) | espera más larga " + F(longest) + " s | esperas de más de 4 s: " + longWaits);
            foreach (var k in kinds.OrderBy(k => k.Key)) o.WriteLine(k.Key + ": " + F(k.Value[0]) + " s tocándose en " + k.Value[1] + " veces, hasta " + F(k.Value[2] * 100f) + " cm metido; " + F(k.Value[3]) + " s muy metidos");
            o.WriteLine("cedido el paso " + BistroBuilderCrowd.Yields + " veces (" + BistroBuilderCrowd.Refuges + " metiéndose en un hueco) | de perfil " + BistroBuilderCrowd.Squeezes + " | otro camino " + BistroBuilderCrowd.Replans + " | por la puerta " + BistroBuilderCrowd.Detours + " | rodeos " + BistroBuilderCrowd.Arounds);
            o.WriteLine("# sucesos"); foreach (var e in events) o.WriteLine(e);
        }
    }
}
