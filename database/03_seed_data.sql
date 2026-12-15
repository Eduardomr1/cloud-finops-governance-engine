-- ============================================================================
-- FinOpsCore - 03_seed_data.sql
-- Idempotent Seed Data for Multi-Cloud FinOps Governance
-- ============================================================================
USE [FinOpsCoreDb];
GO

-- 1. Cost Centers
MERGE dbo.CostCenters AS target
USING (VALUES
    ('11111111-1111-1111-1111-111111111101', N'CC-CORE-01', N'Core Platform Engineering', N'platform-finops@finopscore.io', N'Engineering'),
    ('11111111-1111-1111-1111-111111111102', N'CC-DATA-02', N'Enterprise Data & AI',      N'data-finops@finopscore.io',     N'Data Science'),
    ('11111111-1111-1111-1111-111111111103', N'CC-SEC-03',  N'Cloud Security & SRE',      N'sre-finops@finopscore.io',      N'Infrastructure')
) AS src (Id, Code, Name, OwnerEmail, Department)
ON target.Id = src.Id
WHEN NOT MATCHED THEN
    INSERT (Id, Code, Name, OwnerEmail, Department)
    VALUES (src.Id, src.Code, src.Name, src.OwnerEmail, src.Department);
GO

-- 2. Cloud Accounts
MERGE dbo.CloudAccounts AS target
USING (VALUES
    ('22222222-2222-2222-2222-222222222201', N'aws-prod-88412',   N'AWS Production Core',     N'AWS',   N'Production'),
    ('22222222-2222-2222-2222-222222222202', N'az-sub-44901',     N'Azure Data Lake Prod',    N'Azure', N'Production'),
    ('22222222-2222-2222-2222-222222222203', N'gcp-proj-ml-772',  N'GCP ML Inference Fleet',  N'GCP',   N'Staging')
) AS src (Id, AccountExternalId, AccountName, Provider, Environment)
ON target.Id = src.Id
WHEN NOT MATCHED THEN
    INSERT (Id, AccountExternalId, AccountName, Provider, Environment)
    VALUES (src.Id, src.AccountExternalId, src.AccountName, src.Provider, src.Environment);
GO

-- 3. Budgets (2026-12)
MERGE dbo.Budgets AS target
USING (VALUES
    ('33333333-3333-3333-3333-333333333301', '11111111-1111-1111-1111-111111111101', '2026-12', 18000.00, 80.00, 100.00),
    ('33333333-3333-3333-3333-333333333302', '11111111-1111-1111-1111-111111111102', '2026-12', 14000.00, 80.00, 100.00),
    ('33333333-3333-3333-3333-333333333303', '11111111-1111-1111-1111-111111111103', '2026-12',  6500.00, 80.00, 100.00)
) AS src (Id, CostCenterId, YearMonth, MonthlyLimitUsd, WarningThresholdPct, BreachThresholdPct)
ON target.Id = src.Id
WHEN NOT MATCHED THEN
    INSERT (Id, CostCenterId, YearMonth, MonthlyLimitUsd, WarningThresholdPct, BreachThresholdPct)
    VALUES (src.Id, src.CostCenterId, src.YearMonth, src.MonthlyLimitUsd, src.WarningThresholdPct, src.BreachThresholdPct);
GO

