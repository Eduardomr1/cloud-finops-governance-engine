# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.2.0] - 2026-12-25

### Added

- **Canonical Domain Glossary & ADR Alignment:**
  - Added root `GLOSSARY.md` defining canonical FOCUS / FinOps domain vocabulary (`Cost Line Item`, `Cost Center`, `Efficiency Grade`, `Budget Alert`, `Anomaly Window`, `FX Rate Snapshot`, `Governance Policy`, `Chargeback`, `Showback`, `Commitment`, `Commitment Utilization`, `Commitment Coverage`).
  - Aligned `AGENTS.md` and `docs/agents/domain.md` to reference `docs/architecture/ADR-*.md` directly.
- **Commitment & RI/Savings Plan Utilization Engine:**
  - Added `CommitmentUtilizationAnalyzer` in `FinOpsCore.Domain` computing commitment coverage, utilization, unused commitment waste, realized discounts, and cross-cost-center reallocation recommendations.
  - Exposed `GET /api/v1/commitments/utilization` and `POST /api/v1/commitments/utilization/evaluate` in `CommitmentsController`.
  - Added standalone Angular 19 `CommitmentsComponent` (`/commitments`) displaying KPIs, reallocation recommendations, and coverage/utilization breakdown.
- **Budget Forecast & Burn-Rate Alert Simulator:**
  - Added `BudgetBurnRateSimulator` in `FinOpsCore.Domain` integrating `MonthlySpendForecaster` and `SpendAnomalyDetector` (`ADR-002`) with 95% confidence bounds and 80%/100%/120% threshold alerts (`Warning`, `Breach`, `Critical`).
  - Exposed `GET /api/v1/budgets/burn-rate-simulation` in `BudgetSimulationController`.
- **FOCUS CSV / JSON Audit Bundle Export:**
  - Added `AuditBundleExportService` and `GET /api/v1/costs/export/audit-bundle` supporting `format=json|csv`, `costCenterCode`, `provider`, and target `currency` FX conversion with deterministic row ordering and shared `X-Audit-Checksum-Sha256` verification.

## [1.1.0] - 2026-12-24

### Added

- **RBAC Auth Handler:**
  - Role-based access control authentication handler and policy enforcement across API endpoints.
- **Cost Center Efficiency Leaderboard:**
  - Cost-center efficiency ranking and leaderboard view comparing spend efficiency, realized savings, and budget governance across teams.
- **Playwright E2E Test Suite (`tests/e2e/`):**
  - Added `@playwright/test` configuration (`tests/e2e/playwright.config.ts`) and TypeScript smoke suite (`tests/e2e/finops.spec.ts`) covering Dashboard, Cost Explorer, Recommendations, Budgets & Alerts, and FOCUS Billing Import flows.
- **CI Security Scan:**
  - Added `Check vulnerable NuGet packages` (`dotnet list FinOpsCore.sln package --vulnerable --include-transitive`) to the `.NET 9 Build & Test` GitHub Actions job.

## [1.0.0] - 2026-12-23

### Added

- **SQL Server Database Schema, Views & Stored Procedures:**
  - Idempotent schema (`database/01_schema_finops.sql`), analytical views and `usp_EvaluateBudgetAlerts` stored procedure (`database/02_views_and_procs.sql`), and multi-cloud AWS/Azure/GCP seed dataset (`database/03_seed_data.sql`).
- **.NET 9 Clean Architecture Backend:**
  - Layered solution (`FinOpsCore.Domain`, `FinOpsCore.Application`, `FinOpsCore.Infrastructure`, `FinOpsCore.Api`) with EF Core 9 persistence, Dapper analytical queries, FluentValidation, and Swagger/OpenAPI support.
- **FOCUS Streaming Ingestion:**
  - Multi-cloud FOCUS CSV and JSON billing ingestion (`POST /api/v1/billing/import`, `POST /api/v1/billing/import-file`) with idempotent batch tracking via `ImportBatches`.
- **Multi-Currency USD Normalization:**
  - Preserves original billing amount and currency alongside USD-converted amounts using dated exchange rates for cross-provider cost comparison.
- **Cloud Billing Connectors:**
  - On-demand provider sync endpoint (`POST /api/v1/connectors/sync/{provider}`) supporting `AWS`, `Azure`, and `GCP` billing feeds.
- **Z-Score Anomaly Detection & Monthly Forecasting:**
  - Statistical Z-score spend spike detection across services and accounts (`GET /api/v1/costs/anomalies`) and end-of-month spend projection (`GET /api/v1/costs/forecast`), alongside cost summary (`GET /api/v1/costs/summary`), CSV export (`GET /api/v1/costs/export/csv`), and paginated FOCUS line items (`GET /api/v1/costs/line-items`).
- **Idle Resource Recommendations & Savings Summary:**
  - Automated detection of `UnattachedVolume`, `UnderutilizedCompute`, and `UnassignedIp` resources (`IdleResourceAnalyzer`), with `Apply` (`POST /api/v1/recommendations/{id}/apply`), `Dismiss` (`POST /api/v1/recommendations/{id}/dismiss`), and realized vs. pending savings KPIs (`GET /api/v1/recommendations/savings-summary`, `SavingsSummaryCalculator`).
- **Budget Governance & Webhook Alerts:**
  - Monthly cost-center budget evaluation (`Warning >= 80%`, `Breach >= 100%`) via `GET/POST /api/v1/budgets`, background evaluation (`BudgetEvaluationWorker`), alert acknowledgement (`POST /api/v1/budgets/alerts/{id}/acknowledge`), and outbound webhook notifications (`WebhookAlertNotifier`).
- **Observability, Correlation, Error Handling & Rate Limiting:**
  - OpenTelemetry metrics (`FinOpsMetrics` under meter `FinOpsCore.Engine`) exported at `/metrics` for Prometheus, with Grafana dashboard and Prometheus scrape config (`deploy/observability/`).
  - `CorrelationIdMiddleware` propagating `X-Correlation-Id` across `HttpContext.TraceIdentifier`, response headers, and `ILogger` scopes.
  - RFC 7807 `ProblemDetails` global exception handling (`GlobalExceptionHandler`) and liveness/readiness health probes (`/health/live`, `/health/ready`, `/health`).
  - Fixed-window rate limiting (`finops-ingest`, 60 requests/minute) on `api/v1/billing` returning `429 Too Many Requests` `ProblemDetails`.
- **Angular 19 Signals SPA:**
  - Standalone Signals-based web UI (`FinOpsCore.Web`) featuring Executive Dashboard, Cost Explorer (`/line-items`), Recommendations (apply/dismiss), Budgets (utilization bars & alert acknowledgement), Billing Import, and HTTP `ProblemDetails` toast error handling.
