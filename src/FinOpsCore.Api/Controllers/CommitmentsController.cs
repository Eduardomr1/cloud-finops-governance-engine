using FinOpsCore.Domain.Services;
using FinOpsCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.Api.Controllers;

public sealed record CommitmentUtilizationEvaluateRequest(
    string? Provider,
    string? CostCenterCode,
    IReadOnlyList<CommitmentAllocation> Commitments);

[ApiController]
[Route("api/v1/commitments")]
public sealed class CommitmentsController(
    FinOpsDbContext dbContext,
    CommitmentUtilizationAnalyzer analyzer) : ControllerBase
{
    [HttpGet("utilization")]
    [ProducesResponseType<CommitmentUtilizationReport>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUtilizationAsync(
        [FromQuery] string? provider,
        [FromQuery] string? costCenterCode,
        CancellationToken ct = default)
    {
        var (costCenters, lineItems) = await LoadFilteredDataAsync(provider, costCenterCode, ct);
        var report = analyzer.Analyze(costCenters, lineItems);
        return Ok(report);
    }

    [HttpPost("utilization/evaluate")]
    [ProducesResponseType<CommitmentUtilizationReport>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> EvaluateUtilizationAsync(
        [FromBody] CommitmentUtilizationEvaluateRequest request,
        CancellationToken ct = default)
    {
        if (request.Commitments is null)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid commitments payload",
                detail: "Commitments collection must be provided.");
        }

        var (costCenters, lineItems) = await LoadFilteredDataAsync(request.Provider, request.CostCenterCode, ct);
        var report = analyzer.Analyze(costCenters, lineItems, request.Commitments);
        return Ok(report);
    }

    private async Task<(List<Domain.Entities.CostCenter> CostCenters, List<Domain.Entities.CostLineItem> LineItems)> LoadFilteredDataAsync(
        string? provider,
        string? costCenterCode,
        CancellationToken ct)
    {
        var costCentersQuery = dbContext.CostCenters.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(costCenterCode))
        {
            var normalizedCode = costCenterCode.Trim();
            costCentersQuery = costCentersQuery.Where(c => c.Code == normalizedCode);
        }

        var costCenters = await costCentersQuery.ToListAsync(ct);

        var lineItemsQuery = dbContext.CostLineItems.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(provider))
        {
            var normalizedProvider = provider.Trim();
            lineItemsQuery = lineItemsQuery.Where(x => x.Provider == normalizedProvider);
        }

        if (!string.IsNullOrWhiteSpace(costCenterCode))
        {
            var matchingIds = costCenters.Select(c => c.Id).ToHashSet();
            lineItemsQuery = lineItemsQuery.Where(x => matchingIds.Contains(x.CostCenterId));
        }

        var lineItems = await lineItemsQuery.ToListAsync(ct);
        return (costCenters, lineItems);
    }
}
