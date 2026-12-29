using UnityEngine;

/// <summary>
/// Andar de camarero: pisa con el talón y la pierna casi estirada, rueda sobre el pie, empuja con la punta y solo dobla la rodilla al pasar
/// la pierna. El largo del paso sale de la velocidad (a paso de servicio, unos 70 cm y 125 pasos por minuto) y el pie que pisa no patina.
/// La captura sigue poniendo tronco, cabeza y cadencia de brazos; aquí se deciden cadera, piernas y, para quien lo pida, el brazo libre.
/// </summary>
public sealed class BistroBuilderWaiterGait
{
    public sealed class Leg
    {
        public Transform upper, lower, foot, toes; public float side; public Quaternion flat, toesBind; public float sole;
        public Vector3 target, rest; public Quaternion rotation, restRotation; public float pitch;
        public Vector3 anchor, slip; public float anchorYaw, twist; public bool planted;
    }
    private const float Contact = .61f, Heel = .055f, Ball = .125f, Track = .062f, Turn = 6f;
    /// <summary>Momento de la captura de andar (0..1) en el que pisa el talón izquierdo.</summary>
    public const float ClipLeftStrike = .525f;

    public readonly Leg Left, Right;
    private readonly Animator animator; private readonly Transform hips;
    private Quaternion hipsUpright = Quaternion.identity; private float centre, standing, scale = 1f, length = .85f, rise, shownStep, clipSeconds = .8667f; private bool learned;
    private sealed class Upright { public Transform bone; public Quaternion local; public float share; }
    private readonly System.Collections.Generic.List<Upright> trunk = new System.Collections.Generic.List<Upright>(); private Transform chest;
    private float weight, hipY = float.NaN;
    /// <summary>0 manda la animación, 1 manda este andar.</summary>
    public float Weight { get; private set; }
    /// <summary>0..1 desde que pisa el talón izquierdo.</summary>
    public float Phase { get; private set; }
    /// <summary>0..1: cuánto bracea (paso corto, poco).</summary>
    public float Amount { get; private set; }
    /// <summary>Velocidad a la que hay que reproducir la captura para que brazos y tronco vayan con las piernas.</summary>
    public float ClipRate { get; private set; } = 1f;
    public bool Ready => learned && hips != null;
    /// <summary>Acaba de echar a andar: conviene saltar la captura a esta fase.</summary>
    public bool JustStarted { get; private set; }

    public BistroBuilderWaiterGait(Animator source)
    {
        animator = source; hips = source.GetBoneTransform(HumanBodyBones.Hips);
        Leg Make(HumanBodyBones u, HumanBodyBones l, HumanBodyBones f, HumanBodyBones t, float side, float sole)
        {
            var leg = new Leg { upper = source.GetBoneTransform(u), lower = source.GetBoneTransform(l), foot = source.GetBoneTransform(f), toes = source.GetBoneTransform(t), side = side, sole = sole };
            if (leg.toes == null && leg.foot != null && leg.foot.childCount > 0) leg.toes = leg.foot.GetChild(0);
            if (leg.toes != null) leg.toesBind = leg.toes.localRotation; return leg;
        }
        Left = Make(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, -1f, source.leftFeetBottomHeight);
        Right = Make(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes, 1f, source.rightFeetBottomHeight);
        void Keep(HumanBodyBones b, float share) { var t = source.GetBoneTransform(b); if (t != null) trunk.Add(new Upright { bone = t, local = t.localRotation, share = share }); }
        Keep(HumanBodyBones.Spine, .85f); Keep(HumanBodyBones.Chest, .85f); Keep(HumanBodyBones.UpperChest, .85f); Keep(HumanBodyBones.LeftShoulder, .7f); Keep(HumanBodyBones.RightShoulder, .7f); Keep(HumanBodyBones.Neck, .7f); Keep(HumanBodyBones.Head, .7f);
        chest = source.GetBoneTransform(HumanBodyBones.UpperChest); if (chest == null) chest = source.GetBoneTransform(HumanBodyBones.Chest);
        if (source.runtimeAnimatorController != null) foreach (var c in source.runtimeAnimatorController.animationClips) if (c != null && c.name.Contains("MocapWalk")) clipSeconds = c.length;
    }

