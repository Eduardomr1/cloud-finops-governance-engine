using System.Net;
using System.Text.Json;
using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;
using FinOpsCore.Infrastructure.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinOpsCore.UnitTests;

public sealed class AlertNotifierTests
{
    [Fact]
    public async Task NotifyAsync_WhenWebhookUrlIsNotConfigured_IsNoOp()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var httpClient = new HttpClient(handler);
        var sut = new WebhookAlertNotifier(httpClient, configuration, NullLogger<WebhookAlertNotifier>.Instance);

        var alert = CreateSampleAlert();
        await sut.NotifyAsync(alert, CancellationToken.None);

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task NotifyAsync_WhenWebhookUrlIsWhitespace_IsNoOp()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [WebhookAlertNotifier.WebhookUrlConfigKey] = "   "
            })
            .Build();

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var httpClient = new HttpClient(handler);
        var sut = new WebhookAlertNotifier(httpClient, configuration, NullLogger<WebhookAlertNotifier>.Instance);

        await sut.NotifyAsync(CreateSampleAlert(), CancellationToken.None);

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task NotifyAsync_WhenWebhookUrlIsConfigured_PostsAlertJsonPayload()
    {
        const string webhookUrl = "https://hooks.example.test/finops-alerts";
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [WebhookAlertNotifier.WebhookUrlConfigKey] = webhookUrl
            })
            .Build();

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        using var httpClient = new HttpClient(handler);
        var sut = new WebhookAlertNotifier(httpClient, configuration, NullLogger<WebhookAlertNotifier>.Instance);

        var alert = CreateSampleAlert();
        await sut.NotifyAsync(alert, CancellationToken.None);

        var recorded = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, recorded.Method);
        Assert.Equal(new Uri(webhookUrl), recorded.RequestUri);
        Assert.NotNull(recorded.Body);

        using var doc = JsonDocument.Parse(recorded.Body!);
        var root = doc.RootElement;
        Assert.Equal(alert.Id, root.GetProperty("id").GetGuid());
        Assert.Equal("Breach", root.GetProperty("severity").GetString());
        Assert.Equal(alert.ConsumedAmountUsd, root.GetProperty("consumedAmountUsd").GetDecimal());
        Assert.Equal(alert.Message, root.GetProperty("message").GetString());
    }

    [Fact]
    public async Task NotifyAsync_WhenWebhookReturnsServerError_DoesNotThrow()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [WebhookAlertNotifier.WebhookUrlConfigKey] = "https://hooks.example.test/finops-alerts"
            })
            .Build();

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var httpClient = new HttpClient(handler);
        var sut = new WebhookAlertNotifier(httpClient, configuration, NullLogger<WebhookAlertNotifier>.Instance);

        await sut.NotifyAsync(CreateSampleAlert(), CancellationToken.None);

        Assert.Single(handler.Requests);
    }

    private static BudgetAlert CreateSampleAlert() =>
        new()
        {
            Id = Guid.NewGuid(),
            BudgetId = Guid.NewGuid(),
            CostCenterId = Guid.NewGuid(),
            Severity = AlertSeverity.Breach,
            ConsumedAmountUsd = 12500.00m,
            BudgetLimitUsd = 10000.00m,
            UtilizationPct = 125.00m,
            Message = "Cost center CC-PLATFORM breached 100% monthly budget."
        };

    private sealed record RecordedRequest(HttpMethod Method, Uri? RequestUri, string? Body);

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        public List<RecordedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            Requests.Add(new RecordedRequest(request.Method, request.RequestUri, body));
            return responder(request);
        }
    }
}
