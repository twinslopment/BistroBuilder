using System.Collections.Generic;
using UnityEngine;

/// <summary>Final visual contact pass: articulated bind-space fingers and evaluated skin support.
/// It changes only presentation bones and props; gameplay and navigation keep their authorities.</summary>
public sealed class BistroBuilderWaiterHandContact
{
    public enum Shape { Relaxed, Tray, Device, Point, Plate, Glass, Authored }
    private sealed class Joint
    {
        public Transform bone;
        public Vector3 position, axis;
        public Quaternion rotation;
        public bool left;
        public int finger, segment;
        public float angle;
        public float velocity;
    }
    private struct Sample { public Vector3 point; public BoneWeight weights; public bool left, index, hand; public int finger, id; }
    private readonly List<Joint> joints = new List<Joint>();
    private readonly List<Sample> samples = new List<Sample>();
    private Transform left, right, actor;
    private Transform[] skinBones;
    private Matrix4x4[] bind, matrices;
    private Vector3[] worldSamples;
    private Vector3 leftForward, rightForward, leftNormal, rightNormal;
    private Transform spine, chest, leftLower;
    private Vector3 homeLocal;
    private Animator source;
    private Quaternion homeRotation;
    public float IndexError { get; private set; }
    public float TabletPenetration { get; private set; }
    public float TrayPenetration { get; private set; }
    public float ItemPenetration { get; private set; }
    public int SkinSampleCount => samples.Count;
    public string CollisionDetail { get; private set; }
    public float ReachError { get; private set; }
    public Vector3 WristGoal { get; private set; }
    public float GripSurfaceGap { get; private set; }

    public void BeginGesture()
    {
        homeLocal = actor.InverseTransformPoint(right.position);
        homeRotation = Quaternion.Inverse(actor.rotation) * right.rotation;
        TabletPenetration = TrayPenetration = ItemPenetration = ReachError = 0f;
        CollisionDetail = string.Empty;
    }

    public void Configure(Animator animator, BistroBuilderWaiterServiceProfile profile)
    {
        actor = animator.transform; source = animator;
        left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        right = animator.GetBoneTransform(HumanBodyBones.RightHand);
        spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        leftLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        foreach (var rest in profile.fingerRest)
        {
            Transform bone = animator.GetBoneTransform(rest.bone);
            if (bone != null) bone.SetLocalPositionAndRotation(rest.localPosition, rest.localRotation);
        }
        GetFrame(animator, true, out leftForward, out leftNormal);
        GetFrame(animator, false, out rightForward, out rightNormal);
        foreach (var rest in profile.fingerRest)
        {
            Transform bone = animator.GetBoneTransform(rest.bone);
            if (bone == null || bone.childCount == 0) continue;
            string name = rest.bone.ToString();
            int finger = name.Contains("Thumb") ? 0 : name.Contains("Index") ? 1 : name.Contains("Middle") ? 2 : name.Contains("Ring") ? 3 : 4;
            int segment = name.Contains("Proximal") ? 0 : name.Contains("Intermediate") ? 1 : 2;
            bool isLeft = name.StartsWith("Left");
            Transform hand = isLeft ? left : right;
            Vector3 normal = hand.TransformDirection(isLeft ? leftNormal : rightNormal);
            Vector3 axis = Vector3.Cross(bone.GetChild(0).position - bone.position, normal).normalized;
            joints.Add(new Joint { bone = bone, position = rest.localPosition, rotation = rest.localRotation,
                axis = bone.InverseTransformDirection(axis), left = isLeft, finger = finger, segment = segment });
        }
        var skin = animator.GetComponentInChildren<SkinnedMeshRenderer>();
        if (skin == null || skin.sharedMesh == null || !skin.sharedMesh.isReadable) return;
        var mesh = skin.sharedMesh;
        skinBones = skin.bones; bind = mesh.bindposes; matrices = new Matrix4x4[skinBones.Length];
        Vector3[] vertices = mesh.vertices; BoneWeight[] weights = mesh.boneWeights;
        int leftWrist = -1, rightWrist = -1;
        for (int i = 0; i < skinBones.Length; i++) { if (skinBones[i] == left) leftWrist = i; if (skinBones[i] == right) rightWrist = i; }
        int handVertex = 0;
        for (int i = 0; i < vertices.Length; i++)
        {
            BoneWeight w = weights[i];
            float lh = HandWeight(w, "LeftHand"), rh = HandWeight(w, "RightHand");
            float lw = lh + HandWeight(w, "LeftForeArm"), rw = rh + HandWeight(w, "RightForeArm");
            if (Mathf.Max(lw, rw) < 0.85f) continue;
            if (Mathf.Max(lh, rh) < .85f)
            {
                int wrist = lw > rw ? leftWrist : rightWrist;
                if (wrist < 0 || skinBones[wrist].TransformVector(bind[wrist].MultiplyPoint3x4(vertices[i])).magnitude > .30f) continue;
            }
            bool index = Name(w.boneIndex0).Contains("RightHandIndex") || Name(w.boneIndex1).Contains("RightHandIndex");
            // Dense tip samples and a deterministic subset over both complete hand surfaces.
            if (++handVertex % 4 != 0 && !index) continue;
            string dominant = Name(w.boneIndex0);
            int finger = dominant.Contains("Thumb") ? 0 : dominant.Contains("Index") ? 1 : dominant.Contains("Middle") ? 2 : dominant.Contains("Ring") ? 3 : dominant.Contains("Pinky") ? 4 : -1;
            samples.Add(new Sample { point = vertices[i], weights = w, left = lw > rw, index = index, hand = Mathf.Max(lh, rh) > .99f, finger = finger, id = samples.Count });
        }
        worldSamples = new Vector3[samples.Count];
    }

