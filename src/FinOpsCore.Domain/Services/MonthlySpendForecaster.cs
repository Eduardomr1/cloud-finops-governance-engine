namespace FinOpsCore.Domain.Services;

public sealed record MonthlyForecastResult(
    int Year,
    int Month,
    decimal MonthToDateSpendUsd,
    int ElapsedDays,
    int TotalDaysInMonth,
    decimal DailyRunRateUsd,
    decimal ProjectedMonthEndSpendUsd,
    decimal RemainingProjectedSpendUsd);

/// <summary>
/// Computes weighted linear end-of-month cloud spend projections from month-to-date
/// spend, elapsed days, and total days in the billing month.
/// </summary>
public sealed class MonthlySpendForecaster
{
    private const decimal BaseRunRateWeight = 0.60m;
    private const decimal RecentRunRateWeight = 0.40m;

    public MonthlyForecastResult Forecast(
        int year,
        int month,
        decimal monthToDateSpendUsd,
        int elapsedDays,
        int? totalDaysInMonth = null,
        decimal? recentDailySpendUsd = null)
    {
        if (year is < 1 or > 9999)
            throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1 and 9999.");
        if (month is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12.");
        if (monthToDateSpendUsd < 0m)
            throw new ArgumentOutOfRangeException(nameof(monthToDateSpendUsd), "Month-to-date spend cannot be negative.");
        if (recentDailySpendUsd is < 0m)
            throw new ArgumentOutOfRangeException(nameof(recentDailySpendUsd), "Recent daily spend cannot be negative.");

        var totalDays = totalDaysInMonth ?? DateTime.DaysInMonth(year, month);
        if (totalDays <= 0)
            throw new ArgumentOutOfRangeException(nameof(totalDaysInMonth), "Total days in month must be positive.");
        if (elapsedDays < 0 || elapsedDays > totalDays)
            throw new ArgumentOutOfRangeException(nameof(elapsedDays), "Elapsed days must be between 0 and total days in month.");

        var mtdRounded = decimal.Round(monthToDateSpendUsd, 2, MidpointRounding.AwayFromZero);

        if (elapsedDays == 0)
        {
            var initialRate = recentDailySpendUsd ?? 0m;
            var initialProjected = decimal.Round(initialRate * totalDays, 2, MidpointRounding.AwayFromZero);
            return new MonthlyForecastResult(
                year,
                month,
                mtdRounded,
                elapsedDays,
                totalDays,
                decimal.Round(initialRate, 2, MidpointRounding.AwayFromZero),
                initialProjected,
                initialProjected);
        }

        var baseDailyRate = monthToDateSpendUsd / elapsedDays;
        var effectiveDailyRate = recentDailySpendUsd is { } recentRate
            ? (baseDailyRate * BaseRunRateWeight) + (recentRate * RecentRunRateWeight)
            : baseDailyRate;

        var remainingDays = totalDays - elapsedDays;
        var remainingProjected = decimal.Round(effectiveDailyRate * remainingDays, 2, MidpointRounding.AwayFromZero);
        var projectedMonthEnd = decimal.Round(mtdRounded + remainingProjected, 2, MidpointRounding.AwayFromZero);

        return new MonthlyForecastResult(
            year,
            month,
            mtdRounded,
            elapsedDays,
            totalDays,
            decimal.Round(effectiveDailyRate, 2, MidpointRounding.AwayFromZero),
            projectedMonthEnd,
            remainingProjected);
    }

    public MonthlyForecastResult ForecastFromDailySeries(
        int year,
        int month,
        IEnumerable<DailySpendPoint> dailyPoints,
        int? elapsedDays = null)
    {
        ArgumentNullException.ThrowIfNull(dailyPoints);
        if (year is < 1 or > 9999)
            throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1 and 9999.");
        if (month is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12.");

        var totalDays = DateTime.DaysInMonth(year, month);
        var monthTotalsByDay = dailyPoints
            .Where(p => p.Date.Year == year && p.Date.Month == month)
            .GroupBy(p => p.Date.Day)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.AmountUsd));

        var mtdSpend = monthTotalsByDay.Values.Sum();
        var effectiveElapsed = elapsedDays ?? (monthTotalsByDay.Count > 0 ? monthTotalsByDay.Keys.Max() : 0);
        effectiveElapsed = Math.Clamp(effectiveElapsed, 0, totalDays);

        decimal? recentDailyAvg = null;
        if (monthTotalsByDay.Count >= 2 && effectiveElapsed > 0)
        {
            var windowStart = Math.Max(1, effectiveElapsed - 6);
            var windowDays = effectiveElapsed - windowStart + 1;
            var recentSum = monthTotalsByDay
                .Where(kv => kv.Key >= windowStart && kv.Key <= effectiveElapsed)
                .Sum(kv => kv.Value);
            recentDailyAvg = recentSum / windowDays;
        }

        return Forecast(year, month, mtdSpend, effectiveElapsed, totalDays, recentDailyAvg);
    }
}
