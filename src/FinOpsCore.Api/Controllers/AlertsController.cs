using FinOpsCore.Application.DTOs;
using FinOpsCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.Api.Controllers;

[ApiController]
[Route("api/v1/budgets/alerts")]
public sealed class AlertsController(FinOpsDbContext dbContext) : ControllerBase
{
    [HttpPost("{id:guid}/acknowledge")]
    [ProducesResponseType<BudgetAlertDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcknowledgeAsync(Guid id, CancellationToken ct)
    {
        var alert = await dbContext.BudgetAlerts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (alert is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Budget alert not found",
                detail: $"Budget alert '{id}' does not exist.");
        }

        if (!alert.IsAcknowledged)
        {
            alert.IsAcknowledged = true;
            await dbContext.SaveChangesAsync(ct);
        }

        var costCenterCode = await dbContext.CostCenters
            .Where(c => c.Id == alert.CostCenterId)
            .Select(c => c.Code)
            .FirstOrDefaultAsync(ct) ?? string.Empty;

        var dto = new BudgetAlertDto(
            alert.Id,
            alert.CostCenterId,
            costCenterCode,
            alert.Severity.ToString(),
            alert.ConsumedAmountUsd,
            alert.BudgetLimitUsd,
            alert.UtilizationPct,
            alert.Message,
            alert.IsAcknowledged,
            alert.TriggeredAtUtc);

        return Ok(dto);
    }
}