    private string Name(int index) => index >= 0 && index < skinBones.Length && skinBones[index] != null ? skinBones[index].name : string.Empty;
    private float HandWeight(BoneWeight w, string name) =>
        (Name(w.boneIndex0).Contains(name) ? w.weight0 : 0f) + (Name(w.boneIndex1).Contains(name) ? w.weight1 : 0f) +
        (Name(w.boneIndex2).Contains(name) ? w.weight2 : 0f) + (Name(w.boneIndex3).Contains(name) ? w.weight3 : 0f);

    private static void GetFrame(Animator animator, bool isLeft, out Vector3 forward, out Vector3 normal)
    {
        var hand = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var index = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
        var middle = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
        var little = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
        if (index == null || middle == null || little == null)
        {
            // Personajes sin huesos de dedos (p. ej. autorig de Meshy): el marco de la palma se deduce del antebrazo
            // y de la pose de reposo (palma hacia el suelo). En ese caso no hay dedos articulados que animar.
            var lower = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            Vector3 along = lower != null ? hand.position - lower.position : animator.transform.right * (isLeft ? -1f : 1f);
            along = along.sqrMagnitude > 1e-8f ? along.normalized : animator.transform.forward;
            Vector3 palmDown = Vector3.ProjectOnPlane(-animator.transform.up, along);
            palmDown = palmDown.sqrMagnitude > 1e-8f ? palmDown.normalized : -animator.transform.up;
            forward = hand.InverseTransformDirection(along);
            normal = hand.InverseTransformDirection(palmDown);
            return;
        }
        Vector3 palm = -Vector3.Cross(index.position - hand.position, little.position - hand.position).normalized;
        forward = hand.InverseTransformDirection(Vector3.ProjectOnPlane(middle.position - hand.position, palm).normalized);
        normal = hand.InverseTransformDirection(palm);
    }

    public void Fingers(Shape leftShape, Shape rightShape, float grip, bool evaluateSkin = true)
    {
        foreach (var joint in joints)
        {
            Shape shape = joint.left ? leftShape : rightShape;
            if (shape == Shape.Authored) { joint.velocity = 0f; continue; }   // los dedos del propio gesto
            float desired = Angle(shape, joint.finger, joint.segment);
            if (!joint.left && (shape == Shape.Glass || shape == Shape.Plate))
                desired = Mathf.Lerp(Angle(Shape.Relaxed, joint.finger, joint.segment), desired, grip);
            if (shape == Shape.Relaxed) desired += Mathf.Sin(Time.time * 1.7f + joint.finger * 0.5f) * 0.8f;
            joint.angle = Mathf.SmoothDampAngle(joint.angle, desired, ref joint.velocity, .07f, 300f, Time.deltaTime);
            joint.bone.SetLocalPositionAndRotation(joint.position, joint.rotation * Quaternion.AngleAxis(joint.angle, joint.axis));
        }
        // Thumb opposition, with a separate joint axis from finger flexion.
        foreach (var joint in joints)
        {
            if (joint.finger != 0 || joint.segment != 0 || (joint.left ? leftShape : rightShape) == Shape.Authored) continue;
            Transform hand = joint.left ? left : right;
            Vector3 normal = hand.TransformDirection(joint.left ? leftNormal : rightNormal);
            Vector3 forward = hand.TransformDirection(joint.left ? leftForward : rightForward);
            Vector3 thumb = joint.bone.GetChild(0).position - joint.bone.position;
            float opposition = Vector3.SignedAngle(Vector3.ProjectOnPlane(thumb, normal), forward, normal);
            float fraction = 0.25f;
            joint.bone.rotation = Quaternion.AngleAxis(opposition * fraction, normal) * joint.bone.rotation;
        }
        if (evaluateSkin) Refresh();
    }

