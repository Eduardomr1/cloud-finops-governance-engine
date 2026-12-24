using FinOpsCore.Domain.Enums;
using FinOpsCore.Domain.Services;
using FinOpsCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.Api.Controllers;

[ApiController]
[Route("api/v1/costs")]
public sealed class EfficiencyController(FinOpsDbContext dbContext) : ControllerBase
{
    [HttpGet("efficiency-leaderboard")]
    [ProducesResponseType<IReadOnlyList<CostCenterEfficiencyResult>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEfficiencyLeaderboardAsync(CancellationToken ct = default)
    {
        var costCenters = await dbContext.CostCenters
            .AsNoTracking()
            .ToListAsync(ct);

        var lineItems = await dbContext.CostLineItems
            .AsNoTracking()
            .ToListAsync(ct);

        var budgets = await dbContext.Budgets
            .AsNoTracking()
            .ToListAsync(ct);

        var pendingRecommendations = await dbContext.OptimizationRecommendations
            .AsNoTracking()
            .Where(r => r.Status == RecommendationStatus.Pending)
            .ToListAsync(ct);

        var analyzer = new CostCenterEfficiencyAnalyzer();
        var leaderboard = analyzer.Analyze(costCenters, lineItems, budgets, pendingRecommendations);

        return Ok(leaderboard);
    }
}
