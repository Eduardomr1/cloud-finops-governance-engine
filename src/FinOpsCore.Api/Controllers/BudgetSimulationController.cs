using FinOpsCore.Domain.Services;
using FinOpsCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.Api.Controllers;

[ApiController]
[Route("api/v1/budgets")]
public sealed class BudgetSimulationController(
    FinOpsDbContext dbContext,
    BudgetBurnRateSimulator simulator) : ControllerBase
{
    [HttpGet("burn-rate-simulation")]
    [ProducesResponseType<IReadOnlyList<BudgetBurnRateSimulationResult>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SimulateBurnRateAsync(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] string? costCenterCode,
        [FromQuery] string? provider,
        [FromQuery] int? elapsedDays,
        CancellationToken ct = default)
    {
        if (year is < 1 or > 9999)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid year",
                detail: "Year must be between 1 and 9999.");
        }

        if (month is < 1 or > 12)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid month",
                detail: "Month must be between 1 and 12.");
        }

        var budgetsQuery = dbContext.Budgets.AsNoTracking();
        if (year.HasValue)
            budgetsQuery = budgetsQuery.Where(b => b.PeriodYear == year.Value);
        if (month.HasValue)
            budgetsQuery = budgetsQuery.Where(b => b.PeriodMonth == month.Value);

        var budgets = await budgetsQuery.ToListAsync(ct);
        if (budgets.Count == 0)
            return Ok(Array.Empty<BudgetBurnRateSimulationResult>());

        var costCenters = await dbContext.CostCenters
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, ct);

        if (!string.IsNullOrWhiteSpace(costCenterCode))
        {
            var normalizedCode = costCenterCode.Trim();
            budgets = budgets
                .Where(b => costCenters.TryGetValue(b.CostCenterId, out var cc) &&
                            string.Equals(cc.Code, normalizedCode, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var lineItemsQuery = dbContext.CostLineItems.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(provider))
        {
            var normalizedProvider = provider.Trim();
            lineItemsQuery = lineItemsQuery.Where(x => x.Provider == normalizedProvider);
        }

        var lineItems = await lineItemsQuery.ToListAsync(ct);
        var results = new List<BudgetBurnRateSimulationResult>();

        foreach (var budget in budgets)
        {
            if (!costCenters.TryGetValue(budget.CostCenterId, out var cc))
                continue;

            var points = lineItems
                .Where(x => x.CostCenterId == budget.CostCenterId &&
                            x.BillingPeriodStart.Year == budget.PeriodYear &&
                            x.BillingPeriodStart.Month == budget.PeriodMonth)
                .GroupBy(x => (x.BillingPeriodStart, x.Provider, x.ServiceName))
                .Select(g => new DailySpendPoint(
                    g.Key.BillingPeriodStart,
                    g.Key.Provider,
                    g.Key.ServiceName,
                    g.Sum(x => x.EffectiveCost)))
                .ToList();

            results.Add(simulator.Simulate(budget, cc, points, elapsedDays));
        }

        return Ok(results
            .OrderByDescending(r => r.ProjectedUtilizationPct)
            .ThenBy(r => r.CostCenterCode, StringComparer.OrdinalIgnoreCase)
            .ToList());
    }
}
