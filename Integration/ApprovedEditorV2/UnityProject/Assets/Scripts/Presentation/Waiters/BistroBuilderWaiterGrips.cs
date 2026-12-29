using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Agarres reales de los gestos de BB Anim Studio: posición y giro de cada objeto respecto a la mano que lo lleva,
/// tal como quedaron aprobados en el editor (constantes durante todo el gesto). El marco de la mano se construye con la
/// muñeca y los nudillos, así que no depende de los ejes de los huesos de cada importación.
/// Datos: Resources/BistroBuilder/WaiterService/WaiterGrips.json.
/// </summary>
public static class BistroBuilderWaiterGrips
{
    [Serializable] public sealed class Grip { public string character; public string use; public bool right; public Vector3 pos; public Quaternion rot; }
    [Serializable] private sealed class File { public List<Grip> grips = new List<Grip>(); }
    private static List<Grip> loaded;

    public static Grip Find(Animator animator, string use)
    {
        if (loaded == null)
        {
            var asset = Resources.Load<TextAsset>("BistroBuilder/WaiterService/WaiterGrips");
            loaded = asset != null ? JsonUtility.FromJson<File>(asset.text).grips : new List<Grip>();
        }
        string avatar = animator != null && animator.avatar != null ? animator.avatar.name : string.Empty;
        string character = avatar.IndexOf("Waitress", StringComparison.OrdinalIgnoreCase) >= 0 ? "waitress" : "waiter";
        foreach (var grip in loaded) if (grip.character == character && grip.use == use) return grip;
        return null;
    }

    /// <summary>Marco de la mano: origen en la muñeca, Z hacia los nudillos, X del meñique al índice.</summary>
    public static bool TryHandFrame(Animator animator, bool right, out Vector3 origin, out Quaternion frame)
    {
        origin = default; frame = Quaternion.identity;
        if (animator == null) return false;
        var hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        var index = animator.GetBoneTransform(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
        var middle = animator.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
        var little = animator.GetBoneTransform(right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
        if (hand == null || index == null || middle == null || little == null) return false;
        origin = hand.position;
        Vector3 z = (middle.position - origin).normalized;
        Vector3 s = Vector3.ProjectOnPlane(index.position - little.position, z).normalized;
        frame = Quaternion.LookRotation(z, Vector3.Cross(z, s));
        return true;
    }

    public static bool Place(Animator animator, Grip grip, Transform prop)
    {
        if (grip == null || prop == null || !TryHandFrame(animator, grip.right, out Vector3 origin, out Quaternion frame)) return false;
        prop.SetPositionAndRotation(origin + frame * grip.pos, frame * grip.rot);
        return true;
    }
}
