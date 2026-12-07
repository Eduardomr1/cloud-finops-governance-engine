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

- **FOCUS Multi-Cloud Billing Ingestion (`POST /api/v1/billing/import`):** Normalizes AWS, Azure, and GCP billing records (CSV or JSON) with strict idempotency keys (`ImportBatches`).
- **Idle Resource Optimization Engine (`IdleResourceAnalyzer`):** Automatically detects:
  - Unattached storage volumes (`UnattachedVolume` — 100% monthly savings)
  - Underutilized compute instances with `<10%` sustained CPU (`UnderutilizedCompute` — 50% rightsizing savings)
  - Unassigned public IPs (`UnassignedIp` — 100% monthly savings)
- **Budget Governance & Alerts (`GET/POST /api/v1/budgets`):** Evaluates monthly spend per cost center against configured limits (`Warning >= 80%`, `Breach >= 100%`).
- **Executive Analytics & CSV Export (`GET /api/v1/costs/summary`, `GET /api/v1/costs/export/csv`):** High-throughput Dapper aggregations by cloud provider, service, and cost center.
- **Observability & Resilience:** RFC 7807 `ProblemDetails` global exception handling, FluentValidation, and OpenTelemetry Prometheus `/metrics`.

---

## Project Structure

```text
├── database/
│   ├── 01_schema_finops.sql        # Idempotent tables, FKs, constraints, indexes
│   ├── 02_views_and_procs.sql      # Analytical views & usp_EvaluateBudgetAlerts
│   └── 03_seed_data.sql            # Multi-cloud AWS/Azure/GCP seed dataset
├── src/
│   ├── FinOpsCore.Domain/          # Pure domain entities, enums & governance analyzers
│   ├── FinOpsCore.Application/     # FOCUS CSV parser, validators, use cases, CSV export
│   ├── FinOpsCore.Infrastructure/  # EF Core 9, Dapper queries, OpenTelemetry metrics
│   ├── FinOpsCore.Api/             # ASP.NET Core 9 Web API (/api/v1, /metrics, /health)
│   └── FinOpsCore.Web/             # Angular 19 feature modules (Dashboard, Recommendations, Budgets, Import)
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

### 4. Docker Compose (Full Stack)
```bash
docker compose up --build
```
- **Angular Web UI:** `http://localhost:4200`
- **API & Swagger:** `http://localhost:5000/swagger`
- **Prometheus Metrics:** `http://localhost:5000/metrics`
