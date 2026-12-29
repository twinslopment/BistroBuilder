using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Naturalidad del cuerpo por encima de cualquier animación:
/// 1) al cambiar de gesto el cuerpo sigue desde la postura exacta que llevaba (sin pasar por la de reposo ni fundir dos posturas);
/// 2) respiración, reparto del peso y pequeñas miradas, para que nada quede congelado;
/// 3) la cabeza acompaña a lo que atiende (cliente, tablet, vaso), con retraso y sin giros bruscos.
/// 4) los pies se quedan clavados en el suelo mientras está de pie y, si el cuerpo se desplaza, da pasos de verdad (IK de pierna
///    con la rodilla siempre hacia delante) en vez de patinar;
/// 5) arrastre: tronco y brazos van un poco por detrás al arrancar, frenar y girar, y la cabeza se adelanta al giro.
/// Se aplica antes de colocar manos y objetos, así que los agarres siguen siendo exactos.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(60)]
public sealed class BistroBuilderWaiterFluidMotion : MonoBehaviour
{
    private sealed class Joint { public Transform bone; public Quaternion raw, shown, offset = Quaternion.identity; }
    private readonly List<Joint> joints = new List<Joint>();
    private Animator animator;
    private Transform hips, spine, chest, neck, head;
    private Vector3 hipsRaw, hipsShown, hipsOffset;
    private float blendStarted = -10f, blendSeconds = .38f, armedUntil = -1f, seed;
    private bool primed;
    private Vector3? gaze; private Vector2 gazeAngles, gazeVelocity;
    private sealed class Foot { public Transform upper, lower, foot; public Vector3 planted, from; public Quaternion plantedRotation, fromRotation; public float step = -1f; public Vector3 animated; public Quaternion animatedRotation; public bool locked; public Vector3 lockAt, slip; public float lastForward; public Quaternion flat = Quaternion.identity; public bool hasFlat; }
    private Foot leftFoot, rightFoot;
    private float plantWeight;
    private Transform leftArm, rightArm;
    private Vector3 lastPosition, velocity, acceleration, lagVelocity, lag;
    private float lastYaw, yawRate, turnLag, turnLagVelocity;
    private BistroBuilderWaiterMocap mocap;
    /// <summary>Brazos con su largo corregido: hay que reponerlo antes de usar la postura.</summary>
    public BistroBuilderWaiterBody Body { get; set; }
    /// <summary>En un gesto propio (el controlador no aporta la captura de estar de pie) y cuánto alarga el brazo.</summary>
    public bool InGesture { get; set; }
    public float Reach { get; set; }
    /// <summary>Manda el controlador (de pie o andando con la captura) y no un gesto propio.</summary>
    public System.Func<bool> ControllerDriven;
    private float gestureWeight, shownReach;
    /// <summary>Lo que avanza de verdad el cuerpo (m/s), con el acercamiento a la mesa incluido.</summary>
    public float Speed => velocity.magnitude;
    /// <summary>Si está andando manda la animación de andar; parado, los pies se plantan.</summary>
    public bool Walking { get; set; }
    public bool CarryingTray { get; set; }
    /// <summary>1 de pie o andando; menos durante los gestos de precisión.</summary>
    public float Liveliness { get; set; } = 1f;
    private float shownLiveliness = 1f;

