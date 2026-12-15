namespace FinOpsCore.Domain.Services;

public sealed record DailySpendPoint(
    DateOnly Date,
    string Provider,
    string ServiceName,
    decimal AmountUsd);

public sealed record SpendAnomaly(
    DateOnly Date,
    string Provider,
    string ServiceName,
    decimal ActualSpendUsd,
    decimal MeanUsd,
    decimal StdDevUsd,
    decimal ZScore,
    string Severity);

/// <summary>
/// Detects statistically significant cloud spend spikes using Z-score analysis
/// over daily or period spend series per provider and service.
/// </summary>
public sealed class SpendAnomalyDetector
{
    public const decimal DefaultZScoreThreshold = 2.0m;

    public IReadOnlyList<SpendAnomaly> Detect(
        IEnumerable<DailySpendPoint> series,
        decimal zScoreThreshold = DefaultZScoreThreshold,
        bool useSampleStdDev = false)
    {
        ArgumentNullException.ThrowIfNull(series);
        if (zScoreThreshold <= 0m)
            throw new ArgumentOutOfRangeException(nameof(zScoreThreshold), "Z-score threshold must be greater than zero.");

        var anomalies = new List<SpendAnomaly>();

        var groups = series
            .GroupBy(p => (
                Provider: p.Provider.Trim(),
                ServiceName: p.ServiceName.Trim()),
                TupleIgnoreCaseComparer.Instance);

        foreach (var group in groups)
        {
            var points = group.ToList();
            if (points.Count < 2)
                continue;

            var (mean, stdDev) = ComputeStatistics(points.Select(p => p.AmountUsd).ToList(), useSampleStdDev);
            if (stdDev <= 0m)
                continue;

            foreach (var point in points)
            {
                var zScore = (point.AmountUsd - mean) / stdDev;
                if (zScore < zScoreThreshold)
                    continue;

                var roundedZ = decimal.Round(zScore, 2, MidpointRounding.AwayFromZero);
                var severity = zScore >= 3.0m ? "Critical" : "Warning";

                anomalies.Add(new SpendAnomaly(
                    point.Date,
                    group.Key.Provider,
                    group.Key.ServiceName,
                    decimal.Round(point.AmountUsd, 2, MidpointRounding.AwayFromZero),
                    decimal.Round(mean, 2, MidpointRounding.AwayFromZero),
                    decimal.Round(stdDev, 2, MidpointRounding.AwayFromZero),
                    roundedZ,
                    severity));
            }
        }

        return anomalies
            .OrderByDescending(a => a.ZScore)
            .ThenByDescending(a => a.Date)
            .ToList();
    }

    public static (decimal Mean, decimal StdDev) ComputeStatistics(
        IReadOnlyList<decimal> values,
        bool useSampleStdDev = false)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0)
            return (0m, 0m);

        var mean = values.Sum() / values.Count;
        if (values.Count < 2)
            return (mean, 0m);

        double sumSquaredDiff = 0d;
        var meanDouble = (double)mean;
        foreach (var value in values)
        {
            var diff = (double)value - meanDouble;
            sumSquaredDiff += diff * diff;
        }

        var divisor = useSampleStdDev ? values.Count - 1 : values.Count;
        var variance = sumSquaredDiff / divisor;
        var stdDev = (decimal)Math.Sqrt(variance);
        return (mean, stdDev);
    }

    private sealed class TupleIgnoreCaseComparer : IEqualityComparer<(string Provider, string ServiceName)>
    {
        public static readonly TupleIgnoreCaseComparer Instance = new();

        public bool Equals((string Provider, string ServiceName) x, (string Provider, string ServiceName) y) =>
            string.Equals(x.Provider, y.Provider, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.ServiceName, y.ServiceName, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string Provider, string ServiceName) obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Provider),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.ServiceName));
    }
}
