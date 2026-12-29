using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Los gestos del servicio, todos con el mismo sistema: cada mano recorre un único arco suave hasta su objeto, lo agarra de verdad,
/// lo lleva y vuelve a donde la tenga el cuerpo (que sigue vivo con la captura de movimiento). No hay animaciones fijas de brazo, así que
/// nada se pelea con nada y valen para cualquier mesa. Los tiempos de cada gesto están en BistroBuilderWaiterGestureTimings.
/// </summary>
public sealed class BistroBuilderWaiterChoreography
{
    public sealed class Scene
    {
        public BistroBuilderWaiterGesture gesture;
        public bool active, approaching;        // approaching: va andando con el objeto del gesto ya en la mano
        public float t, seconds = 1f;
        public bool chained;                    // viene de otro gesto en la misma mesa
        public Transform item; public float itemRadius, itemHeight; public bool drink, wine;
        public Vector3 source, destination; public bool confirmed; public Quaternion destinationRotation = Quaternion.identity;
        public System.Func<Vector3, Vector3> fit;   // si el brazo se queda corto: cuánto de esa diferencia cabe en la mesa sin pisar nada
        public BistroBuilderWaiterGrips.Grip plateGrip;
        public Transform tray; public Vector3 trayHalf; public bool hasTray, trayLoaded, trayKept; public float trayClear;   // trayClear: altura que debe librar la bandeja (comensales y copas que tiene debajo)
        public float tallestCarried;
        public Vector3 slot; public bool hasSlot;   // hueco de la bandeja (local a ella) del que sale o al que va el objeto
        public Transform prop;                  // carta, cuenta, tableta, datáfono, jarra, botella o paño
        public bool propReleased;
        public float surfaceY;
        public Vector3 spot; public Quaternion spotRotation = Quaternion.identity;   // dónde queda la carta o la cuenta
        public Vector3 glass; public float glassHeight; public bool hasGlass;
        public Vector3 diner; public bool hasDiner;
        public Vector3 wipeEdge;                // borde de la mesa frente al camarero
        public Vector3 wipeForward, wipeRight; public float wipeWidth = .5f, wipeDepth = .4f;
        public readonly List<Vector4> obstacles = new List<Vector4>();   // x, z, radio, opacidad
        public bool walking;
        public BistroBuilderWaiterGait gait;
        public float closeRight, closeLeft;     // compañero al lado: recoge ese brazo
        public Vector3 trayPull;                // compañero cerca: cuánto recoge la bandeja (derecha, arriba, delante)
    }

    private struct Pose { public Vector3 p; public Quaternion r; public Pose(Vector3 position, Quaternion rotation) { p = position; r = rotation; } }
    private sealed class Track { public Vector3 p; public Quaternion r = Quaternion.identity; public Vector3 offset; public Quaternion turn = Quaternion.identity; public float start = -10f, seconds = .35f; public bool primed; public float weight, weightOffset; }

    private readonly BistroBuilderWaiterBody body;
    private readonly Track left = new Track(), right = new Track();
    private readonly Transform actor;
    private float drop = .235f, over, spin, squeeze, squeezeLeft, shownIn, besideR, besideL; private Vector3 pull, pullVelocity;
    private float clock, carry, loaded, work, near, approach, propShown;
    private BistroBuilderWaiterGesture last; private bool wasActive;
    private Quaternion itemTurn = Quaternion.identity; private bool itemHeld;
    private Vector3 cloth; private bool clothPrimed;
    public Vector3 RightWrist { get; private set; }
    public float ReachError { get; private set; }
    public float Reach { get; private set; }

    public BistroBuilderWaiterChoreography(BistroBuilderWaiterBody source) { body = source; actor = source.Actor; }

