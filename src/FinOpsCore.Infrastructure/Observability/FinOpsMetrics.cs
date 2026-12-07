using System.Diagnostics.Metrics;
using FinOpsCore.Application.Abstractions;

namespace FinOpsCore.Infrastructure.Observability;

public sealed class FinOpsMetrics : IFinOpsMetrics
{
    public const string MeterName = "FinOpsCore.Engine";

    private readonly Counter<long> _recordsImported;
    private readonly Counter<double> _billedCostIngested;
    private readonly Counter<long> _recommendationsApplied;
    private readonly Counter<double> _monthlySavingsRealized;
    private readonly Counter<long> _budgetAlertsTriggered;

    public FinOpsMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _recordsImported = meter.CreateCounter<long>("finops.billing.records.imported", "records");
        _billedCostIngested = meter.CreateCounter<double>("finops.billing.cost.ingested", "USD");
        _recommendationsApplied = meter.CreateCounter<long>("finops.recommendations.applied", "recommendations");
        _monthlySavingsRealized = meter.CreateCounter<double>("finops.recommendations.savings.monthly", "USD");
        _budgetAlertsTriggered = meter.CreateCounter<long>("finops.budgets.alerts.triggered", "alerts");
    }

    public void RecordBillingImport(string provider, int recordCount, decimal billedCost)
    {
        _recordsImported.Add(recordCount, new KeyValuePair<string, object?>("provider", provider));
        _billedCostIngested.Add((double)billedCost, new KeyValuePair<string, object?>("provider", provider));
    }

    public void RecordRecommendationApplied(string category, decimal monthlySavingsUsd)
    {
        _recommendationsApplied.Add(1, new KeyValuePair<string, object?>("category", category));
        _monthlySavingsRealized.Add((double)monthlySavingsUsd, new KeyValuePair<string, object?>("category", category));
    }

    public void RecordBudgetAlert(string severity) =>
        _budgetAlertsTriggered.Add(1, new KeyValuePair<string, object?>("severity", severity));
}
