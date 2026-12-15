namespace FinOpsCore.Application.DTOs;

public sealed record SpendForecastDto(
    int Year,
    int Month,
    string? Provider,
    decimal MonthToDateSpendUsd,
    int ElapsedDays,
    int TotalDaysInMonth,
    decimal DailyRunRateUsd,
    decimal ProjectedMonthEndSpendUsd,
    decimal RemainingProjectedSpendUsd);

public sealed record SpendAnomalyDto(
    DateOnly Date,
    string Provider,
    string ServiceName,
    decimal ActualSpendUsd,
    decimal MeanUsd,
    decimal StdDevUsd,
    decimal ZScore,
    string Severity);
