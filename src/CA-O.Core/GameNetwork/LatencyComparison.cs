namespace CAO.Core.GameNetwork;

/// <summary>Diferencias entre dos mediciones comparables; no atribuye causalidad.</summary>
public sealed record LatencyComparison(
    bool CanCompare,
    string ReasonEs,
    LatencyStats Baseline,
    LatencyStats Candidate,
    double? MedianDeltaMs,
    double? P95DeltaMs,
    double? JitterDeltaMs,
    double? LossDeltaPercentagePoints)
{
    public static LatencyComparison Compare(LatencyStats baseline, LatencyStats candidate)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(candidate);
        if (baseline.Sent != candidate.Sent)
        {
            return new LatencyComparison(false,
                "Las mediciones tienen un número de muestras distinto y no son comparables.",
                baseline, candidate, null, null, null, null);
        }
        if (baseline.MedianMs is null || candidate.MedianMs is null || baseline.P95Ms is null || candidate.P95Ms is null)
        {
            return new LatencyComparison(false,
                "Faltan respuestas válidas en una de las dos mediciones.",
                baseline, candidate, null, null, null, null);
        }

        double? jitterDelta = baseline.JitterMs is not null && candidate.JitterMs is not null
            ? Delta(candidate.JitterMs.Value, baseline.JitterMs.Value)
            : null;
        return new LatencyComparison(true,
            "Diferencia medida con el mismo destino y el mismo número de muestras.",
            baseline,
            candidate,
            Delta(candidate.MedianMs.Value, baseline.MedianMs.Value),
            Delta(candidate.P95Ms.Value, baseline.P95Ms.Value),
            jitterDelta,
            Delta(candidate.LossPercent, baseline.LossPercent));
    }

    private static double Delta(double candidate, double baseline) => Math.Round(candidate - baseline, 1);
}