    /// <summary>De pie y quieto: aprende cómo quedan cadera y pies apoyados.</summary>
    public void Learn(float dt)
    {
        Transform a = animator.transform; if (hips == null || Left.foot == null || Right.foot == null) return;
        length = (Reach(Left) + Reach(Right)) * .5f; scale = length / .84f;
        Quaternion h = Quaternion.Inverse(a.rotation) * hips.rotation; float c = Vector3.Dot((Left.upper.position + Right.upper.position) * .5f - a.position, a.forward);
        float k = learned ? 1f - Mathf.Exp(-1.5f * dt) : 1f;
        // sin el giro de la cadera al repartir el peso: solo la inclinación
        hipsUpright = learned ? Quaternion.Slerp(hipsUpright, h, k) : h; centre = Mathf.Lerp(centre, Mathf.Clamp(c, -.06f, .06f), k);
        standing = Mathf.Max(learned ? standing - dt * .002f : 0f, (Left.upper.position.y + Right.upper.position.y) * .5f - Mathf.Min(Left.foot.position.y - Left.sole, Right.foot.position.y - Right.sole));
        foreach (var u in trunk) u.local = learned ? Quaternion.Slerp(u.local, u.bone.localRotation, k) : u.bone.localRotation;
        foreach (var leg in new[] { Left, Right })
        {
            Quaternion flat = Quaternion.Inverse(a.rotation) * leg.foot.rotation;
            if (leg.toes != null)
            {
                Vector3 d = Vector3.ProjectOnPlane(leg.toes.position - leg.foot.position, Vector3.up);
                if (d.sqrMagnitude > 1e-5f) flat = Quaternion.AngleAxis(leg.side * 7f - Vector3.SignedAngle(a.forward, d, Vector3.up), Vector3.up) * flat;
            }
            leg.flat = learned ? Quaternion.Slerp(leg.flat, flat, k) : flat;
        }
        learned = true;
    }

    /// <summary>Largo de un paso (de un pie al otro) a esa velocidad.</summary>
    public float StepLength(float speed) => Mathf.Clamp(.15f + .365f * speed, .20f, .76f) * Mathf.Pow(length / .90f, .7f);

    /// <summary>Coloca la cadera y decide dónde va cada pie. Los pies se aplican después con Solve.</summary>
    public void Update(bool walking, float speed, float floor, float clipPhase, float dt)
    {
        JustStarted = false; Transform a = animator.transform;
        bool on = walking && learned; float before = weight;
        weight = Mathf.MoveTowards(weight, on ? 1f : 0f, dt / (on ? .24f : .22f)); Weight = weight * weight * (3f - 2f * weight);
        if (weight <= 0f) { Left.planted = Right.planted = false; hipY = float.NaN; shownStep = 0f; return; }
        float step = StepLength(speed); shownStep = shownStep <= 0f ? step : Mathf.Lerp(shownStep, step, 1f - Mathf.Exp(-6f * dt)); float stride = shownStep * 2f;
        Amount = Mathf.Clamp01(shownStep / (.62f * Mathf.Pow(length / .90f, .7f)));
        if (before <= 0f)
        {   // sale con el pie que ha quedado más atrás; el otro ya está apoyado
            float l = Vector3.Dot(Left.foot.position - a.position, a.forward), r = Vector3.Dot(Right.foot.position - a.position, a.forward);
            Phase = l < r - .02f ? .72f : .22f; JustStarted = true;
        }
        else Phase = Mathf.Repeat(Phase + speed * dt / stride, 1f);
        float rate = clipSeconds * speed / stride;
        if (clipPhase >= 0f) { float e = Mathf.Repeat(Phase - (clipPhase - ClipLeftStrike) + .5f, 1f) - .5f; rate *= 1f + Mathf.Clamp(e * 2.5f, -.4f, .6f); }
        ClipRate = Mathf.Clamp(rate, .35f, 1.7f);

        // cadera: lo más alta que permiten las dos piernas durante todo el paso, con un vaivén suave
        float Bob(float p) => .0215f * scale * Amount * (1f - Mathf.Cos(4f * Mathf.PI * (p - .005f)));
        float high = standing - .004f;
        for (int i = 0; i < 20; i++)
        {
            float p = i / 20f; Foot(p, stride, Left.sole, out float x, out float y, out _);
            x -= .085f * scale * Mathf.Sin(Turn * Amount * Mathf.Deg2Rad) * Mathf.Cos(2f * Mathf.PI * p);   // la cadera gira y acompaña a la pierna
            float limit = y + Mathf.Sqrt(Mathf.Max(.01f, length * length * .998f - x * x)); high = Mathf.Min(high, limit - Mathf.Max(Bob(p), Bob(p + .5f)));
        }
        rise = float.IsNaN(hipY) ? high : Mathf.Lerp(rise, high, 1f - Mathf.Exp(-9f * dt)); hipY = floor + rise + Bob(Phase);
        float turn = 2f * Mathf.PI * Phase, support = Mathf.Sin(turn - .3f);   // support > 0: apoya la izquierda
        Quaternion pelvis = Quaternion.AngleAxis(Turn * Amount * Mathf.Cos(turn), Vector3.up) * a.rotation * Quaternion.AngleAxis(-2.2f * Amount * support, Vector3.forward) * hipsUpright;
        hips.rotation = Quaternion.Slerp(hips.rotation, pelvis, Weight * .85f);
        Vector3 joints = (Left.upper.position + Right.upper.position) * .5f, want = a.position + a.forward * centre - a.right * (.013f * scale * Amount * support); want.y = hipY;
        hips.position += (want - joints) * Weight;

        // tronco erguido: la captura se echa atrás y a un lado al cargar la pierna derecha; de ella queda solo un poco de vida, y los hombros giran al revés que la cadera
        foreach (var u in trunk) u.bone.localRotation = Quaternion.Slerp(u.bone.localRotation, u.local, u.share * Weight);
        if (chest != null)
        {
            Quaternion counter = Quaternion.AngleAxis(-(Turn + 4f) * Amount * Mathf.Cos(turn) * Weight, Vector3.up); var neck = trunk[trunk.Count - 1].bone.parent; Quaternion head = neck != null ? neck.rotation : Quaternion.identity;
            chest.rotation = Quaternion.AngleAxis(1.5f * Weight, a.right) * counter * chest.rotation; if (neck != null && neck != chest) neck.rotation = Quaternion.Slerp(neck.rotation, head, .8f);
        }

        Place(Left, Phase, stride, floor, dt); Place(Right, Mathf.Repeat(Phase + .5f, 1f), stride, floor, dt);
    }

