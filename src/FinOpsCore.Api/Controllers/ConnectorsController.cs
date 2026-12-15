using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinOpsCore.Api.Controllers;

[ApiController]
[Route("api/v1/connectors")]
public sealed class ConnectorsController(
    IEnumerable<ICloudBillingConnector> connectors,
    FinOpsGovernanceService governanceService) : ControllerBase
{
    [HttpPost("sync/{provider}")]
    [ProducesResponseType<BillingImportResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SyncAsync(string provider, CancellationToken ct)
    {
        var connector = connectors.FirstOrDefault(c =>
            string.Equals(c.Provider, provider, StringComparison.OrdinalIgnoreCase));

        if (connector is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Cloud connector not found",
                detail: $"No billing connector is registered for provider '{provider}'.");
        }

        var records = await connector.FetchLatestRecordsAsync(ct);
        var idempotencyKey = $"connector-{connector.Provider.ToLowerInvariant()}-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}";
        var request = new BillingImportRequest(idempotencyKey, FocusCsvContent: null, Records: records);

        var result = await governanceService.ImportBillingAsync(request, ct);
        return Ok(result);
    }
}
