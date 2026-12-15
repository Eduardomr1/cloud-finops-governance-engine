using FinOpsCore.Application.DTOs;
using FinOpsCore.Application.Services;
using FinOpsCore.Domain.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinOpsCore.Api.Controllers;

[ApiController]
[Route("api/v1/costs")]
public sealed class AnalyticsController(FinOpsAnalyticsService analyticsService) : ControllerBase
{
    [HttpGet("forecast")]
    [ProducesResponseType<SpendForecastDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetForecastAsync(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] string? provider,
        [FromQuery] string? costCenterCode,
        CancellationToken ct)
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

        var forecast = await analyticsService.GetSpendForecastAsync(year, month, provider, costCenterCode, ct);
        return Ok(forecast);
    }

    [HttpGet("anomalies")]
    [ProducesResponseType<IReadOnlyList<SpendAnomalyDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAnomaliesAsync(
        [FromQuery] string? provider,
        [FromQuery] string? costCenterCode,
        [FromQuery] decimal threshold = SpendAnomalyDetector.DefaultZScoreThreshold,
        CancellationToken ct = default)
    {
        if (threshold <= 0m)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid Z-score threshold",
                detail: "Threshold must be greater than zero.");
        }

        var anomalies = await analyticsService.GetSpendAnomaliesAsync(provider, costCenterCode, threshold, ct);
        return Ok(anomalies);
    }
}
