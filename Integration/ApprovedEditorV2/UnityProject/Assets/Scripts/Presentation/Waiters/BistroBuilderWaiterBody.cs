using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cuerpo del camarero: el único sitio donde se decide cómo quedan tronco, brazos y dedos en cada fotograma.
/// - Hombro y codo están donde los tiene la ropa (medido en la malla), no donde los puso el rig de origen: el codo quedaba
///   8 cm por encima del de la manga y el hombro 4 cm dentro del pecho, y al doblar el brazo la manga se estiraba.
/// - Brazo y antebrazo con proporción humana (27 + 22,5 cm; el total, 49,5 cm, no cambia).
/// - El codo es una bisagra: el giro de la muñeca se reparte por el antebrazo con huesos de torsión y la manga no se estruja.
/// - La muñeca tiene tope; el codo cuelga por su peso.
/// - Los dedos se cierran hasta tocar el objeto (vaso, copa, asa, plato, paño...).
/// </summary>
public sealed class BistroBuilderWaiterBody
{
    private const float UpperLength = .270f, ForeLength = .225f;
    private const float AnimatedUpper = .231f, AnimatedFore = .264f;   // largos con los que se lee dónde deja la mano la animación de base
    private const int ForeTwists = 3, Helpers = 7;                      // hombro a medias, 2 de torsión del brazo, codo a medias, 3 del antebrazo
    private const float ElbowBlend = .045f, MaxElbow = 132f;

    /// <summary>Articulaciones medidas en la malla (metros, ejes de la malla, brazo izquierdo): centro del hombro y del codo de la manga.</summary>
    private struct Joints { public Vector3 shoulder, elbow, front; public float twistCentre; }
    private static readonly Joints WaiterJoints = new Joints { shoulder = new Vector3(-.172f, .094f, .463f), elbow = new Vector3(-.346f, .060f, .358f), twistCentre = 75f };
    private static readonly Joints WaitressJoints = new Joints { shoulder = new Vector3(-.176f, 1.333f, -.049f), elbow = new Vector3(-.410f, 1.309f, -.054f), front = Vector3.forward };

    public sealed class Arm
    {
        public bool right;
        public Transform shoulder, upper, lower, hand, shoulderHalf, elbowHalf;
        public Transform[] upperTwist, foreTwist;
        public Vector3 upperAnimated, lowerAnimated, handAnimated;   // desplazamientos con los que se lee la animación de base
        public Vector3 upperLocal, lowerLocal, handLocal;            // los de verdad: articulaciones en su sitio
        public Quaternion elbowBind; public float twistCentre;
        public Vector3 upperAxis, upperHinge, lowerAxis, lowerHinge;
        public Quaternion handBind, upperBind;         // giro de reposo de la mano en el antebrazo y del brazo en la clavícula
        public Vector3 palmForward, palmNormal;        // en el espacio de la mano
        public Finger[] fingers;
        public Vector3 basePosition, baseApex, framePosition; public Quaternion baseRotation, frameRotation;   // frame: dónde está la mano antes de mover el tronco
        public float WristBend, ForeTwist, ElbowEdit;   // ElbowEdit: giro del codo puesto a mano en el editor
        public float swivel, swivelVelocity;
        public Transform[] added; public bool fine;   // added: falanges puestas aquí (camarera); fine: mano de ella, más larga y fina
        public float[] fingerEdit;                      // retoque a mano en el editor: por dedo, base, punta y separación (en el pulgar, hacia la palma)
        public Mitten mitten; public float graspShift, held, gather, gatherTarget;   // manos sin huesos de dedos: se los pone esta clase
    }
    /// <summary>Dedos de una mano que viene sin ellos (camarera): los cuatro juntos en dos tramos y el pulgar aparte.</summary>
    public sealed class Mitten
    {
        public Transform knuckle, middle, thumb, tip, thumbTip; public Vector3 along, palm;
        public float[] angle = new float[3], target = new float[3], velocity = new float[3];
    }
    private sealed class HandShape { public Vector3 knuckle, middle, thumb, tip, thumbTip, along, palm; public float length, side; }
    private static readonly Dictionary<string, HandShape> shapes = new Dictionary<string, HandShape>();
    public sealed class Finger
    {
        public Transform[] bone = new Transform[3]; public Transform tip;
        public Vector3[] position = new Vector3[3], axis = new Vector3[3]; public Quaternion[] rest = new Quaternion[3];
        public float[] angle = new float[3], target = new float[3], velocity = new float[3];
        public float oppose, opposeTarget, opposeVelocity;
        public bool thumb;
    }

    public readonly Arm Left, Right;
    public readonly Transform Actor;
    public readonly bool Ready;
    private readonly Animator animator;
    private readonly Transform hips, spine, chest, upperChest, neck, head;
    private readonly Transform[] leg = new Transform[6];
    public float LeanShown { get; private set; }
    public float YawShown { get; private set; }
    private float leanVelocity, yawVelocity;

    public BistroBuilderWaiterBody(Animator source, BistroBuilderWaiterServiceProfile profile)
    {
        animator = source; Actor = source.transform;
        Transform B(HumanBodyBones b) => source.GetBoneTransform(b);
        hips = B(HumanBodyBones.Hips); spine = B(HumanBodyBones.Spine); chest = B(HumanBodyBones.Chest); upperChest = B(HumanBodyBones.UpperChest);
        neck = B(HumanBodyBones.Neck); head = B(HumanBodyBones.Head);
        leg[0] = B(HumanBodyBones.LeftUpperLeg); leg[1] = B(HumanBodyBones.LeftLowerLeg); leg[2] = B(HumanBodyBones.LeftFoot);
        leg[3] = B(HumanBodyBones.RightUpperLeg); leg[4] = B(HumanBodyBones.RightLowerLeg); leg[5] = B(HumanBodyBones.RightFoot);
        Left = new Arm { right = false, shoulder = B(HumanBodyBones.LeftShoulder), upper = B(HumanBodyBones.LeftUpperArm), lower = B(HumanBodyBones.LeftLowerArm), hand = B(HumanBodyBones.LeftHand) };
        Right = new Arm { right = true, shoulder = B(HumanBodyBones.RightShoulder), upper = B(HumanBodyBones.RightUpperArm), lower = B(HumanBodyBones.RightLowerArm), hand = B(HumanBodyBones.RightHand) };
        if (hips == null || spine == null || Left.hand == null || Right.hand == null) return;
        var skin = source.GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (skin == null || skin.sharedMesh == null) return;
        if (!Rebuild(skin)) return;
        foreach (var arm in new[] { Left, Right }) { Fingers(arm, profile); PalmFrame(arm); }
        Ready = true;
    }

    // ───────────────────────── malla: largo de brazo y huesos de torsión ─────────────────────────
    private static readonly Dictionary<Mesh, Mesh> rebuilt = new Dictionary<Mesh, Mesh>();

