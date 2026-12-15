using FinOpsCore.Application.DTOs;
using FinOpsCore.Domain.Entities;
using FinOpsCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.Api.Controllers;

[ApiController]
public sealed class RecommendationsActionsController(FinOpsDbContext dbContext) : ControllerBase
{
    [HttpPost("api/v1/recommendations/{id:guid}/dismiss")]
    [ProducesResponseType<RecommendationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DismissAsync(Guid id, [FromBody] DismissRecommendationRequest request, CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.DismissedBy))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request",
                detail: "DismissedBy is required.");
        }

        var rec = await dbContext.OptimizationRecommendations.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rec is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Recommendation not found",
                detail: $"Recommendation '{id}' does not exist.");
        }

        rec.Dismiss(request.DismissedBy);
        await dbContext.SaveChangesAsync(ct);

        var costCenterCode = await dbContext.CostCenters
            .Where(c => c.Id == rec.CostCenterId)
            .Select(c => c.Code)
            .FirstOrDefaultAsync(ct) ?? string.Empty;

        return Ok(new RecommendationDto(
            rec.Id,
            rec.Provider,
            costCenterCode,
            rec.ResourceId,
            rec.ResourceName,
            rec.ResourceType,
            rec.Category.ToString(),
            rec.Title,
            rec.Rationale,
            rec.EstimatedMonthlySavingsUsd,
            rec.EstimatedAnnualSavingsUsd,
            rec.Status.ToString(),
            rec.AppliedBy,
            rec.AppliedAtUtc));
    }

    [HttpGet("api/v1/costs/line-items")]
    [ProducesResponseType<PagedResult<CostLineItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLineItemsAsync(
        [FromQuery] string? provider,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = dbContext.CostLineItems.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(provider))
        {
            var p = provider.Trim();
            query = query.Where(i => i.Provider == p);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(i => i.BillingPeriodStart)
            .ThenBy(i => i.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return Ok(new PagedResult<CostLineItem>(items, page, pageSize, total, totalPages));
    }
}
