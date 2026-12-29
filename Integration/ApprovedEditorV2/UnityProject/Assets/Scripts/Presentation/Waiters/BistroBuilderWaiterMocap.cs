using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Movimiento del cuerpo grabado de una persona real (Mixamo) para sumarlo a los gestos propios: cómo se reparte el peso al
/// estar de pie y cómo acompañan cadera, tronco y hombros cuando se alarga el brazo. Son diferencias respecto a la postura
/// inicial de cada toma, así que se pueden poner encima de cualquier gesto sin cambiar dónde acaban las manos.
/// Datos: Resources/BistroBuilder/WaiterService/WaiterMocap.json (los genera BistroBuilderWaiterMocapInstaller).
/// </summary>
public sealed class BistroBuilderWaiterMocap
{
    public static readonly HumanBodyBones[] Bones = { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest,
        HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder };
    [Serializable] public sealed class Take { public string character, name; public float length; public int frames; public List<Vector3> hips = new List<Vector3>(); public List<Quaternion> rotations = new List<Quaternion>(); }
    /// <summary>Giro (grados) que hay que dar al brazo y a la mano para que la captura caiga natural en este esqueleto: el codo
    /// dobla hacia delante y el pulgar mira al frente. La postura de referencia de cada personaje trae los brazos girados distinto.</summary>
    [Serializable] public sealed class Arms { public string character; public float leftUpper, rightUpper, leftHand, rightHand; }
    [Serializable] public sealed class File { public List<Take> takes = new List<Take>(); public List<Arms> arms = new List<Arms>(); }
    private static File loaded;
    private Take idle, reach;
    private Transform[] bones;
    private Arms arms;
    private Animator source;

    public bool Ready => idle != null && reach != null;

    public BistroBuilderWaiterMocap(Animator animator)
    {
        if (loaded == null)
        {
            var asset = Resources.Load<TextAsset>("BistroBuilder/WaiterService/WaiterMocap");
            loaded = asset != null ? JsonUtility.FromJson<File>(asset.text) : new File();
        }
        string character = animator.avatar != null && animator.avatar.name.IndexOf("Waitress", StringComparison.OrdinalIgnoreCase) >= 0 ? "waitress" : "waiter";
        foreach (var take in loaded.takes)
            if (take.character == character) { if (take.name == "Idle") idle = take; else if (take.name == "ReachingOut") reach = take; }
        foreach (var a in loaded.arms) if (a.character == character) arms = a;
        source = animator;
        bones = new Transform[Bones.Length];
        for (int i = 0; i < bones.Length; i++) bones[i] = animator.GetBoneTransform(Bones[i]);
    }

    public void FixArms() { if (arms != null) { Fix(source, false, arms.leftUpper, arms.leftHand); Fix(source, true, arms.rightUpper, arms.rightHand); } }

    public static void Fix(Animator animator, bool right, float upperDegrees, float handDegrees)
    {
        var upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
        var lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        var hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        if (upper == null || lower == null || hand == null) return;
        upper.rotation = Quaternion.AngleAxis(upperDegrees, (lower.position - upper.position).normalized) * upper.rotation;
        // La mitad en el antebrazo y el resto en la muñeca, para que la manga no se retuerza.
        Vector3 axis = (hand.position - lower.position).normalized; Quaternion wrist = hand.rotation;
        lower.rotation = Quaternion.AngleAxis(handDegrees * .55f, axis) * lower.rotation;
        hand.rotation = Quaternion.AngleAxis(handDegrees, axis) * wrist;
    }

    public void AddIdle(Transform actor, float time, float weight) { if (idle != null) Add(idle, actor, Mathf.Repeat(time / idle.length, 1f), weight, true); }
    /// <summary>amount 0 = en reposo, 1 = brazo del todo alargado.</summary>
    public void AddReach(Transform actor, float amount, float weight) { if (reach != null) Add(reach, actor, Mathf.Clamp01(amount) * .85f, weight, false); }

    private void Add(Take take, Transform actor, float normalized, float weight, bool loop)
    {
        if (weight <= .001f || take.frames < 2) return;
        float f = normalized * (take.frames - 1); int a = Mathf.Clamp((int)f, 0, take.frames - 1), b = Mathf.Min(a + 1, take.frames - 1); float s = f - a;
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == null) continue;
            Quaternion delta = Quaternion.Slerp(take.rotations[a * bones.Length + i], take.rotations[b * bones.Length + i], s);
            bones[i].localRotation *= Quaternion.Slerp(Quaternion.identity, delta, weight);
        }
        if (bones[0] != null) bones[0].position += actor.rotation * (Vector3.Lerp(take.hips[a], take.hips[b], s) * weight);
    }
}
