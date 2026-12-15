using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.Validators;
using FinOpsCore.Infrastructure.Connectors;

namespace FinOpsCore.UnitTests;

public sealed class CloudConnectorsTests
{
    private readonly FocusBillingRecordInputValidator _validator = new();

    public static TheoryData<ICloudBillingConnector, string> Connectors => new()
    {
        { new AwsCurConnector(), "AWS" },
        { new AzureCostManagementConnector(), "Azure" },
        { new GcpBigQueryConnector(), "GCP" }
    };

    [Theory]
    [MemberData(nameof(Connectors))]
    public async Task FetchLatestRecordsAsync_ReturnsValidNormalizedFocusRecords(
        ICloudBillingConnector connector,
        string expectedProvider)
    {
        Assert.Equal(expectedProvider, connector.Provider);

        var records = await connector.FetchLatestRecordsAsync(CancellationToken.None);

        Assert.NotEmpty(records);
        Assert.All(records, record =>
        {
            Assert.Equal(expectedProvider, record.Provider);
            Assert.False(string.IsNullOrWhiteSpace(record.ExternalAccountId));
            Assert.False(string.IsNullOrWhiteSpace(record.AccountName));
            Assert.False(string.IsNullOrWhiteSpace(record.CostCenterCode));
            Assert.False(string.IsNullOrWhiteSpace(record.ServiceName));
            Assert.False(string.IsNullOrWhiteSpace(record.ResourceId));
            Assert.True(record.BillingPeriodStart <= record.BillingPeriodEnd);
            Assert.True(record.BilledCost >= 0m);
            Assert.True(record.EffectiveCost >= 0m);
            Assert.Equal("USD", record.Currency);

            var validation = _validator.Validate(record);
            Assert.True(validation.IsValid, string.Join("; ", validation.Errors.Select(e => e.ErrorMessage)));
        });
    }

    [Theory]
    [MemberData(nameof(Connectors))]
    public async Task FetchLatestRecordsAsync_WhenCancelled_ThrowsOperationCanceledException(
        ICloudBillingConnector connector,
        string _)
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => connector.FetchLatestRecordsAsync(cts.Token));
    }

    [Fact]
    public async Task AwsCurConnector_IncludesUnattachedStorageForIdleAnalysis()
    {
        var connector = new AwsCurConnector();

        var records = await connector.FetchLatestRecordsAsync(CancellationToken.None);

        Assert.Contains(records, r => !r.IsAttached && r.ServiceCategory == "Storage");
    }

    [Fact]
    public async Task AzureCostManagementConnector_IncludesUnderutilizedComputeForIdleAnalysis()
    {
        var connector = new AzureCostManagementConnector();

        var records = await connector.FetchLatestRecordsAsync(CancellationToken.None);

        Assert.Contains(records, r => r.AvgCpuUtilizationPct is < 10m && r.ServiceCategory == "Compute");
    }

    [Fact]
    public async Task GcpBigQueryConnector_IncludesUnassignedNetworkIpForIdleAnalysis()
    {
        var connector = new GcpBigQueryConnector();

        var records = await connector.FetchLatestRecordsAsync(CancellationToken.None);

        Assert.Contains(records, r => !r.IsAttached && r.ServiceCategory == "Networking");
    }
}
