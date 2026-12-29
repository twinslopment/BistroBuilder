using UnityEngine;

/// <summary>Ritmo de un gesto: cuánto dura de verdad y qué parte del clip se ve en cada momento. Permite saltar los tiempos
/// muertos del clip y moverse a velocidad humana sin tocar la animación aprobada. Claves normalizadas (tiempo, clip) con
/// curva monótona suave: el movimiento acelera y frena, nunca se para en seco.</summary>
public sealed class BistroBuilderMotionTiming
{
    public readonly float Seconds, Contact;
    private readonly float[] t, y, m;

    public BistroBuilderMotionTiming(float seconds, float contact, params float[] timeAndClip)
    {
        Seconds = Mathf.Max(.1f, seconds); Contact = contact;
        int n = timeAndClip.Length / 2;
        t = new float[n]; y = new float[n]; m = new float[n];
        for (int i = 0; i < n; i++) { t[i] = timeAndClip[i * 2]; y[i] = timeAndClip[i * 2 + 1]; }
        var d = new float[n - 1];
        for (int i = 0; i < n - 1; i++) d[i] = (y[i + 1] - y[i]) / Mathf.Max(1e-4f, t[i + 1] - t[i]);
        m[0] = d[0]; m[n - 1] = d[n - 2];
        for (int i = 1; i < n - 1; i++) m[i] = d[i - 1] * d[i] <= 0f ? 0f : 2f * d[i - 1] * d[i] / (d[i - 1] + d[i]);
    }

    /// <summary>Posición del clip (0-1) en el instante u (0-1). Pasado el final sigue con la inercia que llevaba.</summary>
    public float Clip(float u)
    {
        int n = t.Length;
        if (u <= t[0]) return y[0];
        if (u >= t[n - 1]) return Mathf.Min(1f, y[n - 1] + m[n - 1] * .6f * (u - t[n - 1]));
        int i = 0; while (i < n - 2 && u > t[i + 1]) i++;
        float h = t[i + 1] - t[i], s = (u - t[i]) / h, s2 = s * s, s3 = s2 * s;
        return (2f * s3 - 3f * s2 + 1f) * y[i] + (s3 - 2f * s2 + s) * h * m[i] + (-2f * s3 + 3f * s2) * y[i + 1] + (s3 - s2) * h * m[i + 1];
    }
}
