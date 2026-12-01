using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

/// <summary>
/// Medidor de coste por sistema (solo diagnostico). Desactivado por defecto: la build de
/// prueba lo activa para saber que parte del juego se come el tiempo del hilo principal.
/// Las mediciones pueden anidarse (una ruta dentro del Update de un camarero cuenta en ambas).
/// </summary>
public static class BistroBuilderPerfProbe
{
    public static bool Enabled;

    private sealed class Entry
    {
        public double ms;
        public double worst;
        public int calls;
    }

    private static readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
    private static readonly List<KeyValuePair<string, Entry>> sorted = new List<KeyValuePair<string, Entry>>();
    private static readonly double TickMs = 1000.0 / Stopwatch.Frequency;

    public static long Begin()
    {
        return Enabled ? Stopwatch.GetTimestamp() : 0L;
    }

    public static void End(string key, long start)
    {
        if (!Enabled || start == 0L) return;
        double ms = (Stopwatch.GetTimestamp() - start) * TickMs;
        if (!entries.TryGetValue(key, out Entry entry))
        {
            entry = new Entry();
            entries[key] = entry;
        }
        entry.ms += ms;
        entry.calls++;
        if (ms > entry.worst) entry.worst = ms;
    }

    /// <summary>Resumen de la ventana (ms por frame, llamadas, peor llamada) y reinicio.</summary>
    public static string DrainReport(int frames)
    {
        if (entries.Count == 0) return "sin mediciones";
        sorted.Clear();
        foreach (KeyValuePair<string, Entry> pair in entries) sorted.Add(pair);
        sorted.Sort((a, b) => b.Value.ms.CompareTo(a.Value.ms));
        var text = new StringBuilder(512);
        int f = frames > 0 ? frames : 1;
        for (int i = 0; i < sorted.Count && i < 12; i++)
        {
            Entry e = sorted[i].Value;
            if (i > 0) text.Append(" | ");
            text.Append(sorted[i].Key).Append(' ')
                .Append((e.ms / f).ToString("0.0")).Append(" ms/frame (")
                .Append(e.calls).Append(" llamadas, peor ")
                .Append(e.worst.ToString("0")).Append(" ms)");
        }
        entries.Clear();
        return text.ToString();
    }
}