-- 4. Cost Line Items (FOCUS-normalized)
MERGE dbo.CostLineItems AS target
USING (VALUES
    ('44444444-4444-4444-4444-444444444401', N'seed-aws-ec2-001',   '22222222-2222-2222-2222-222222222201', '11111111-1111-1111-1111-111111111101', '2026-12-01', '2026-12-31', N'AWS',   N'Amazon EC2',           N'i-0a9f8c7d6e5b4a321',   N'ComputeInstance', N'us-east-1',    720.0000, N'Hours', 9450.0000, 11200.0000, 62.40, 1, N'{"env":"prod","team":"core"}'),
    ('44444444-4444-4444-4444-444444444402', N'seed-aws-ebs-002',   '22222222-2222-2222-2222-222222222201', '11111111-1111-1111-1111-111111111101', '2026-12-01', '2026-12-31', N'AWS',   N'Amazon EBS',           N'vol-0f1e2d3c4b5a69870', N'BlockVolume',     N'us-east-1',   4000.0000, N'GB-Mo', 1240.0000,  1240.0000,  NULL, 0, N'{"env":"prod","orphan":"true"}'),
    ('44444444-4444-4444-4444-444444444403', N'seed-aws-eip-003',   '22222222-2222-2222-2222-222222222201', '11111111-1111-1111-1111-111111111103', '2026-12-01', '2026-12-31', N'AWS',   N'Amazon VPC',           N'eipalloc-0987654321ab', N'PublicIpAddress', N'us-west-2',    720.0000, N'Hours',  145.0000,   145.0000,  NULL, 0, N'{"env":"prod"}'),
    ('44444444-4444-4444-4444-444444444404', N'seed-az-synapse-004','22222222-2222-2222-2222-222222222202', '11111111-1111-1111-1111-111111111102', '2026-12-01', '2026-12-31', N'Azure', N'Azure Synapse',        N'synw-analytics-prod-01',N'DataWarehouse',   N'eastus2',      720.0000, N'Hours', 8920.0000,  9800.0000, 48.10, 1, N'{"env":"prod","domain":"data"}'),
    ('44444444-4444-4444-4444-444444444405', N'seed-az-vm-005',     '22222222-2222-2222-2222-222222222202', '11111111-1111-1111-1111-111111111102', '2026-12-01', '2026-12-31', N'Azure', N'Azure Virtual Machines',N'vm-etl-worker-09',     N'ComputeInstance', N'eastus2',      720.0000, N'Hours', 3680.0000,  3680.0000,  4.20, 1, N'{"env":"prod","role":"etl"}'),
    ('44444444-4444-4444-4444-444444444406', N'seed-gcp-gke-006',   '22222222-2222-2222-2222-222222222203', '11111111-1111-1111-1111-111111111101', '2026-12-01', '2026-12-31', N'GCP',   N'Google Kubernetes Engine',N'gke-inference-pool-2',N'ComputeCluster',  N'us-central1',  720.0000, N'Hours', 5850.0000,  6400.0000, 55.00, 1, N'{"env":"staging"}'),
    ('44444444-4444-4444-4444-444444444407', N'seed-gcp-gce-007',   '22222222-2222-2222-2222-222222222203', '11111111-1111-1111-1111-111111111103', '2026-12-01', '2026-12-31', N'GCP',   N'Compute Engine',       N'gce-sec-scanner-idle',  N'ComputeInstance', N'us-central1',  720.0000, N'Hours', 5420.0000,  5420.0000,  6.50, 1, N'{"env":"staging"}')
) AS src (Id, IdempotencyKey, CloudAccountId, CostCenterId, BillingPeriodStart, BillingPeriodEnd, Provider, ServiceName, ResourceId, ResourceType, Region, UsageQuantity, UsageUnit, EffectiveCostUsd, ListCostUsd, AvgCpuUtilizationPct, IsAttached, TagsJson)
ON target.IdempotencyKey = src.IdempotencyKey
WHEN NOT MATCHED THEN
    INSERT (Id, IdempotencyKey, CloudAccountId, CostCenterId, BillingPeriodStart, BillingPeriodEnd, Provider, ServiceName, ResourceId, ResourceType, Region, UsageQuantity, UsageUnit, EffectiveCostUsd, ListCostUsd, AvgCpuUtilizationPct, IsAttached, TagsJson)
    VALUES (src.Id, src.IdempotencyKey, src.CloudAccountId, src.CostCenterId, src.BillingPeriodStart, src.BillingPeriodEnd, src.Provider, src.ServiceName, src.ResourceId, src.ResourceType, src.Region, src.UsageQuantity, src.UsageUnit, src.EffectiveCostUsd, src.ListCostUsd, src.AvgCpuUtilizationPct, src.IsAttached, src.TagsJson);
GO

