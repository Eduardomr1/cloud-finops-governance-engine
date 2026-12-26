using FinOpsCore.Application.Services;
using FinOpsCore.Domain.Entities;

namespace FinOpsCore.UnitTests;

public sealed class AuditBundleExportServiceTests
{
    private readonly AuditBundleExportService _service = new(new CsvExportService());

    private static readonly IReadOnlyDictionary<string, decimal> RatesToUsd = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
    {
        ["USD"] = 1.0m,
        ["EUR"] = 1.085m,
        ["GBP"] = 1.27m,
        ["MXN"] = 0.05m
    };

    private static CostLineItem CreateItem(string provider, string resourceId, decimal billedUsd, decimal effectiveUsd, DateOnly date) => new()
    {
        ImportBatchId = Guid.NewGuid(),
        CloudAccountId = Guid.NewGuid(),
        CostCenterId = Guid.NewGuid(),
        BillingPeriodStart = date,
        BillingPeriodEnd = date,
        Provider = provider,
        ServiceName = "Amazon EC2",
        ServiceCategory = "Compute",
        ResourceId = resourceId,
        ResourceName = resourceId,
        ResourceType = "m6i.large",
        Region = "us-east-1",
        UsageQuantity = 24m,
        UsageUnit = "Hours",
        BilledCost = billedUsd,
        EffectiveCost = effectiveUsd,
        Currency = "USD"
    };

    [Fact]
    public void BuildJsonAuditBundle_ConvertsCurrencyAndProducesDeterministicSha256Checksum()
    {
        var itemB = CreateItem("GCP", "res-b", 100m, 80m, new DateOnly(2026, 12, 2));
        var itemA = CreateItem("AWS", "res-a", 50m, 50m, new DateOnly(2026, 12, 1));
        var fixedTime = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

        // Input order differs ([B, A] vs [A, B]) -> output and checksum must be identical
        var bundle1 = _service.BuildJsonAuditBundle([itemB, itemA], "MXN", RatesToUsd, null, "CC-ENG", fixedTime);
        var bundle2 = _service.BuildJsonAuditBundle([itemA, itemB], "MXN", RatesToUsd, null, "CC-ENG", fixedTime);

        Assert.Equal("FOCUS-1.0", bundle1.SchemaVersion);
        Assert.Equal("MXN", bundle1.Currency);
        Assert.Equal(2, bundle1.RecordCount);
        // 50 USD / 0.05 = 1000 MXN; 100 USD / 0.05 = 2000 MXN => total billed = 3000 MXN
        Assert.Equal(3000.0000m, bundle1.TotalBilledCost);
        // 50 USD / 0.05 = 1000 MXN; 80 USD / 0.05 = 1600 MXN => total effective = 2600 MXN
        Assert.Equal(2600.0000m, bundle1.TotalEffectiveCost);
        Assert.Equal(bundle1.ChecksumSha256, bundle2.ChecksumSha256);
        Assert.Equal(64, bundle1.ChecksumSha256.Length);
        Assert.Equal("res-a", bundle1.Items[0].ResourceId);
        Assert.Equal("res-b", bundle1.Items[1].ResourceId);
    }

    [Fact]
    public void BuildCsvAuditBundle_ConvertsCurrencyToTargetAndMatchesCanonicalFormat()
    {
        var item = CreateItem("AWS", "res-1", 108.50m, 108.50m, new DateOnly(2026, 12, 1));

        var (csv, checksum) = _service.BuildCsvAuditBundle([item], "EUR", RatesToUsd);

        Assert.Contains("100.0000,100.0000,EUR", csv);
        Assert.Equal(64, checksum.Length);
    }

    [Fact]
    public void BuildJsonAuditBundle_UnsupportedCurrency_ThrowsInvalidOperationException()
    {
        var item = CreateItem("AWS", "res-1", 10m, 10m, new DateOnly(2026, 12, 1));

        Assert.Throws<InvalidOperationException>(() =>
            _service.BuildJsonAuditBundle([item], "JPY", RatesToUsd, null, null));
    }
}
