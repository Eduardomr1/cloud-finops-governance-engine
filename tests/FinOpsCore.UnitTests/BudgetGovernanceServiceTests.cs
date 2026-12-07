using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.UnitTests;

public sealed class BudgetGovernanceServiceTests
{
    private readonly BudgetGovernanceService _sut = new();

    [Theory]
    [InlineData(500, 1000, BudgetGovernanceStatus.Healthy, null)]
    [InlineData(800, 1000, BudgetGovernanceStatus.Warning, AlertSeverity.Warning)]
    [InlineData(950, 1000, BudgetGovernanceStatus.Warning, AlertSeverity.Warning)]
    [InlineData(1000, 1000, BudgetGovernanceStatus.Breach, AlertSeverity.Breach)]
    [InlineData(1250, 1000, BudgetGovernanceStatus.Breach, AlertSeverity.Breach)]
    public void Evaluate_ReturnsExpectedStatusAndAlert(
        decimal spend,
        decimal limit,
        BudgetGovernanceStatus expectedStatus,
        AlertSeverity? expectedSeverity)
    {
        var cc = new CostCenter
        {
            Code = "CC-PLATFORM",
            Name = "Core Platform",
            OwnerEmail = "ops@finopscore.io",
            Department = "Engineering"
        };
        var budget = new Budget
        {
            CostCenterId = cc.Id,
            PeriodYear = 2026,
            PeriodMonth = 12,
            MonthlyLimitUsd = limit
        };

        var result = _sut.Evaluate(budget, cc, spend);

        Assert.Equal(expectedStatus, result.Status);
        if (expectedSeverity is null)
        {
            Assert.Null(result.TriggeredAlert);
        }
        else
        {
            Assert.NotNull(result.TriggeredAlert);
            Assert.Equal(expectedSeverity.Value, result.TriggeredAlert!.Severity);
        }
    }
}
