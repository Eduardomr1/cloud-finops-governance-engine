-- ============================================================================
-- FinOpsCore - 01_schema_finops.sql
-- Idempotent SQL Server Schema for Enterprise FinOps & Cloud Cost Governance
-- ============================================================================
IF DB_ID(N'FinOpsCoreDb') IS NULL
BEGIN
    CREATE DATABASE [FinOpsCoreDb];
END
GO

USE [FinOpsCoreDb];
GO

IF OBJECT_ID(N'dbo.CostCenters', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CostCenters
    (
        Id            UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_CostCenters PRIMARY KEY,
        Code          NVARCHAR(32)     NOT NULL,
        Name          NVARCHAR(120)    NOT NULL,
        OwnerEmail    NVARCHAR(180)    NOT NULL,
        Department    NVARCHAR(80)     NOT NULL,
        CreatedAtUtc  DATETIME2(3)     NOT NULL CONSTRAINT DF_CostCenters_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_CostCenters_Code UNIQUE (Code)
    );
END
GO

IF OBJECT_ID(N'dbo.CloudAccounts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CloudAccounts
    (
        Id                 UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_CloudAccounts PRIMARY KEY,
        AccountExternalId  NVARCHAR(64)     NOT NULL,
        AccountName        NVARCHAR(120)    NOT NULL,
        Provider           NVARCHAR(16)     NOT NULL,
        Environment        NVARCHAR(32)     NOT NULL,
        IsActive           BIT              NOT NULL CONSTRAINT DF_CloudAccounts_IsActive DEFAULT (1),
        CONSTRAINT UQ_CloudAccounts_Provider_ExternalId UNIQUE (Provider, AccountExternalId)
    );
END
GO

IF OBJECT_ID(N'dbo.CostLineItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CostLineItems
    (
        Id                    UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_CostLineItems PRIMARY KEY,
        IdempotencyKey        NVARCHAR(128)    NOT NULL,
        CloudAccountId        UNIQUEIDENTIFIER NOT NULL,
        CostCenterId          UNIQUEIDENTIFIER NOT NULL,
        BillingPeriodStart    DATE             NOT NULL,
        BillingPeriodEnd      DATE             NOT NULL,
        Provider              NVARCHAR(16)     NOT NULL,
        ServiceName           NVARCHAR(100)    NOT NULL,
        ResourceId            NVARCHAR(180)    NOT NULL,
        ResourceType          NVARCHAR(64)     NOT NULL,
        Region                NVARCHAR(64)     NOT NULL,
        UsageQuantity         DECIMAL(18, 4)   NOT NULL,
        UsageUnit             NVARCHAR(32)     NOT NULL,
        EffectiveCostUsd      DECIMAL(18, 4)   NOT NULL,
        ListCostUsd           DECIMAL(18, 4)   NOT NULL,
        AvgCpuUtilizationPct  DECIMAL(5, 2)    NULL,
        IsAttached            BIT              NOT NULL CONSTRAINT DF_CostLineItems_IsAttached DEFAULT (1),
        TagsJson              NVARCHAR(MAX)    NULL,
        IngestedAtUtc         DATETIME2(3)     NOT NULL CONSTRAINT DF_CostLineItems_IngestedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_CostLineItems_IdempotencyKey UNIQUE (IdempotencyKey),
        CONSTRAINT FK_CostLineItems_CloudAccounts FOREIGN KEY (CloudAccountId) REFERENCES dbo.CloudAccounts(Id),
        CONSTRAINT FK_CostLineItems_CostCenters FOREIGN KEY (CostCenterId) REFERENCES dbo.CostCenters(Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CostLineItems_Period_Provider' AND object_id = OBJECT_ID(N'dbo.CostLineItems'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_CostLineItems_Period_Provider
        ON dbo.CostLineItems (BillingPeriodStart, Provider, CostCenterId)
        INCLUDE (ServiceName, EffectiveCostUsd, ListCostUsd);
END
GO

IF OBJECT_ID(N'dbo.Budgets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Budgets
    (
        Id                   UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Budgets PRIMARY KEY,
        CostCenterId         UNIQUEIDENTIFIER NOT NULL,
        YearMonth            CHAR(7)          NOT NULL,
        MonthlyLimitUsd      DECIMAL(18, 2)   NOT NULL,
        WarningThresholdPct  DECIMAL(5, 2)    NOT NULL CONSTRAINT DF_Budgets_Warning DEFAULT (80.00),
        BreachThresholdPct   DECIMAL(5, 2)    NOT NULL CONSTRAINT DF_Budgets_Breach DEFAULT (100.00),
        CreatedAtUtc         DATETIME2(3)     NOT NULL CONSTRAINT DF_Budgets_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_Budgets_CostCenter_YearMonth UNIQUE (CostCenterId, YearMonth),
        CONSTRAINT FK_Budgets_CostCenters FOREIGN KEY (CostCenterId) REFERENCES dbo.CostCenters(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.BudgetAlerts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BudgetAlerts
    (
        Id              UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_BudgetAlerts PRIMARY KEY,
        BudgetId        UNIQUEIDENTIFIER NOT NULL,
        CostCenterId    UNIQUEIDENTIFIER NOT NULL,
        YearMonth       CHAR(7)          NOT NULL,
        ActualSpendUsd  DECIMAL(18, 2)   NOT NULL,
        BudgetLimitUsd  DECIMAL(18, 2)   NOT NULL,
        UtilizationPct  DECIMAL(7, 2)    NOT NULL,
        Severity        NVARCHAR(16)     NOT NULL,
        Message         NVARCHAR(400)    NOT NULL,
        CreatedAtUtc    DATETIME2(3)     NOT NULL CONSTRAINT DF_BudgetAlerts_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        IsAcknowledged  BIT              NOT NULL CONSTRAINT DF_BudgetAlerts_IsAck DEFAULT (0),
        CONSTRAINT FK_BudgetAlerts_Budgets FOREIGN KEY (BudgetId) REFERENCES dbo.Budgets(Id),
        CONSTRAINT FK_BudgetAlerts_CostCenters FOREIGN KEY (CostCenterId) REFERENCES dbo.CostCenters(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.OptimizationRecommendations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OptimizationRecommendations
    (
        Id                          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OptimizationRecommendations PRIMARY KEY,
        CloudAccountId              UNIQUEIDENTIFIER NOT NULL,
        CostCenterId                UNIQUEIDENTIFIER NOT NULL,
        ResourceId                  NVARCHAR(180)    NOT NULL,
        Provider                    NVARCHAR(16)     NOT NULL,
        ServiceName                 NVARCHAR(100)    NOT NULL,
        Category                    NVARCHAR(48)     NOT NULL,
        Severity                    NVARCHAR(16)     NOT NULL,
        EstimatedMonthlySavingsUsd  DECIMAL(18, 2)   NOT NULL,
        EstimatedAnnualSavingsUsd   DECIMAL(18, 2)   NOT NULL,
        Rationale                   NVARCHAR(500)    NOT NULL,
        Status                      NVARCHAR(24)     NOT NULL,
        CreatedAtUtc                DATETIME2(3)     NOT NULL CONSTRAINT DF_OptimizationRecs_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        AppliedAtUtc                DATETIME2(3)     NULL,
        AppliedBy                   NVARCHAR(120)    NULL,
        CONSTRAINT FK_OptimizationRecs_CloudAccounts FOREIGN KEY (CloudAccountId) REFERENCES dbo.CloudAccounts(Id),
        CONSTRAINT FK_OptimizationRecs_CostCenters FOREIGN KEY (CostCenterId) REFERENCES dbo.CostCenters(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.ExchangeRates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ExchangeRates
    (
        Id            UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ExchangeRates PRIMARY KEY DEFAULT NEWID(),
        CurrencyCode  NVARCHAR(8)      NOT NULL,
        RateToUsd     DECIMAL(18, 6)   NOT NULL,
        EffectiveDate DATE             NOT NULL,
        UpdatedAtUtc  DATETIME2(3)     NOT NULL CONSTRAINT DF_ExchangeRates_UpdatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_ExchangeRates_CurrencyCode UNIQUE (CurrencyCode),
        CONSTRAINT CK_ExchangeRates_Rate CHECK (RateToUsd > 0)
    );
END
GO
