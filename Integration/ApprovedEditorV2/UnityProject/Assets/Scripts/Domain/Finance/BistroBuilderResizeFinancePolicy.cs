using System;

/// <summary>Finance owns expansion pricing. Ratios are relative to the published
/// asset; reducing size never creates cash. No viewport or ledger dependency.</summary>
public static class BistroBuilderResizeFinancePolicy
{
    public static bool TryQuote(long catalogCents, double beforeVolumeRatio,
        double afterVolumeRatio, double authoredFactor, out long cents, out string error)
    {
        cents = 0; error = "";
        if (catalogCents < 0 || !Positive(beforeVolumeRatio) || !Positive(afterVolumeRatio) ||
            double.IsNaN(authoredFactor) || double.IsInfinity(authoredFactor) || authoredFactor < 0)
        { error = "La valoración de las dimensiones no es válida."; return false; }
        try
        {
            decimal added = Math.Max(0m, (decimal)afterVolumeRatio - (decimal)beforeVolumeRatio);
            cents = checked((long)Math.Round(catalogCents * added * (decimal)authoredFactor,
                0, MidpointRounding.AwayFromZero));
            return true;
        }
        catch (OverflowException) { error = "El coste de ampliación queda fuera de rango."; return false; }
    }
    private static bool Positive(double v) => v > 0 && !double.IsNaN(v) && !double.IsInfinity(v);
}