    public void Configure(Animator source)
    {
        animator = source; joints.Clear(); primed = false;
        if (animator == null || !animator.isHuman) return;
        for (var b = HumanBodyBones.Hips; b < HumanBodyBones.LastBone; b++)
        {
            var bone = animator.GetBoneTransform(b);
            if (bone != null) joints.Add(new Joint { bone = bone });
        }
        hips = animator.GetBoneTransform(HumanBodyBones.Hips); spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest); neck = animator.GetBoneTransform(HumanBodyBones.Neck); head = animator.GetBoneTransform(HumanBodyBones.Head);
        leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm); rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        Foot Make(HumanBodyBones u, HumanBodyBones l, HumanBodyBones f) => new Foot { upper = animator.GetBoneTransform(u), lower = animator.GetBoneTransform(l), foot = animator.GetBoneTransform(f) };
        leftFoot = Make(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
        rightFoot = Make(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
        lastPosition = animator.transform.position; lastYaw = animator.transform.eulerAngles.y;
        mocap = new BistroBuilderWaiterMocap(animator); gait = new BistroBuilderWaiterGait(animator);
        canJump = animator.runtimeAnimatorController != null && animator.HasState(0, WalkState);
        seed = Mathf.Abs(GetInstanceID() % 977) * .37f;
    }

    /// <summary>Va a cambiar la animación: en cuanto salte la postura, se reparte el salto en el tiempo indicado.</summary>
    public void Bridge(float seconds) { armedUntil = BistroBuilderWaiterClock.Now + .45f; blendSeconds = Mathf.Max(.05f, seconds); }
    public void LookAt(Vector3? worldPoint) { gaze = worldPoint; }

    private void LateUpdate()
    {
        if (animator == null || joints.Count == 0) return;
        float now = BistroBuilderWaiterClock.Now, dt = Mathf.Min(Time.deltaTime, .1f);
        if (Body != null && Body.Ready) Body.KeepLengths();
        if (mocap != null && ControllerDriven != null && ControllerDriven()) mocap.FixArms();
        if (primed && now < armedUntil)
        {
            float jump = hips != null ? Vector3.Distance(hips.localPosition, hipsRaw) * 300f : 0f;
            for (int i = 0; i < joints.Count; i++) jump = Mathf.Max(jump, Quaternion.Angle(joints[i].bone.localRotation, joints[i].raw));
            if (jump > 10f)
            {
                for (int i = 0; i < joints.Count; i++) joints[i].offset = joints[i].shown * Quaternion.Inverse(joints[i].bone.localRotation);
                if (hips != null) hipsOffset = hipsShown - hips.localPosition;
                blendStarted = now; armedUntil = -1f;
            }
        }
        float s = Mathf.Clamp01((now - blendStarted) / blendSeconds);
        float keep = 1f - s * s * s * (10f + s * (-15f + 6f * s));
        for (int i = 0; i < joints.Count; i++)
        {
            var j = joints[i];
            j.raw = j.bone.localRotation;
            if (keep > .0005f) j.bone.localRotation = Quaternion.Slerp(Quaternion.identity, j.offset, keep) * j.raw;
            j.shown = j.bone.localRotation;
        }
        if (hips != null)
        {
            hipsRaw = hips.localPosition;
            if (keep > .0005f) hips.localPosition = hipsRaw + hipsOffset * keep;
            hipsShown = hips.localPosition;
        }
        primed = true;
        StandTall(dt);
        FollowThrough(dt);
        Live(dt);
        Gaze(dt);
        PlantFeet(dt);
        gait?.Toes();
    }

    /// <summary>Gestos en los que no hace falta agacharse: se inclina el tronco y las rodillas quedan casi rectas.</summary>
    public bool KeepsTall { get; set; }
    /// <summary>Largo del paso respecto al de la animación: 1 a su velocidad, menos al arrancar, frenar o ceder el paso.</summary>
    public float Stride { get; set; } = 1f;
    private float standing, raise, stride = 1f, gather, tall;
    private static readonly int WalkState = Animator.StringToHash("MocapWalk");
    private BistroBuilderWaiterGait gait; private bool canJump; private float hold;
    /// <summary>Andar propio (cadera, piernas y braceo) por encima de la captura.</summary>
    public BistroBuilderWaiterGait Gait => gait;
    /// <summary>Altura del suelo que pisa.</summary>
    public float Floor { get; set; } = float.NaN;
    private float ClipPhase()
    {
        if (animator.runtimeAnimatorController == null) return -1f;
        var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        return state.shortNameHash == WalkState ? Mathf.Repeat(state.normalizedTime, 1f) : -1f;
    }
    private void StandTall(float dt)
    {
        if (hips == null || leftFoot == null || leftFoot.foot == null || rightFoot.foot == null) return;
        leftFoot.animated = leftFoot.foot.position; rightFoot.animated = rightFoot.foot.position;
        leftFoot.animatedRotation = leftFoot.foot.rotation; rightFoot.animatedRotation = rightFoot.foot.rotation;
        float height = hips.position.y - Mathf.Min(leftFoot.animated.y, rightFoot.animated.y);
        standing = Mathf.Max(standing - dt * .002f, height);
        float wanted = KeepsTall && !Walking ? Mathf.Clamp(standing * 1.0f - height, 0f, .16f) : 0f;
        raise = Mathf.Lerp(raise, wanted, 1f - Mathf.Exp(-14f * dt));
        hips.position += Vector3.up * (raise * plantWeight);
        if (gait != null && !float.IsNaN(Floor))
        {
            float phase = ClipPhase();
            if (!Walking && plantWeight >= 1f && gait.Weight <= 0f && Speed < .05f && phase < 0f && (hold <= 0f || !gait.Ready) && (ControllerDriven == null || ControllerDriven())) gait.Learn(dt);
            hold = Mathf.MoveTowards(hold, phase >= 0f && gait.Ready ? 1f : 0f, dt / (phase >= 0f ? .12f : .30f));
            if (hold > 0f && gait.Weight < 1f)
            {
                gait.Stand(hold, Floor);
                leftFoot.animated = Vector3.Lerp(leftFoot.animated, gait.Left.rest, hold); leftFoot.animatedRotation = Quaternion.Slerp(leftFoot.animatedRotation, gait.Left.restRotation, hold);
                rightFoot.animated = Vector3.Lerp(rightFoot.animated, gait.Right.rest, hold); rightFoot.animatedRotation = Quaternion.Slerp(rightFoot.animatedRotation, gait.Right.restRotation, hold);
            }
            gait.Update(Walking, Mathf.Min(Speed, 2.2f), Floor, phase, dt);
            if (gait.JustStarted && canJump && phase < 0f) animator.CrossFadeInFixedTime(WalkState, .20f, 0, Mathf.Repeat(gait.Phase + BistroBuilderWaiterGait.ClipLeftStrike, 1f) * .8667f);
            if (gait.Weight > 0f)
            {
                float w = gait.Weight;
                leftFoot.animated = Vector3.Lerp(leftFoot.animated, gait.Left.target, w); leftFoot.animatedRotation = Quaternion.Slerp(leftFoot.animatedRotation, gait.Left.rotation, w);
                rightFoot.animated = Vector3.Lerp(rightFoot.animated, gait.Right.target, w); rightFoot.animatedRotation = Quaternion.Slerp(rightFoot.animatedRotation, gait.Right.rotation, w);
                gather = tall = 0f; stride = 1f; return;
            }
        }
        // Pasos cortos: los pies se recogen hacia debajo del cuerpo y la cadera sube lo que baja en una zancada abierta.
        stride = Mathf.Lerp(stride, Walking ? Mathf.Max(.10f, Stride) : 1f, 1f - Mathf.Exp(-9f * dt));
        gather = Mathf.Lerp(gather, Walking ? 1f - stride : 0f, 1f - Mathf.Exp(-12f * dt));
        if (gather > .02f)
        {
            Transform a = animator.transform; float ground = Mathf.Min(leftFoot.animated.y, rightFoot.animated.y);
            hips.position += Vector3.up * (gather * Mathf.Clamp(standing * .985f - height, 0f, .06f));
            foreach (var f in new[] { leftFoot, rightFoot })
            {
                Vector3 local = f.animated - a.position; float along = Vector3.Dot(local, a.forward);
                f.animated += a.forward * (-along * gather * .92f); f.animated.y = Mathf.Lerp(f.animated.y, ground, gather * .6f);
                f.animatedRotation = Quaternion.Slerp(f.animatedRotation, Flat(f), gather * .7f);
            }
        }
        // Andar erguido: la captura camina con las rodillas dobladas y parece una zancada; la cadera sube hasta casi estirar la pierna que más lejos queda.
        float room = 0f;
        if (Walking && leftFoot.lower != null && rightFoot.lower != null) room = Mathf.Clamp(Mathf.Min(LegRoom(leftFoot), LegRoom(rightFoot)) * .8f, 0f, .05f);
        tall = Mathf.Lerp(tall, room, 1f - Mathf.Exp(-(room < tall ? 22f : 9f) * dt));
        if (tall > .001f) hips.position += Vector3.up * tall;
    }

    /// <summary>Cuánto puede subir la cadera antes de que esa pierna quede estirada.</summary>
    private static float LegRoom(Foot f)
    {
        float length = (Vector3.Distance(f.upper.position, f.lower.position) + Vector3.Distance(f.lower.position, f.foot.position)) * .985f;
        Vector3 d = f.animated - f.upper.position; float flat = d.x * d.x + d.z * d.z;
        return Mathf.Sqrt(Mathf.Max(0f, length * length - flat)) + d.y;
    }

    /// <summary>El pie apoyado plano, mirando al frente (medido de pie).</summary>
    private Quaternion Flat(Foot f) => f.hasFlat ? animator.transform.rotation * f.flat : f.animatedRotation;

    private void FollowThrough(float dt)
    {
        Transform a = animator.transform; dt = Mathf.Max(dt, .001f);
        Vector3 v = (a.position - lastPosition) / dt; v.y = 0f; lastPosition = a.position;
        if (v.magnitude > 4f) v = velocity;   // recolocación, no movimiento
        Vector3 before = velocity; velocity = Vector3.Lerp(velocity, v, 1f - Mathf.Exp(-9f * dt));
        acceleration = Vector3.Lerp(acceleration, (velocity - before) / dt, 1f - Mathf.Exp(-8f * dt));
        float yaw = a.eulerAngles.y; yawRate = Mathf.Lerp(yawRate, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -300f, 300f), 1f - Mathf.Exp(-9f * dt)); lastYaw = yaw;
        lag = Vector3.SmoothDamp(lag, Vector3.ClampMagnitude(acceleration * 2.2f, 5f), ref lagVelocity, .16f, 60f, dt);
        turnLag = Mathf.SmoothDamp(turnLag, yawRate * .035f, ref turnLagVelocity, .14f, 90f, dt);
        float back = -Vector3.Dot(lag, a.forward), side = Vector3.Dot(lag, a.right);
        if (spine != null) spine.rotation = Quaternion.AngleAxis(back, a.right) * Quaternion.AngleAxis(side, a.forward) * Quaternion.AngleAxis(-turnLag * .5f, a.up) * spine.rotation;
        if (chest != null) chest.rotation = Quaternion.AngleAxis(-turnLag * .6f, a.up) * chest.rotation;
        if (head != null) head.rotation = Quaternion.AngleAxis(turnLag * 2.2f, a.up) * Quaternion.AngleAxis(-back * .7f, a.right) * head.rotation;
        Quaternion swing = Quaternion.AngleAxis(-back * 1.3f, a.right) * Quaternion.AngleAxis(-turnLag * .5f, a.up);
        if (rightArm != null) rightArm.rotation = swing * rightArm.rotation;
        if (leftArm != null && !CarryingTray) leftArm.rotation = swing * leftArm.rotation;
    }

    private void PlantFeet(float dt)
    {
        if (leftFoot == null || leftFoot.foot == null || rightFoot.foot == null || leftFoot.lower == null || rightFoot.lower == null) return;
        plantWeight = Mathf.MoveTowards(plantWeight, Walking ? 0f : 1f, dt / (Walking ? .12f : .18f));
        if (plantWeight <= 0f)
        {
            if (gait != null && gait.Weight > 0f)
                foreach (var f in new[] { leftFoot, rightFoot }) { f.slip = Vector3.zero; f.locked = false; Solve(f, BistroBuilderWaiterObstacles.PushFoot(f.animated, .07f), f.animatedRotation); }
            else { Lock(leftFoot, rightFoot, dt); Lock(rightFoot, leftFoot, dt); }
            Reset(leftFoot); Reset(rightFoot); return;
        }
        leftFoot.locked = rightFoot.locked = false; leftFoot.slip = rightFoot.slip = Vector3.zero;
        // Empieza el pie que más lejos queda; nunca los dos a la vez.
        Foot first = Gap(leftFoot) >= Gap(rightFoot) ? leftFoot : rightFoot, second = first == leftFoot ? rightFoot : leftFoot;
        Tick(first, second, dt); Tick(second, first, dt);
        if (plantWeight >= 1f && !InGesture)
            foreach (var f in new[] { leftFoot, rightFoot }) { f.flat = Quaternion.Inverse(animator.transform.rotation) * f.animatedRotation; f.hasFlat = true; }
    }

    /// <summary>Andando: el pie que pisa se queda clavado donde ha pisado hasta que se levanta, y la diferencia se va en el aire.</summary>
    private void Lock(Foot f, Foot other, float dt)
    {
        Transform a = animator.transform; float ahead = Vector3.Dot(f.animated - a.position, a.forward), moving = (ahead - f.lastForward) / Mathf.Max(.001f, dt); f.lastForward = ahead;
        bool low = f.animated.y < other.animated.y + (f.locked ? .035f : .012f), back = moving < (f.locked ? .15f : -.15f);
        if (low && back)
        {
            if (!f.locked) { f.locked = true; f.lockAt = f.animated + f.slip; }
            Vector3 d = f.lockAt - f.animated; d.y = 0f;
            if (d.magnitude > .11f) { d = d.normalized * .11f; f.lockAt = f.animated + d; }
            f.slip = d;
        }
        else { f.locked = false; f.slip *= Mathf.Exp(-9f * dt); }
        Vector3 free = BistroBuilderWaiterObstacles.PushFoot(f.animated + f.slip, .07f);
        if ((free - f.animated).sqrMagnitude > 1e-6f || gather > .02f || tall > .001f) Solve(f, free, f.animatedRotation);
    }

    private static void Reset(Foot f) { f.planted = f.animated + f.slip; f.plantedRotation = f.animatedRotation; f.step = -1f; }
    private static float Gap(Foot f)
    {
        Vector3 d = f.animated - f.planted; d.y = 0f;
        return d.magnitude + Quaternion.Angle(f.animatedRotation, f.plantedRotation) * .0035f;
    }

    private void Tick(Foot f, Foot other, float dt)
    {
        Vector3 animated = f.animated; Quaternion animatedRotation = f.animatedRotation;
        if (f.step < 0f && other.step < 0f && Gap(f) > .11f) { f.step = 0f; f.from = f.planted; f.fromRotation = f.plantedRotation; }
        Vector3 target = f.planted; Quaternion rotation = f.plantedRotation;
        if (f.step >= 0f)
        {
            f.step = Mathf.Min(1f, f.step + dt / .27f);
            float s = Mathf.SmoothStep(0f, 1f, f.step);
            target = Vector3.Lerp(f.from, animated, s); rotation = Quaternion.Slerp(f.fromRotation, animatedRotation, s);
            f.planted = target; f.plantedRotation = rotation;
            if (f.step >= 1f) f.step = -1f;
        }
        target.y = animated.y + (f.step >= 0f ? Mathf.Sin(f.step * Mathf.PI) * .045f : 0f);
        Solve(f, BistroBuilderWaiterObstacles.PushFoot(Vector3.Lerp(animated, target, plantWeight), .07f), Quaternion.Slerp(animatedRotation, rotation, plantWeight));
    }

    /// <summary>IK de pierna de dos huesos; el polo es el propio plano de la rodilla animada, orientado hacia delante.</summary>
    private void Solve(Foot f, Vector3 target, Quaternion rotation)
    {
        float a = Vector3.Distance(f.upper.position, f.lower.position), b = Vector3.Distance(f.lower.position, f.foot.position);
        Vector3 delta = target - f.upper.position, direction = delta.normalized;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .001f, (a + b) * .9995f);
        Vector3 pole = animator.transform.forward + Vector3.ProjectOnPlane(f.lower.position - (f.upper.position + f.foot.position) * .5f, Vector3.up) * 4f;
        Vector3 bend = Vector3.ProjectOnPlane(pole, direction).normalized;
        float along = (a * a - b * b + distance * distance) / (2f * distance);
        Vector3 knee = f.upper.position + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        f.upper.rotation = Quaternion.FromToRotation(f.lower.position - f.upper.position, knee - f.upper.position) * f.upper.rotation;
        f.lower.rotation = Quaternion.FromToRotation(f.foot.position - f.lower.position, target - f.lower.position) * f.lower.rotation;
        f.foot.rotation = rotation;
    }

    private float Noise(float speed, float channel) => Mathf.PerlinNoise(seed + Time.time * speed, channel * 7.3f + seed) * 2f - 1f;

    private void Live(float dt)
    {
        shownLiveliness = Mathf.MoveTowards(shownLiveliness, Liveliness, dt * 3f);
        float k = shownLiveliness; Transform a = animator.transform;
        if (mocap != null && mocap.Ready)
        {
            gestureWeight = Mathf.MoveTowards(gestureWeight, InGesture && !Walking ? 1f : 0f, dt * 4f);
            shownReach = Mathf.Lerp(shownReach, Reach, 1f - Mathf.Exp(-16f * dt));
            mocap.AddIdle(a, Time.time + seed, gestureWeight);
            mocap.AddReach(a, shownReach, .35f);
            k *= .55f;   // la captura ya respira y reparte el peso
        }
        float breath = Mathf.Sin((Time.time + seed) * 1.55f);
        if (spine != null) spine.rotation = Quaternion.AngleAxis(Noise(.23f, 1f) * 1.6f * k, a.forward) * Quaternion.AngleAxis((breath * .35f + Noise(.19f, 2f) * 1.0f) * k, a.right) * spine.rotation;
        if (chest != null) chest.rotation = Quaternion.AngleAxis(Noise(.17f, 3f) * 2.0f * k, a.up) * Quaternion.AngleAxis(-breath * .9f * Mathf.Max(.5f, k), a.right) * chest.rotation;
    }

    private float AnimatedPitch(Transform a)
    {
        // Eje cuello-coronilla: de pie apunta hacia arriba; al agacharse, hacia delante.
        Vector3 up = neck != null ? head.position - neck.position : head.up;
        Vector3 local = Quaternion.Inverse(a.rotation) * up;
        return Mathf.Clamp(Mathf.Atan2(local.z, Mathf.Max(.01f, local.y)) * Mathf.Rad2Deg - 15f, -20f, 60f);
    }

    private void Gaze(float dt)
    {
        if (head == null) return;
        Transform a = animator.transform;
        Vector2 wanted = new Vector2(Noise(.13f, 5f) * 9f, Noise(.11f, 6f) * 3.5f) * shownLiveliness;
        if (gaze.HasValue)
        {
            Vector3 local = Quaternion.Inverse(a.rotation) * (gaze.Value - head.position);
            float yaw = Mathf.Atan2(local.x, Mathf.Max(.05f, local.z)) * Mathf.Rad2Deg, pitch = Mathf.Atan2(-local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
            // La animación ya inclina el tronco y la cabeza: se descuenta esa inclinación.
            wanted += new Vector2(Mathf.Clamp(yaw, -55f, 55f), Mathf.Clamp(pitch - AnimatedPitch(a), -22f, 22f));
        }
        gazeAngles.x = Mathf.SmoothDampAngle(gazeAngles.x, wanted.x, ref gazeVelocity.x, .20f, 240f, dt);
        gazeAngles.y = Mathf.SmoothDampAngle(gazeAngles.y, wanted.y, ref gazeVelocity.y, .20f, 160f, dt);
        Quaternion Turn(float share) => Quaternion.AngleAxis(gazeAngles.x * share, a.up) * Quaternion.AngleAxis(gazeAngles.y * share, a.right);
        if (chest != null && gaze.HasValue) chest.rotation = Quaternion.AngleAxis(gazeAngles.x * .12f, a.up) * chest.rotation;
        if (neck != null) neck.rotation = Turn(.35f) * neck.rotation;
        head.rotation = Turn(neck != null ? .5f : .85f) * head.rotation;
    }
}
