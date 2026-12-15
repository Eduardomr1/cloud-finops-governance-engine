using FinOpsCore.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FinOpsCore.Infrastructure.Workers;

/// <summary>
/// Periodically evaluates all configured cost center budgets and persists newly triggered alerts.
/// </summary>
public sealed class BudgetEvaluationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<BudgetEvaluationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan EvaluationInterval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Budget evaluation worker started with interval {Interval}.", EvaluationInterval);

        using var timer = new PeriodicTimer(EvaluationInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await EvaluateOnceSafelyAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Budget evaluation worker stopping due to cancellation.");
        }
    }

    public async Task<int> EvaluateOnceAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var governanceService = scope.ServiceProvider.GetRequiredService<FinOpsGovernanceService>();
        var alertsTriggered = await governanceService.EvaluateAllBudgetsAsync(ct);

        logger.LogInformation("Completed scheduled budget evaluation. AlertsTriggered={AlertsTriggered}", alertsTriggered);
        return alertsTriggered;
    }

    private async Task EvaluateOnceSafelyAsync(CancellationToken stoppingToken)
    {
        try
        {
            await EvaluateOnceAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error during scheduled budget evaluation.");
        }
    }
}
