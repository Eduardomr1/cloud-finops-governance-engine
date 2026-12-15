using System.Threading.RateLimiting;
using FinOpsCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FinOpsCore.Api.Extensions;

public static class ObservabilityAndRateLimitExtensions
{
    public const string IngestRateLimitPolicyName = "finops-ingest";

    public static IServiceCollection AddFinOpsRateLimiting(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddFixedWindowLimiter(IngestRateLimitPolicyName, limiterOptions =>
            {
                limiterOptions.PermitLimit = 60;
                limiterOptions.Window = TimeSpan.FromMinutes(1);
                limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                limiterOptions.QueueLimit = 0;
            });

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Rate limit exceeded",
                        Detail = "Too many billing ingestion requests. Please retry later.",
                        Instance = context.HttpContext.Request.Path,
                        Type = "https://httpstatuses.com/429"
                    },
                    cancellationToken);
            };
        });

        return services;
    }

    public static IEndpointRouteBuilder MapFinOpsHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet("/health/live", () =>
            Results.Ok(new
            {
                status = "Healthy",
                check = "live",
                timestampUtc = DateTime.UtcNow
            }));

        endpoints.MapGet("/health/ready", async (FinOpsDbContext dbContext, CancellationToken ct) =>
        {
            var canConnect = await dbContext.Database.CanConnectAsync(ct);
            if (!canConnect)
            {
                return Results.Json(
                    new
                    {
                        status = "Unhealthy",
                        check = "ready",
                        database = "Disconnected",
                        timestampUtc = DateTime.UtcNow
                    },
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            return Results.Ok(new
            {
                status = "Healthy",
                check = "ready",
                database = "Connected",
                timestampUtc = DateTime.UtcNow
            });
        });

        return endpoints;
    }
}
