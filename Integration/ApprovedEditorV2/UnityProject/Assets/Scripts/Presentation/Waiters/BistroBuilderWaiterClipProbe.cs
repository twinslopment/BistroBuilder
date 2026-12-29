using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>SOLO BUILD DE PRUEBA ("-medirRoces"). En cada fotograma mide cuánto se mete cada parte del camarero (brazos, manos, cuerpo,
/// piernas, bandeja y lo que lleva) en mesas, pase, sillas, comensales y vajilla, y escribe el resumen en Roces.txt.</summary>
[DefaultExecutionOrder(2000)]
public sealed class BistroBuilderWaiterClipProbe : MonoBehaviour
{
    public static bool Requested => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-medirRoces") >= 0;
    private sealed class Row { public int frames; public float depth, sum, first, worst; public int waiter; public string at; }
    private readonly Dictionary<string, Row> rows = new Dictionary<string, Row>(); private readonly Dictionary<string, int> frames = new Dictionary<string, int>();
    private readonly List<string> marks = new List<string>(); private readonly Dictionary<int, string> lastMark = new Dictionary<int, string>();
    private struct Part { public string name; public Vector3 a, b; public float r; public int kind; }   // kind: 0 cuerpo, 1 brazo, 2 mano, 3 pierna
    private readonly List<Part> parts = new List<Part>();
    private const float Tolerance = .012f;

    private void Awake() { WaiterMovementView.Trace = true; }
    private void LateUpdate()
    {
        foreach (var w in FindObjectsByType<BistroBuilderWaiterServicePresentation>(FindObjectsSortMode.None)) if (w.IsConfigured && w.Props != null) Measure(w);
    }

    private void Measure(BistroBuilderWaiterServicePresentation w)
    {
        var a = w.Animator; var props = w.Props; var waiter = w.GetComponent<Waiter>(); var view = w.GetComponent<WaiterMovementView>();
        string phase = w.IsBusy && props.HasVisualContact ? props.Gesture + (props.GestureProgress < .3f ? " 1" : props.GestureProgress < .66f ? " 2" : " 3") : view != null && view.IsMoving ? view.ServiceApproachDistance < 5f ? "Llegando" : "Andando" : "Quieto";
        string who = a.avatar != null && a.avatar.name.Contains("Waitress") ? "ella" : "el"; string key0 = who + " " + phase;
        frames.TryGetValue(key0, out int n); frames[key0] = n + 1;
        if (!lastMark.TryGetValue(waiter.WaiterId, out string mark) || mark != phase) { lastMark[waiter.WaiterId] = phase; }
        parts.Clear(); Transform B(HumanBodyBones b) => a.GetBoneTransform(b);
        void Add(string name, HumanBodyBones x, HumanBodyBones y, float r, int kind) { var p = B(x); var q = B(y); if (p != null && q != null) parts.Add(new Part { name = name, a = p.position, b = q.position, r = r, kind = kind }); }
        Add("tronco", HumanBodyBones.Hips, HumanBodyBones.Neck, .125f, 0); Add("cabeza", HumanBodyBones.Neck, HumanBodyBones.Head, .085f, 0);
        Add("brazo dcho", HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, .045f, 1); Add("brazo izdo", HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, .045f, 1);
        Add("antebrazo dcho", HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, .034f, 1); Add("antebrazo izdo", HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, .034f, 1);
        Add("pierna", HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, .065f, 3); Add("pierna", HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, .065f, 3);
        Add("pierna", HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, .045f, 3); Add("pierna", HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, .045f, 3);
        if (props.Body != null && props.Body.Ready)
            foreach (var arm in new[] { props.Body.Right, props.Body.Left })
                parts.Add(new Part { name = arm.right ? "mano dcha" : "mano izda", a = arm.hand.position, b = arm.hand.position + props.Body.Forward(arm, arm.hand.rotation) * .125f, r = .014f, kind = 2 });

        void Hit(string part, string what, float depth, Vector3 p)
        {
            if (depth < Tolerance) return;
            string key = key0 + "|" + part + "|" + what;
            if (!rows.TryGetValue(key, out var row)) rows[key] = row = new Row { first = BistroBuilderWaiterClock.Now };
            row.frames++; row.sum += depth;
            if (depth > row.depth) { row.depth = depth; row.worst = BistroBuilderWaiterClock.Now; row.waiter = waiter.WaiterId; row.at = (Quaternion.Inverse(a.transform.rotation) * (p - a.transform.position)).ToString("0.00"); }
            if (depth > .03f && marks.Count < 6000) marks.Add(BistroBuilderWaiterClock.Now.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + waiter.WaiterId + " " + phase + " " + part + " / " + what + " " + (depth * 100f).ToString("0.0") + " en " + a.transform.position.ToString("0.00"));
        }
        Vector3 here = a.transform.position; var item = props.CurrentItem;
        bool Near(BistroBuilderWaiterObstacles.Shape s) => new Vector2(s.center.x - here.x, s.center.z - here.z).magnitude < 1.5f + Mathf.Max(s.half.x, s.half.z);
        // Bandeja: borde y centro de la cara de abajo. Objeto en la mano: base y borde.
        var tray = props.HasTray ? props.Tray : null; float trayRadius = .2f; var trayPoints = new List<Vector3>();
        if (tray != null)
        {
            var body = tray.Find("TrayBody"); if (body != null) trayRadius = body.localScale.x * .5f;
            trayPoints.Add(tray.position); for (int i = 0; i < 16; i++) { float g = i * Mathf.PI / 8f; trayPoints.Add(tray.TransformPoint(new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)) * trayRadius)); trayPoints.Add(tray.TransformPoint(new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)) * (trayRadius * .55f))); }
        }
        var held = new List<Vector3>(); bool moving = item != null && item.InInteraction && props.GestureProgress > .32f && props.GestureProgress < .62f;
        if (moving) for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4f; Vector3 d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)) * item.Radius; held.Add(item.transform.position + d * (item.IsDrink ? .8f : 1f) + Vector3.up * (item.IsDrink ? .01f : item.Height)); held.Add(item.transform.position + d + Vector3.up * item.Height); }
        var prop = props.ShownProp; if (prop != null) { var box = LocalBox(prop); for (int i = 0; i < 27; i++) held.Add(prop.TransformPoint(box.center + Vector3.Scale(box.extents, new Vector3(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1)))); }

        void Against(BistroBuilderWaiterObstacles.Shape s, string what)
        {
            if (!Near(s)) return;
            foreach (var part in parts)
            {
                float worst = 0f; Vector3 at = default;
                for (int i = 0; i <= 8; i++) { Vector3 p = Vector3.Lerp(part.a, part.b, i / 8f); float depth = part.r - s.Distance(p); if (depth > worst) { worst = depth; at = p; } }
                Hit(part.name, what, worst, at);
            }
            float t = 0f; Vector3 q = default; foreach (var p in trayPoints) { float d = -s.Distance(p); if (d > t) { t = d; q = p; } } if (t > 0f) Hit("bandeja", what, t + .005f, q);
            t = 0f; foreach (var p in held) { float d = -s.Distance(p); if (d > t) { t = d; q = p; } } if (t > 0f) Hit(prop != null ? "objeto " + prop.name : item != null && item.IsDrink ? "vaso en mano" : "plato en mano", what, t, q);
        }
        foreach (var s in BistroBuilderWaiterObstacles.Still) Against(s, s.kind == BistroBuilderWaiterObstacles.Kind.Table ? "mesa" : s.kind == BistroBuilderWaiterObstacles.Kind.Counter ? "pase" : "silla");
        foreach (var s in BistroBuilderWaiterObstacles.People) Against(s, "comensal");
        foreach (var s in BistroBuilderWaiterObstacles.Items)
        {
            var other = (BistroBuilderWaiterServiceItemVisual)s.owner; if (other == null || other == item) continue;
            if (other.CarrierId != 0 && other.CarrierId != waiter.WaiterId) continue;
            bool mine = other.CarrierId == waiter.WaiterId;
            if (mine)
            {   // lo que lleva en su bandeja: solo cuentan la mano derecha, su antebrazo y lo que mueve
                var keep = trayPoints.ToArray(); trayPoints.Clear(); var body = parts.ToArray(); parts.RemoveAll(p => !p.name.EndsWith("dcho") && !p.name.EndsWith("dcha"));
                Against(s, "lo de la bandeja"); parts.Clear(); parts.AddRange(body); trayPoints.AddRange(keep);
            }
            else Against(s, "vajilla");
        }
        // Consigo mismo: bandeja, antebrazos y objeto contra el tronco; brazo derecho contra la bandeja.
        Vector3 hip = B(HumanBodyBones.Hips).position, neck = B(HumanBodyBones.Neck).position; const float belly = .105f;
        float Torso(Vector3 p) { Vector3 d = neck - hip; float k = Mathf.Clamp01(Vector3.Dot(p - hip, d) / d.sqrMagnitude); return Vector3.Distance(p, hip + d * k) - belly; }
        foreach (var p in trayPoints) Hit("bandeja", "su cuerpo", -Torso(p), p); foreach (var p in held) Hit("objeto", "su cuerpo", -Torso(p), p);
        foreach (var part in parts)
        {
            if (part.kind != 1 && part.kind != 2 || part.name.StartsWith("brazo")) continue;
            for (int i = 2; i <= 8; i++) { Vector3 p = Vector3.Lerp(part.a, part.b, i / 8f); Hit(part.name, "su cuerpo", part.r * .8f - Torso(p), p); }
            if (tray != null && part.name.EndsWith("dcho") | part.name.EndsWith("dcha"))
                for (int i = 0; i <= 8; i++) { Vector3 p = Vector3.Lerp(part.a, part.b, i / 8f), l = tray.InverseTransformPoint(p); float flat = new Vector2(l.x, l.z).magnitude; if (flat < trayRadius) Hit(part.name, "su bandeja", part.r + .008f - Mathf.Abs(l.y), p); }
        }
        // Otros camareros: su cuerpo, brazos, piernas y bandeja contra los míos.
        foreach (var other in FindObjectsByType<BistroBuilderWaiterServicePresentation>(FindObjectsSortMode.None))
        {
            if (other == w || !other.IsConfigured) continue; var oa = other.Animator; Vector3 gap = oa.transform.position - here; gap.y = 0f; if (gap.magnitude > 1.7f) continue;
            var theirs = new List<Part>(); void Their(HumanBodyBones x, HumanBodyBones y, float r) { var p = oa.GetBoneTransform(x); var q = oa.GetBoneTransform(y); if (p != null && q != null) theirs.Add(new Part { a = p.position, b = q.position, r = r }); }
            Their(HumanBodyBones.Hips, HumanBodyBones.Neck, .125f); Their(HumanBodyBones.Neck, HumanBodyBones.Head, .085f);
            Their(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, .045f); Their(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, .045f);
            Their(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, .034f); Their(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, .034f);
            Their(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, .065f); Their(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, .065f);
            Their(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, .045f); Their(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, .045f);
            float Depth(Vector3 p) { float d = -9f; foreach (var c in theirs) { Vector3 e = c.b - c.a; float k = Mathf.Clamp01(Vector3.Dot(p - c.a, e) / Mathf.Max(1e-6f, e.sqrMagnitude)); d = Mathf.Max(d, c.r - Vector3.Distance(p, c.a + e * k)); } return d; }
            foreach (var part in parts)
            {
                float worst = 0f; Vector3 at = default;
                for (int i = 0; i <= 6; i++) { Vector3 p = Vector3.Lerp(part.a, part.b, i / 6f); float d = Depth(p) + part.r; if (d > worst) { worst = d; at = p; } }
                Hit(part.name, "otro camarero", worst, at);
            }
            float t = 0f; Vector3 q = default; foreach (var p in trayPoints) { float d = Depth(p); if (d > t) { t = d; q = p; } } if (t > 0f) Hit("bandeja", "otro camarero", t + .005f, q);
            t = 0f; foreach (var p in held) { float d = Depth(p); if (d > t) { t = d; q = p; } } if (t > 0f) Hit("objeto", "otro camarero", t, q);
            if (other.Props != null && other.Props.HasTray && other.Props.Tray != null)
            {
                t = 0f; foreach (var p in trayPoints) { Vector3 l = other.Props.Tray.InverseTransformPoint(p); if (Mathf.Abs(l.y) < .06f) { float d = trayRadius - new Vector2(l.x, l.z).magnitude; if (d > t) { t = d; q = p; } } }
                if (t > 0f) Hit("bandeja", "otra bandeja", t, q);
            }
        }
    }

    private static Bounds LocalBox(Transform root)
    {
        bool any = false; Bounds b = default;
        foreach (var f in root.GetComponentsInChildren<MeshFilter>())
        {
            if (f.sharedMesh == null) continue; Bounds m = f.sharedMesh.bounds;
            for (int i = 0; i < 8; i++) { Vector3 p = root.InverseTransformPoint(f.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))); if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); }
        }
        return b;
    }

    private bool saved;
    private void OnDisable() { Save(); }
    private void OnApplicationQuit() { Save(); }
    private void Save()
    {
        if (saved) return; saved = true;
        using (var o = new StreamWriter(Path.Combine(Application.persistentDataPath, "Roces.txt"), false))
        {
            o.WriteLine("# fase|parte|contra|fotogramas|de|max cm|media cm|camarero|instante peor|sitio (dcha, alto, delante)");
            foreach (var p in rows.OrderByDescending(r => r.Value.depth * Mathf.Sqrt(r.Value.frames)))
                o.WriteLine(p.Key + "|" + p.Value.frames + "|" + frames[p.Key.Split('|')[0]] + "|" + (p.Value.depth * 100f).ToString("0.0") + "|" + (p.Value.sum / p.Value.frames * 100f).ToString("0.0") + "|" + p.Value.waiter + "|" + p.Value.worst.ToString("0.0") + "|" + p.Value.at);
            o.WriteLine("# formas");
            foreach (var s in BistroBuilderWaiterObstacles.Still) o.WriteLine(s.kind + " c=" + s.center.ToString("0.00") + " h=" + s.half.ToString("0.00"));
            foreach (var s in BistroBuilderWaiterObstacles.People) o.WriteLine(s.kind + " c=" + s.center.ToString("0.00") + " h=" + s.half.ToString("0.00") + " r=" + s.radius.ToString("0.00"));
            o.WriteLine("# marcas"); foreach (var m in marks) o.WriteLine(m);
        }
    }
}
