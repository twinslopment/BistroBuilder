using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Authors humanoid service clips from anatomical arm poses; locomotion remains the original Mixamo clip.</summary>
public static class BistroBuilderWaiterServiceClipAuthor
{
    public static Dictionary<string, AnimationClip> Build(Animator animator, string directory)
    {
        var result = new Dictionary<string, AnimationClip>();
        var bones = new List<Transform>();
        var rotations = new List<Quaternion>();
        foreach (Transform bone in animator.GetComponentsInChildren<Transform>()) { bones.Add(bone); rotations.Add(bone.localRotation); }
        using (var handler = new HumanPoseHandler(animator.avatar, animator.transform))
        {
            result["idle"] = Bake("idle", 2.4f, true);
            result["carry"] = Bake("carry", 2.4f, true);
            foreach (BistroBuilderWaiterGesture gesture in Enum.GetValues(typeof(BistroBuilderWaiterGesture)))
                result[gesture.ToString()] = Bake(gesture.ToString(), gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.Pickup ||
                    gesture == BistroBuilderWaiterGesture.Serve || gesture == BistroBuilderWaiterGesture.ClearTable || gesture == BistroBuilderWaiterGesture.Unload ? 3.6f :
                    gesture == BistroBuilderWaiterGesture.CollectPayment ? 2.8f : 2f, false);

            AnimationClip Bake(string name, float seconds, bool loop)
            {
                var muscleCurves = new AnimationCurve[HumanTrait.MuscleCount];
                for (int i = 0; i < muscleCurves.Length; i++) muscleCurves[i] = new AnimationCurve();
                var root = new AnimationCurve[7];
                for (int i = 0; i < root.Length; i++) root[i] = new AnimationCurve();
                int frames = Mathf.RoundToInt(seconds * 30f);
                var pose = new HumanPose();
                Quaternion previousRoot = Quaternion.identity;
                for (int frame = 0; frame <= frames; frame++)
                {
                    for (int i = 0; i < bones.Count; i++) bones[i].localRotation = rotations[i];
                    float t = frame / (float)frames;
                    ApplyPose(animator, name, t);
                    handler.GetHumanPose(ref pose);
                    float sample = frame / 30f;
                    for (int i = 0; i < muscleCurves.Length; i++) muscleCurves[i].AddKey(sample, pose.muscles[i]);
                    Quaternion q = pose.bodyRotation;
                    if (Quaternion.Dot(previousRoot, q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    previousRoot = q;
                    float[] values = { 0f, pose.bodyPosition.y, 0f, q.x, q.y, q.z, q.w };
                    for (int i = 0; i < values.Length; i++) root[i].AddKey(sample, values[i]);
                }
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(directory + "/" + name + ".anim");
                if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, directory + "/" + name + ".anim"); }
                clip.ClearCurves(); clip.name = "Waiter_" + name; clip.frameRate = 30f;
                for (int i = 0; i < muscleCurves.Length; i++) clip.SetCurve(string.Empty, typeof(Animator), HumanTrait.MuscleName[i], muscleCurves[i]);
                string[] rootNames = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
                for (int i = 0; i < root.Length; i++) clip.SetCurve(string.Empty, typeof(Animator), rootNames[i], root[i]);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop; settings.loopBlend = loop; settings.keepOriginalPositionY = true;
                settings.keepOriginalPositionXZ = true; settings.keepOriginalOrientation = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                clip.EnsureQuaternionContinuity();
                EditorUtility.SetDirty(clip);
                return clip;
            }
        }
        for (int i = 0; i < bones.Count; i++) bones[i].localRotation = rotations[i];
        return result;
    }