-- 5. Initial Optimization Recommendations
MERGE dbo.OptimizationRecommendations AS target
USING (VALUES
    ('55555555-5555-5555-5555-555555555501', '22222222-2222-2222-2222-222222222201', '11111111-1111-1111-1111-111111111101', N'vol-0f1e2d3c4b5a69870', N'AWS',   N'Amazon EBS',             N'UnattachedVolume',     N'High',   1240.00, 14880.00, N'Unattached EBS volume (4000 GB-Mo) incurring full storage charges with zero instance attachment.', N'Pending'),
    ('55555555-5555-5555-5555-555555555502', '22222222-2222-2222-2222-222222222202', '11111111-1111-1111-1111-111111111102', N'vm-etl-worker-09',      N'Azure', N'Azure Virtual Machines', N'UnderutilizedCompute', N'High',   1840.00, 22080.00, N'Sustained CPU utilization at 4.20% (<10% threshold). Rightsize or schedule auto-shutdown.',         N'Pending'),
    ('55555555-5555-5555-5555-555555555503', '22222222-2222-2222-2222-222222222203', '11111111-1111-1111-1111-111111111103', N'gce-sec-scanner-idle',  N'GCP',   N'Compute Engine',         N'UnderutilizedCompute', N'High',   2710.00, 32520.00, N'Sustained CPU utilization at 6.50% (<10% threshold). Downsize to E2-medium or preemptible.',      N'Pending'),
    ('55555555-5555-5555-5555-555555555504', '22222222-2222-2222-2222-222222222201', '11111111-1111-1111-1111-111111111103', N'eipalloc-0987654321ab', N'AWS',   N'Amazon VPC',             N'UnassignedIp',         N'Medium',  145.00,  1740.00, N'Unassigned Elastic IP address incurring idle public IPv4 charges.',                                N'Pending')
) AS src (Id, CloudAccountId, CostCenterId, ResourceId, Provider, ServiceName, Category, Severity, EstimatedMonthlySavingsUsd, EstimatedAnnualSavingsUsd, Rationale, Status)
ON target.Id = src.Id
WHEN NOT MATCHED THEN
    INSERT (Id, CloudAccountId, CostCenterId, ResourceId, Provider, ServiceName, Category, Severity, EstimatedMonthlySavingsUsd, EstimatedAnnualSavingsUsd, Rationale, Status)
    VALUES (src.Id, src.CloudAccountId, src.CostCenterId, src.ResourceId, src.Provider, src.ServiceName, src.Category, src.Severity, src.EstimatedMonthlySavingsUsd, src.EstimatedAnnualSavingsUsd, src.Rationale, src.Status);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.ExchangeRates WHERE CurrencyCode = N'USD')
    INSERT INTO dbo.ExchangeRates (Id, CurrencyCode, RateToUsd, EffectiveDate)
    VALUES ('77777777-7777-7777-7777-777777777701', N'USD', 1.000000, '2026-12-01');

IF NOT EXISTS (SELECT 1 FROM dbo.ExchangeRates WHERE CurrencyCode = N'EUR')
    INSERT INTO dbo.ExchangeRates (Id, CurrencyCode, RateToUsd, EffectiveDate)
    VALUES ('77777777-7777-7777-7777-777777777702', N'EUR', 1.085000, '2026-12-01');

IF NOT EXISTS (SELECT 1 FROM dbo.ExchangeRates WHERE CurrencyCode = N'GBP')
    INSERT INTO dbo.ExchangeRates (Id, CurrencyCode, RateToUsd, EffectiveDate)
    VALUES ('77777777-7777-7777-7777-777777777703', N'GBP', 1.270000, '2026-12-01');

IF NOT EXISTS (SELECT 1 FROM dbo.ExchangeRates WHERE CurrencyCode = N'MXN')
    INSERT INTO dbo.ExchangeRates (Id, CurrencyCode, RateToUsd, EffectiveDate)
    VALUES ('77777777-7777-7777-7777-777777777704', N'MXN', 0.050000, '2026-12-01');
GO
