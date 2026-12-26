using System.Text;
using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinOpsCore.Api.Controllers;

[ApiController]
[Route("api/v1/costs/export")]
public sealed class AuditExportController(
    ICostAnalyticsQueryService queryService,
    IFinOpsRepository repository,
    AuditBundleExportService auditExportService) : ControllerBase
{
    public const string ChecksumHeaderName = "X-Audit-Checksum-Sha256";

    [HttpGet("audit-bundle")]
    [ProducesResponseType<FocusAuditBundleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportAuditBundleAsync(
        [FromQuery] string format = "json",
        [FromQuery] string? provider = null,
        [FromQuery] string? costCenterCode = null,
        [FromQuery] string currency = "USD",
        CancellationToken ct = default)
    {
        var normalizedFormat = string.IsNullOrWhiteSpace(format)
            ? "json"
            : format.Trim().ToLowerInvariant();

        if (normalizedFormat is not ("json" or "csv"))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid export format",
                detail: "Supported audit bundle formats are 'json' and 'csv'.");
        }

        var items = await queryService.GetCostLineItemsForExportAsync(provider, costCenterCode, ct);
        var rates = await repository.GetExchangeRatesToUsdAsync(ct);

        if (normalizedFormat == "csv")
        {
            var (csv, checksum) = auditExportService.BuildCsvAuditBundle(items, currency, rates);
            Response.Headers[ChecksumHeaderName] = checksum;
            var fileName = $"finopscore-audit-bundle-{currency.Trim().ToUpperInvariant()}-{DateTime.UtcNow:yyyyMMdd}.csv";
            return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
        }

        var bundle = auditExportService.BuildJsonAuditBundle(items, currency, rates, provider, costCenterCode);
        Response.Headers[ChecksumHeaderName] = bundle.ChecksumSha256;
        return Ok(bundle);
    }
}