    private static void ApplyPose(Animator actor, string name, float t)
    {
        Transform lShoulder = actor.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform rShoulder = actor.GetBoneTransform(HumanBodyBones.RightUpperArm);
        Transform spine = actor.GetBoneTransform(HumanBodyBones.Spine);
        float height = Vector3.Distance(actor.GetBoneTransform(HumanBodyBones.Head).position, actor.GetBoneTransform(HumanBodyBones.LeftFoot).position);
        float scale = height / 1.55f;
        Vector3 up = actor.transform.up, forward = actor.transform.forward, right = actor.transform.right;
        bool carrying = name == "carry" || name == "Pickup" || name == "Serve" || name == "ClearTable" || name == "Unload" || name == "TakeTray" || name == "StowTray";
        bool device = name == "TakeOrder" || name == "PresentBill" || name == "CollectPayment";
        bool writing = name == "TakeOrder" || name == "CollectPayment";
        float engagement = name == "idle" || name == "carry" ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Min(t / 0.18f, (1f - t) / 0.14f));
        float breath = Mathf.Sin(t * Mathf.PI * 2f) * 0.35f;
        if (spine != null) spine.localRotation *= Quaternion.Euler(breath, 0f, carrying ? -0.8f : 0f);
        Vector3 lRelaxed = lShoulder.position + (-right * 0.025f - up * 0.425f + forward * 0.035f) * scale;
        Vector3 rRelaxed = rShoulder.position + (right * 0.025f - up * 0.425f + forward * 0.035f) * scale;
        Vector3 lCarry = lShoulder.position + (-right * 0.16f - up * 0.28f + forward * 0.30f) * scale;
        Vector3 lDevice = lShoulder.position + (right * 0.045f - up * 0.30f + forward * 0.215f) * scale;
        float leftEngagement = name == "TakeTray" ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.55f)) : name == "StowTray" ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.45f) / 0.55f)) : carrying ? 1f : engagement;
        SolveArm(actor, false, Vector3.Lerp(lRelaxed, carrying ? lCarry : device ? lDevice : lRelaxed, leftEngagement),
            carrying ? -right * .35f - up * 1.2f + forward * .10f : -right * 0.55f - up * 0.8f + forward * 0.35f, carrying || device);
        Vector3 rTarget = rRelaxed;
        if (writing)
        {
            float tap = Mathf.Sin(t * Mathf.PI * 12f) * 0.008f;
            Vector3 touch = lDevice + right * 0.10f + up * (0.055f + tap) + forward * 0.045f;
            rTarget = Vector3.Lerp(rRelaxed, touch, engagement);
        }
        else if (carrying && name != "carry" && name != "TakeTray" && name != "StowTray")
        {
            float phase = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.24f) / 0.40f));
            Vector3 nearTray = lCarry + right * 0.14f + up * 0.07f;
            Vector3 reach = rShoulder.position + (-right * 0.08f - up * 0.30f + forward * 0.31f) * scale;
            Vector3 from = name == "Pickup" || name == "ClearTable" ? reach : nearTray;
            Vector3 to = name == "Pickup" || name == "ClearTable" ? nearTray : reach;
            rTarget = Vector3.Lerp(rRelaxed, Vector3.Lerp(from, to, phase), engagement);
        }
        SolveArm(actor, true, rTarget, right * 0.55f - up * 0.8f + forward * 0.35f, false);
        if (writing)
        {
            Transform hand = actor.GetBoneTransform(HumanBodyBones.RightHand);
            Transform index = actor.GetBoneTransform(HumanBodyBones.RightIndexDistal);
            Transform little = actor.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            Transform indexBase = actor.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            Vector3 touch = lDevice + forward * 0.12f + up * 0.04f;
            if (hand != null && index != null && little != null && indexBase != null && engagement > 0.01f)
            {
                Quaternion original = hand.rotation;
                Vector3 direction = (touch - hand.position).normalized;
                hand.rotation = Quaternion.FromToRotation(index.position - hand.position, direction) * hand.rotation;
                Vector3 normal = -Vector3.Cross(indexBase.position - hand.position, little.position - hand.position).normalized;
                Vector3 palm = Vector3.ProjectOnPlane(normal, direction).normalized;
                Vector3 down = Vector3.ProjectOnPlane(-up, direction).normalized;
                hand.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(palm, down, direction), direction) * hand.rotation;
                hand.rotation = Quaternion.Slerp(original, hand.rotation, engagement);
            }
            // Explicitly leave the right index extended; curl the remaining fingers around the relaxed palm.
            Curl(actor, HumanBodyBones.RightMiddleProximal, 22f * engagement);
            Curl(actor, HumanBodyBones.RightRingProximal, 26f * engagement);
            Curl(actor, HumanBodyBones.RightLittleProximal, 30f * engagement);
        }
    }

    private static void Curl(Animator animator, HumanBodyBones bone, float degrees)
    {
        Transform transform = animator.GetBoneTransform(bone);
        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        Transform index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        Transform little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        if (transform == null || transform.childCount == 0 || hand == null || index == null || little == null) return;
        Vector3 palm = -Vector3.Cross(index.position - hand.position, little.position - hand.position).normalized;
        Vector3 direction = transform.GetChild(0).position - transform.position;
        Vector3 axis = Vector3.Cross(direction, palm).normalized;
        transform.rotation = Quaternion.AngleAxis(degrees, axis) * transform.rotation;
    }

    private static void SolveArm(Animator actor, bool rightSide, Vector3 target, Vector3 pole, bool palmUp)
    {
        Transform upper = actor.GetBoneTransform(rightSide ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
        Transform lower = actor.GetBoneTransform(rightSide ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        Transform hand = actor.GetBoneTransform(rightSide ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position);
        Vector3 delta = target - upper.position;
        float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + 0.001f, (a + b) * 0.96f);
        Vector3 direction = delta.normalized;
        Vector3 bend = Vector3.ProjectOnPlane(pole, direction).normalized;
        float along = (a * a - b * b + d * d) / (2f * d);
        Vector3 elbow = upper.position + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;
        if (!palmUp) return;
        Transform index = actor.GetBoneTransform(rightSide ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
        Transform little = actor.GetBoneTransform(rightSide ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
        if (index != null && little != null)
        {
            Vector3 normal = Vector3.Cross(index.position - hand.position, little.position - hand.position).normalized;
            if (!rightSide) normal = -normal;
            hand.rotation = Quaternion.FromToRotation(normal, actor.transform.up) * hand.rotation;
        }
    }
}