    public void Anticipate(float time)
    {
        float weight = Smooth(time / .20f) * (1f - Smooth((time - .74f) / .22f));
        if (spine != null) spine.rotation = Quaternion.AngleAxis(2.5f * weight, actor.right) * spine.rotation;
        if (chest != null) chest.rotation = Quaternion.AngleAxis(4f * weight, actor.right) * chest.rotation;
    }

    private static float Angle(Shape shape, int finger, int segment)
    {
        if (finger == 0) return shape == Shape.Point ? (segment == 0 ? -8f : segment == 1 ? -5f : 3f) : (segment == 0 ? 7f : segment == 1 ? 10f : 5f);
        if (shape == Shape.Point && finger == 1) return segment == 0 ? 2f : segment == 1 ? 4f : 2f;
        if (shape == Shape.Point) return (segment == 0 ? 55f : segment == 1 ? 85f : 35f) + (finger - 2) * 2f;
        if (shape == Shape.Tray) return segment == 0 ? 1f : segment == 1 ? 2f : 1f;
        if (shape == Shape.Device) return segment == 0 ? 3f : segment == 1 ? 6f : 3f;
        if (shape == Shape.Plate) return segment == 0 ? 5f : segment == 1 ? 35f : 20f;
        if (shape == Shape.Glass) return segment == 0 ? 5f : segment == 1 ? 35f : 20f;
        return (segment == 0 ? 7f : segment == 1 ? 14f : 8f) + (finger - 1) * 2f;
    }

    private void Refresh()
    {
        if (matrices == null) return;
        for (int i = 0; i < matrices.Length; i++) matrices[i] = skinBones[i].localToWorldMatrix * bind[i];
        foreach (var sample in samples) worldSamples[sample.id] = Evaluate(sample);
    }
    private Vector3 World(Sample s)
    {
        return worldSamples[s.id];
    }
    private Vector3 Evaluate(Sample s)
    {
        BoneWeight w = s.weights;
        return matrices[w.boneIndex0].MultiplyPoint3x4(s.point) * w.weight0 + matrices[w.boneIndex1].MultiplyPoint3x4(s.point) * w.weight1 +
            matrices[w.boneIndex2].MultiplyPoint3x4(s.point) * w.weight2 + matrices[w.boneIndex3].MultiplyPoint3x4(s.point) * w.weight3;
    }
    private Quaternion Orientation(bool isLeft, Vector3 forward, Vector3 normal)
    {
        Transform hand = isLeft ? left : right;
        Vector3 sourceForward = hand.TransformDirection(isLeft ? leftForward : rightForward);
        Vector3 sourceNormal = hand.TransformDirection(isLeft ? leftNormal : rightNormal);
        return Quaternion.LookRotation(forward, normal) * Quaternion.Inverse(Quaternion.LookRotation(sourceForward, sourceNormal)) * hand.rotation;
    }

