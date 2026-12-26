using FinOpsCore.Application.Services;
using FinOpsCore.Application.Validators;
using FinOpsCore.Domain.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FinOpsCore.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddFinOpsApplication(this IServiceCollection services)
    {
        services.AddSingleton<IdleResourceAnalyzer>();
        services.AddSingleton<BudgetGovernanceService>();
        services.AddSingleton<CurrencyConverter>();
        services.AddSingleton<SpendAnomalyDetector>();
        services.AddSingleton<MonthlySpendForecaster>();
        services.AddSingleton<CommitmentUtilizationAnalyzer>();
        services.AddSingleton<BudgetBurnRateSimulator>();
        services.AddSingleton<FocusCsvParser>();
        services.AddSingleton<CsvExportService>();
        services.AddSingleton<AuditBundleExportService>();
        services.AddScoped<FinOpsGovernanceService>();
        services.AddScoped<FinOpsAnalyticsService>();
        services.AddValidatorsFromAssemblyContaining<BillingImportRequestValidator>();
        return services;
    }
}
