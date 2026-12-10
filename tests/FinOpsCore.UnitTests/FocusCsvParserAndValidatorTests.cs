using FinOpsCore.Application.DTOs;
using FinOpsCore.Application.Services;
using FinOpsCore.Application.Validators;

namespace FinOpsCore.UnitTests;

public sealed class FocusCsvParserAndValidatorTests
{
    [Fact]
    public void Parse_ValidFocusCsv_ReturnsNormalizedRecords()
    {
        const string csv = """
            ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
            AWS,109876543210,aws-prod,CC-PLATFORM,Core Platform,2026-12-01,2026-12-31,Amazon EC2,Compute,i-123,web-01,m6i.large,us-east-1,720,Hours,500.00,450.00,USD,7.5,true
            Azure,sub-001,az-prod,CC-PRODUCT,Product Eng,2026-12-01,2026-12-31,Azure Disk,Storage,disk-99,orphan-disk,Premium_LRS,eastus2,512,GB-Month,120.00,120.00,USD,,false
            """;

        var parser = new FocusCsvParser();
        var records = parser.Parse(csv);

        Assert.Equal(2, records.Count);
        Assert.Equal("AWS", records[0].Provider);
        Assert.Equal(7.5m, records[0].AvgCpuUtilizationPct);
        Assert.True(records[0].IsAttached);
        Assert.Equal("Azure", records[1].Provider);
        Assert.False(records[1].IsAttached);
    }

    [Fact]
    public void Parse_HeaderOnlyCsv_ThrowsFormatException()
    {
        var parser = new FocusCsvParser();
        Assert.Throws<FormatException>(() => parser.Parse("ProviderName,ServiceName,BilledCost"));
    }

    [Fact]
    public void Validator_RejectsEmptyImportRequest()
    {
        var validator = new BillingImportRequestValidator();
        var result = validator.Validate(new BillingImportRequest("batch-1", null, null));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_RejectsInvalidBudgetThreshold()
    {
        var validator = new CreateBudgetRequestValidator();
        var result = validator.Validate(new CreateBudgetRequest("CC-PLATFORM", "Platform", 2026, 12, 5000m, 95m, 80m));
        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ParseStreamAsync_LargeFocusCsv_StreamsAllRows()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached");
        for (var i = 0; i < 10500; i++)
        {
            sb.AppendLine($"AWS,109876543210,aws-prod,CC-PLATFORM,Core Platform,2026-12-01,2026-12-31,Amazon EC2,Compute,i-{i},node-{i},m6i.large,us-east-1,1,Hours,1.50,1.25,USD,45.0,true");
        }

        await using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(sb.ToString()));
        var parser = new FocusCsvParser();
        var count = 0;
        await foreach (var _ in parser.ParseStreamAsync(stream))
            count++;

        Assert.Equal(10500, count);
    }

    [Fact]
    public async Task ParseStreamAsync_HeaderOnlyStream_ThrowsFormatException()
    {
        await using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("ProviderName,ServiceName,BilledCost\n"));
        var parser = new FocusCsvParser();

        await Assert.ThrowsAsync<FormatException>(async () =>
        {
            await foreach (var _ in parser.ParseStreamAsync(stream))
            {
            }
        });
    }
}