    public void SupportLeft(Transform prop, bool device)
    {
        if (prop == null || left == null) return;
        Vector3 normal = device ? (actor.rotation * Quaternion.Euler(-25f, 0f, 0f)) * Vector3.up : actor.up;
        Vector3 forward = Vector3.ProjectOnPlane(actor.forward, normal).normalized;
        Quaternion orientation = Orientation(true, forward, normal);
        BistroBuilderCharacterRigAdapter.DistributeWristTwist(leftLower, left, orientation, .8f);
        left.rotation = orientation;
        Refresh();
        prop.rotation = Quaternion.LookRotation(forward, normal);
        Vector3 half = BodyHalf(prop);
        // Keep the tray's rear edge beyond the shirt cuff when the forearm slopes down.
        // (23/12) la bandeja real de varios platos es mayor: se adelanta para no meterse en la manga
        Vector3 center = left.position + forward * (device ? .105f : Mathf.Max(.16f, half.z - .03f));
        float surface = Vector3.Dot(left.position, normal);
        foreach (var sample in samples)
        {
            if (!sample.left) continue;
            Vector3 point = World(sample);
            Vector3 local = Quaternion.Inverse(prop.rotation) * (point - center);
            if (Mathf.Abs(local.x) < half.x + .002f && Mathf.Abs(local.z) < half.z + .002f)
                surface = Mathf.Max(surface, Vector3.Dot(point, normal));
        }
        float thickness = half.y;
        center += normal * (surface + thickness + 0.0015f - Vector3.Dot(center, normal));
        prop.position = center;
        if (device) TabletPenetration = BoxPenetration(prop, half, true);
        else TrayPenetration = BoxPenetration(prop, half, true);
    }

    private static Vector3 BodyHalf(Transform prop)
    {
        foreach (Transform child in prop)
            if (child.name.EndsWith("Body")) return child.localScale * .5f;
        return new Vector3(.11f, .006f, .075f);
    }

    public void Point(Transform device, float time, BistroBuilderCharacterRigAdapter rig)
    {
        if (device == null || right == null || samples.Count == 0) return;
        Transform screen = device.Find("ScreenContact");
        if (screen == null) return;
        Vector3 normal = device.up;
        Vector3 direction = (Vector3.ProjectOnPlane(actor.forward, normal).normalized - normal * 1.6f).normalized;
        Quaternion rotation = Orientation(false, direction, -normal);
        Quaternion delta = rotation * Quaternion.Inverse(right.rotation);
        Vector3 localPad = IndexPad(normal, delta);
        Vector3 offset = delta * (localPad - right.position);
        // A deliberate series of taps and short strokes, with clearance between contacts.
        float stroke = (time - .30f) * 19f;
        float lift = .0008f + Mathf.Pow(.5f + .5f * Mathf.Sin(stroke * Mathf.PI * 2f), 3f) * .007f;
        lift += .05f * (1f - Smooth((time - .22f) / .10f)) + .12f * Smooth((time - .72f) / .13f);
        Vector3 touch = screen.position + normal * lift + device.right * (Mathf.Sin(time * 17f) * .023f) + device.forward * (Mathf.Cos(time * 13f) * .016f);
        Vector3 wrist = touch - offset;
        if (time < .26f)
        {
            float approach = Smooth(time / .26f);
            Vector3 home = actor.TransformPoint(homeLocal);
            wrist = Vector3.Lerp(home, wrist, approach) + actor.up * (Mathf.Sin(approach * Mathf.PI) * .09f);
            rotation = Quaternion.Slerp(actor.rotation * homeRotation, rotation, approach);
        }
        if (time > .85f) ReturnHome(ref wrist, ref rotation, time, .85f);
        rig.ApplyServiceContact(true, wrist, rotation, 1f);
        Refresh();
        // Walking can leave a different starting wrist pose. Keep the approaching index above
        // the screen before it enters contact, instead of blending it through the device.
        float clearance = Mathf.Lerp(.006f, .0004f, Smooth((time - .25f) / .07f));
        for (int iteration = 0; iteration < 3; iteration++)
        {
            float liftIndex = 0f;
            Vector3 half = BodyHalf(device);
            foreach (var sample in samples)
            {
                if (!sample.index) continue;
                Vector3 p = Quaternion.Inverse(device.rotation) * (World(sample) - device.position);
                if (Mathf.Abs(p.x) <= half.x + .003f && Mathf.Abs(p.z) <= half.z + .003f)
                    liftIndex = Mathf.Max(liftIndex, screen.localPosition.y + clearance - p.y);
            }
            if (liftIndex <= .00001f) break;
            wrist = right.position + normal * liftIndex;
            rig.ApplyServiceContact(true, wrist, rotation, 1f);
            Refresh();
        }
        ClearFingers(device, false, screen.localPosition.y - BodyHalf(device).y + .0015f);
        WristGoal = wrist; ReachError = Vector3.Distance(right.position, wrist);
        IndexError = Vector3.Distance(IndexPad(normal, Quaternion.identity), touch);
        TabletPenetration = Mathf.Max(TabletPenetration, BoxPenetration(device, BodyHalf(device), false));
    }

