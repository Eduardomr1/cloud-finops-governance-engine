using FinOpsCore.Domain.Services;
using FinOpsCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.Api.Controllers;

[ApiController]
[Route("api/v1/recommendations")]
public sealed class SavingsController(FinOpsDbContext dbContext) : ControllerBase
{
    [HttpGet("savings-summary")]
    [ProducesResponseType<SavingsSummaryResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSavingsSummaryAsync(CancellationToken ct = default)
    {
        var recommendations = await dbContext.OptimizationRecommendations
            .AsNoTracking()
            .ToListAsync(ct);

        var calculator = new SavingsSummaryCalculator();
        var summary = calculator.Calculate(recommendations);

        return Ok(summary);
    }
}
