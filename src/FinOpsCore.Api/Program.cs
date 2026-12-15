using FinOpsCore.Api.Extensions;
using FinOpsCore.Api.Middleware;
using FinOpsCore.Application;
using FinOpsCore.Application.Abstractions;
using FinOpsCore.Infrastructure;
using FinOpsCore.Infrastructure.Notifications;
using FinOpsCore.Infrastructure.Observability;
using OpenTelemetry.Metrics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFinOpsApplication();
builder.Services.AddFinOpsInfrastructure(builder.Configuration);
builder.Services.AddHttpClient<IAlertNotifier, WebhookAlertNotifier>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "FinOpsCore Governance Engine API",
        Version = "v1",
        Description = "Enterprise Multi-Cloud FinOps Ingestion, Idle Resource Analysis, and Budget Governance API"
    });
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddFinOpsRateLimiting();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FinOpsWeb", policy =>
        policy.WithOrigins("http://localhost:4200", "http://localhost:8080")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics.AddMeter(FinOpsMetrics.MeterName);
        metrics.AddPrometheusExporter();
    });

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("FinOpsWeb");
app.UseRateLimiter();
app.MapControllers();
app.MapPrometheusScrapingEndpoint("/metrics");
app.MapFinOpsHealthEndpoints();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "FinOpsCore.Api" }));

app.Run();

public partial class Program;