    private void ClearFingers(Transform device, bool includeIndex, float margin)
    {
        Vector3 half = BodyHalf(device), normal = device.up;
        foreach (var joint in joints)
        {
            if (joint.left || joint.segment != 0 || (!includeIndex && joint.finger == 1)) continue;
            float correction = 0f;
            for (int iteration = 0; iteration < 4; iteration++)
            {
                float lift = 0f; Vector3 contact = joint.bone.position;
                foreach (var sample in samples)
                {
                    if (sample.left || sample.finger != joint.finger) continue;
                    Vector3 point = World(sample);
                    Vector3 p = Quaternion.Inverse(device.rotation) * (point - device.position);
                    if (Mathf.Abs(p.x) > half.x + .001f || Mathf.Abs(p.z) > half.z + .001f || p.y < -half.y - .012f) continue;
                    float needed = half.y + margin - p.y;
                    if (needed > lift) { lift = needed; contact = point; }
                }
                if (lift <= 0f || correction >= 32f) break;
                Vector3 lever = contact - joint.bone.position;
                Vector3 axis = Vector3.Cross(lever, normal).normalized;
                float arm = Vector3.ProjectOnPlane(lever, normal).magnitude;
                float angle = Mathf.Clamp(Mathf.Asin(Mathf.Clamp01((lift + .001f) / Mathf.Max(.01f, arm))) * Mathf.Rad2Deg, 1f, 32f - correction);
                joint.bone.rotation = Quaternion.AngleAxis(angle, axis) * joint.bone.rotation;
                correction += angle; Refresh();
            }
        }
    }

    private Vector3 IndexPad(Vector3 surfaceNormal, Quaternion delta)
    {
        Vector3 best = right.position; float pad = float.PositiveInfinity;
        foreach (var sample in samples)
        {
            if (!sample.index) continue;
            Vector3 point = World(sample);
            float side = Vector3.Dot(delta * (point - right.position), surfaceNormal);
            if (side < pad) { best = point; pad = side; }
        }
        return best;
    }

