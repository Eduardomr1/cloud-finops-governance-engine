using System.Net.Http.Json;
using FinOpsCore.Application.Abstractions;
using FinOpsCore.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FinOpsCore.Infrastructure.Notifications;

public sealed class WebhookAlertNotifier(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<WebhookAlertNotifier> logger) : IAlertNotifier
{
    public const string WebhookUrlConfigKey = "FinOps:WebhookUrl";

    public async Task NotifyAsync(BudgetAlert alert, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(alert);

        var webhookUrl = configuration[WebhookUrlConfigKey];
        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            logger.LogDebug(
                "Skipping webhook notification for budget alert {AlertId} because {ConfigKey} is not configured.",
                alert.Id,
                WebhookUrlConfigKey);
            return;
        }

        if (!Uri.TryCreate(webhookUrl, UriKind.Absolute, out var webhookUri) ||
            (webhookUri.Scheme != Uri.UriSchemeHttp && webhookUri.Scheme != Uri.UriSchemeHttps))
        {
            logger.LogWarning(
                "Skipping webhook notification for budget alert {AlertId} because {ConfigKey} is not a valid HTTP(S) URI.",
                alert.Id,
                WebhookUrlConfigKey);
            return;
        }

        var payload = new
        {
            alert.Id,
            alert.BudgetId,
            alert.CostCenterId,
            Severity = alert.Severity.ToString(),
            alert.ConsumedAmountUsd,
            alert.BudgetLimitUsd,
            alert.UtilizationPct,
            alert.Message,
            alert.TriggeredAtUtc
        };

        try
        {
            using var response = await httpClient.PostAsJsonAsync(webhookUri, payload, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Webhook notification for budget alert {AlertId} returned non-success status code {StatusCode}.",
                    alert.Id,
                    (int)response.StatusCode);
                return;
            }

            logger.LogInformation(
                "Sent webhook notification for budget alert {AlertId} ({Severity}) to {WebhookHost}.",
                alert.Id,
                alert.Severity,
                webhookUri.Host);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(
                ex,
                "Failed to deliver webhook notification for budget alert {AlertId} to {WebhookHost}.",
                alert.Id,
                webhookUri.Host);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(
                ex,
                "Webhook notification timed out for budget alert {AlertId} to {WebhookHost}.",
                alert.Id,
                webhookUri.Host);
        }
    }
}
