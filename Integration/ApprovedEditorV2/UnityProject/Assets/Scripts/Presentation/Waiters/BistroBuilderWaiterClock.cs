using UnityEngine;

/// <summary>Reloj de los gestos de servicio: tiempo real, salvo al grabar un vídeo a 30 imágenes fijas (ahí manda el tiempo del juego,
/// que avanza un treintavo por fotograma aunque el ordenador vaya lento). Al cambiar de uno a otro sigue donde iba.</summary>
public static class BistroBuilderWaiterClock
{
    private static bool capturing; private static float shift, last;
    public static float Now
    {
        get
        {
            bool capture = Time.captureFramerate > 0; float raw = capture ? Time.time : Time.unscaledTime;
            if (capture != capturing) { capturing = capture; shift = last - raw; }
            return last = raw + shift;
        }
    }
    public static float Delta => Time.captureFramerate > 0 ? Time.deltaTime : Time.unscaledDeltaTime;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Reset() { capturing = false; shift = last = 0f; }
}