    public void Transfer(BistroBuilderWaiterServiceItemVisual item, Vector3 position, float time, BistroBuilderCharacterRigAdapter rig,
        BistroBuilderWaiterGrips.Grip plateGrip, float towardsTray)
    {
        if (item == null || right == null) return;
        bool drink = item.IsDrink, authored = false;
        float radius = item.Radius, height = item.Height;
        Vector3 approach = Vector3.zero;
        Vector3 forward = drink ? actor.forward : (actor.forward - actor.right).normalized;
        Vector3 normal = drink ? -actor.right : (actor.forward + actor.right).normalized;
        Quaternion rotation = Orientation(false, forward, normal);
        Quaternion delta = rotation * Quaternion.Inverse(right.rotation);
        Vector3 palm = right.TransformDirection(rightForward) * .10f;
        Vector3 wrist = position - delta * palm;
        if (drink)
        {
            // Palm at the near side of the glass; curled phalanges wrap around its cylindrical wall.
            // Fitted in Blender against the actual Meshy hand surface and the 55 mm glass.
            wrist += actor.right * (.0475f + radius) + actor.up * Mathf.Min(.09f, height * .55f);
            wrist = FitGlassContact(wrist, delta, position, radius, height);
        }
        else if (plateGrip != null && BistroBuilderWaiterGrips.TryHandFrame(source, true, out _, out Quaternion frame))
        {
            // Agarre aprobado del plato real: dedos bajo el ala y pulgar encima. La mano entra y sale de lado, sin atravesar el ala.
            authored = true;
            Quaternion handInPlate = Quaternion.Inverse(plateGrip.rot);
            Vector3 heading = Vector3.Slerp(actor.forward * .95f - actor.right * .30f, actor.forward * .50f - actor.right * .86f, towardsTray);
            Vector3 flat = Vector3.ProjectOnPlane(handInPlate * Vector3.forward, Vector3.up);
            Quaternion wanted = Quaternion.AngleAxis(Vector3.SignedAngle(flat, Vector3.ProjectOnPlane(heading, Vector3.up), Vector3.up), Vector3.up) * handInPlate;
            wrist = position + Vector3.up * (height * .5f) - wanted * plateGrip.pos;
            rotation = wanted * Quaternion.Inverse(frame) * right.rotation;
            approach = Vector3.ProjectOnPlane(heading, Vector3.up).normalized;
        }
        else
        {
            // Vertical rim grip: palm stays beside the dish, the fingertips close over its rim.
            wrist = position - forward * (radius + .135f) - normal * .03f;
            float lowest = float.PositiveInfinity;
            foreach (var sample in samples)
            {
                if (sample.left) continue;
                Vector3 offset = delta * (World(sample) - right.position);
                Vector3 relative = wrist + offset - position;
                if (new Vector2(relative.x, relative.z).magnitude < radius + .001f)
                    lowest = Mathf.Min(lowest, offset.y);
            }
            if (float.IsPositiveInfinity(lowest)) lowest = -.045f;
            wrist.y = position.y + .026f - lowest;
        }
        // Un brazo humano no va de punto en punto parandose en cada uno: hace un unico gesto
        // continuo con perfil de minimo tiron (Smooth es el polinomio 10-15-6). Antes la mano
        // recorria 4 tramos rectos y se detenia en seco entre ellos (0,07 / 0,14 / 0,23) y al
        // retirarse otros 2 (0,81 / 0,93): de ahi el aspecto robotico.
        if (time < .30f)
        {
            // Alcance directo hacia donde esta el objeto, con una ligera curva hacia arriba y un
            // pequeno margen a la derecha para no rozar la bandeja; entra en vertical sobre el
            // agarre. (La version anterior salia siempre 24 cm hacia fuera por la derecha, aunque
            // el plato estuviera delante o a la izquierda: un rodeo visible en el video.)
            Vector3 home = actor.TransformPoint(homeLocal);
            Vector3 lift = home + (wrist - home) * .35f + actor.up * .08f + actor.right * .04f;
            Vector3 overGrip = authored ? wrist - approach * .14f + actor.up * .03f : wrist + actor.up * .14f;
            wrist = Bezier(home, lift, overGrip, wrist, Smooth(time / .30f));
            rotation = Quaternion.Slerp(actor.rotation * homeRotation, rotation, Smooth(time / .22f));
        }
        else if (time > .64f)
        {
            // Retirada: suelta, sube despejando lo que hay en la bandeja/mesa y vuelve a reposo
            // en un solo arco.
            Vector3 home = actor.TransformPoint(homeLocal);
            Vector3 clear = authored ? wrist - approach * .15f + actor.up * .05f : wrist + actor.up * .16f + actor.right * .10f;
            Vector3 side = home + actor.right * .19f - actor.forward * .04f + actor.up * .04f;
            wrist = Bezier(wrist, clear, side, home, Smooth((time - .64f) / .36f));
            rotation = Quaternion.Slerp(rotation, actor.rotation * homeRotation, Smooth((time - .70f) / .30f));
        }
        rig.ApplyServiceContact(true, wrist, rotation, 1f);
        Refresh();
        WristGoal = wrist;
        ReachError = Vector3.Distance(right.position, wrist);
        ItemPenetration = CylinderPenetration(position, radius, height);
    }

