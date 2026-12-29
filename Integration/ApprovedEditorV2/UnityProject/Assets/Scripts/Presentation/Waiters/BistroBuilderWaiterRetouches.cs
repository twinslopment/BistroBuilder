using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Retoques hechos a mano en BB Movimientos (el editor). No guardan huesos: guardan cuánto se aparta una mano, un codo, el tronco o la
/// cabeza en un momento del gesto. El cuerpo se resuelve después como siempre, así que un retoque nunca puede estirar ni romper un brazo.
/// Datos: Resources/BistroBuilder/WaiterService/WaiterRetoques.json (los escribe el editor al pulsar «Guardar para el juego»).
/// </summary>
public static class BistroBuilderWaiterRetouches
{
    [Serializable] public sealed class Key
    {
        public string gesture, part; public float t, width; public bool always;
        public Vector3 p; public Quaternion q = Quaternion.identity; public float a, b; public float[] d;   // d: dedos, tres valores por dedo de pulgar a meñique (base, punta, separación)
    }
    [Serializable] private sealed class File { public List<Key> keys = new List<Key>(); }
    public struct Hand { public Vector3 offset; public Quaternion turn; public float elbow; public float[] fingers; }
    public struct Result { public bool any; public Hand left, right; public float lean, yaw, headPitch, headYaw; }

    private static Dictionary<string, List<Key>> loaded;
    /// <summary>Para sacar los gestos tal cual los hace el juego, sin retoques.</summary>
    public static bool Disabled;

    private static Dictionary<string, List<Key>> Load()
    {
        if (loaded != null) return loaded;
        loaded = new Dictionary<string, List<Key>>(); var asset = Resources.Load<TextAsset>("BistroBuilder/WaiterService/WaiterRetoques"); if (asset == null) return loaded;
        try
        {
            var file = JsonUtility.FromJson<File>(asset.text); int n = 0;
            foreach (var k in file.keys)
            {
                if (string.IsNullOrEmpty(k.gesture) || string.IsNullOrEmpty(k.part)) continue;
                k.p = Vector3.ClampMagnitude(k.p, .40f); if (k.q.x * k.q.x + k.q.y * k.q.y + k.q.z * k.q.z + k.q.w * k.q.w < .5f) k.q = Quaternion.identity; k.q.Normalize();
                if (!loaded.TryGetValue(k.gesture, out var list)) loaded[k.gesture] = list = new List<Key>(); list.Add(k); n++;
            }
            if (n > 0) Debug.Log("[RETOQUES] " + n + " retoques del editor en " + loaded.Count + " gestos.");
        }
        catch (Exception e) { Debug.LogWarning("[RETOQUES] No se pudo leer WaiterRetoques.json (" + e.Message + "); los gestos van sin retoques."); loaded.Clear(); }
        return loaded;
    }

    public static Result At(string gesture, float t, bool walk, float weight)
    {
        var r = new Result { left = new Hand { turn = Quaternion.identity }, right = new Hand { turn = Quaternion.identity } };
        if (Disabled || weight <= .001f || string.IsNullOrEmpty(gesture) || !Load().TryGetValue(gesture, out var list)) return r;
        foreach (var k in list)
        {
            float w = walk ? 1f : k.always ? Ramp(t / .12f) * Ramp((1f - t) / .12f) : Mathf.Abs(t - k.t) >= k.width ? 0f : .5f * (1f + Mathf.Cos(Mathf.PI * Mathf.Abs(t - k.t) / Mathf.Max(.001f, k.width)));
            w *= weight; if (w <= .0005f) continue; r.any = true;
            switch (k.part)
            {
                case "ManoI": r.left.offset += k.p * w; r.left.turn = Quaternion.Slerp(Quaternion.identity, k.q, w) * r.left.turn; break;
                case "ManoD": r.right.offset += k.p * w; r.right.turn = Quaternion.Slerp(Quaternion.identity, k.q, w) * r.right.turn; break;
                case "DedosI": Fingers(ref r.left.fingers, leftFingers, k.d, w); break;
                case "DedosD": Fingers(ref r.right.fingers, rightFingers, k.d, w); break;
                case "CodoI": r.left.elbow += k.a * w; break;
                case "CodoD": r.right.elbow += k.a * w; break;
                case "Tronco": r.lean += k.a * w; r.yaw += k.b * w; break;
                case "Cabeza": r.headPitch += k.a * w; r.headYaw += k.b * w; break;
            }
        }
        return r;
    }
    private static readonly float[] leftFingers = new float[15], rightFingers = new float[15];
    private static void Fingers(ref float[] into, float[] buffer, float[] add, float w)
    {
        if (add == null || add.Length != 15) return;
        if (into == null) { into = buffer; Array.Clear(buffer, 0, 15); }
        for (int i = 0; i < 15; i++) buffer[i] += Mathf.Clamp(add[i], -120f, 120f) * w;
    }
    private static float Ramp(float v) { v = Mathf.Clamp01(v); return v * v * (3f - 2f * v); }

    /// <summary>El nombre con el que el editor conoce cada gesto.</summary>
    public static string Name(BistroBuilderWaiterGesture gesture, bool drink)
    {
        if (gesture == BistroBuilderWaiterGesture.Pickup) return drink ? "PickupGlass" : "PickupPlate";
        if (gesture == BistroBuilderWaiterGesture.Serve) return drink ? "ServeWine" : "ServePlate";
        return gesture.ToString();
    }
}