    private bool Rebuild(SkinnedMeshRenderer skin)
    {
        Mesh source = skin.sharedMesh; Transform[] bones = skin.bones; Matrix4x4[] bind = source.bindposes;
        int Index(Transform t) { for (int i = 0; i < bones.Length; i++) if (bones[i] == t) return i; return -1; }
        bool done = source.name.EndsWith("_BBArms");
        var list = new List<Transform>(bones); var binds = new List<Matrix4x4>(bind);
        Vector3[] vertices = null; BoneWeight[] weights = null; bool cached = false; Mesh ready = null;
        if (done) return false;
        var detail = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal) == null ? BistroBuilderWaiterHandDetail.For(source, bones) : null;
        if (rebuilt.TryGetValue(source, out ready) && ready != null) cached = true;
        else if (detail != null) { vertices = (Vector3[])detail.vertices.Clone(); weights = (BoneWeight[])detail.weights.Clone(); }
        else if (source.isReadable) { vertices = source.vertices; weights = source.boneWeights; }
        else { Debug.LogWarning("[BRAZOS] La malla " + source.name + " no es legible."); return false; }
        foreach (var arm in new[] { Left, Right })
        {
            int iu = Index(arm.upper), il = Index(arm.lower), ih = Index(arm.hand), ic = Index(arm.shoulder);
            if (iu < 0 || il < 0 || ih < 0) return false;
            Matrix4x4 mu = bind[iu].inverse, ml = bind[il].inverse, mh = bind[ih].inverse;
            Vector3 pu = mu.GetColumn(3), pl = ml.GetColumn(3), ph = mh.GetColumn(3);
            Quaternion ru = Rotation(mu), rl = Rotation(ml), rh = Rotation(mh);
            // de metros a unidades de la malla: el hueso del antebrazo mide lo mismo en la escena y en la postura de reposo
            float unit = (ph - pl).magnitude / Mathf.Max(.01f, arm.hand.localPosition.magnitude * arm.lower.lossyScale.x);
            Joints joints = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal) != null ? WaiterJoints : WaitressJoints;
            Vector3 Side(Vector3 p) => new Vector3(p.x * Mathf.Sign(pu.x) * -1f, p.y, p.z) * unit;
            Vector3 ps = Side(joints.shoulder), pe = Side(joints.elbow);
            Vector3 du = (pe - ps).normalized, dl = (ph - pe).normalized, hinge = Vector3.Cross(du, dl);
            if (hinge.magnitude < .25f) hinge = Vector3.Cross(du, Vector3.ProjectOnPlane(joints.front, du));   // brazo recto en la postura de reposo: el codo dobla hacia delante
            hinge.Normalize(); float meshUpper = (pe - ps).magnitude, meshFore = (ph - pe).magnitude;
            arm.upperAxis = Quaternion.Inverse(ru) * du; arm.upperHinge = Quaternion.Inverse(ru) * hinge;
            arm.lowerAxis = Quaternion.Inverse(rl) * dl; arm.lowerHinge = Quaternion.Inverse(rl) * hinge;
            arm.handBind = Quaternion.Inverse(rl) * rh; arm.elbowBind = Quaternion.Inverse(ru) * rl; arm.twistCentre = joints.twistCentre * (arm.right ? 1f : -1f);
            arm.upperBind = ic >= 0 ? Quaternion.Inverse(Rotation(bind[ic].inverse)) * ru : Quaternion.identity;
            float upperNow = Vector3.Distance(arm.upper.position, arm.lower.position), foreNow = Vector3.Distance(arm.lower.position, arm.hand.position);
            float ku = Mathf.Clamp(AnimatedUpper / Mathf.Max(.01f, upperNow), 1f, 1.25f), kf = Mathf.Clamp(AnimatedFore / Mathf.Max(.01f, foreNow), 1f, 1.15f);
            if (ku < 1.02f) ku = 1f; if (kf < 1.02f) kf = 1f;
            arm.upperAnimated = arm.upper.localPosition; arm.lowerAnimated = arm.lower.localPosition * ku; arm.handAnimated = arm.hand.localPosition * kf;
            Vector3 su = du * (UpperLength * unit - meshUpper), sf = dl * (ForeLength * unit - meshFore), elbow = pe + su;
            Matrix4x4 newUpper = bind[iu] * Matrix4x4.Translate(pu - ps), atElbow = bind[iu] * Matrix4x4.Translate(pu - elbow), newLower = bind[il] * Matrix4x4.Translate(pl - elbow);
            arm.upperLocal = ic >= 0 ? bind[ic].MultiplyPoint3x4(ps) : arm.upperAnimated; arm.lowerLocal = newUpper.MultiplyPoint3x4(elbow); arm.handLocal = newLower.MultiplyPoint3x4(ph + su + sf);
            // huesos auxiliares
            Transform Helper(Transform parent, string name, Vector3 at, Matrix4x4 pose, out int id) { var t = Child(parent, name); t.localPosition = at; id = list.Count; list.Add(t); binds.Add(pose); return t; }
            arm.shoulderHalf = Helper(arm.shoulder != null ? arm.shoulder : arm.upper, "BB_HombroMedio", arm.shoulder != null ? arm.upperLocal : Vector3.zero, newUpper, out int ish);
            arm.upperTwist = new Transform[2]; var iut = new int[2]; for (int k = 0; k < 2; k++) arm.upperTwist[k] = Helper(arm.upper, "BB_TorsionBrazo" + k, Vector3.zero, newUpper, out iut[k]);
            arm.elbowHalf = Helper(arm.upper, "BB_CodoMedio", arm.lowerLocal, atElbow, out int ieh);
            arm.foreTwist = new Transform[ForeTwists]; var ift = new int[ForeTwists]; for (int k = 0; k < ForeTwists; k++) arm.foreTwist[k] = Helper(arm.lower, "BB_TorsionAntebrazo" + k, Vector3.zero, newLower, out ift[k]);
            HandShape shape = null; int id0 = -1, id1 = -1, idt = -1; int[] ifi = null;
            if (detail != null)
            {
                ifi = new int[15]; arm.added = new Transform[20]; arm.fine = true; string name = (arm.right ? "Right" : "Left") + "Hand"; Matrix4x4 hb = bind[ih] * Matrix4x4.Translate(-(su + sf));
                for (int f = 0; f < 5; f++)
                    for (int s = 0; s < 4; s++)
                    {
                        Vector3 at = bind[ih].MultiplyPoint3x4(detail.Joint(arm.right, f, s)), from = s > 0 ? bind[ih].MultiplyPoint3x4(detail.Joint(arm.right, f, s - 1)) : Vector3.zero;
                        var t = Child(s > 0 ? arm.added[f * 4 + s - 1] : arm.hand, name + BistroBuilderWaiterHandDetail.FingerNames[f] + (s + 1)); t.SetLocalPositionAndRotation(at - from, Quaternion.identity); arm.added[f * 4 + s] = t;
                        if (s < 3) { ifi[f * 3 + s] = list.Count; list.Add(t); binds.Add(Matrix4x4.Translate(-at) * hb); }
                    }
            }
            else if (animator.GetBoneTransform(arm.right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal) == null)
            {
                string shapeKey = source.GetInstanceID() + (arm.right ? "R" : "L");
                if (!shapes.TryGetValue(shapeKey, out shape) && vertices != null) shapes[shapeKey] = shape = Measure(vertices, weights, ih, ph, dl, BindDown(bones, bind));
                if (shape != null)
                {
                    arm.fine = true; var m = arm.mitten = new Mitten { along = (Quaternion.Inverse(rh) * shape.along).normalized, palm = (Quaternion.Inverse(rh) * shape.palm).normalized }; Vector3 In(Vector3 p) => bind[ih].MultiplyPoint3x4(p);
                    Transform Bone(Transform parent, string name, Vector3 at, Vector3 from) { var t = Child(parent, name); t.SetLocalPositionAndRotation(In(at) - from, Quaternion.identity); return t; }
                    m.knuckle = Bone(arm.hand, "BB_Dedos", shape.knuckle, Vector3.zero); m.middle = Bone(m.knuckle, "BB_Dedos2", shape.middle, In(shape.knuckle)); m.tip = Bone(m.middle, "BB_DedosPunta", shape.tip, In(shape.middle));
                    m.thumb = Bone(arm.hand, "BB_Pulgar", shape.thumb, Vector3.zero); m.thumbTip = Bone(m.thumb, "BB_PulgarPunta", shape.thumbTip, In(shape.thumb));
                    Matrix4x4 hb = bind[ih] * Matrix4x4.Translate(-(su + sf));
                    id0 = list.Count; list.Add(m.knuckle); binds.Add(Matrix4x4.Translate(-In(shape.knuckle)) * hb);
                    id1 = list.Count; list.Add(m.middle); binds.Add(Matrix4x4.Translate(-In(shape.middle)) * hb);
                    idt = list.Count; list.Add(m.thumb); binds.Add(Matrix4x4.Translate(-In(shape.thumb)) * hb);
                }
            }
            var kind = new int[bones.Length + 2 * (Helpers + 15)];   // 1 brazo, 2 antebrazo, 3 mano y dedos
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null) continue;
                if (i == iu) kind[i] = 1; else if (i == il) kind[i] = 2; else if (bones[i] == arm.hand || bones[i].IsChildOf(arm.hand)) kind[i] = 3;
            }
            binds[iu] = newUpper; binds[il] = newLower; Vector3 bisector = (du + dl).normalized;
            for (int i = 0; i < bones.Length; i++) if (kind[i] == 3) binds[i] = bind[i] * Matrix4x4.Translate(-(su + sf));
            if (cached) continue;
            var pieces = new List<KeyValuePair<int, float>>(16);
            for (int v = 0; v < vertices.Length; v++)
            {
                BoneWeight w = weights[v]; float own = 0f;
                void Sum(int b, float x) { if (x > 0f && kind[b] > 0) own += x; }
                Sum(w.boneIndex0, w.weight0); Sum(w.boneIndex1, w.weight1); Sum(w.boneIndex2, w.weight2); Sum(w.boneIndex3, w.weight3);
                if (own <= .001f) continue;
                Vector3 p = vertices[v];
                own = Mathf.Min(1f, own);
                float tu = Mathf.Clamp01(Vector3.Dot(p - ps, du) / meshUpper), tf = Mathf.Clamp01(Vector3.Dot(p - pe, dl) / meshFore), blend = ElbowBlend * unit;
                float bent = Mathf.Clamp01((Vector3.Dot(p - pe, bisector) + blend) / (2f * blend)); bent = bent * bent * (3f - 2f * bent); float straight = 1f - bent;
                pieces.Clear();
                void Add(int b, float x) { if (x <= .0005f) return; for (int i = 0; i < pieces.Count; i++) if (pieces[i].Key == b) { pieces[i] = new KeyValuePair<int, float>(b, pieces[i].Value + x); return; } pieces.Add(new KeyValuePair<int, float>(b, x)); }
                // Entre el tronco y el brazo, un hueso a medio giro: el hombro no se hunde ni se hincha.
                Add(ish, 2f * own * (1f - own));
                void Spread(int b, float x)
                {
                    if (x <= 0f) return;
                    if (kind[b] == 0) { Add(b, x * (1f - own)); return; }
                    x *= own;
                    if (b == iu || b == il)
                    {
                        float u = x * straight * straight, k = Mathf.Clamp01(tu / .85f) * 2f; Add(ieh, x * 2f * bent * straight);
                        Add(iut[0], u * Mathf.Clamp01(1f - k)); Add(iut[1], u * (k < 1f ? k : 2f - k)); Add(iu, u * Mathf.Clamp01(k - 1f));
                        float l = x * bent * bent, s = tf * ForeTwists; int n0 = Mathf.Min(ForeTwists - 1, (int)s); float f = s - n0; Add(n0 == 0 ? il : ift[n0 - 1], l * (1f - f)); Add(ift[n0], l * f);
                    }
                    else if (b == ih && ifi != null)
                    {
                        float rest = 1f; for (int k = 0; k < 3; k++) { int which = detail.finger[v * 3 + k]; if (which > 14) continue; float share = detail.fingerWeight[v * 3 + k]; rest -= share; Add(ifi[which], x * share); }
                        Add(ih, x * Mathf.Max(0f, rest));
                    }
                    else if (b == ih && shape != null)
                    {
                        Vector3 q = p - ph; float z = Vector3.Dot(q, shape.along) / shape.length, out_ = Vector3.Dot(q, Vector3.Cross(shape.palm, shape.along)) * shape.side / shape.length;
                        float S(float from, float to, float value) { value = Mathf.Clamp01((value - from) / (to - from)); return value * value * (3f - 2f * value); }
                        float thumb = z < .72f && z > .20f ? S(.155f, .200f, out_) * S(.22f, .32f, z) : 0f, f0 = (1f - thumb) * S(.50f, .60f, z), f1 = S(.71f, .80f, z);
                        Add(idt, x * thumb); Add(ih, x * (1f - thumb - f0)); Add(id0, x * f0 * (1f - f1)); Add(id1, x * f0 * f1);
                    }
                    else Add(b, x);
                }
                Spread(w.boneIndex0, w.weight0); Spread(w.boneIndex1, w.weight1); Spread(w.boneIndex2, w.weight2); Spread(w.boneIndex3, w.weight3);
                pieces.Sort((a, b) => b.Value.CompareTo(a.Value));
                float total = 0f; int n = Mathf.Min(4, pieces.Count); for (int i = 0; i < n; i++) total += pieces[i].Value;
                var r = new BoneWeight();
                if (n > 0) { r.boneIndex0 = pieces[0].Key; r.weight0 = pieces[0].Value / total; }
                if (n > 1) { r.boneIndex1 = pieces[1].Key; r.weight1 = pieces[1].Value / total; }
                if (n > 2) { r.boneIndex2 = pieces[2].Key; r.weight2 = pieces[2].Value / total; }
                if (n > 3) { r.boneIndex3 = pieces[3].Key; r.weight3 = pieces[3].Value / total; }
                weights[v] = r;
                vertices[v] = p + (su * tu + sf * tf) * own;
            }
        }
        if (!cached)
        {
            ready = detail != null ? detail.Build(source) : Object.Instantiate(source); ready.name = source.name + "_BBArms";
            ready.vertices = vertices; ready.boneWeights = weights; ready.bindposes = binds.ToArray();
            rebuilt[source] = ready;
        }
        skin.sharedMesh = ready; skin.bones = list.ToArray();
        KeepLengths();
        Debug.Log("[BRAZOS] " + source.name + ": brazo " + (Right.lowerLocal.magnitude * Right.upper.lossyScale.x * 100f).ToString("0.0") + " cm, antebrazo " + (Right.handLocal.magnitude * Right.lower.lossyScale.x * 100f).ToString("0.0") + " cm.");
        return true;
    }

    private Vector3 BindDown(Transform[] bones, Matrix4x4[] bind)
    {
        Vector3 At(Transform t) { for (int i = 0; i < bones.Length; i++) if (bones[i] == t) return bind[i].inverse.GetColumn(3); return Vector3.zero; }
        return (At(hips) - At(neck != null ? neck : head)).normalized;
    }

    /// <summary>Mide una mano abierta: dónde están los nudillos, el pliegue de los dedos y el pulgar.</summary>
    private static HandShape Measure(Vector3[] vertices, BoneWeight[] weights, int hand, Vector3 wrist, Vector3 along, Vector3 down)
    {
        Vector3 palm = Vector3.ProjectOnPlane(down, along).normalized, side = Vector3.Cross(palm, along); var points = new List<Vector3>();
        for (int v = 0; v < vertices.Length; v++)
        {
            BoneWeight w = weights[v]; float x = (w.boneIndex0 == hand ? w.weight0 : 0f) + (w.boneIndex1 == hand ? w.weight1 : 0f) + (w.boneIndex2 == hand ? w.weight2 : 0f) + (w.boneIndex3 == hand ? w.weight3 : 0f);
            if (x > .3f) { Vector3 q = vertices[v] - wrist; points.Add(new Vector3(Vector3.Dot(q, side), Vector3.Dot(q, palm), Vector3.Dot(q, along))); }
        }
        if (points.Count < 40) return null;
        float length = 0f, left = 0f, right = 0f;
        foreach (var q in points) length = Mathf.Max(length, q.z);
        foreach (var q in points) if (q.z > .2f * length && q.z < .72f * length) { left = Mathf.Min(left, q.x); right = Mathf.Max(right, q.x); }
        var shape = new HandShape { along = along, palm = palm, length = length, side = right > -left ? 1f : -1f };
        // Centro del dedo o del pulgar a esa altura.
        Vector3 Centre(float z, bool thumb)
        {
            Vector3 sum = Vector3.zero; int n = 0;
            for (float band = .05f; band < .25f && n < 4; band += .05f)
            {
                sum = Vector3.zero; n = 0;
                foreach (var q in points) if (Mathf.Abs(q.z / length - z) < band && (q.x * shape.side / length > .17f && q.z < .72f * length) == thumb) { sum += q; n++; }
            }
            sum = n > 0 ? sum / n : Vector3.zero; sum.z = z * length; if (!thumb) sum.x = 0f;
            return wrist + side * sum.x + palm * sum.y + along * sum.z;
        }
        shape.knuckle = Centre(.55f, false); shape.middle = Centre(.76f, false); shape.tip = Centre(.95f, false); shape.thumb = Centre(.27f, true); shape.thumbTip = Centre(.62f, true);
        // La raíz del pulgar queda dentro de la palma, no en el borde.
        shape.thumb = shape.thumb + side * (shape.side * length * .15f - Vector3.Dot(shape.thumb - wrist, side));
        return shape;
    }

    private static Transform Child(Transform parent, string name)
    {
        var existing = parent.Find(name); if (existing != null) return existing;
        var t = new GameObject(name).transform; t.SetParent(parent, false); return t;
    }

    private static Quaternion Rotation(Matrix4x4 m) => Quaternion.LookRotation(((Vector3)m.GetColumn(2)).normalized, ((Vector3)m.GetColumn(1)).normalized);

    /// <summary>Deja los brazos como los entiende la animación de base, para leer dónde pone las manos. Capture los pasa a las articulaciones de verdad.</summary>
    public void KeepLengths()
    {
        foreach (var arm in new[] { Left, Right }) { arm.upper.localPosition = arm.upperAnimated; arm.lower.localPosition = arm.lowerAnimated; arm.hand.localPosition = arm.handAnimated; }
    }

    // ───────────────────────── manos ─────────────────────────
    private void Fingers(Arm arm, BistroBuilderWaiterServiceProfile profile)
    {
        var first = arm.right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal;
        var list = new List<Finger>();
        if (arm.added != null)
        {
            for (int f = 0; f < 5; f++)
            {
                var finger = new Finger { thumb = f == 0, tip = arm.added[f * 4 + 3] };
                for (int s = 0; s < 3; s++) { finger.bone[s] = arm.added[f * 4 + s]; finger.position[s] = finger.bone[s].localPosition; finger.rest[s] = Quaternion.identity; }
                list.Add(finger);
            }
        }
        else if (profile != null)
            for (int f = 0; f < 5; f++)
            {
                var finger = new Finger { thumb = f == 0 }; bool ok = true;
                for (int s = 0; s < 3 && ok; s++)
                {
                    var id = (HumanBodyBones)((int)first + f * 3 + s); finger.bone[s] = animator.GetBoneTransform(id);
                    var rest = profile.fingerRest.Find(r => r.bone == id);
                    if (finger.bone[s] == null || rest == null || finger.bone[s].childCount == 0) { ok = false; break; }
                    finger.position[s] = rest.localPosition; finger.rest[s] = rest.localRotation;
                    finger.bone[s].SetLocalPositionAndRotation(rest.localPosition, rest.localRotation);
                }
                if (!ok) { list.Clear(); break; }
                finger.tip = finger.bone[2].GetChild(0); list.Add(finger);
            }
        arm.fingers = list.ToArray();
        if (list.Count == 5 && arm.fine) arm.graspShift = Mathf.Clamp(Vector3.Distance(arm.hand.position, list[2].bone[0].position) - .092f, 0f, .03f);
        if (list.Count == 5) Debug.Log("[BRAZOS] Nudillo a " + (Vector3.Distance(arm.hand.position, list[2].bone[0].position) * 100f).ToString("0.0") + " cm de la muñeca.");
        else if (arm.mitten != null)
        {
            float knuckle = Vector3.Distance(arm.hand.position, arm.mitten.knuckle.position);
            arm.graspShift = Mathf.Clamp(knuckle - .092f, 0f, .03f);
            Debug.Log("[BRAZOS] Mano sin dedos: se articulan aquí. Nudillo a " + (knuckle * 100f).ToString("0.0") + " cm de la muñeca.");
        }
    }

    private void PalmFrame(Arm arm)
    {
        Vector3 forward, normal;
        if (arm.fingers.Length == 5)
        {
            Vector3 o = arm.hand.position, index = arm.fingers[1].bone[0].position, middle = arm.fingers[2].bone[0].position, little = arm.fingers[4].bone[0].position;
            normal = Vector3.Cross(index - o, little - o).normalized;
            // La palma es el lado hacia el que ya se curvan los dedos en reposo.
            Vector3 curl = Vector3.zero;
            for (int f = 1; f < 5; f++) curl += (arm.fingers[f].tip.position - arm.fingers[f].bone[1].position).normalized - (arm.fingers[f].bone[1].position - arm.fingers[f].bone[0].position).normalized
                + (arm.fingers[f].bone[0].position - o).normalized * -.001f;
            float side = Vector3.Dot(curl, normal);
            float byHand = arm.right ? -1f : 1f;   // por anatomía: índice x meñique apunta al dorso en la derecha
            normal *= byHand;
            forward = Vector3.ProjectOnPlane(middle - o, normal).normalized;
            Debug.Log("[BRAZOS] Palma " + (arm.right ? "derecha" : "izquierda") + ": curvatura de reposo " + (side * byHand).ToString("0.00"));
        }
        else
        {
            // Sin dedos: palma hacia el suelo con el brazo en la postura de la malla.
            forward = (arm.hand.position - arm.lower.position).normalized;
            normal = Vector3.ProjectOnPlane(-Actor.up, forward).normalized;
        }
        arm.palmForward = arm.hand.InverseTransformDirection(forward); arm.palmNormal = arm.hand.InverseTransformDirection(normal);
        if (arm.mitten != null) { arm.palmForward = arm.mitten.along; arm.palmNormal = arm.mitten.palm; }   // medido en la malla: la postura de partida puede traer la mano girada
        foreach (var finger in arm.fingers)
            for (int s = 0; s < 3; s++)
            {
                Vector3 along = (s < 2 ? finger.bone[s + 1].position : finger.tip.position) - finger.bone[s].position;
                finger.axis[s] = finger.bone[s].InverseTransformDirection(Vector3.Cross(along, normal).normalized);
            }
    }

    /// <summary>Giro de la mano para que mire hacia 'forward' (de la muñeca a los nudillos) con la palma hacia 'palm'.</summary>
    public Quaternion HandRotation(Arm arm, Vector3 forward, Vector3 palm)
    {
        palm = Vector3.ProjectOnPlane(palm, forward);
        return Quaternion.LookRotation(forward, palm) * Quaternion.Inverse(Quaternion.LookRotation(arm.palmForward, arm.palmNormal));
    }
    public Vector3 Forward(Arm arm, Quaternion hand) => hand * arm.palmForward;
    public Vector3 Palm(Arm arm, Quaternion hand) => hand * arm.palmNormal;
    /// <summary>Hacia el pulgar.</summary>
    public Vector3 Thumb(Arm arm, Quaternion hand) => Vector3.Cross(Palm(arm, hand), Forward(arm, hand)) * (arm.right ? 1f : -1f);

    /// <summary>Forma sólida para cerrar los dedos: distancia a la superficie en el espacio de la palma (x = pulgar, y = palma, z = dedos).</summary>
    public abstract class Solid { public abstract float Distance(Vector3 p); }
    public sealed class Cylinder : Solid
    {
        public Vector3 center, axis = Vector3.right; public float radius, half;
        public override float Distance(Vector3 p)
        {
            Vector3 d = p - center; float a = Vector3.Dot(d, axis), r = (d - axis * a).magnitude;
            float dr = r - radius, da = Mathf.Abs(a) - half;
            return Mathf.Min(Mathf.Max(dr, da), 0f) + new Vector2(Mathf.Max(dr, 0f), Mathf.Max(da, 0f)).magnitude;
        }
    }
    public sealed class Box : Solid
    {
        public Vector3 center, half; public Quaternion rotation = Quaternion.identity;
        public override float Distance(Vector3 p)
        {
            Vector3 q = Quaternion.Inverse(rotation) * (p - center); q = new Vector3(Mathf.Abs(q.x) - half.x, Mathf.Abs(q.y) - half.y, Mathf.Abs(q.z) - half.z);
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f);
        }
    }

    public sealed class Grip { public float[,] angle = new float[5, 3]; public float oppose; }
    private readonly Dictionary<string, Grip> grips = new Dictionary<string, Grip>();

    /// <summary>Cierra cada dedo, falange a falange, hasta tocar el objeto. Se calcula una vez por tipo de agarre.</summary>
    public Grip Close(Arm arm, string key, Solid solid, float oppose, float maxProximal = 75f, Solid thumbSolid = null)
    {
        key = (arm.right ? "R" : "L") + key;
        if (grips.TryGetValue(key, out var grip)) return grip;
        grip = new Grip { oppose = oppose };
        if (arm.fingers.Length < 5 && arm.mitten == null) return grips[key] = grip;
        Quaternion hand = arm.hand.rotation;
        Vector3 z = Forward(arm, hand), y = Palm(arm, hand), x = Thumb(arm, hand); Vector3 origin = arm.hand.position + z * arm.graspShift;
        Vector3 Local(Vector3 w) { w -= origin; return new Vector3(Vector3.Dot(w, x), Vector3.Dot(w, y), Vector3.Dot(w, z)); }
        if (arm.fingers.Length < 5)
        {
            var m = arm.mitten; var bend = new float[3];
            bool Hits(Solid what, Transform a, Transform b)
            {
                PoseMitten(arm, bend); Vector3 p = Local(a.position), q = Local(b.position);
                for (int i = 1; i <= 6; i++) if (what.Distance(Vector3.Lerp(p, q, i / 6f)) < .0085f) return true;
                return false;
            }
            while (bend[0] < maxProximal && !Hits(solid, m.knuckle, m.middle)) bend[0] += 2f;
            while (bend[1] < 95f && !Hits(solid, m.middle, m.tip)) bend[1] += 2f;
            while (bend[2] < Mathf.Min(62f, oppose + 8f) && !Hits(thumbSolid ?? solid, m.thumb, m.thumbTip)) bend[2] += 2f;
            for (int f = 1; f < 5; f++) { grip.angle[f, 0] = bend[0]; grip.angle[f, 1] = bend[1]; }
            grip.oppose = bend[2]; PoseMitten(arm, m.angle);
            return grips[key] = grip;
        }
        for (int f = 0; f < 5; f++)
        {
            var finger = arm.fingers[f]; float skin = finger.thumb ? .0095f : .0078f;
            var angle = new float[3]; if (finger.thumb) { angle[0] = -12f; angle[1] = -6f; } else angle[0] = -6f;
            bool Touches(int from)
            {
                Pose(arm, finger, angle, oppose);
                for (int s = from; s < 3; s++)
                {
                    Vector3 a = Local(finger.bone[s].position), b = Local(s < 2 ? finger.bone[s + 1].position : finger.tip.position);
                    for (int i = 1; i <= 4; i++) if ((finger.thumb && thumbSolid != null ? thumbSolid : solid).Distance(Vector3.Lerp(a, b, i / 4f)) < skin) return true;
                }
                return false;
            }
            // Tableta y datáfono descansan en la palma: el pulgar se queda por debajo o al lado, nunca los atraviesa.
            if (finger.thumb && !arm.right && solid is Box) { while (oppose > -22f && Touches(0)) oppose -= 3f; grip.oppose = oppose; }
            float[] top = finger.thumb ? new[] { 45f, 50f, 45f } : new[] { maxProximal, 95f, 60f };
            for (int s = 0; s < 3; s++)
            {
                while (angle[s] < top[s] && !Touches(s)) angle[s] += 2f;
                angle[s] -= s < 2 ? 1f : 0f;
            }
            // En su mano, más fina, el pulgar puede empezar ya dentro de una botella o de un tallo: se busca por dónde la rodea de verdad.
            if (finger.thumb && arm.fine && thumbSolid == null && solid is Cylinder)
            {
                float Gap(int s, float at) => solid.Distance(Vector3.Lerp(Local(finger.bone[s].position), Local(s < 2 ? finger.bone[s + 1].position : finger.tip.position), at));
                float best = float.MaxValue; var kept = (float[])angle.Clone(); float keptOppose = oppose; var trial = new float[3];
                for (float o = 10f; o <= 70f; o += 6f) for (float b = -24f; b <= 44f; b += 6f)
                {
                    trial[0] = b; trial[1] = -2f; trial[2] = 0f; float inside = 0f; Pose(arm, finger, trial, o);
                    bool Clear(int from) { Pose(arm, finger, trial, o); for (int s = from; s < 3; s++) for (int i = 1; i <= 4; i++) if (Gap(s, i / 4f) < skin) return false; return true; }
                    if (!Clear(1)) continue;
                    for (int i = 2; i <= 4; i++) inside += Mathf.Max(0f, skin - Gap(0, i / 4f));
                    while (trial[1] < 50f && Clear(1)) trial[1] += 4f; trial[1] -= 4f; while (trial[2] < 45f && Clear(2)) trial[2] += 4f; trial[2] -= 4f; Pose(arm, finger, trial, o);
                    float score = inside * 5f + Mathf.Max(0f, Gap(2, 1f) - skin) + .6f * Mathf.Max(0f, Gap(2, 0f) - skin) + .00012f * Mathf.Abs(o - 40f) + .00012f * Mathf.Abs(b - 5f);
                    if (score < best) { best = score; kept = (float[])trial.Clone(); keptOppose = o; }
                }
                if (best < .05f) { angle = kept; grip.oppose = keptOppose; }
            }
            for (int s = 0; s < 3; s++) grip.angle[f, s] = angle[s];
        }
        return grips[key] = grip;
    }

    private void PoseMitten(Arm arm, float[] bend)
    {
        var m = arm.mitten; Vector3 across = Vector3.Cross(arm.palmForward, arm.palmNormal).normalized, thumb = Vector3.Cross(arm.palmNormal, arm.palmForward) * (arm.right ? 1f : -1f);
        m.knuckle.localRotation = Quaternion.AngleAxis(bend[0], across); m.middle.localRotation = Quaternion.AngleAxis(bend[1], across);
        // El pulgar gira hacia la palma y se recoge un poco hacia los dedos.
        float sign = Mathf.Sign(Vector3.SignedAngle(thumb, arm.palmNormal, arm.palmForward));
        m.thumb.localRotation = Quaternion.AngleAxis(sign * bend[2], arm.palmForward);
    }

    private void Pose(Arm arm, Finger finger, float[] angle, float oppose)
    {
        for (int s = 0; s < 3; s++) finger.bone[s].SetLocalPositionAndRotation(finger.position[s], finger.rest[s] * Quaternion.AngleAxis(angle[s], finger.axis[s]));
        if (finger.thumb && Mathf.Abs(oppose) > .01f)
        {
            Vector3 f = Forward(arm, arm.hand.rotation), t = Thumb(arm, arm.hand.rotation), p = Palm(arm, arm.hand.rotation);
            float sign = Mathf.Sign(Vector3.SignedAngle(t, p, f));
            finger.bone[0].rotation = Quaternion.AngleAxis(sign * oppose, f) * finger.bone[0].rotation;
        }
    }

    public static readonly Grip Relaxed = Make(8f, 6f, 10f, 8f, 13f, 20f, 10f, 17f, 25f, 12f, 21f, 28f, 14f, 24f, 30f, 15f);
    public static readonly Grip Walk = Make(12f, 10f, 16f, 12f, 28f, 30f, 12f, 32f, 34f, 14f, 35f, 37f, 15f, 38f, 38f, 16f);
    /// <summary>Al andar, en la mano de ella: en reposo sus dedos van rectos y con los ángulos de él quedaría en puño.</summary>
    public static readonly Grip WalkFine = Make(8f, 6f, 10f, 8f, 14f, 19f, 9f, 17f, 23f, 10f, 20f, 26f, 11f, 23f, 28f, 12f);
    public static readonly Grip Open = Make(14f, 0f, 6f, 4f, 6f, 14f, 8f, 7f, 16f, 9f, 8f, 17f, 9f, 9f, 18f, 9f);
    public static readonly Grip Flat = Make(4f, 2f, 4f, 2f, 1f, 5f, 3f, 1f, 5f, 3f, 1f, 5f, 3f, 1f, 6f, 3f);
    /// <summary>Bajo la bandeja: la mano sube hacia los dedos y estos quedan planos contra ella.</summary>
    public static readonly Grip Tray = Make(0f, -4f, 0f, 0f, -15f, 1f, 1f, -16f, 1f, 1f, -15f, 1f, 1f, -13f, 1f, 1f);
    public static readonly Grip PointIndex = Make(40f, 16f, 28f, 20f, 8f, 12f, 8f, 58f, 78f, 40f, 62f, 80f, 42f, 64f, 80f, 42f);
    /// <summary>Bandeja vacía bajo el brazo: mano plana por fuera y las puntas de los dedos enganchadas bajo el canto.</summary>
    public static readonly Grip Hook = Make(6f, 0f, 4f, 2f, 2f, 14f, 46f, 2f, 15f, 48f, 2f, 15f, 48f, 2f, 14f, 46f);
    private static Grip Make(float oppose, params float[] a)
    {
        var g = new Grip { oppose = oppose }; for (int f = 0; f < 5; f++) for (int s = 0; s < 3; s++) g.angle[f, s] = a[f * 3 + s]; return g;
    }

    public void SetFingers(Arm arm, Grip from, Grip to, float amount)
    {
        for (int f = 0; f < arm.fingers.Length; f++)
        {
            for (int s = 0; s < 3; s++) arm.fingers[f].target[s] = Mathf.Lerp(from.angle[f, s], to.angle[f, s], amount);
            arm.fingers[f].opposeTarget = Mathf.Lerp(from.oppose, to.oppose, amount);
        }
        if (arm.mitten == null) return;
        // Los cuatro dedos van juntos: media de los cuatro; la punta se suma al segundo tramo.
        float Mean(Grip g, int joint) => (g.angle[1, joint] + g.angle[2, joint] + g.angle[3, joint] + g.angle[4, joint]) * .25f;
        arm.mitten.target[0] = Mathf.Lerp(Mean(from, 0), Mean(to, 0), amount);
        arm.mitten.target[1] = Mathf.Lerp(Mean(from, 1) + Mean(from, 2) * .5f, Mean(to, 1) + Mean(to, 2) * .5f, amount);
        arm.mitten.target[2] = Mathf.Lerp(from.oppose, to.oppose, amount);
    }

    private const float MaxSpread = 22f;
    private static float SpreadSign(int finger) => finger <= 2 ? 1f : -1f;   // abrir: índice y corazón hacia el pulgar, anular y meñique hacia fuera
    private readonly float[] edited = new float[3];
    /// <summary>Ángulos de un dedo con el retoque del editor, siempre dentro de lo que da un dedo de verdad.</summary>
    private float[] Edited(Arm arm, int f, out float oppose)
    {
        var finger = arm.fingers[f]; float e0 = arm.fingerEdit[f * 3], e1 = arm.fingerEdit[f * 3 + 1];
        float Within(float angle, float add, float low, float high) => Mathf.Abs(add) < .01f ? angle : Mathf.Clamp(angle + add, Mathf.Min(low, angle), Mathf.Max(high, angle));
        edited[0] = Within(finger.angle[0], e0, finger.thumb ? -25f : -20f, finger.thumb ? 50f : 90f); edited[1] = Within(finger.angle[1], e1, -4f, finger.thumb ? 60f : 105f); edited[2] = Within(finger.angle[2], e1 * .7f, -4f, finger.thumb ? 70f : 75f);
        oppose = finger.thumb ? Within(finger.oppose, arm.fingerEdit[2], -25f, 75f) : finger.oppose; return edited;
    }

    private void ApplyFingers(Arm arm, float dt)
    {
        foreach (var finger in arm.fingers)
        {
            for (int s = 0; s < 3; s++) finger.angle[s] = Mathf.SmoothDamp(finger.angle[s], finger.target[s], ref finger.velocity[s], .045f, 900f, dt);
            finger.oppose = Mathf.SmoothDamp(finger.oppose, finger.opposeTarget, ref finger.opposeVelocity, .045f, 900f, dt);
            Pose(arm, finger, finger.angle, finger.oppose);
        }
        if (arm.fingerEdit != null) for (int f = 0; f < arm.fingers.Length; f++) Pose(arm, arm.fingers[f], Edited(arm, f, out float turned), turned);
        // Al andar la mano va suelta y recogida: los dedos juntos, no abiertos en abanico como los trae la malla.
        arm.gather = Mathf.MoveTowards(arm.gather, arm.gatherTarget, dt * 5f); arm.gatherTarget = 0f;
        if (arm.gather > .01f && arm.mitten == null)
        {
            Vector3 along = Forward(arm, arm.hand.rotation), palm = Palm(arm, arm.hand.rotation);
            foreach (var finger in arm.fingers)
            {
                Vector3 d = Vector3.ProjectOnPlane(finger.bone[1].position - finger.bone[0].position, palm); if (d.sqrMagnitude < 1e-8f) continue;
                float open = Mathf.Clamp(Vector3.SignedAngle(d, along, palm), -45f, 45f);
                finger.bone[0].rotation = Quaternion.AngleAxis(open * arm.gather * (finger.thumb ? .55f : .85f), palm) * finger.bone[0].rotation;
            }
        }
        if (arm.fingerEdit != null && arm.fingers.Length == 5)
        {
            Vector3 palm = Palm(arm, arm.hand.rotation), side = Thumb(arm, arm.hand.rotation);
            for (int f = 1; f < 5; f++)
            {
                float open = arm.fingerEdit[f * 3 + 2]; if (Mathf.Abs(open) < .05f) continue; var bone = arm.fingers[f].bone[0]; Vector3 along = arm.fingers[f].bone[1].position - bone.position;
                bone.rotation = Quaternion.AngleAxis(Mathf.Clamp(open, -MaxSpread, MaxSpread) * SpreadSign(f) * Mathf.Sign(Vector3.Dot(Vector3.Cross(palm, Forward(arm, arm.hand.rotation)), side)), palm) * bone.rotation;
            }
        }
        if (arm.mitten == null) return;
        for (int s = 0; s < 3; s++) arm.mitten.angle[s] = Mathf.SmoothDamp(arm.mitten.angle[s], arm.mitten.target[s], ref arm.mitten.velocity[s], .045f, 900f, dt);
        PoseMitten(arm, arm.mitten.angle);
    }

    // ───────────────────────── tronco ─────────────────────────
    /// <summary>Lo que hay que inclinarse para que el hombro llegue cómodo al objetivo: 0 si el brazo llega solo o si inclinarse no acerca
    /// (algo que queda a un lado se alcanza girando el tronco, no agachándose).</summary>
    public float NeededLean(Arm arm, Vector3 wrist, float maximum, float yaw)
    {
        float reach = Length(arm) * .955f; Vector3 pivot = (hips.position + spine.position) * .5f; Vector3 axis = Actor.right;
        Vector3 shoulder = pivot + Quaternion.AngleAxis(yaw * .8f, Vector3.up) * (arm.upper.position - pivot);
        float Miss(float angle) => Mathf.Max(0f, Vector3.Distance(pivot + Quaternion.AngleAxis(angle * .82f, axis) * (shoulder - pivot), wrist) - reach);
        float start = Miss(0f); if (start <= 0f) return 0f;
        // El menor ángulo que llega; si ninguno llega, el que más acerca siempre que compense (al menos 1 mm por grado).
        float best = 0f, bestCost = start;
        for (float angle = 1f; angle <= maximum; angle += 1f)
        {
            float miss = Miss(angle), cost = miss + angle * .0010f;
            if (miss <= 0f) return start < .02f ? angle * start / .02f : angle;
            if (cost < bestCost) { bestCost = cost; best = angle; }
        }
        return best;
    }
    public bool Reaches(Arm arm, Vector3 wrist, out float excess) { excess = Vector3.Distance(arm.upper.position, wrist) - Length(arm) * .955f; return excess <= 0f; }
    public static float Length(Arm arm) => Vector3.Distance(arm.upper.position, arm.lower.position) + Vector3.Distance(arm.lower.position, arm.hand.position);

    /// <summary>Inclina y gira el tronco desde la cadera, con los pies en su sitio.</summary>
    public void Torso(float lean, float yaw, float dt)
    {
        step = dt;
        LeanShown = Mathf.SmoothDamp(LeanShown, lean, ref leanVelocity, .10f, 260f, dt);
        YawShown = Mathf.SmoothDamp(YawShown, yaw, ref yawVelocity, .12f, 260f, dt);
        if (Mathf.Abs(LeanShown) < .02f && Mathf.Abs(YawShown) < .02f) return;
        Vector3 up = Vector3.up, right = Actor.right;
        Vector3 lf = leg[2].position, rf = leg[5].position; Quaternion lr = leg[2].rotation, rr = leg[5].rotation;
        void Turn(Transform b, float pitch, float turn) { if (b != null) b.rotation = Quaternion.AngleAxis(turn, up) * Quaternion.AngleAxis(pitch, right) * b.rotation; }
        Turn(hips, LeanShown * .34f, YawShown * .10f);
        hips.position -= Actor.forward * (Mathf.Max(0f, LeanShown) * .0020f) + up * (Mathf.Max(0f, LeanShown) * .0005f + Mathf.InverseLerp(20f, 44f, LeanShown) * .045f);   // la cadera va atrás para no caerse
        if (upperChest != null) { Turn(spine, LeanShown * .24f, YawShown * .25f); Turn(chest, LeanShown * .24f, YawShown * .30f); Turn(upperChest, LeanShown * .18f, YawShown * .35f); }
        else { Turn(spine, LeanShown * .33f, YawShown * .40f); Turn(chest, LeanShown * .33f, YawShown * .50f); }
        Turn(neck, -LeanShown * .22f, -YawShown * .35f); Turn(head, -LeanShown * .22f, -YawShown * .35f);
        Plant(0, lf, lr); Plant(3, rf, rr);
    }

    /// <summary>Giro de cabeza puesto a mano en el editor: un tercio en el cuello y el resto en la cabeza.</summary>
    public void TurnHead(float pitch, float yaw)
    {
        if (Mathf.Abs(pitch) + Mathf.Abs(yaw) < .05f) return;
        Quaternion Turn(float k) => Quaternion.AngleAxis(yaw * k, Vector3.up) * Quaternion.AngleAxis(pitch * k, Actor.right);
        if (neck != null) neck.rotation = Turn(.35f) * neck.rotation; head.rotation = Turn(neck != null ? .65f : 1f) * head.rotation;
    }

    private void Plant(int i, Vector3 target, Quaternion rotation)
    {
        Transform upper = leg[i], lower = leg[i + 1], foot = leg[i + 2]; if (upper == null || lower == null || foot == null) return;
        Vector3 knee = Joint(upper.position, target, Vector3.Distance(upper.position, lower.position), Vector3.Distance(lower.position, foot.position), Actor.forward, .9995f, out Vector3 end);
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, knee - upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(foot.position - lower.position, end - lower.position) * lower.rotation;
        foot.rotation = rotation;
    }

    private static Vector3 Joint(Vector3 root, Vector3 target, float a, float b, Vector3 pole, float limit, out Vector3 end)
    {
        Vector3 delta = target - root, d = delta.normalized; float distance = Mathf.Clamp(delta.magnitude, limit < .999f ? Mathf.Sqrt(a * a + b * b + 2f * a * b * Mathf.Cos(MaxElbow * Mathf.Deg2Rad)) : Mathf.Abs(a - b) + .02f, (a + b) * limit);
        end = root + d * distance; Vector3 bend = Vector3.ProjectOnPlane(pole, d).normalized;
        float along = (a * a - b * b + distance * distance) / (2f * distance);
        return root + d * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
    }

    // ───────────────────────── brazos ─────────────────────────
    /// <summary>Guarda dónde deja la mano la animación de base (de pie o andando) antes de tocar nada.</summary>
    public void Capture()
    {
        foreach (var arm in new[] { Left, Right })
        {
            arm.basePosition = arm.hand.position; arm.baseRotation = arm.hand.rotation;
            Vector3 s = arm.upper.position, h = arm.hand.position, e = arm.lower.position, d = (h - s).normalized;
            Vector3 apex = Vector3.ProjectOnPlane(e - s, d);
            // casi recto: el codo mira hacia atrás y un poco hacia fuera
            Vector3 natural = Vector3.ProjectOnPlane(-Actor.forward + Actor.right * (arm.right ? .35f : -.35f), d).normalized;
            arm.baseApex = Vector3.Slerp(natural, apex.sqrMagnitude > 1e-6f ? apex.normalized : natural, Mathf.InverseLerp(.008f, .035f, apex.magnitude));
            // Desde aquí, hombro y codo en su sitio. La mano acompaña al hombro, que queda algo más afuera.
            arm.upper.localPosition = arm.upperLocal; arm.lower.localPosition = arm.lowerLocal; arm.hand.localPosition = arm.handLocal;
            arm.framePosition = arm.hand.position; arm.frameRotation = arm.hand.rotation;
            // En reposo el brazo cuelga suelto: codo apenas doblado, palma hacia el muslo y dedos hacia abajo. De la animación de base solo queda el vaivén.
            Vector3 out_ = Actor.right * (arm.right ? 1f : -1f), rest = arm.upper.position - Actor.up * .466f + out_ * .042f + Actor.forward * .045f;
            arm.basePosition = Vector3.Lerp(rest, arm.basePosition + Vector3.ProjectOnPlane(arm.upper.position - s, Actor.up), .18f);
            arm.baseRotation = Quaternion.Slerp(HandRotation(arm, (-Actor.up * .96f + Actor.forward * .22f - out_ * .05f).normalized, -out_ * .93f - Actor.forward * .30f), arm.baseRotation, .12f);
        }
    }

    /// <summary>Lleva la mano a su sitio. weight = cuánto manda el gesto sobre la animación de base en la postura del codo.</summary>
    public void Solve(Arm arm, Vector3 wrist, Quaternion rotation, float weight, Vector3? pole = null)
    {
        Vector3 side = Actor.right * (arm.right ? 1f : -1f);
        arm.held = weight; wrist -= Forward(arm, rotation) * (arm.graspShift * weight);
        // la clavícula ayuda cuando el brazo va muy estirado
        if (arm.shoulder != null && weight > .01f)
        {
            float stretch = Vector3.Distance(arm.upper.position, wrist) / Length(arm);
            float help = Mathf.InverseLerp(.80f, 1.05f, stretch) * 13f * weight;
            if (help > .05f)
            {
                Vector3 from = arm.upper.position - arm.shoulder.position, to = wrist - arm.shoulder.position;
                arm.shoulder.rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(from, to), help) * arm.shoulder.rotation;
            }
        }
        Vector3 s = arm.upper.position; float a = Vector3.Distance(s, arm.lower.position), b = Vector3.Distance(arm.lower.position, arm.hand.position);
        Vector3 d = (wrist - s).normalized;
        Vector3 wanted = pole ?? (Vector3.down * .80f + side * .34f - Actor.forward * .30f);
        Vector3 apex = Vector3.Slerp(Vector3.ProjectOnPlane(arm.baseApex, d).normalized, Vector3.ProjectOnPlane(wanted, d).normalized, weight);
        // El codo se abre o se cierra lo justo para que el brazo no se meta en el cuerpo, en un comensal, en la silla o en la mesa.
        arm.swivel = Mathf.SmoothDamp(arm.swivel, Around.Count > 0 || weight > .05f ? Swivel(arm, s, wrist, a, b, apex, d, weight > .05f) : 0f, ref arm.swivelVelocity, .09f, 420f, Mathf.Max(.001f, step));
        if (Mathf.Abs(arm.swivel) > .1f) apex = Quaternion.AngleAxis(arm.swivel, d) * apex;
        if (Mathf.Abs(arm.ElbowEdit) > .1f) apex = Quaternion.AngleAxis(arm.ElbowEdit, d) * apex;
        Vector3 elbow = Joint(s, wrist, a, b, apex, .995f, out Vector3 end);
        // tope de muñeca
        Vector3 fore = (end - elbow).normalized; float bend = Vector3.Angle(fore, Forward(arm, rotation)); arm.WristBend = bend;
        const float limit = 58f;
        if (bend > limit) rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Forward(arm, rotation), fore), (bend - limit) / bend) * rotation;
        Orient(arm, s, elbow, end, apex, rotation);
    }

    /// <summary>Lo que hay cerca (comensales, sillas, tableros). Lo pone el gesto antes de resolver los brazos.</summary>
    public readonly List<BistroBuilderWaiterObstacles.Shape> Around = new List<BistroBuilderWaiterObstacles.Shape>();
    /// <summary>Lo que lleva en su propia bandeja: solo cuenta para apartar el codo derecho, no para la mano que lo coge.</summary>
    public readonly List<BistroBuilderWaiterObstacles.Shape> Carried = new List<BistroBuilderWaiterObstacles.Shape>();
    private float step = .02f;
    /// <summary>Cuánto se mete un punto del brazo (de radio r) en el tronco o en lo que hay alrededor.</summary>
    /// <summary>El mismo punto, apartado del tronco si había quedado dentro.</summary>
    public Vector3 OutOfTorso(Vector3 p, float r)
    {
        Vector3 low = hips.position, axis = neck.position - low; float k = Mathf.Clamp01(Vector3.Dot(p - low, axis) / axis.sqrMagnitude);
        Vector3 d = p - (low + axis * k); float depth = .115f + r - d.magnitude;
        return depth > 0f && d.sqrMagnitude > 1e-6f ? p + d.normalized * depth : p;
    }
    private float Inside(Vector3 p, float r, bool torso)
    {
        float worst = 0f;
        if (torso)
        {
            Vector3 low = hips.position, axis = neck.position - low; float k = Mathf.Clamp01(Vector3.Dot(p - low, axis) / axis.sqrMagnitude);
            worst = Mathf.Max(0f, .115f + r - Vector3.Distance(p, low + axis * k));
        }
        for (int i = 0; i < Around.Count; i++) worst = Mathf.Max(worst, r + (Around[i].kind == BistroBuilderWaiterObstacles.Kind.Diner ? .025f : .01f) - Around[i].Distance(p));
        if (torso) for (int i = 0; i < Carried.Count; i++) worst = Mathf.Max(worst, r + .006f - Carried[i].Distance(p));
        return worst;
    }
    private float Swivel(Arm arm, Vector3 s, Vector3 wrist, float a, float b, Vector3 apex, Vector3 d, bool torso)
    {
        float best = 0f, bestCost = float.PositiveInfinity;
        for (int i = -5; i <= 5; i++)
        {
            float angle = i * 14f; Vector3 e = Joint(s, wrist, a, b, Quaternion.AngleAxis(angle, d) * apex, .995f, out Vector3 h);
            float cost = Mathf.Abs(angle) * .0002f + Mathf.Abs(angle - arm.swivel) * .00012f;
            cost += Inside(Vector3.Lerp(s, e, .75f), .042f, false) + Inside(e, .042f, torso) * 1.2f + Inside(Vector3.Lerp(e, h, .33f), .036f, torso) + Inside(Vector3.Lerp(e, h, .66f), .033f, torso) + Inside(h, .028f, torso) * .3f;
            if (cost < bestCost) { bestCost = cost; best = angle; }
        }
        return best;
    }

    private void Orient(Arm arm, Vector3 s, Vector3 e, Vector3 h, Vector3 apex, Quaternion hand)
    {
        Vector3 du = (e - s).normalized, dl = (h - e).normalized, n = Vector3.Cross((h - s).normalized, -apex).normalized;
        Quaternion Aim(Vector3 d, Vector3 localAxis, Vector3 localHinge) => Quaternion.LookRotation(d, Vector3.ProjectOnPlane(n, d)) * Quaternion.Inverse(Quaternion.LookRotation(localAxis, localHinge));
        arm.upper.rotation = Aim(du, arm.upperAxis, arm.upperHinge);
        arm.lower.rotation = Aim(dl, arm.lowerAxis, arm.lowerHinge);
        arm.hand.rotation = hand;
        float twist = arm.twistCentre + Mathf.DeltaAngle(arm.twistCentre, Twist(Quaternion.Inverse(arm.lower.rotation) * hand * Quaternion.Inverse(arm.handBind), arm.lowerAxis)); arm.ForeTwist = twist - arm.twistCentre;
        for (int k = 0; k < ForeTwists; k++) arm.foreTwist[k].localRotation = Quaternion.AngleAxis(twist * (k + 1f) / ForeTwists, arm.lowerAxis);
        arm.elbowHalf.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(arm.upper.rotation) * arm.lower.rotation * Quaternion.Inverse(arm.elbowBind), .5f);
        if (arm.shoulder != null)
        {
            Quaternion local = Quaternion.Inverse(arm.shoulder.rotation) * arm.upper.rotation;
            float roll = Twist(Quaternion.Inverse(arm.upperBind) * local, arm.upperAxis);
            Quaternion free = arm.upper.rotation * Quaternion.AngleAxis(-roll, arm.upperAxis), basis = arm.shoulder.rotation * arm.upperBind;
            arm.shoulderHalf.rotation = Quaternion.Slerp(basis, free, .5f);
            arm.upperTwist[0].localRotation = Quaternion.AngleAxis(-roll, arm.upperAxis); arm.upperTwist[1].localRotation = Quaternion.AngleAxis(-roll * .5f, arm.upperAxis);
        }
    }

    private static float Twist(Quaternion q, Vector3 axis)
    {
        float angle = 2f * Mathf.Atan2(q.x * axis.x + q.y * axis.y + q.z * axis.z, q.w) * Mathf.Rad2Deg;
        return Mathf.DeltaAngle(0f, angle);
    }

    public void Gather(Arm arm, float amount) => arm.gatherTarget = Mathf.Max(arm.gatherTarget, Mathf.Clamp01(amount));
    public void Finish(float dt) { ApplyFingers(Left, dt); ApplyFingers(Right, dt); }
    public void SnapFingers() { foreach (var arm in new[] { Left, Right }) foreach (var f in arm.fingers) { for (int s = 0; s < 3; s++) { f.angle[s] = f.target[s]; f.velocity[s] = 0f; } f.oppose = f.opposeTarget; } foreach (var arm in new[] { Left, Right }) if (arm.mitten != null) for (int s = 0; s < 3; s++) { arm.mitten.angle[s] = arm.mitten.target[s]; arm.mitten.velocity[s] = 0f; } }
    /// <summary>Muñeca desde la que se miden los agarres (en una mano más larga queda un poco adelantada).</summary>
    public Vector3 Wrist(Arm arm) => arm.hand.position + Forward(arm, arm.hand.rotation) * (arm.graspShift * arm.held);
    public Transform Head => head; public Transform Hips => hips;
}