    public static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float s)
    {
        float r = 1f - s;
        return r * r * r * a + 3f * r * r * s * b + 3f * r * s * s * c + s * s * s * d;
    }

    private void ReturnHome(ref Vector3 wrist, ref Quaternion rotation, float time, float from)
    {
        Vector3 home = actor.TransformPoint(homeLocal);
        Vector3 side = home + actor.right * .19f - actor.forward * .04f;
        if (time < .93f) wrist = Vector3.Lerp(wrist, side, Smooth((time - from) / (.93f - from)));
        else wrist = Vector3.Lerp(side, home, Smooth((time - .93f) / .07f));
        rotation = Quaternion.Slerp(rotation, actor.rotation * homeRotation, Smooth((time - from) / (1f - from)));
    }

    private Vector3 FitGlassContact(Vector3 wrist, Quaternion rotationDelta, Vector3 glass, float radius, float height)
    {
        float closest = float.PositiveInfinity; Vector3 direction = Vector3.zero;
        foreach (var sample in samples)
        {
            if (sample.left || sample.finger < 0 || !sample.hand) continue;
            Vector3 p = wrist + rotationDelta * (World(sample) - right.position) - glass;
            if (p.y < .012f || p.y > height - .012f) continue;
            Vector3 radial = new Vector3(p.x, 0f, p.z);
            float gap = radial.magnitude - radius;
            if (gap < closest) { closest = gap; direction = -radial.normalized; }
        }
        if (float.IsPositiveInfinity(closest) || closest <= .0015f) return wrist;
        Vector3 shift = direction * Mathf.Min(.04f, closest - .0015f);
        float low = 0f, high = 1f;
        for (int iteration = 0; iteration < 8; iteration++)
        {
            float fraction = (low + high) * .5f; bool safe = true;
            foreach (var sample in samples)
            {
                if (sample.left || !sample.hand) continue;
                Vector3 p = wrist + shift * fraction + rotationDelta * (World(sample) - right.position) - glass;
                if (p.y <= 0f || p.y >= height) continue;
                if (new Vector2(p.x, p.z).magnitude < radius + .0008f) { safe = false; break; }
            }
            if (safe) low = fraction; else high = fraction;
        }
        return wrist + shift * low;
    }

    private float BoxPenetration(Transform prop, Vector3 half, bool isLeft)
    {
        float maximum = 0f;
        foreach (var sample in samples)
        {
            if (sample.left != isLeft) continue;
            Vector3 p = Quaternion.Inverse(prop.rotation) * (World(sample) - prop.position);
            Vector3 depth = half - new Vector3(Mathf.Abs(p.x), Mathf.Abs(p.y), Mathf.Abs(p.z));
            if (depth.x > 0f && depth.y > 0f && depth.z > 0f)
            {
                float penetration = Mathf.Min(depth.x, depth.y, depth.z);
                if (penetration > maximum) { maximum = penetration; CollisionDetail = prop.name + ":" + Name(sample.weights.boneIndex0) + ":" + (penetration * 1000f).ToString("F2"); }
            }
        }
        return maximum;
    }
    public void CheckTray(Transform tray)
    {
        if (tray == null) return;
        ClearFingers(tray, true, .002f);
        TrayPenetration = Mathf.Max(BoxPenetration(tray, BodyHalf(tray), true), BoxPenetration(tray, BodyHalf(tray), false));
    }

    public void CheckDevice(Transform device)
    {
        if (device == null) return;
        Vector3 half = BodyHalf(device);
        TabletPenetration = Mathf.Max(BoxPenetration(device, half, true), BoxPenetration(device, half, false));
        Transform screen = device.Find("Screen");
        if (screen != null)
        {
            Vector3 screenHalf = screen.lossyScale * .5f;
            TabletPenetration = Mathf.Max(TabletPenetration, BoxPenetration(screen, screenHalf, true), BoxPenetration(screen, screenHalf, false));
        }
    }

    public void CheckItem(BistroBuilderWaiterServiceItemVisual item)
    {
        float radius = item.Radius, halfHeight = item.Height * .5f;
        ItemPenetration = CylinderPenetration(item.transform.position, radius, item.Height);
        GripSurfaceGap = float.PositiveInfinity;
        foreach (var sample in samples)
        {
            if (sample.left || sample.finger < 0) continue;
            Vector3 p = World(sample) - item.transform.position;
            float radial = new Vector2(p.x, p.z).magnitude - radius;
            float vertical = Mathf.Abs(p.y - halfHeight) - halfHeight;
            float outside = new Vector2(Mathf.Max(radial, 0f), Mathf.Max(vertical, 0f)).magnitude;
            GripSurfaceGap = Mathf.Min(GripSurfaceGap, outside + Mathf.Min(Mathf.Max(radial, vertical), 0f));
        }
    }
    private float CylinderPenetration(Vector3 position, float radius, float height)
    {
        float maximum = 0f;
        foreach (var sample in samples)
        {
            if (sample.left) continue;
            Vector3 p = World(sample) - position;
            if (p.y < 0f || p.y > height) continue;
            maximum = Mathf.Max(maximum, Mathf.Min(radius - new Vector2(p.x, p.z).magnitude, Mathf.Min(p.y, height - p.y)));
        }
        return maximum;
    }
    public static float Smooth(float value) { float t = Mathf.Clamp01(value); return t * t * t * (10f + t * (-15f + 6f * t)); }
}