    /// <summary>Quieto o girando en el sitio con la captura de andar todavía puesta: la captura camina agachada y echada atrás, así que se le pone la postura de pie.</summary>
    public void Stand(float amount, float floor)
    {
        if (!Ready || amount <= 0f) return; Transform a = animator.transform;
        hips.rotation = Quaternion.Slerp(hips.rotation, a.rotation * hipsUpright, amount);
        Vector3 joints = (Left.upper.position + Right.upper.position) * .5f, want = a.position + a.forward * centre; want.y = floor + standing - .004f;
        hips.position += (want - joints) * amount;
        foreach (var u in trunk) u.bone.localRotation = Quaternion.Slerp(u.bone.localRotation, u.local, u.share * amount);
        foreach (var leg in new[] { Left, Right })
        {
            leg.rest = a.position + a.forward * (centre + leg.side * .018f * scale) + a.right * (leg.side * Track * 1.25f * scale); leg.rest.y = floor + leg.sole; leg.restRotation = a.rotation * leg.flat;
        }
    }

    private void Place(Leg leg, float phase, float stride, float floor, float dt)
    {
        Transform a = animator.transform; Foot(phase, stride, leg.sole, out float x, out float y, out float pitch);
        float reference = Reference(phase, stride); Vector3 line = a.position + a.forward * centre + a.right * (leg.side * Track * scale); line.y = 0f;
        Vector3 flat = line + a.forward * reference; float yaw = a.eulerAngles.y;
        if (phase < Contact)
        {   // apoyado: clavado donde pisó
            if (!leg.planted) { leg.planted = true; Vector3 at = weight < .9f ? new Vector3(leg.foot.position.x, 0f, leg.foot.position.z) : flat + leg.slip; leg.anchor = at; leg.anchorYaw = yaw + (weight < .9f ? 0f : leg.twist); }
            Vector3 d = leg.anchor - flat; d.y = 0f; if (d.magnitude > .13f) { d = d.normalized * .13f; leg.anchor = flat + d; }
            leg.slip = d; leg.twist = Mathf.Clamp(Mathf.DeltaAngle(yaw, leg.anchorYaw), -28f, 28f);
        }
        else { leg.planted = false; leg.slip *= Mathf.Exp(-10f * dt); leg.twist *= Mathf.Exp(-10f * dt); }
        Quaternion heading = Quaternion.AngleAxis(leg.twist, Vector3.up) * a.rotation;
        leg.target = line + a.forward * x + leg.slip; leg.target.y = floor + y; leg.pitch = pitch;
        leg.rotation = heading * Quaternion.AngleAxis(-pitch, Vector3.right) * leg.flat;
    }

