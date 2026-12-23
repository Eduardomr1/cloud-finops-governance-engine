using System.Net;
using System.Net.Http.Json;
using System.Text;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.IntegrationTests;

public sealed class FinOpsWave3IntegrationTests(FinOpsWebApplicationFactory factory)
    : IClassFixture<FinOpsWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task DismissRecommendation_ValidId_TransitionsToDismissedAndReturnsOk()
    {
        const string csv = """
            ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
            AWS,109876543210,aws-prod,CC-WAVE3-DISMISS,Wave3 Dismiss,2026-12-01,2026-12-31,Amazon EC2,Compute,i-wave3-dismiss-1,worker-dismiss-1,m6i.xlarge,us-east-1,720,Hours,400.00,400.00,USD,4.5,true
            """;

        var importResp = await _client.PostAsJsonAsync(
            "/api/v1/billing/import",
            new BillingImportRequest($"wave3-dismiss-{Guid.NewGuid():N}", csv, null));
        importResp.EnsureSuccessStatusCode();

        var pending = await _client.GetFromJsonAsync<List<RecommendationDto>>("/api/v1/recommendations?status=Pending");
        Assert.NotNull(pending);
        var target = Assert.Single(pending!, r => r.ResourceId == "i-wave3-dismiss-1");

        var dismissResp = await _client.PostAsJsonAsync(
            $"/api/v1/recommendations/{target.Id}/dismiss",
            new DismissRecommendationRequest("finops-reviewer@finopscore.io", "Intentional burst capacity"));

        Assert.Equal(HttpStatusCode.OK, dismissResp.StatusCode);
        var dismissed = await dismissResp.Content.ReadFromJsonAsync<RecommendationDto>();
        Assert.NotNull(dismissed);
        Assert.Equal(target.Id, dismissed!.Id);
        Assert.Equal("Dismissed", dismissed.Status);
        Assert.Equal("finops-reviewer@finopscore.io", dismissed.AppliedBy);

        var dismissedList = await _client.GetFromJsonAsync<List<RecommendationDto>>("/api/v1/recommendations?status=Dismissed");
        Assert.NotNull(dismissedList);
        Assert.Contains(dismissedList!, r => r.Id == target.Id && r.Status == "Dismissed");
    }

    [Fact]
    public async Task DismissRecommendation_UnknownGuid_ReturnsNotFound()
    {
        var resp = await _client.PostAsJsonAsync(
            $"/api/v1/recommendations/{Guid.NewGuid()}/dismiss",
            new DismissRecommendationRequest("finops-reviewer@finopscore.io", null));

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task GetSavingsSummary_ReturnsAccuratePendingRealizedAndCaptureRate()
    {
        const string csv = """
            ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
            AWS,109876543210,aws-prod,CC-WAVE3-SAV,Wave3 Savings,2026-12-01,2026-12-31,Amazon EC2,Compute,i-wave3-sav-1,worker-sav-1,m6i.2xlarge,us-east-1,720,Hours,800.00,800.00,USD,5.0,true
            Azure,sub-001,az-prod,CC-WAVE3-SAV,Wave3 Savings,2026-12-01,2026-12-31,Azure Disk,Storage,disk-wave3-sav-2,orphan-sav-2,Premium_LRS,eastus2,500,GB-Month,300.00,300.00,USD,,false
            """;

        var importResp = await _client.PostAsJsonAsync(
            "/api/v1/billing/import",
            new BillingImportRequest($"wave3-savings-{Guid.NewGuid():N}", csv, null));
        importResp.EnsureSuccessStatusCode();

        var pending = await _client.GetFromJsonAsync<List<RecommendationDto>>("/api/v1/recommendations?status=Pending");
        Assert.NotNull(pending);
        var toApply = Assert.Single(pending!, r => r.ResourceId == "i-wave3-sav-1");

        var applyResp = await _client.PostAsJsonAsync(
            $"/api/v1/recommendations/{toApply.Id}/apply",
            new ApplyRecommendationRequest("finops-lead@finopscore.io"));
        applyResp.EnsureSuccessStatusCode();

        var allRecs = await _client.GetFromJsonAsync<List<RecommendationDto>>("/api/v1/recommendations");
        Assert.NotNull(allRecs);

        var expectedPendingMonthly = decimal.Round(
            allRecs!.Where(r => r.Status == "Pending").Sum(r => r.EstimatedMonthlySavingsUsd),
            2,
            MidpointRounding.AwayFromZero);
        var expectedRealizedMonthly = decimal.Round(
            allRecs.Where(r => r.Status == "Applied").Sum(r => r.EstimatedMonthlySavingsUsd),
            2,
            MidpointRounding.AwayFromZero);
        var expectedRealizedAnnual = decimal.Round(
            allRecs.Where(r => r.Status == "Applied").Sum(r => r.EstimatedAnnualSavingsUsd),
            2,
            MidpointRounding.AwayFromZero);
        var expectedPendingCount = allRecs.Count(r => r.Status == "Pending");
        var expectedAppliedCount = allRecs.Count(r => r.Status == "Applied");
        var expectedDismissedCount = allRecs.Count(r => r.Status == "Dismissed");
        var totalAddressable = expectedPendingMonthly + expectedRealizedMonthly;
        var expectedCaptureRatePct = totalAddressable > 0m
            ? decimal.Round((expectedRealizedMonthly / totalAddressable) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        var summaryResp = await _client.GetAsync("/api/v1/recommendations/savings-summary");
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);

        var summary = await summaryResp.Content.ReadFromJsonAsync<SavingsSummaryResult>();
        Assert.NotNull(summary);
        Assert.True(summary!.PendingMonthlyUsd > 0m);
        Assert.True(summary.RealizedMonthlyUsd > 0m);
        Assert.Equal(expectedPendingMonthly, summary.PendingMonthlyUsd);
        Assert.Equal(expectedRealizedMonthly, summary.RealizedMonthlyUsd);
        Assert.Equal(expectedRealizedAnnual, summary.RealizedAnnualUsd);
        Assert.Equal(expectedPendingCount, summary.PendingCount);
        Assert.Equal(expectedAppliedCount, summary.AppliedCount);
        Assert.Equal(expectedDismissedCount, summary.DismissedCount);
        Assert.Equal(expectedCaptureRatePct, summary.CaptureRatePct);
    }

    [Fact]
    public async Task GetCostLineItems_WithPagination_ReturnsPagedResultWithMetadata()
    {
        var sb = new StringBuilder();
        sb.AppendLine("ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached");
        for (var i = 1; i <= 5; i++)
        {
            sb.AppendLine($"GCP,gcp-wave3-01,gcp-wave3,CC-WAVE3-PAGE,Wave3 Paging,2026-12-01,2026-12-31,Compute Engine,Compute,vm-wave3-page-{i},worker-page-{i},e2-medium,us-central1,10,Hours,25.00,25.00,USD,50.0,true");
        }

        var importResp = await _client.PostAsJsonAsync(
            "/api/v1/billing/import",
            new BillingImportRequest($"wave3-paging-{Guid.NewGuid():N}", sb.ToString(), null));
        importResp.EnsureSuccessStatusCode();

        var resp = await _client.GetAsync("/api/v1/costs/line-items?page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var paged = await resp.Content.ReadFromJsonAsync<PagedResult<CostLineItem>>();
        Assert.NotNull(paged);
        Assert.Equal(1, paged!.Page);
        Assert.Equal(2, paged.PageSize);
        Assert.Equal(2, paged.Items.Count);
        Assert.True(paged.TotalCount >= 5);
        Assert.Equal((int)Math.Ceiling(paged.TotalCount / 2.0), paged.TotalPages);
    }

    [Fact]
    public async Task CorrelationIdHeader_EchoesProvidedHeader_AndGeneratesWhenOmitted()
    {
        const string providedCorrelationId = "wave3-corr-id-12345";
        using var echoRequest = new HttpRequestMessage(HttpMethod.Get, "/health");
        echoRequest.Headers.Add("X-Correlation-Id", providedCorrelationId);

        var echoResponse = await _client.SendAsync(echoRequest);
        Assert.Equal(HttpStatusCode.OK, echoResponse.StatusCode);
        Assert.True(echoResponse.Headers.TryGetValues("X-Correlation-Id", out var echoedValues));
        Assert.Equal(providedCorrelationId, Assert.Single(echoedValues));

        var generatedResponse = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, generatedResponse.StatusCode);
        Assert.True(generatedResponse.Headers.TryGetValues("X-Correlation-Id", out var generatedValues));
        var generatedCorrelationId = Assert.Single(generatedValues);
        Assert.False(string.IsNullOrWhiteSpace(generatedCorrelationId));
        Assert.True(Guid.TryParseExact(generatedCorrelationId, "N", out _));
    }
}
