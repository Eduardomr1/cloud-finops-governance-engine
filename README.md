# FinOpsCore — Enterprise FinOps & Cloud Cost Governance Engine

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Angular 19](https://img.shields.io/badge/Angular-19-DD0031?logo=angular)](https://angular.dev/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-2019%2B-CC2927?logo=microsoftsqlserver)](https://www.microsoft.com/sql-server)
[![CI](https://github.com/Eduardomr1/cloud-finops-governance-engine/actions/workflows/ci.yml/badge.svg)](https://github.com/Eduardomr1/cloud-finops-governance-engine/actions/workflows/ci.yml)

**FinOpsCore** is a multi-cloud FinOps ingestion, idle-resource optimization, and budget governance platform built with **.NET 9 (Clean Architecture)**, **EF Core 9 + Dapper**, **SQL Server**, and **Angular 19 (Standalone Components & Signals)**.

---

## Architecture

```mermaid
flowchart LR
    Web["Angular 19 SPA<br/>(Signals + Reactive Forms)"] -->|/api/v1/*| Api["FinOpsCore.Api<br/>(.NET 9 + ProblemDetails + OTel /metrics)"]
    Api --> App["FinOpsCore.Application<br/>(FOCUS CSV Parser, FluentValidation, Use Cases)"]
    App --> Domain["FinOpsCore.Domain<br/>(IdleResourceAnalyzer, BudgetGovernanceService)"]
    App --> Infra["FinOpsCore.Infrastructure<br/>(EF Core 9 + Dapper Analytics)"]
    Infra --> Sql[("SQL Server<br/>(Views, Procs, Idempotent Schema)")]
```

---

## Core Capabilities

- **FOCUS Multi-Cloud Billing Ingestion (`POST /api/v1/billing/import`, `POST /api/v1/billing/import-file`):** Normalizes AWS, Azure, and GCP billing records (CSV or JSON) with strict idempotency keys (`ImportBatches`).
- **Cloud Billing Connectors (`POST /api/v1/connectors/sync/{provider}`):** On-demand connector sync for `AWS`, `Azure`, and `GCP` billing feeds.
- **Idle Resource Optimization & Savings KPIs (`IdleResourceAnalyzer`, `SavingsSummaryCalculator`):** Automatically detects:
  - Unattached storage volumes (`UnattachedVolume` — 100% monthly savings)
  - Underutilized compute instances with `<10%` sustained CPU (`UnderutilizedCompute` — 50% rightsizing savings)
  - Unassigned public IPs (`UnassignedIp` — 100% monthly savings)
  - Supports **Apply** (`POST /api/v1/recommendations/{id}/apply`), **Dismiss** (`POST /api/v1/recommendations/{id}/dismiss`), and **Savings Summary** (`GET /api/v1/recommendations/savings-summary`) for pending vs. realized savings and capture rate.
- **Budget Governance & Alert Acknowledgement (`GET/POST /api/v1/budgets`, `POST /api/v1/budgets/alerts/{id}/acknowledge`):** Evaluates monthly spend per cost center against configured limits (`Warning >= 80%`, `Breach >= 100%`) with one-click alert acknowledgement.
- **Executive Analytics, Forecasting & Anomaly Detection:**
  - `GET /api/v1/costs/summary` & `GET /api/v1/costs/export/csv` — Dapper aggregations by cloud provider, service, and cost center.
  - `GET /api/v1/costs/forecast` — End-of-month spend projection.
  - `GET /api/v1/costs/anomalies` — Z-score spend spike detection across services and accounts.
  - `GET /api/v1/costs/line-items` — Paginated FOCUS cost line items (`page`, `pageSize`, `provider`).
- **Angular 19 Cost Explorer & Governance UI:** Standalone Signals-based views for Executive Dashboard (with forecast, anomalies, and connector sync), Recommendations (apply/dismiss), Budgets (utilization progress bars & alert acknowledgement), Billing Import, and **Cost Explorer** (`/line-items`) for paginated FOCUS line-item inspection.
- **Observability, Health & Resilience:** RFC 7807 `ProblemDetails` global exception handling, correlation ID propagation (`X-Correlation-Id`), FluentValidation, liveness/readiness probes (`/health/live`, `/health/ready`), and OpenTelemetry Prometheus `/metrics` with optional Prometheus + Grafana stack.

---

## Project Structure

```text
├── database/
│   ├── 01_schema_finops.sql        # Idempotent tables, FKs, constraints, indexes
│   ├── 02_views_and_procs.sql      # Analytical views & usp_EvaluateBudgetAlerts
│   └── 03_seed_data.sql            # Multi-cloud AWS/Azure/GCP seed dataset
├── deploy/
│   └── observability/
│       ├── prometheus.yml          # Prometheus scrape config for /metrics
│       └── finopscore-grafana-dashboard.json
├── docs/
│   ├── api/
│   │   └── finopscore.http         # Ready-to-run HTTP collection for all endpoints
│   └── architecture/
│       ├── ADR-001-clean-architecture-and-focus.md
│       └── ADR-002-multi-currency-and-anomaly-engine.md
├── src/
│   ├── FinOpsCore.Domain/          # Pure domain entities, enums & governance analyzers
│   ├── FinOpsCore.Application/     # FOCUS CSV parser, validators, use cases, CSV export
│   ├── FinOpsCore.Infrastructure/  # EF Core 9, Dapper queries, OpenTelemetry metrics
│   ├── FinOpsCore.Api/             # ASP.NET Core 9 Web API (/api/v1, /metrics, /health/*)
│   └── FinOpsCore.Web/             # Angular 19 SPA (Dashboard, Cost Explorer, Recommendations, Budgets, Import)
├── tests/
│   ├── FinOpsCore.UnitTests/       # Domain & Application xUnit tests
│   └── FinOpsCore.IntegrationTests/# End-to-end WebApplicationFactory API tests
├── docker-compose.yml
└── .github/workflows/ci.yml
```

---

## Local Quick Start

### 1. Database (SQL Server / LocalDB)
Run the idempotent SQL scripts in order:
```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -I -b -i database\01_schema_finops.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -I -b -i database\02_views_and_procs.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -I -b -i database\03_seed_data.sql
```

### 2. Backend (.NET 9)
```powershell
dotnet build FinOpsCore.sln --configuration Release
dotnet test FinOpsCore.sln --configuration Release --no-build
dotnet run --project src/FinOpsCore.Api
```

### 3. Frontend (Angular 19)
```powershell
cd src/FinOpsCore.Web
npm ci
npx ng serve --proxy-config proxy.conf.json
```

### 4. Docker Compose (Full Stack & Observability)
```bash
# Core stack (SQL Server + API + Angular Web UI)
docker compose up --build

# Include Prometheus observability profile
docker compose --profile observability up --build
```
- **Angular Web UI:** `http://localhost:4200`
- **API & Swagger:** `http://localhost:5000/swagger`
- **Health Probes:** `http://localhost:5000/health/live` | `http://localhost:5000/health/ready`
- **Prometheus Metrics:** `http://localhost:5000/metrics`
- **Prometheus UI (observability profile):** `http://localhost:9090`
- **Grafana Dashboard:** Import `deploy/observability/finopscore-grafana-dashboard.json` into Grafana pointing to your Prometheus datasource.
- **API HTTP Collection:** Open `docs/api/finopscore.http` in VS Code (REST Client) or JetBrains Rider to execute sample requests against all `/api/v1`, `/health/*`, and `/metrics` endpoints.

---

## Architecture Decision Records (ADRs)

- [ADR-001: Clean Architecture and FOCUS billing schema](docs/architecture/ADR-001-clean-architecture-and-focus.md)
- [ADR-002: Multi-currency handling and anomaly engine](docs/architecture/ADR-002-multi-currency-and-anomaly-engine.md)
