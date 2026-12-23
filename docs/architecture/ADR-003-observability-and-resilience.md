# ADR-003: Observability and API Resilience

Status: Accepted

## Context
FinOpsCore exposes multi-cloud billing ingestion, cost analytics, and budget governance endpoints that run in containerized environments. Operators need Prometheus-compatible telemetry, end-to-end request correlation in logs, consistent machine-readable error responses, and protection against bursty billing ingestion traffic.

## Decision
- **OpenTelemetry Prometheus `/metrics`:**
  - `FinOpsMetrics` (`FinOpsCore.Infrastructure.Observability`) registers an `IMeterFactory` meter named `FinOpsCore.Engine` with counters for `finops.billing.records.imported`, `finops.billing.cost.ingested` (USD), `finops.recommendations.applied`, `finops.recommendations.savings.monthly` (USD), and `finops.budgets.alerts.triggered`.
  - `FinOpsCore.Api` configures OpenTelemetry metrics with `AddPrometheusExporter()` and exposes the scrape endpoint at `/metrics` via `MapPrometheusScrapingEndpoint("/metrics")`, alongside `/health/live` and `/health/ready` readiness/liveness probes.
- **Correlation ID Propagation (`CorrelationIdMiddleware`):**
  - Runs first in the ASP.NET Core pipeline, reading `X-Correlation-Id` from incoming request headers or generating a 32-character GUID (`Guid.NewGuid().ToString("N")`) when absent.
  - Assigns the value to `HttpContext.TraceIdentifier`, echoes `X-Correlation-Id` on the response headers, and opens an `ILogger` scope containing `CorrelationId` for all downstream logs.
- **RFC 7807 `ProblemDetails` (`GlobalExceptionHandler`):**
  - Registers `AddProblemDetails()` and `GlobalExceptionHandler : IExceptionHandler` via `UseExceptionHandler()`.
  - Maps `FormatException`, `InvalidOperationException`, and `ArgumentException` to `400 Bad Request`, and unhandled exceptions to `500 Internal Server Error`, returning structured RFC 7807 `ProblemDetails` JSON (`status`, `title`, `detail`, `instance`, `type`).
- **Fixed-Window Rate Limiting (`ObservabilityAndRateLimitExtensions`):**
  - `AddFinOpsRateLimiting()` configures ASP.NET Core rate limiting with the `finops-ingest` fixed-window policy (`PermitLimit = 60`, `Window = 1 minute`, `QueueLimit = 0`), applied via `[EnableRateLimiting("finops-ingest")]` on the `api/v1/billing` controller.
  - Rejected requests return `429 Too Many Requests` with an RFC 7807 `ProblemDetails` payload.

## Consequences
- Prometheus and Grafana can scrape business and operational FinOps KPIs out of the box, and every API request is traceable across logs and client responses via `X-Correlation-Id`.
- Clients and the Angular 19 SPA receive uniform RFC 7807 `ProblemDetails` payloads for both domain validation errors and `429` throttling responses.
- Fixed-window rate limiting is per-instance in memory; horizontal multi-replica deployments will require a distributed rate-limit store or API gateway enforcement if global quotas are needed.