    public static float Smooth(float v) { float t = Mathf.Clamp01(v); return t * t * t * (10f + t * (-15f + 6f * t)); }
    private static float Phase(float t, float a, float b) => Smooth((t - a) / (b - a));
    private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float s) { float r = 1f - s; return r * r * r * a + 3f * r * r * s * b + 3f * r * s * s * c + s * s * s * d; }
    private static Pose Mix(Pose a, Pose b, float w, float arc = 0f) { return new Pose(Vector3.Lerp(a.p, b.p, w) + Vector3.up * (Mathf.Sin(w * Mathf.PI) * arc), Quaternion.Slerp(a.r, b.r, w)); }

    /// <summary>Empieza otro gesto: lo que falte hasta la nueva trayectoria se reparte en un instante, sin salto.</summary>
    public void Restart(float seconds = .30f)
    {
        foreach (var track in new[] { left, right }) { track.start = clock; track.seconds = seconds; track.primed = track.primed && true; rebase = true; }
        itemHeld = false; landed = false; Landing = Vector3.zero;
    }
    private bool rebase;
    /// <summary>0 = bajo el brazo, 1 = en alto sobre la palma.</summary>
    public float TrayRaised => loaded;
    /// <summary>Opacidad de la bandeja al cogerla y al guardarla (t del gesto).</summary>
    public static float TrayTaken(float t) => Mathf.SmoothStep(0f, 1f, (t - .03f) / .42f);
    public static float TrayStowed(float t) => 1f - Mathf.SmoothStep(0f, 1f, (t - .50f) / .46f);

    public void Update(Scene s, float dt)
    {
        if (!body.Ready) return;
        dt = Mathf.Clamp(dt, .0001f, .1f); clock += dt;
        if (s.active != wasActive || (s.active && s.gesture != last)) Restart(s.active ? .28f : .34f);
        wasActive = s.active; last = s.gesture;
        body.Capture();
        Vector3 up = Vector3.up, forward = Vector3.ProjectOnPlane(actor.forward, up).normalized, side = Vector3.Cross(up, forward);
        Pose L = new Pose(body.Left.basePosition, body.Left.baseRotation), R = new Pose(body.Right.basePosition, body.Right.baseRotation);
        float wl = 0f, wr = 0f, lean = 0f, yaw = 0f, resting = 0f; Reach = 0f;
        body.SetFingers(body.Left, BistroBuilderWaiterBody.Relaxed, BistroBuilderWaiterBody.Relaxed, 0f);
        body.SetFingers(body.Right, BistroBuilderWaiterBody.Relaxed, BistroBuilderWaiterBody.Relaxed, 0f);
        Vector3? pole = null, leftPole = null;
        // Andando, los brazos libres los lleva el andar: péndulo suelto, codo atrás y palma hacia el muslo.
        float striding = s.gait != null ? s.gait.Weight : 0f, strideR = 0f, strideL = 0f;
        if (striding > .001f)
        {
            Pose Swing(BistroBuilderWaiterBody.Arm arm, bool right, out Vector3 elbow)
            {
                s.gait.Arm(right, arm.upper.position, Vector3.Distance(arm.upper.position, arm.lower.position), Vector3.Distance(arm.lower.position, arm.hand.position), out Vector3 wrist, out Vector3 fingers, out Vector3 palm, out elbow);
                return new Pose(wrist, body.HandRotation(arm, fingers, palm));
            }
            R = Mix(R, Swing(body.Right, true, out Vector3 elbowR), striding); pole = Vector3.Slerp((Vector3.down * .80f + side * .34f - forward * .30f).normalized, elbowR.normalized, striding * (1f - Smooth(squeeze)) * (1f - Smooth(approach))); strideR = striding; body.SetFingers(body.Right, BistroBuilderWaiterBody.Relaxed, body.Right.fine ? BistroBuilderWaiterBody.WalkFine : BistroBuilderWaiterBody.Walk, striding); body.Gather(body.Right, striding);
            if (!s.hasTray) { L = Mix(L, Swing(body.Left, false, out Vector3 elbowL), striding); leftPole = Vector3.Slerp((Vector3.down * .85f - side * .30f - forward * .32f).normalized, elbowL.normalized, striding); strideL = striding; body.SetFingers(body.Left, BistroBuilderWaiterBody.Relaxed, body.Right.fine ? BistroBuilderWaiterBody.WalkFine : BistroBuilderWaiterBody.Walk, striding); body.Gather(body.Left, striding); }
        }
        // Entre dos sillas o junto a alguien sentado recoge los brazos delante de la cintura: colgando rozaría los respaldos.
        Vector3 root = actor.position; bool tight = BistroBuilderWaiterObstacles.Room(root, .30f) < -.015f;
        squeeze = Mathf.MoveTowards(squeeze, tight ? 1f : 0f, dt / (tight ? .26f : .40f)); float q = Smooth(squeeze);
        // El brazo izquierdo solo se recoge si de verdad tiene algo a ese lado; si no, cuelga suelto.
        bool tightLeft = tight && BistroBuilderWaiterObstacles.Room(root - side * .24f, .13f) < 0f;
        squeezeLeft = Mathf.MoveTowards(squeezeLeft, tightLeft ? 1f : 0f, dt / (tightLeft ? .26f : .40f));
        besideR = Mathf.MoveTowards(besideR, s.active ? 0f : s.closeRight, dt / .30f); besideL = Mathf.MoveTowards(besideL, s.active ? 0f : s.closeLeft, dt / .30f);
        float qRight = Mathf.Max(q, Smooth(besideR) * .8f), qLeft = s.hasTray ? 0f : Mathf.Max(Smooth(squeezeLeft), Smooth(besideL) * .8f);
        if (qRight > .001f || qLeft > .001f)
        {
            Vector3 waist = body.Hips.position + up * (s.hasTray ? .025f : body.Right.fine ? .150f : .080f) + forward * (s.hasTray || body.Right.fine ? .205f : .170f);   // con la bandeja encima, algo más baja
            foreach (var t in body.Around) if (t.kind == BistroBuilderWaiterObstacles.Kind.Table && BistroBuilderWaiterObstacles.Flat(t, waist) < .14f) waist.y = Mathf.Max(waist.y, t.Top + .055f);
            Pose Tuck(BistroBuilderWaiterBody.Arm arm, float sign)
            {
                Vector3 fingers = (-side * (sign * .70f) + forward * .50f + up * .10f).normalized;
                return new Pose(waist + side * (sign * .135f) + up * (sign < 0f ? -.035f : 0f), body.HandRotation(arm, fingers, -forward * .75f - up * .45f));
            }
            R = Mix(R, Tuck(body.Right, 1f), qRight); if (qLeft > .001f)
            {
                Pose tucked = Tuck(body.Left, -1f);
                if (s.active && s.gesture == BistroBuilderWaiterGesture.ClearTable && !body.Right.fine)
                {   // al inclinarse a limpiar la apoya en la cadera: delante de la cintura quedaría en el aire
                    Vector3 rest = body.Hips.position + up * .03f + forward * .118f - side * .130f, fingers = (side * .60f - up * .45f + forward * .25f).normalized;
                    foreach (var t in body.Around) if (t.kind == BistroBuilderWaiterObstacles.Kind.Table && BistroBuilderWaiterObstacles.Flat(t, rest) < .10f) rest.y = Mathf.Max(rest.y, t.Top + .055f);
                    tucked = Mix(tucked, new Pose(rest, body.HandRotation(body.Left, fingers, -forward * .90f - up * .10f)), Smooth(Phase(s.t, 0f, .14f)) * (1f - Smooth(Phase(s.t, .90f, 1f))));
                }
                L = Mix(L, tucked, qLeft); resting = s.active && s.gesture == BistroBuilderWaiterGesture.ClearTable && !body.Right.fine ? qLeft : 0f;
            }
        }

        // ── bandeja en la izquierda ──
        bool trayGesture = s.active && (s.gesture == BistroBuilderWaiterGesture.TakeTray || s.gesture == BistroBuilderWaiterGesture.StowTray);
        bool transfer = s.active && s.item != null;
        float trayWeight = s.hasTray ? trayGesture ? s.gesture == BistroBuilderWaiterGesture.TakeTray ? s.trayKept ? 1f : Phase(s.t, .05f, .85f) : 1f - Phase(s.t, .15f, .95f) : 1f : 0f;
        carry = trayGesture ? trayWeight : Mathf.MoveTowards(carry, s.hasTray ? 1f : 0f, dt / .32f);
        loaded = Mathf.MoveTowards(loaded, s.trayLoaded || transfer || (trayGesture && s.gesture == BistroBuilderWaiterGesture.TakeTray && s.t > .20f) ? 1f : 0f, dt / .45f);
        // Al coger o dejar algo en la bandeja la acerca; mientras trabaja en la mesa la aparta a la izquierda.
        float wantNear = !transfer ? 0f : s.gesture == BistroBuilderWaiterGesture.Pickup ? Phase(s.t, .32f, .52f) * (1f - Phase(s.t, .72f, .95f)) : 1f - Phase(s.t, .36f, .54f);
        if (tight && !s.active && carry > .9f && loaded > .5f) loaded = Mathf.Min(1f, loaded + dt * 2.3f);   // entre comensales la sigue llevando en alto; la baja ya fuera
        near = Mathf.MoveTowards(near, wantNear, dt / .30f);
        work = Mathf.MoveTowards(work, transfer ? 1f : 0f, dt / .30f);
        if (s.hasTray && carry > .001f)
        {
            Vector3 shoulder = body.Left.upper.position;
            Vector3 F0 = (forward - side * .22f).normalized;
            Vector3 center = shoulder - up * .225f + forward * .385f - side * .02f;
            // Gira la bandeja sobre la palma para que el hueco que toca quede junto a la mano derecha: el brazo no pasa por encima de lo demás.
            if (s.hasSlot && transfer && s.t < .60f)
            {
                float angle = Mathf.Atan2(s.slot.z, s.slot.x) * Mathf.Rad2Deg - spinGoal;
                if (!spinSet) { spinSet = true; spinGoal += Mathf.Clamp(Mathf.DeltaAngle(-18f, angle), -80f, 80f); }
            }
            else if (!transfer) spinSet = false;
            spin = Mathf.SmoothDampAngle(spin, spinGoal, ref spinVelocity, .13f, 420f, dt);
            Vector3 slot = Quaternion.AngleAxis(spin, up) * new Vector3(s.slot.x, 0f, s.slot.z);
            // En el pase la lleva algo más alta: por debajo hay copas de pie.
            drop = Mathf.MoveTowards(drop, transfer && s.gesture == BistroBuilderWaiterGesture.Pickup ? .200f : .235f, dt * .16f);
            Vector3 aside = shoulder - up * drop + forward * .27f - side * .25f, close = shoulder - up * drop + forward * .40f - side * .03f;
            if (s.hasSlot && transfer)
            {
                // Gira la bandeja hacia la mano derecha: el hueco que toca queda delante del pecho, a mano.
                Vector3 handy = shoulder - up * .235f + forward * .375f + side * .11f - forward * slot.z - side * slot.x, d = handy - shoulder;
                close = shoulder - up * drop + forward * Mathf.Clamp(Vector3.Dot(d, forward), .43f, .49f) + side * Mathf.Clamp(Vector3.Dot(d, side), -.10f, .07f);
            }
            // Al pasar junto a alguien sentado la sube por encima de su cabeza.
            float lift = Mathf.Clamp(s.trayClear - (Mathf.Min(center.y, aside.y) - s.trayHalf.y), 0f, .34f);
            over = Mathf.SmoothDamp(over, lift, ref overVelocity, lift > over ? .10f : .22f, 1.6f, dt);
            Vector3 lifted = up * over - side * (over * .3f); center += lifted; aside += lifted; close += up * Mathf.Min(over, .10f);
            pull = Vector3.SmoothDamp(pull, transfer ? Vector3.zero : s.trayPull, ref pullVelocity, .16f, 1.6f, dt);
            Vector3 inward = side * (pull.x + .05f * q) + up * pull.y + forward * pull.z; center += inward; aside += side * (.05f * q);
            center = Vector3.Lerp(center, Vector3.Lerp(aside, close, Smooth(near)), Smooth(work));
            Vector3 F = Vector3.Slerp(F0, (forward - side * .8f).normalized, Smooth(work) * (1f - Smooth(near)));
            // La muñeca queda más baja que los dedos: la manga no asoma por la bandeja.
            Vector3 raised = Quaternion.AngleAxis(-17f, Vector3.Cross(up, F)) * F;
            Pose full = new Pose(center - up * (s.trayHalf.y + TrayLift) - F * (.082f + TrayAhead), body.HandRotation(body.Left, raised, Vector3.Cross(raised, Vector3.Cross(up, F))));
            // Vacía: de canto bajo el brazo, pegada al costado (así cabe entre dos sillas y no roza a nadie).
            // El brazo cae por fuera casi estirado y los dedos se enganchan bajo el canto; la parte de arriba queda sujeta bajo el brazo.
            Vector3 down = (-up * .975f + forward * .22f).normalized, wristAt = body.Hips.position - side * (TuckSide + .002f + TuckGap) + forward * .035f; wristAt.y = shoulder.y - .422f;
            Pose hang = new Pose(wristAt, body.HandRotation(body.Left, down, side - up * .10f));
            leftPole = Vector3.Slerp((Vector3.down * .85f - side * .30f - forward * .32f).normalized, (Vector3.down * .40f - side * .88f - forward * .34f).normalized, 1f - Smooth(loaded));
            // Primero sube pegada al costado y luego se abre delante: así no barre el mostrador ni le roza el cuerpo.
            float rise = Smooth(Mathf.Clamp01(loaded / .62f)), open = Smooth(Mathf.Clamp01((loaded - .16f) / .84f));
            Pose goal = Mix(hang, full, open); goal.p.y = Mathf.Lerp(hang.p.y, full.p.y, rise);
            float swing = Mathf.Sin(Smooth(loaded) * Mathf.PI); goal.p += (s.active && s.gesture == BistroBuilderWaiterGesture.TakeTray ? up * .07f + forward * .09f - side * .21f : up * .06f + forward * .09f - side * .15f) * swing;   // por arriba y por fuera: ni cruza el tronco ni barre las copas de la mesa
            wl = Smooth(carry); L = Mix(L, goal, wl, .02f);
            if (trayGesture)
            {   // al sacarla o guardarla en el pase, el canto no baja del mostrador
                Vector3 middle = L.p + body.Forward(body.Left, L.r) * (.082f + TrayAhead); float raise = 0f;
                foreach (var t in body.Around)
                    if (t.kind == BistroBuilderWaiterObstacles.Kind.Counter || t.kind == BistroBuilderWaiterObstacles.Kind.Table)
                        raise = Mathf.Max(raise, (t.Top + s.trayHalf.y + .035f - middle.y) * Mathf.InverseLerp(s.trayHalf.x + .02f, s.trayHalf.x * .45f, BistroBuilderWaiterObstacles.Flat(t, middle)));
                L.p += up * Mathf.Clamp(raise, 0f, .22f);
            }
            body.SetFingers(body.Left, BistroBuilderWaiterBody.Hook, BistroBuilderWaiterBody.Tray, Smooth(loaded));
        }

        // ── lo que lleva en la mano mientras se acerca a la mesa ──
        approach = Mathf.MoveTowards(approach, s.approaching || (s.active && s.prop != null) ? 1f : 0f, dt / .35f);
        if (s.approaching && s.prop != null && RightHanded(s.gesture))
        {
            Pose hold = CarryPose(s, forward, side, up); wr = Smooth(approach); R = Mix(R, hold, wr, .02f);
            body.SetFingers(body.Right, BistroBuilderWaiterBody.Relaxed, GripFor(s), wr);
        }
        else if (transfer) Transfer(s, ref R, ref wr, forward, side, up, dt);
        else if (s.active)
            switch (s.gesture)
            {
                case BistroBuilderWaiterGesture.DeliverMenu:
                case BistroBuilderWaiterGesture.PresentBill: Place(s, ref R, ref wr, forward, side, up); break;
                case BistroBuilderWaiterGesture.TakeOrder:
                case BistroBuilderWaiterGesture.CollectPayment: Device(s, ref L, ref wl, ref R, ref wr, forward, side, up, ref lean, ref yaw); break;
                case BistroBuilderWaiterGesture.PourWater:
                case BistroBuilderWaiterGesture.PourWine: Pour(s, ref R, ref wr, forward, side, up, ref pole, dt); break;
                case BistroBuilderWaiterGesture.ClearTable: Wipe(s, ref R, ref wr, forward, side, up, dt); pole = (Vector3.down * .55f + side * .75f - forward * .25f).normalized; break;
            }

        // ── continuidad al cambiar de gesto ──
        float wLeft = Mathf.Max(Mathf.Max(wl, qLeft), strideL), wRight = Mathf.Max(Mathf.Max(wr, qRight), strideR);
        Settle(left, ref L, ref wLeft); Settle(right, ref R, ref wRight); rebase = false;

        // ── tronco: se inclina lo justo para que el brazo llegue cómodo ──
        float need = 0f;
        if (wr > .01f)
        {
            Vector3 toward = Vector3.ProjectOnPlane(R.p - body.Hips.position, up); float angle = Vector3.SignedAngle(forward, toward, up);
            body.Reaches(body.Right, R.p, out float excess); float far = Mathf.InverseLerp(0f, .14f, excess) * Mathf.InverseLerp(.10f, .22f, Vector3.Dot(toward, forward));
            // al alargar el brazo el hombro derecho se adelanta
            float turn = Mathf.Lerp(Mathf.Clamp(angle * .40f, -24f, 14f), Mathf.Clamp(angle * .75f - 14f, -40f, 12f), far) * Mathf.InverseLerp(.05f, .20f, Vector3.Dot(toward, forward));
            if (q > 0f) turn = Mathf.Lerp(turn, Mathf.Min(turn, -5f), q);   // entre dos comensales adelanta el hombro en vez de abrirse hacia el de la derecha
            need = body.NeededLean(body.Right, R.p, 40f, turn * wr) * Mathf.Clamp01(wr * 1.4f); yaw += turn * wr;
        }
        yaw -= 9f * q * (s.active && s.item == null ? .4f : 1f);   // en un hueco estrecho adelanta el hombro derecho: pasa y sirve algo de lado
        lean = Mathf.Max(lean, need);
        Reach = Mathf.Clamp01(need / 30f + wr * .35f);
        Vector3 hipsBefore = body.Hips.position;
        // Retoques hechos a mano en el editor: mueven los mandos (manos, codos, tronco, cabeza) y el cuerpo se resuelve igual que siempre.
        var retouch = s.active ? BistroBuilderWaiterRetouches.At(BistroBuilderWaiterRetouches.Name(s.gesture, s.drink), s.t, false, 1f)
            : BistroBuilderWaiterRetouches.At(!s.hasTray ? "Andar" : s.trayLoaded ? "AndarBandeja" : "AndarVacia", 0f, true, striding);
        body.Torso(lean + retouch.lean, yaw + retouch.yaw, dt); body.TurnHead(retouch.headPitch, retouch.headYaw);
        if (resting > .001f) L.p = body.OutOfTorso(L.p + (body.Hips.position - hipsBefore) * resting, .030f);   // la mano apoyada va con la cadera cuando esta se echa atrás

        // ── brazos ──
        // Sin gesto, el brazo cuelga: se le descuenta la inclinación del tronco.
        if (wLeft < .999f) L = Hang(body.Left, L, wLeft);
        if (wRight < .999f) R = Hang(body.Right, R, wRight);
        L = Clear(body.Left, L); R = Clear(body.Right, R); R.p = body.OutOfTorso(R.p, .034f);
        body.Left.ElbowEdit = retouch.left.elbow; body.Right.ElbowEdit = retouch.right.elbow; body.Left.fingerEdit = retouch.left.fingers; body.Right.fingerEdit = retouch.right.fingers;
        if (retouch.any)
        {
            Quaternion basis = Quaternion.LookRotation(forward, up);
            Pose Moved(Pose p, BistroBuilderWaiterRetouches.Hand h) => h.offset.sqrMagnitude > 1e-8f || h.turn != Quaternion.identity ? new Pose(body.OutOfTorso(p.p + basis * h.offset, .034f), basis * h.turn * Quaternion.Inverse(basis) * p.r) : p;
            L = Moved(L, retouch.left); R = Moved(R, retouch.right);
        }
        body.Solve(body.Left, L.p, L.r, wLeft, leftPole.HasValue && qLeft < .5f ? leftPole.Value : Vector3.down * .85f - side * Mathf.Lerp(.30f, .02f, q) - forward * .32f);
        wanted = R.p;
        body.Solve(body.Right, R.p, R.r, wRight, pole);
        body.Gather(body.Left, .8f * (1f - wLeft)); body.Gather(body.Right, .8f * (1f - wRight));   // manos sueltas, sin los dedos en abanico
        RightWrist = body.Wrist(body.Right); ReachError = wRight > .5f ? Vector3.Distance(RightWrist, R.p) : 0f;
        Remember(left, body.Left, wLeft); Remember(right, body.Right, wRight);
        body.Finish(dt);

        // ── objetos, siempre donde ha quedado la mano ──
        if (s.hasTray && s.tray != null) PlaceTray(s, up);
        if (s.prop != null && !s.propReleased && (s.active || s.approaching)) PlaceProp(s, up, dt);
        if (transfer) PlaceItem(s);
    }

    /// <summary>Última comprobación: si la mano o los dedos quedan dentro de un tablero, un comensal o una silla, la saca por donde menos cuesta.</summary>
    private Pose Clear(BistroBuilderWaiterBody.Arm arm, Pose pose)
    {
        if (body.Around.Count == 0) return pose;
        Vector3 F = body.Forward(arm, pose.r), P = body.Palm(arm, pose.r); const float r = .010f;
        for (int pass = 0; pass < 2; pass++)
        {
            Vector3 push = Vector3.zero;
            for (int i = 0; i < body.Around.Count; i++)
            {
                var s = body.Around[i]; Vector3 worst = Vector3.zero;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 p = pose.p + F * (k * .055f) + P * .004f; float depth = r - s.Distance(p); if (depth <= 0f || depth <= worst.magnitude) continue;
                    if (s.round) { Vector3 d = p - s.center; d.y = 0f; worst = (d.sqrMagnitude > 1e-5f ? d.normalized : -actor.forward) * depth; continue; }
                    float rise = s.Top + r - p.y; Vector3 q = p - s.center; float ox = s.half.x + r - Mathf.Abs(q.x), oz = s.half.z + r - Mathf.Abs(q.z);
                    worst = rise < Mathf.Min(ox, oz) + (s.kind == BistroBuilderWaiterObstacles.Kind.Counter || s.kind == BistroBuilderWaiterObstacles.Kind.Table ? .12f : .03f) ? Vector3.up * rise : ox < oz ? Vector3.right * (Mathf.Sign(q.x) * ox) : Vector3.forward * (Mathf.Sign(q.z) * oz);
                }
                push += worst;
            }
            if (push.sqrMagnitude < 1e-8f) break;
            pose.p += Vector3.ClampMagnitude(push, .16f);
        }
        return pose;
    }

    // La mano de base se ha movido con el tronco: la parte que no manda el gesto la sigue, colgando.
    private Pose Hang(BistroBuilderWaiterBody.Arm arm, Pose goal, float weight)
    {
        Vector3 now = arm.hand.position; Quaternion turn = arm.hand.rotation;
        Vector3 shoulder = arm.upper.position; Quaternion upright = Quaternion.AngleAxis(-body.LeanShown * .75f, actor.right);
        now = shoulder + upright * (now - shoulder); turn = upright * turn;
        Vector3 shift = now - arm.framePosition; Quaternion spin = turn * Quaternion.Inverse(arm.frameRotation);
        return new Pose(goal.p + shift * (1f - weight), Quaternion.Slerp(Quaternion.identity, spin, 1f - weight) * goal.r);
    }

    private void Settle(Track track, ref Pose pose, ref float weight)
    {
        Vector3 local = actor.InverseTransformPoint(pose.p); Quaternion turn = Quaternion.Inverse(actor.rotation) * pose.r;
        if (!track.primed) { track.offset = Vector3.zero; track.turn = Quaternion.identity; track.weightOffset = 0f; }
        else if (rebase) { track.offset = track.p - local; track.turn = track.r * Quaternion.Inverse(turn); track.weightOffset = track.weight - weight; }
        float keep = 1f - Smooth((clock - track.start) / track.seconds);
        if (keep <= 0f) return;
        pose.p = actor.TransformPoint(local + track.offset * keep);
        pose.r = actor.rotation * (Quaternion.Slerp(Quaternion.identity, track.turn, keep) * turn);
        weight = Mathf.Clamp01(weight + track.weightOffset * keep);
    }
    private void Remember(Track track, BistroBuilderWaiterBody.Arm arm, float weight)
    {
        track.p = actor.InverseTransformPoint(body.Wrist(arm)); track.r = Quaternion.Inverse(actor.rotation) * arm.hand.rotation; track.weight = weight; track.primed = true;
    }

    // ───────────────────────── agarres ─────────────────────────
    private static bool RightHanded(BistroBuilderWaiterGesture g) => g != BistroBuilderWaiterGesture.TakeOrder && g != BistroBuilderWaiterGesture.CollectPayment;
    private const float TrayAhead = .05f;   // la palma va bajo el centro, un poco hacia el cuerpo, para que el antebrazo no roce la bandeja
    private const float TrayLift = .042f;
    public const float TabletHalf = .0065f;   // con la funda puesta
    private const float Grasp = .092f;   // de la muñeca al centro de un objeto cilíndrico agarrado

    private BistroBuilderWaiterBody.Grip GlassGrip(Scene s) => s.wine
        ? body.Close(body.Right, "copa", new BistroBuilderWaiterBody.Cylinder { center = new Vector3(0f, .024f, .088f), radius = .0055f, half = .05f }, 55f)
        : body.Close(body.Right, "vaso", new BistroBuilderWaiterBody.Cylinder { center = new Vector3(0f, .016f + s.itemRadius, Grasp), radius = s.itemRadius, half = .055f }, 62f);
    private BistroBuilderWaiterBody.Grip PlateGrip() => body.Close(body.Right, "plato", new BistroBuilderWaiterBody.Box { center = new Vector3(0f, .012f, .185f), half = new Vector3(.11f, .004f, .095f) }, 42f, 26f, new BistroBuilderWaiterBody.Box { center = new Vector3(0f, .043f, .185f), half = new Vector3(.13f, .009f, .097f) });
    private BistroBuilderWaiterBody.Grip GripFor(Scene s)
    {
        switch (s.gesture)
        {
            case BistroBuilderWaiterGesture.DeliverMenu: return body.Close(body.Right, "carta", new BistroBuilderWaiterBody.Box { center = new Vector3(0f, .018f, .075f + .146f), half = new Vector3(.21f, .006f, .146f) }, 40f, 24f);
            case BistroBuilderWaiterGesture.PresentBill: return body.Close(body.Right, "cuenta", new BistroBuilderWaiterBody.Box { center = new Vector3(0f, .022f, .112f + .081f), half = new Vector3(.12f, .010f, .081f) }, 40f, 24f);
            case BistroBuilderWaiterGesture.PourWater: return body.Close(body.Right, "jarra", new BistroBuilderWaiterBody.Cylinder { center = new Vector3(0f, .024f, .088f), radius = .009f, half = .055f }, 55f);
            case BistroBuilderWaiterGesture.PourWine: return body.Close(body.Right, "botella", new BistroBuilderWaiterBody.Cylinder { center = new Vector3(0f, .016f + .037f, Grasp), radius = .037f, half = .10f }, 62f);
            case BistroBuilderWaiterGesture.ClearTable: return body.Close(body.Right, "pano", new BistroBuilderWaiterBody.Box { center = new Vector3(0f, .020f + .0155f, ClothAhead), half = new Vector3(.10f, .0155f, body.Right.fine ? .13f : .077f) }, 8f, body.Right.fine ? 4f : 22f);
            default: return BistroBuilderWaiterBody.Relaxed;
        }
    }

    /// <summary>Dirección cómoda de la mano hacia un punto: la prolongación del antebrazo.</summary>
    private Vector3 Heading(BistroBuilderWaiterBody.Arm arm, Vector3 target, Vector3 forward, Vector3 side, float inward, float outward, out float slope)
    {
        float k = arm.right ? 1f : -1f; Vector3 elbow = arm.upper.position + Vector3.down * .20f + side * (k * .11f) - forward * .02f;
        Vector3 d = target - elbow, flat = Vector3.ProjectOnPlane(d, Vector3.up);
        slope = Mathf.Atan2(d.y, Mathf.Max(.05f, flat.magnitude)) * Mathf.Rad2Deg;
        float angle = Vector3.SignedAngle(forward, flat, Vector3.up) * k;
        return Quaternion.AngleAxis(Mathf.Clamp(angle, -inward, outward) * k, Vector3.up) * forward;
    }

    // ───────────────────────── coger y dejar platos y vasos ─────────────────────────
    private const float GraspAt = .30f, ReleaseAt = .64f;

    private Pose ItemPose(Scene s, Vector3 p, Vector3 forward, Vector3 side, Vector3 up, out Vector3 enter)
    {
        var arm = body.Right;
        if (s.drink)
        {
            float gripHeight = s.wine ? .062f : Mathf.Min(.074f, s.itemHeight * .66f);
            Vector3 F = Heading(arm, p, forward, side, 80f, 25f, out float slope), P = Vector3.Cross(F, up);
            F = Quaternion.AngleAxis(Mathf.Clamp(slope, -24f, 18f), P) * F;
            Vector3 center = p + up * gripHeight, wrist = s.wine ? center - F * .088f - P * .024f : center - F * Grasp - P * (.016f + s.itemRadius);
            enter = -F * .075f - P * .035f + up * .012f;
            return new Pose(wrist, body.HandRotation(arm, F, P));
        }
        else
        {
            Vector3 heading = Heading(arm, p, forward, side, 78f, 20f, out _);
            Quaternion inHand = s.plateGrip != null ? s.plateGrip.rot : Quaternion.identity; Vector3 at = s.plateGrip != null ? s.plateGrip.pos : new Vector3(0f, .025f, .234f);
            Quaternion plate = Quaternion.Inverse(inHand);   // mano vista desde el plato
            Vector3 flat = Vector3.ProjectOnPlane(plate * Vector3.forward, up);
            at.y += .006f;
            Quaternion frame = Quaternion.AngleAxis(3f, Vector3.Cross(up, heading)) * Quaternion.AngleAxis(Vector3.SignedAngle(flat, heading, up), up) * plate;   // algo inclinada hacia abajo: así no hay que agacharse tanto
            enter = -heading * .10f + up * .004f;
            return new Pose(p + up * (s.itemHeight * .5f) - frame * at, body.HandRotation(arm, frame * Vector3.forward, frame * Vector3.up));
        }
    }

    private static Vector3 Above(Vector3 home, float height, Vector3 forward) => new Vector3(home.x, Mathf.Max(home.y, height), home.z) - forward * .02f;
    private Vector3 path;
    private void Transfer(Scene s, ref Pose R, ref float wr, Vector3 forward, Vector3 side, Vector3 up, float dt)
    {
        float t = s.t, move = Phase(t, GraspAt, ReleaseAt - .02f);
        Vector3 a = s.source, b = s.destination;
        // Pasa por encima de lo que ya hay, sin subir más de lo necesario.
        float clear = Mathf.Min(.10f, .040f + s.tallestCarried * .4f), top = Mathf.Max(a.y, b.y) + clear / .75f;
        path = Bezier(a, new Vector3(a.x, top, a.z), new Vector3(b.x, top, b.z), b, move);
        if (s.confirmed) path = s.item.position;
        Pose at = ItemPose(s, path, forward, side, up, out Vector3 enter);
        var grip = s.drink ? GlassGrip(s) : PlateGrip();
        Pose home = R;
        if (t < GraspAt)
        {
            float k = Phase(t, 0f, GraspAt); Vector3 before = at.p + enter;
            Vector3 c1 = Above(home.p, before.y + .05f, forward);   // primero sube, luego entra: no atraviesa el canto de la mesa
            R = new Pose(Bezier(home.p, c1, before, at.p, k), Quaternion.Slerp(home.r, at.r, Phase(t, 0f, GraspAt * .66f)));
            wr = Phase(t, 0f, .16f);
        }
        else if (t > ReleaseAt)
        {
            // Primero saca los dedos hacia atrás, con la mano como estaba, y luego vuelve por encima del canto.
            float k = Phase(t, ReleaseAt + .07f, 1f); Vector3 after = at.p + enter * (1.15f * Phase(t, ReleaseAt + .005f, ReleaseAt + .11f));
            R = new Pose(Bezier(after, after + up * .05f + (s.gesture == BistroBuilderWaiterGesture.Serve ? -forward * .05f : side * .10f + forward * .02f), Above(home.p, after.y + .02f, forward) + forward * (s.gesture == BistroBuilderWaiterGesture.Serve ? 0f : .10f), home.p, k), Quaternion.Slerp(at.r, home.r, Phase(t, ReleaseAt + .15f, 1f)));
            wr = 1f - Phase(t, .78f, 1f);
        }
        else { R = at; wr = 1f; }
        // La mano llega abierta, se cierra al tocar y se abre al soltar.
        // Con un plato los dedos ya van en su postura: se deslizan por debajo del ala, no se cierran a través de ella.
        float open = Phase(t, .04f, .18f), close = s.drink ? Phase(t, .255f, .315f) * (1f - Phase(t, ReleaseAt - .01f, ReleaseAt + .055f)) : Phase(t, .05f, .20f) * (1f - Phase(t, ReleaseAt + .10f, ReleaseAt + .20f));
        if (close > 0f) body.SetFingers(body.Right, BistroBuilderWaiterBody.Open, grip, close);
        else body.SetFingers(body.Right, BistroBuilderWaiterBody.Relaxed, BistroBuilderWaiterBody.Open, t < .5f ? open : 1f - Phase(t, .74f, .92f));
    }

    private void PlaceItem(Scene s)
    {
        if (s.confirmed || s.t < GraspAt || s.item == null) return;
        if (!itemHeld) { itemHeld = true; itemTurn = s.item.rotation; s.item.SetParent(null, true); }
        float move = Phase(s.t, GraspAt, ReleaseAt - .02f);
        // Si el brazo no llega del todo, el objeto se queda en la mano y se deja donde llega la mano, no se va solo a su sitio.
        Vector3 miss = RightWrist - WantedWrist; float settle = Phase(s.t, ReleaseAt - .10f, ReleaseAt - .005f), hold = Phase(s.t, GraspAt, GraspAt + .05f) * (1f - settle);
        if (s.t >= ReleaseAt - .10f && !landed)
        {
            landed = true; Landing = Vector3.zero;
            if (s.fit != null) Landing = s.fit(Vector3.ClampMagnitude(new Vector3(miss.x, 0f, miss.z), .20f));
        }
        s.item.SetPositionAndRotation(path + miss * hold + Landing * settle, Level(itemTurn, s.destinationRotation, move));
    }
    private bool landed;
    /// <summary>Lo que se queda corto del sitio exacto al dejarlo en la mesa (0 casi siempre).</summary>
    public Vector3 Landing { get; private set; }
    /// <summary>Siempre horizontal: solo gira sobre sí mismo (un plato nunca se vuelca por el camino).</summary>
    private static Quaternion Level(Quaternion a, Quaternion b, float w)
    {
        float Yaw(Quaternion q) { Vector3 f = Vector3.ProjectOnPlane(q * Vector3.forward, Vector3.up); return f.sqrMagnitude > .001f ? Quaternion.LookRotation(f).eulerAngles.y : 0f; }
        Quaternion flat = Quaternion.AngleAxis(Mathf.LerpAngle(Yaw(a), Yaw(b), w), Vector3.up);
        return w < .15f ? Quaternion.Slerp(a, flat, w / .15f) : w > .85f ? Quaternion.Slerp(flat, b, (w - .85f) / .15f) : flat;
    }
    private Vector3 WantedWrist => right.primed ? wanted : RightWrist; private Vector3 wanted;

    // ───────────────────────── bandeja ─────────────────────────
    private float spinGoal, spinVelocity, overVelocity; private bool spinSet;
    private const float TuckSide = .188f;
    /// <summary>De la muñeca al centro del canto, con la bandeja bajo el brazo: el puño de la camisa de él abulta más.</summary>
    private float TuckGap => body.Right.fine ? .026f : .037f;
    private void PlaceTray(Scene s, Vector3 up)
    {
        var arm = body.Left; Quaternion hand = arm.hand.rotation; Vector3 F = body.Forward(arm, hand), P = body.Palm(arm, hand);
        // Del costado a la palma la bandeja gira con la mano y se desliza sobre ella; solo al final, ya arriba, se pone horizontal.
        float full = Smooth((loaded - .60f) / .40f), slide = Smooth(Mathf.Clamp01((loaded - .16f) / .84f));
        Vector3 ahead_ = Vector3.ProjectOnPlane(actor.forward, up).normalized;
        Vector3 center = Vector3.Lerp(body.Wrist(arm) + F * Mathf.Lerp(-.055f, .082f + TrayAhead, slide) + P * Mathf.Lerp(TuckGap, TrayLift + s.trayHalf.y, slide) - ahead_ * (.030f * (1f - slide)), body.Wrist(arm) + Vector3.ProjectOnPlane(F, up).normalized * (.082f + TrayAhead) + up * (TrayLift + s.trayHalf.y), full);
        Quaternion flat = Quaternion.LookRotation(ahead_, up) * Quaternion.AngleAxis(spin, Vector3.up);
        Vector3 ahead = Vector3.ProjectOnPlane(actor.forward, P).normalized;
        s.tray.SetPositionAndRotation(center, Quaternion.Slerp(Quaternion.LookRotation(ahead, P), flat, full));
    }

    // ───────────────────────── carta y cuenta ─────────────────────────
    private static float Depth(Scene s) => s.gesture == BistroBuilderWaiterGesture.DeliverMenu ? .146f : .081f;
    private static float Thick(Scene s) => s.gesture == BistroBuilderWaiterGesture.DeliverMenu ? .006f : .010f;

    private Pose CarryPose(Scene s, Vector3 forward, Vector3 side, Vector3 up)
    {
        var arm = body.Right; Vector3 shoulder = arm.upper.position;
        switch (s.gesture)
        {
            case BistroBuilderWaiterGesture.DeliverMenu:
            case BistroBuilderWaiterGesture.PresentBill:
            {
                Vector3 F = (forward - side * .42f + up * .62f).normalized, P = Vector3.ProjectOnPlane(up - forward * .4f, F).normalized;
                return new Pose(shoulder - up * .32f + forward * .235f - side * .06f, body.HandRotation(arm, F, P));
            }
            case BistroBuilderWaiterGesture.ClearTable:
            {
                Vector3 F = (forward * .8f - up * .55f - side * .15f).normalized;
                return new Pose(shoulder - up * .38f + forward * .24f - side * .02f, body.HandRotation(arm, F, -side - up * .3f));
            }
            default:
            {
                Vector3 F = (forward - side * .25f).normalized;
                return new Pose(shoulder - up * .32f + forward * .23f - side * .03f, body.HandRotation(arm, F, Vector3.Cross(F, up)));
            }
        }
    }

    private void Place(Scene s, ref Pose R, ref float wr, Vector3 forward, Vector3 side, Vector3 up)
    {
        float t = s.t; const float down = .40f; Pose home = R; Pose hold = CarryPose(s, forward, side, up);
        // La deja con el canto de delante primero y saca los dedos hacia atrás.
        Vector3 ahead = Vector3.ProjectOnPlane(s.spotRotation * Vector3.forward, up).normalized; if (Vector3.Dot(ahead, forward) < 0f) ahead = -ahead;
        Vector3 right_ = Vector3.Cross(up, ahead); float tilt = 11f; bool crowded = false;
        foreach (var o in s.obstacles) { Vector3 d = new Vector3(o.x, s.spot.y, o.y) - s.spot; if (Vector3.Dot(d, ahead) < 0f && Mathf.Abs(Vector3.Dot(d, right_)) < o.z + .075f) crowded = true; }
        if (crowded) tilt = 19f;   // hay vajilla por medio: entra por encima
        Vector3 F = Quaternion.AngleAxis(tilt, right_) * ahead, P = Vector3.Cross(F, right_);
        float reach = (s.gesture == BistroBuilderWaiterGesture.PresentBill ? .112f : .075f) + Depth(s); Vector3 center = s.spot + up * (Mathf.Sin(tilt * Mathf.Deg2Rad) * Depth(s) + Thick(s));
        Pose put = new Pose(center - F * reach - P * (.012f + Thick(s)), body.HandRotation(body.Right, F, P));
        if (t <= down + .03f)
        {
            float start = s.chained ? Phase(t, 0f, .14f) : 1f; Pose from = Mix(home, hold, start);
            float k = Phase(t, .02f, down); Vector3 over = put.p + up * .07f - F * .02f;
            R = new Pose(Bezier(from.p, Vector3.Lerp(from.p, over, .4f) + up * .03f, over, put.p, k), Quaternion.Slerp(from.r, put.r, Phase(t, .02f, down - .04f))); wr = 1f;
        }
        else
        {
            // primero saca los dedos de debajo, hacia atrás, y a la vez vuelve
            Vector3 slide = put.p - F * ((s.gesture == BistroBuilderWaiterGesture.Pickup ? .095f : .13f) * Phase(t, down + .02f, down + .22f)) + up * (crowded ? .11f * Phase(t, down + .03f, down + .16f) : -.006f * Phase(t, down + .02f, down + .10f));
            R = new Pose(Vector3.Lerp(slide, home.p, Phase(t, down + (s.gesture == BistroBuilderWaiterGesture.Pickup ? .09f : .14f), .94f)), Quaternion.Slerp(put.r, home.r, Phase(t, down + .16f, .92f))); wr = 1f - Phase(t, .66f, .95f);
        }
        body.SetFingers(body.Right, GripFor(s), BistroBuilderWaiterBody.Open, Phase(t, down + .01f, down + .07f));
        if (t > .60f) body.SetFingers(body.Right, BistroBuilderWaiterBody.Open, BistroBuilderWaiterBody.Relaxed, Phase(t, .60f, .85f));
    }

    // ───────────────────────── tableta y datáfono ─────────────────────────
    private void Device(Scene s, ref Pose L, ref float wl, ref Pose R, ref float wr, Vector3 forward, Vector3 side, Vector3 up, ref float lean, ref float yaw)
    {
        bool pay = s.gesture == BistroBuilderWaiterGesture.CollectPayment; float t = s.t;
        float draw = Phase(t, .02f, .15f), raise = Phase(t, .13f, .32f), lower = Phase(t, .80f, .97f), offer = pay ? Phase(t, .47f, .62f) * (1f - Phase(t, .78f, .92f)) : 0f;
        Pose home = L; Vector3 hip = body.Hips.position;
        // Lo saca del delantal, a la izquierda de la cintura.
        Pose pocket = new Pose(hip - side * (pay ? .225f : .215f) + up * .06f + forward * (pay ? .090f : .085f), body.HandRotation(body.Left, (-up * .92f + forward * .38f).normalized, side));
        Vector3 chest = (body.Left.upper.position + body.Right.upper.position) * .5f;
        Vector3 F = (forward * .62f + side * .72f + up * .12f).normalized;
        Vector3 n = Quaternion.AngleAxis(pay ? -26f : -48f, side) * up;   // pantalla hacia la cara
        Vector3 device = chest - up * .285f + forward * ((pay ? .315f : .30f) + (body.Right.fine ? .045f : .025f)) - side * .035f;   // más separado del cuerpo si el antebrazo rozaría la cintura
        if (pay)
        {
            Vector3 toDiner = s.hasDiner ? Vector3.ProjectOnPlane(s.diner - device, up).normalized : forward;
            float angle = Mathf.Clamp(Vector3.SignedAngle(forward, toDiner, up), -50f, 50f); toDiner = Quaternion.AngleAxis(angle, up) * forward;
            device += (toDiner * .15f - up * .055f) * offer; F = Vector3.Slerp(F, (toDiner * .9f + side * .25f).normalized, offer);
            n = Vector3.Slerp(n, (up * .92f + toDiner * .30f).normalized, offer); lean = 9f * offer; yaw = angle * .30f * offer;
        }
        F = Vector3.ProjectOnPlane(F, n).normalized; float thick = pay ? .025f : TabletHalf;
        Pose show = new Pose(device - F * .084f - n * (.017f + thick), body.HandRotation(body.Left, F, n));
        L = Mix(Mix(home, pocket, draw), show, raise, .03f);
        if (lower > 0f) L = Mix(show, Mix(pocket, home, Phase(t, .92f, 1f)), lower, .02f);
        wl = Mathf.Max(wl, draw * (1f - Phase(t, .93f, 1f)));
        var grip = body.Close(body.Left, pay ? "datafono" : "tableta", new BistroBuilderWaiterBody.Box { center = new Vector3(0f, .017f + thick, .084f), half = pay ? new Vector3(.095f, thick, .040f) : new Vector3(.100f, thick, .070f) }, 48f, 60f);
        body.SetFingers(body.Left, BistroBuilderWaiterBody.Relaxed, grip, draw * (1f - Phase(t, .93f, 1f)));

        // El índice derecho teclea.
        float from = pay ? .12f : .10f, tapUntil = pay ? .48f : .78f, rest = pay ? .68f : .99f;
        float come = Phase(t, from, from + .24f), leave = Phase(t, tapUntil, rest), w = come * (1f - leave);
        if (w > .0005f)
        {
            var arm = body.Right; Vector3 across = Vector3.Cross(n, Vector3.ProjectOnPlane(forward, n).normalized), top = Vector3.ProjectOnPlane(forward, n).normalized;
            // hoja de ruta: varios toques con pequeños saltos de un punto a otro
            float beats = (t - from - .20f) * s.seconds * 4.2f, beat = Mathf.Floor(beats), f = beats - beat;
            Vector2 Spot(float i) { float a = Mathf.Repeat(Mathf.Sin(i * 12.99f + 3f) * 43758.5f, 1f), b = Mathf.Repeat(Mathf.Sin(i * 78.2f + 1f) * 24634.6f, 1f); return new Vector2((a - .5f) * (pay ? .044f : .070f), (b - .5f) * (pay ? .070f : .100f) - (pay ? .035f : 0f)); }
            Vector2 at = Vector2.Lerp(Spot(beat), Spot(beat + 1f), Phase(f, .15f, .75f)); float lift = .003f + .016f * Mathf.Sin(Mathf.Clamp01((f - .1f) / .75f) * Mathf.PI) + (1f - come) * .06f + leave * .05f;
            Vector3 touch = device + n * (thick + lift) + across * at.x + top * at.y;
            Vector3 point = (forward * .52f - side * .50f - n * .72f).normalized, palm = Vector3.ProjectOnPlane(-n - side * .55f, point).normalized;
            Quaternion hand = body.HandRotation(arm, point, palm);
            Pose tap = new Pose(touch - hand * IndexTip(arm), hand); wr = w; R = Mix(R, tap, w, .02f);
            body.SetFingers(arm, BistroBuilderWaiterBody.Relaxed, arm.mitten != null ? BistroBuilderWaiterBody.Open : BistroBuilderWaiterBody.PointIndex, Phase(t, from + .04f, from + .16f) * (1f - Phase(t, tapUntil, tapUntil + .08f)));
        }
        propShown = Phase(t, .10f, .14f) * (1f - Phase(t, .935f, .965f));
    }

    private Vector3? indexTip;
    private Vector3 IndexTip(BistroBuilderWaiterBody.Arm arm)
    {
        if (indexTip.HasValue) return indexTip.Value;
        if (arm.mitten != null) { indexTip = arm.palmForward * .182f + arm.palmNormal * .022f; return indexTip.Value; }
        if (arm.fingers.Length < 5) { indexTip = arm.palmForward * .17f; return indexTip.Value; }
        var keep = BistroBuilderWaiterBody.PointIndex; var finger = arm.fingers[1]; var saved = new Quaternion[3];
        for (int i = 0; i < 3; i++) { saved[i] = finger.bone[i].localRotation; finger.bone[i].localRotation = finger.rest[i] * Quaternion.AngleAxis(keep.angle[1, i], finger.axis[i]); }
        Vector3 tip = finger.tip.position + (finger.tip.position - finger.bone[2].position).normalized * .004f;
        indexTip = Quaternion.Inverse(arm.hand.rotation) * (tip - arm.hand.position);
        for (int i = 0; i < 3; i++) finger.bone[i].localRotation = saved[i];
        return indexTip.Value;
    }

    // ───────────────────────── servir agua y vino ─────────────────────────
    private void Pour(Scene s, ref Pose R, ref float wr, Vector3 forward, Vector3 side, Vector3 up, ref Vector3? pole, float dt)
    {
        float t = s.t; bool wineBottle = s.gesture == BistroBuilderWaiterGesture.PourWine; Pose home = R, hold = CarryPose(s, forward, side, up);
        // Se vierte girando el antebrazo hacia dentro, con la muñeca recta: la boca queda sobre el vaso.
        float tip = Phase(t, .26f, .42f) * (1f - Phase(t, .66f, .80f)), most = wineBottle ? 104f : 62f, little = wineBottle ? 62f : 24f;
        float angle = Mathf.Lerp(little * Phase(t, .10f, .30f) * (1f - Phase(t, .72f, .88f)), most, tip);
        Vector3 rim = s.glass + up * (s.glassHeight + (wineBottle ? .035f : .045f) + (1f - tip) * .05f);
        Vector3 F = Heading(body.Right, rim + side * .15f, forward, side, 35f, 20f, out float slope); Vector3 P = Vector3.Cross(F, up);
        F = Quaternion.AngleAxis(Mathf.Clamp(slope, -14f, 12f), P) * F; P = Vector3.Cross(F, Vector3.ProjectOnPlane(up, F).normalized).normalized;
        Quaternion hand = body.HandRotation(body.Right, F, Quaternion.AngleAxis(angle, F) * P);
        Pose pour = new Pose(rim - hand * Mouth(wineBottle), hand);
        float go = Phase(t, .02f, .30f), back = Phase(t, .72f, .95f);
        Pose start = Mix(home, hold, s.chained ? Phase(t, 0f, .12f) : 1f);
        R = Mix(start, pour, go, .03f); if (back > 0f) R = Mix(pour, hold, back, .03f);
        wr = 1f;
        // el codo se levanta un poco al volcar
        pole = Vector3.Slerp((Vector3.down * .80f + side * .34f - forward * .30f).normalized, (Vector3.down * .45f + side * .85f - forward * .20f).normalized, Mathf.InverseLerp(20f, 100f, angle));
        body.SetFingers(body.Right, GripFor(s), GripFor(s), 1f); shownIn = Mathf.MoveTowards(shownIn, approach > .78f ? 1f : 0f, dt / .13f); propShown = shownIn * (1f - Phase(t, .95f, .995f));   // si no la traía andando, aparece cuando la mano ya está por delante del cuerpo
    }

    /// <summary>Boca de la jarra o la botella vista desde la muñeca (en el espacio de la mano).</summary>
    private Vector3 Mouth(bool bottle)
    {
        var arm = body.Right; Vector3 f = arm.palmForward, p = arm.palmNormal, t = Vector3.Cross(p, f);
        return bottle ? f * Grasp + p * (.016f + .037f) + t * (.15f + .035f) : f * .088f + p * (.024f + .165f) + t * .105f;
    }

    // ───────────────────────── limpiar ─────────────────────────
    /// <summary>De la muñeca al centro del paño. La mano de ella es más larga: el paño va algo más adelante para que no asomen las puntas de los dedos.</summary>
    private float ClothAhead => body.Right.fine ? .118f : .088f;
    private void Wipe(Scene s, ref Pose R, ref float wr, Vector3 forward, Vector3 side, Vector3 up, float dt)
    {
        float t = s.t; Pose home = R, hold = CarryPose(s, forward, side, up);
        // Dos pasadas en eses: la primera por delante y entre los platos; la segunda, por toda la mesa.
        float u = Mathf.Clamp01((t - .10f) / .80f), second = Phase(u, .46f, .56f);
        float swing = Mathf.Sin(u * Mathf.PI * 2f * 3f + .6f), depth = second <= 0f ? Mathf.Lerp(.11f, .20f, Phase(u, 0f, .42f)) : Mathf.Lerp(.24f, .12f, Phase(u, .52f, 1f));
        float width = Mathf.Min(.20f, s.wipeWidth * .5f - .11f);
        Vector3 at = s.wipeEdge + s.wipeForward * Mathf.Min(depth, s.wipeDepth - .10f) + s.wipeRight * (swing * width + .03f);
        for (int pass = 0; pass < 3; pass++)
            foreach (var o in s.obstacles)
            {
                float there = Mathf.Clamp01(o.w / .35f);   // un plato que se desvanece sigue estorbando hasta que casi no se ve
                Vector2 d = new Vector2(at.x - o.x, at.z - o.y); float room = (o.z + .112f) * there;
                // tampoco pasa la mano ni la muñeca por encima de un vaso: se corre de lado
                Vector3 wristAt = at - s.wipeForward * (ClothAhead + .042f); Vector2 h = new Vector2(wristAt.x - o.x, wristAt.z - o.y); float hand = (o.z + .055f) * there;
                if (h.magnitude < hand)
                {
                    Vector2 r = new Vector2(s.wipeRight.x, s.wipeRight.z); float across = Vector2.Dot(h, r), rest = (h - r * across).magnitude, wide = Mathf.Sqrt(Mathf.Max(0f, hand * hand - rest * rest));
                    float move = (across >= 0f ? wide : -wide) - across; at += s.wipeRight * move; d += r * move;
                }
                if (d.magnitude < room) { if (d.sqrMagnitude < 1e-6f) d = -new Vector2(s.wipeForward.x, s.wipeForward.z); d = d.normalized * room; at.x = o.x + d.x; at.z = o.y + d.y; }
            }
        // nunca fuera del tablero por delante
        float inside = Vector3.Dot(at - s.wipeEdge, s.wipeForward); if (inside < .085f) at += s.wipeForward * (.085f - inside);
        at.y = s.surfaceY;
        cloth = clothPrimed && t > .02f ? Vector3.Lerp(cloth, at, 1f - Mathf.Exp(-14f * dt)) : at; clothPrimed = true; at = cloth;
        Vector3 F = Heading(body.Right, at, forward, side, 45f, 25f, out _); Vector3 right_ = Vector3.Cross(up, F);
        F = Quaternion.AngleAxis(body.Right.fine ? 10f : 20f, right_) * F; Vector3 P = -Vector3.Cross(F, right_);
        Pose wipe = new Pose(at + up * (.031f + .020f) - F * (ClothAhead + .006f), body.HandRotation(body.Right, F, P));
        float down = Phase(t, .0f, .12f), leave = Phase(t, .90f, 1f);
        Pose start = Mix(home, hold, s.chained ? Phase(t, 0f, .08f) : 1f);
        R = Mix(start, wipe, down, .02f); if (leave > 0f) R = Mix(wipe, hold, leave, .03f);
        wr = 1f; body.SetFingers(body.Right, GripFor(s), GripFor(s), 1f); propShown = 1f - Phase(t, .95f, .995f);
    }

    // ───────────────────────── objeto en la mano ─────────────────────────
    private void PlaceProp(Scene s, Vector3 up, float dt)
    {
        bool rightHand = RightHanded(s.gesture); var arm = rightHand ? body.Right : body.Left;
        Quaternion hand = arm.hand.rotation; Vector3 o = body.Wrist(arm), F = body.Forward(arm, hand), P = body.Palm(arm, hand), T = body.Thumb(arm, hand);
        Vector3 at; Quaternion turn;
        switch (s.gesture)
        {
            case BistroBuilderWaiterGesture.DeliverMenu: at = o + F * (.075f + .146f) + P * .018f; turn = Quaternion.LookRotation(-T, F); break;      // X (canto fino) hacia la palma, Y = alto de página
            case BistroBuilderWaiterGesture.PresentBill: at = o + F * (.112f + .081f) + P * .022f; turn = Quaternion.LookRotation(F, P); break;
            case BistroBuilderWaiterGesture.PourWater: at = o + F * .088f + P * (.024f + .080f); turn = Quaternion.LookRotation(-P, T); break;          // asa en +Z, pico en -Z
            case BistroBuilderWaiterGesture.PourWine: at = o + F * Grasp + P * (.016f + .037f) + T * .035f; turn = Quaternion.LookRotation(F, T); break;
            case BistroBuilderWaiterGesture.ClearTable: at = o + F * ClothAhead + P * (.022f + .0155f); turn = Quaternion.LookRotation(F, -P); break;
            default:
            {
                float thick = s.gesture == BistroBuilderWaiterGesture.CollectPayment ? .025f : TabletHalf;
                at = o + F * .084f + P * (.017f + thick); Vector3 top = Vector3.ProjectOnPlane(actor.forward, P); turn = Quaternion.LookRotation(top.sqrMagnitude > .01f ? top : F, P); break;
            }
        }
        if (s.gesture == BistroBuilderWaiterGesture.ClearTable && s.active)
        {
            float flat = Phase(s.t, .06f, .13f) * (1f - Phase(s.t, .90f, .95f));
            Vector3 ahead = Vector3.ProjectOnPlane(F, up).normalized; at = Vector3.Lerp(at, new Vector3(at.x, s.surfaceY + .0165f, at.z), flat); turn = Quaternion.Slerp(turn, Quaternion.LookRotation(ahead, up), flat);
        }
        if (s.approaching) shownIn = propShown = Mathf.MoveTowards(propShown, approach > .7f ? 1f : 0f, dt / .18f);
        else if (s.gesture == BistroBuilderWaiterGesture.DeliverMenu || s.gesture == BistroBuilderWaiterGesture.PresentBill) { shownIn = Mathf.MoveTowards(shownIn, approach > .70f ? 1f : 0f, dt / .13f); propShown = shownIn; }
        BistroBuilderWaiterServiceProps.PreservePropSize(s.prop); s.prop.localScale *= Mathf.Clamp(propShown, .02f, 1f);
        s.prop.SetPositionAndRotation(at, turn);
    }
    public void ForgetProp() { propShown = shownIn = 0f; clothPrimed = false; }
}
