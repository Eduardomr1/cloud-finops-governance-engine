using System.Net;
using System.Net.Http.Json;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinOpsCore.IntegrationTests;

public sealed class FinOpsAdvancedEndpointsTests(FinOpsWebApplicationFactory factory)
    : IClassFixture<FinOpsWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ConnectorSync_Aws_ReturnsOk_WithImportedRecords()
    {
        var resp = await _client.PostAsync("/api/v1/connectors/sync/AWS", null);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var result = await resp.Content.ReadFromJsonAsync<BillingImportResult>();
        Assert.NotNull(result);
        Assert.True(result!.RecordsImported > 0);
    }

    [Fact]
    public async Task ConnectorSync_UnknownProvider_ReturnsNotFound()
    {
        var resp = await _client.PostAsync("/api/v1/connectors/sync/UNKNOWN", null);

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/costs/forecast")]
    [InlineData("/api/v1/costs/anomalies")]
    public async Task Analytics_Endpoints_ReturnOk(string url)
    {
        var resp = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task AcknowledgeAlert_RandomGuid_ReturnsNotFound()
    {
        var resp = await _client.PostAsync($"/api/v1/budgets/alerts/{Guid.NewGuid()}/acknowledge", null);

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task AcknowledgeAlert_ExistingTriggeredAlert_ReturnsOk()
    {
        var budgetResp = await _client.PostAsJsonAsync("/api/v1/budgets", new CreateBudgetRequest(
            "CC-ACK", "Ack Center", 2026, 11, 100m, 80m, 100m));
        budgetResp.EnsureSuccessStatusCode();

        const string csv = """
            ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
            AWS,109876543210,aws-prod,CC-ACK,Ack Center,2026-11-01,2026-11-30,Amazon EC2,Compute,i-ack-1,worker-ack,m6i.2xlarge,us-east-1,720,Hours,500.00,500.00,USD,50,true
            """;
        var importResp = await _client.PostAsJsonAsync(
            "/api/v1/billing/import", new BillingImportRequest("ack-batch-001", csv, null));
        importResp.EnsureSuccessStatusCode();

        Guid alertId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FinOpsDbContext>();
            alertId = await db.BudgetAlerts.Select(a => a.Id).FirstAsync();
        }

        var resp = await _client.PostAsync($"/api/v1/budgets/alerts/{alertId}/acknowledge", null);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var dto = await resp.Content.ReadFromJsonAsync<BudgetAlertDto>();
        Assert.NotNull(dto);
        Assert.Equal(alertId, dto!.Id);
        Assert.True(dto.IsAcknowledged);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task HealthEndpoints_ReturnOk_Healthy(string url)
    {
        var resp = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("Healthy", body);
    }
}