    /// <summary>Punto del suelo bajo el tobillo con el pie plano, respecto a la cadera.</summary>
    private static float Reference(float p, float stride) => stride * (.262f - p);

    private static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    private void Foot(float p, float stride, float sole, out float x, out float y, out float pitch)
    {
        p = Mathf.Repeat(p, 1f);
        if (p < Contact) { Stance(p, stride, sole, out x, out y, out pitch); return; }
        const float e = .012f; float u = (p - Contact) / (1f - Contact), span = 1f - Contact;
        Stance(Contact, stride, sole, out float x0, out float y0, out float p0); Stance(Contact - e, stride, sole, out float x0b, out float y0b, out _);
        Stance(0f, stride, sole, out float x1, out float y1, out float p1); Stance(e, stride, sole, out float x1b, out float y1b, out _);
        x = Hermite(x0, (x0 - x0b) / e * span, x1, (x1b - x1) / e * span, u); y = Hermite(y0, (y0 - y0b) / e * span * .5f, y1, (y1b - y1) / e * span, u);
        pitch = Mathf.Lerp(p0, p1, Ease(u * 1.22f));
        // que ni la punta ni el talón arrastren
        float r = pitch * Mathf.Deg2Rad, toe = y + (Ball + .07f) * scale * Mathf.Sin(r) - sole * Mathf.Cos(r), heel = y - Heel * scale * Mathf.Sin(r) - sole * Mathf.Cos(r);
        float clear = .020f * Mathf.Sin(Mathf.PI * u) - Mathf.Min(toe, heel); if (clear > 0f) y += clear;
    }

    private void Stance(float p, float stride, float sole, out float x, out float y, out float pitch)
    {
        float strong = Mathf.Clamp01(stride / (1.22f * scale)), at = Reference(p, stride), heel = Heel * scale, ball = Ball * scale;
        if (p < .11f) pitch = 19f * strong * (1f - Ease(p / .11f)); else if (p < .34f) pitch = 0f;
        else { float t = (p - .34f) / (Contact - .34f); pitch = -56f * Mathf.Lerp(.35f, 1f, strong) * Mathf.Pow(t, 3f); }
        float r = pitch * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
        if (pitch >= 0f) { x = at - heel + heel * c - sole * s; y = heel * s + sole * c; }
        else { x = at + ball - ball * c - sole * s; y = -ball * s + sole * c; }
    }

    private static float Hermite(float a, float va, float b, float vb, float t) { float t2 = t * t, t3 = t2 * t; return a * (2f * t3 - 3f * t2 + 1f) + va * (t3 - 2f * t2 + t) + b * (-2f * t3 + 3f * t2) + vb * (t3 - t2); }
    private static float Reach(Leg leg) => Vector3.Distance(leg.upper.position, leg.lower.position) + Vector3.Distance(leg.lower.position, leg.foot.position);

    /// <summary>Dobla los dedos del pie cuando empuja con la punta.</summary>
    public void Toes()
    {
        foreach (var leg in new[] { Left, Right })
        {
            if (leg.toes == null) continue; leg.toes.localRotation = leg.toesBind;
            if (Weight > 0f && leg.pitch < 0f && leg.planted) leg.toes.rotation = Quaternion.AngleAxis(leg.pitch * .8f * Weight, animator.transform.right) * leg.toes.rotation;
        }
    }

    /// <summary>Brazo libre: péndulo desde el hombro, contrario a la pierna de su lado. Devuelve la muñeca, hacia dónde miran dedos y palma y hacia dónde apunta el codo.</summary>
    public void Arm(bool right, Vector3 shoulder, float upper, float fore, out Vector3 wrist, out Vector3 fingers, out Vector3 palm, out Vector3 elbow)
    {
        Transform a = animator.transform; float side = right ? 1f : -1f;
        float swing = Mathf.Cos(2f * Mathf.PI * (Phase - .02f + (right ? 0f : .5f)));   // 1: el brazo está delante
        float lift = 1f + 15f * Amount * swing + 2f * (1f - Amount), bend = 13f + 6f * Amount * (1f + swing);
        Vector3 Down(float forwardDegrees, float outDegrees) => Quaternion.AngleAxis(side * outDegrees, a.forward) * (Quaternion.AngleAxis(-forwardDegrees, a.right) * Vector3.down);
        Vector3 u = Down(lift, 9f), f = Down(lift + bend, 1.5f);
        wrist = shoulder + u * upper + f * fore; fingers = (f + a.forward * .10f).normalized; palm = (-a.right * side - a.forward * .30f).normalized; elbow = -a.forward + a.right * (side * .25f);
    }
}
