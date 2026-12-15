using System.Text;
using FinOpsCore.Api.Extensions;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Application.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FinOpsCore.Api.Controllers;

[ApiController]
[Route("api/v1/billing")]
[EnableRateLimiting(ObservabilityAndRateLimitExtensions.IngestRateLimitPolicyName)]
public sealed class BillingController(
    FinOpsGovernanceService governanceService,
    IValidator<BillingImportRequest> validator) : ControllerBase
{
    [HttpPost("import")]
    [ProducesResponseType<BillingImportResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ImportAsync([FromBody] BillingImportRequest request, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var result = await governanceService.ImportBillingAsync(request, ct);
        return Ok(result);
    }

    [HttpPost("import-file")]
    [RequestSizeLimit(50_000_000)]
    [ProducesResponseType<BillingImportResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ImportFileAsync(
        [FromForm] string idempotencyKey,
        IFormFile? file,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid IdempotencyKey", detail: "IdempotencyKey is required.");

        if (file is null || file.Length == 0)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid CSV file", detail: "A non-empty FOCUS CSV file is required.");

        await using var stream = file.OpenReadStream();
        var result = await governanceService.ImportBillingStreamAsync(idempotencyKey, stream, ct);
        return Ok(result);
    }
}

[ApiController]
[Route("api/v1/costs")]
public sealed class CostsController(FinOpsGovernanceService governanceService) : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType<CostSummaryDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummaryAsync(
        [FromQuery] string? provider,
        [FromQuery] string? costCenterCode,
        CancellationToken ct)
    {
        var summary = await governanceService.GetCostSummaryAsync(provider, costCenterCode, ct);
        return Ok(summary);
    }

    [HttpGet("export/csv")]
    [Produces("text/csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportCsvAsync(
        [FromQuery] string? provider,
        [FromQuery] string? costCenterCode,
        CancellationToken ct)
    {
        var csv = await governanceService.ExportCostCsvAsync(provider, costCenterCode, ct);
        var bytes = Encoding.UTF8.GetBytes(csv);
        var fileName = $"finopscore-executive-report-{DateTime.UtcNow:yyyyMMdd}.csv";
        return File(bytes, "text/csv", fileName);
    }
}

[ApiController]
[Route("api/v1/recommendations")]
public sealed class RecommendationsController(
    FinOpsGovernanceService governanceService,
    IValidator<ApplyRecommendationRequest> validator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RecommendationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync(
        [FromQuery] string? provider,
        [FromQuery] string? status,
        CancellationToken ct)
    {
        var items = await governanceService.GetRecommendationsAsync(provider, status, ct);
        return Ok(items);
    }

    [HttpPost("{id:guid}/apply")]
    [ProducesResponseType<RecommendationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApplyAsync(Guid id, [FromBody] ApplyRecommendationRequest request, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var updated = await governanceService.ApplyRecommendationAsync(id, request, ct);
        if (updated is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Recommendation not found", detail: $"Recommendation '{id}' does not exist.");

        return Ok(updated);
    }
}

[ApiController]
[Route("api/v1/budgets")]
public sealed class BudgetsController(
    FinOpsGovernanceService governanceService,
    IValidator<CreateBudgetRequest> validator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<BudgetsOverviewDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverviewAsync([FromQuery] int? year, [FromQuery] int? month, CancellationToken ct)
    {
        var overview = await governanceService.GetBudgetsOverviewAsync(year, month, ct);
        return Ok(overview);
    }

    [HttpPost]
    [ProducesResponseType<BudgetStatusDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpsertAsync([FromBody] CreateBudgetRequest request, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var result = await governanceService.UpsertBudgetAsync(request, ct);
        return Ok(result);
    }
}
