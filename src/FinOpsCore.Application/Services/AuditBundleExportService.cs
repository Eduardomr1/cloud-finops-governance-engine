using System.Security.Cryptography;
using System.Text;
using FinOpsCore.Domain.Entities;

namespace FinOpsCore.Application.Services;

public sealed record AuditBundleLineItemDto(
    string Provider,
    string ServiceName,
    string ServiceCategory,
    string ResourceId,
    string ResourceName,
    string ResourceType,
    string Region,
    DateOnly BillingPeriodStart,
    DateOnly BillingPeriodEnd,
    decimal UsageQuantity,
    string UsageUnit,
    decimal BilledCost,
    decimal EffectiveCost,
    string Currency);

public sealed record FocusAuditBundleDto(
    string SchemaVersion,
    DateTimeOffset GeneratedAtUtc,
    string? ProviderFilter,
    string? CostCenterCodeFilter,
    string Currency,
    decimal RateToUsd,
    int RecordCount,
    decimal TotalBilledCost,
    decimal TotalEffectiveCost,
    string ChecksumSha256,
    IReadOnlyList<AuditBundleLineItemDto> Items);

/// <summary>
/// Produces deterministic FOCUS CSV and JSON audit bundles converted to a requested
/// target currency using stored FX rate snapshots and verified with a SHA-256 checksum.
/// </summary>
public sealed class AuditBundleExportService(CsvExportService csvExportService)
{
    public const string FocusSchemaVersion = "FOCUS-1.0";

    public FocusAuditBundleDto BuildJsonAuditBundle(
        IEnumerable<CostLineItem> items,
        string? targetCurrency,
        IReadOnlyDictionary<string, decimal> ratesToUsd,
        string? providerFilter,
        string? costCenterCodeFilter,
        DateTimeOffset? generatedAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(ratesToUsd);

        var (currency, rateToUsd) = ResolveCurrencyRate(targetCurrency, ratesToUsd);
        var converted = ConvertAndSort(items, currency, rateToUsd);
        var canonicalCsv = csvExportService.ExportCostLineItems(converted);
        var checksum = ComputeSha256Hex(canonicalCsv);

        var dtoItems = converted
            .Select(x => new AuditBundleLineItemDto(
                x.Provider,
                x.ServiceName,
                x.ServiceCategory,
                x.ResourceId,
                x.ResourceName,
                x.ResourceType,
                x.Region,
                x.BillingPeriodStart,
                x.BillingPeriodEnd,
                x.UsageQuantity,
                x.UsageUnit,
                x.BilledCost,
                x.EffectiveCost,
                x.Currency))
            .ToList();

        var totalBilled = decimal.Round(dtoItems.Sum(x => x.BilledCost), 4, MidpointRounding.AwayFromZero);
        var totalEffective = decimal.Round(dtoItems.Sum(x => x.EffectiveCost), 4, MidpointRounding.AwayFromZero);

        return new FocusAuditBundleDto(
            FocusSchemaVersion,
            generatedAtUtc ?? DateTimeOffset.UtcNow,
            string.IsNullOrWhiteSpace(providerFilter) ? null : providerFilter.Trim(),
            string.IsNullOrWhiteSpace(costCenterCodeFilter) ? null : costCenterCodeFilter.Trim(),
            currency,
            rateToUsd,
            dtoItems.Count,
            totalBilled,
            totalEffective,
            checksum,
            dtoItems);
    }

    public (string CsvContent, string ChecksumSha256) BuildCsvAuditBundle(
        IEnumerable<CostLineItem> items,
        string? targetCurrency,
        IReadOnlyDictionary<string, decimal> ratesToUsd)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(ratesToUsd);

        var (currency, rateToUsd) = ResolveCurrencyRate(targetCurrency, ratesToUsd);
        var converted = ConvertAndSort(items, currency, rateToUsd);
        var canonicalCsv = csvExportService.ExportCostLineItems(converted);
        var checksum = ComputeSha256Hex(canonicalCsv);
        return (canonicalCsv, checksum);
    }

    private static (string Currency, decimal RateToUsd) ResolveCurrencyRate(
        string? targetCurrency,
        IReadOnlyDictionary<string, decimal> ratesToUsd)
    {
        var normalized = string.IsNullOrWhiteSpace(targetCurrency)
            ? "USD"
            : targetCurrency.Trim().ToUpperInvariant();

        if (normalized == "USD")
            return ("USD", 1.0m);

        if (!ratesToUsd.TryGetValue(normalized, out var rateToUsd) || rateToUsd <= 0m)
            throw new InvalidOperationException($"Unsupported or unconfigured export currency '{targetCurrency}'.");

        return (normalized, rateToUsd);
    }

    private static List<CostLineItem> ConvertAndSort(
        IEnumerable<CostLineItem> items,
        string currency,
        decimal rateToUsd) =>
        items
            .OrderBy(x => x.BillingPeriodStart)
            .ThenBy(x => x.Provider, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.ServiceName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.ResourceId, StringComparer.OrdinalIgnoreCase)
            .Select(x => new CostLineItem
            {
                Id = x.Id,
                ImportBatchId = x.ImportBatchId,
                CloudAccountId = x.CloudAccountId,
                CostCenterId = x.CostCenterId,
                BillingPeriodStart = x.BillingPeriodStart,
                BillingPeriodEnd = x.BillingPeriodEnd,
                Provider = x.Provider,
                ServiceName = x.ServiceName,
                ServiceCategory = x.ServiceCategory,
                ResourceId = x.ResourceId,
                ResourceName = x.ResourceName,
                ResourceType = x.ResourceType,
                Region = x.Region,
                UsageQuantity = x.UsageQuantity,
                UsageUnit = x.UsageUnit,
                BilledCost = ConvertFromUsd(x.BilledCost, rateToUsd),
                EffectiveCost = ConvertFromUsd(x.EffectiveCost, rateToUsd),
                Currency = currency,
                AvgCpuUtilizationPct = x.AvgCpuUtilizationPct,
                IsAttached = x.IsAttached,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToList();

    private static decimal ConvertFromUsd(decimal usdAmount, decimal rateToUsd) =>
        decimal.Round(usdAmount / rateToUsd, 4, MidpointRounding.AwayFromZero);

    private static string ComputeSha256Hex(string content)
    {
        var normalized = content.Replace("\r\n", "\n", StringComparison.Ordinal);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
