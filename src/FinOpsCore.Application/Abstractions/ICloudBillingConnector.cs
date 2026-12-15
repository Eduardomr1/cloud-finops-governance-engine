using FinOpsCore.Application.DTOs;

namespace FinOpsCore.Application.Abstractions;

/// <summary>
/// Adapter interface for fetching normalized FOCUS billing records from a cloud provider.
/// </summary>
public interface ICloudBillingConnector
{
    string Provider { get; }

    Task<IReadOnlyList<FocusBillingRecordInput>> FetchLatestRecordsAsync(CancellationToken ct);
}
