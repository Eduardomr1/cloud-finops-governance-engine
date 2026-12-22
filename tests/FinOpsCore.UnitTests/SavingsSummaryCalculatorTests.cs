using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.UnitTests;

public sealed class SavingsSummaryCalculatorTests
{
    private readonly SavingsSummaryCalculator _calculator = new();

    private static OptimizationRecommendation CreateRecommendation(
        RecommendationStatus status,
        decimal monthlySavingsUsd,
        decimal? annualSavingsUsd = null) => new()
        {
            Provider = "AWS",
            ResourceId = $"res-{Guid.NewGuid():N}",
            ResourceName = "test-resource",
            ResourceType = "EC2",
            Category = RecommendationCategory.UnderutilizedCompute,
            Title = "Rightsize instance",
            Rationale = "Low CPU utilization",
            EstimatedMonthlySavingsUsd = monthlySavingsUsd,
            EstimatedAnnualSavingsUsd = annualSavingsUsd ?? monthlySavingsUsd * 12m,
            Status = status
        };

    [Fact]
    public void Calculate_EmptyList_ReturnsZeroSummary()
    {
        var result = _calculator.Calculate([]);

        Assert.Equal(0m, result.PendingMonthlyUsd);
        Assert.Equal(0m, result.RealizedMonthlyUsd);
        Assert.Equal(0m, result.RealizedAnnualUsd);
        Assert.Equal(0, result.PendingCount);
        Assert.Equal(0, result.AppliedCount);
        Assert.Equal(0, result.DismissedCount);
        Assert.Equal(0m, result.CaptureRatePct);
    }

    [Fact]
    public void Calculate_MixedStatuses_ComputesTotalsCountsAndCaptureRate()
    {
        var recommendations = new[]
        {
            CreateRecommendation(RecommendationStatus.Pending, 120.50m, 1446.00m),
            CreateRecommendation(RecommendationStatus.Pending, 79.50m, 954.00m),
            CreateRecommendation(RecommendationStatus.Applied, 150.00m, 1800.00m),
            CreateRecommendation(RecommendationStatus.Applied, 50.00m, 600.00m),
            CreateRecommendation(RecommendationStatus.Dismissed, 500.00m, 6000.00m)
        };

        var result = _calculator.Calculate(recommendations);

        Assert.Equal(200.00m, result.PendingMonthlyUsd);
        Assert.Equal(200.00m, result.RealizedMonthlyUsd);
        Assert.Equal(2400.00m, result.RealizedAnnualUsd);
        Assert.Equal(2, result.PendingCount);
        Assert.Equal(2, result.AppliedCount);
        Assert.Equal(1, result.DismissedCount);
        Assert.Equal(50.00m, result.CaptureRatePct);
    }

    [Fact]
    public void Calculate_CaptureRatePct_RoundsToTwoDecimalsAwayFromZero()
    {
        var thirdCapture = new[]
        {
            CreateRecommendation(RecommendationStatus.Applied, 100m),
            CreateRecommendation(RecommendationStatus.Pending, 200m)
        };

        var thirdResult = _calculator.Calculate(thirdCapture);
        Assert.Equal(33.33m, thirdResult.CaptureRatePct);

        var midpointCapture = new[]
        {
            CreateRecommendation(RecommendationStatus.Applied, 1m),
            CreateRecommendation(RecommendationStatus.Pending, 799m)
        };

        var midpointResult = _calculator.Calculate(midpointCapture);
        Assert.Equal(0.13m, midpointResult.CaptureRatePct);
    }

    [Fact]
    public void Calculate_OnlyDismissedRecommendations_ReturnsZeroCaptureRate()
    {
        var recommendations = new[]
        {
            CreateRecommendation(RecommendationStatus.Dismissed, 300m)
        };

        var result = _calculator.Calculate(recommendations);

        Assert.Equal(0m, result.PendingMonthlyUsd);
        Assert.Equal(0m, result.RealizedMonthlyUsd);
        Assert.Equal(0m, result.RealizedAnnualUsd);
        Assert.Equal(0, result.PendingCount);
        Assert.Equal(0, result.AppliedCount);
        Assert.Equal(1, result.DismissedCount);
        Assert.Equal(0m, result.CaptureRatePct);
    }

    [Fact]
    public void Calculate_NullRecommendations_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _calculator.Calculate(null!));
    }
}
