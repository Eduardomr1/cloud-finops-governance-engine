-- ============================================================================
-- FinOpsCore - 02_views_and_procs.sql
-- Idempotent Views and Stored Procedures for FinOps Analytics & Governance
-- ============================================================================
USE [FinOpsCoreDb];
GO

CREATE OR ALTER VIEW dbo.vw_MonthlySpendSummary
AS
SELECT
    CONVERT(CHAR(7), cli.BillingPeriodStart, 120) AS YearMonth,
    cli.Provider,
    cli.ServiceName,
    cc.Id AS CostCenterId,
    cc.Code AS CostCenterCode,
    cc.Name AS CostCenterName,
    SUM(cli.EffectiveCostUsd) AS TotalEffectiveCostUsd,
    SUM(cli.ListCostUsd) AS TotalListCostUsd,
    SUM(cli.ListCostUsd - cli.EffectiveCostUsd) AS DiscountSavingsUsd,
    COUNT_BIG(*) AS LineItemCount
FROM dbo.CostLineItems cli
INNER JOIN dbo.CostCenters cc ON cc.Id = cli.CostCenterId
GROUP BY
    CONVERT(CHAR(7), cli.BillingPeriodStart, 120),
    cli.Provider,
    cli.ServiceName,
    cc.Id,
    cc.Code,
    cc.Name;
GO

CREATE OR ALTER VIEW dbo.vw_BudgetUtilizationStatus
AS
SELECT
    b.Id AS BudgetId,
    b.CostCenterId,
    cc.Code AS CostCenterCode,
    cc.Name AS CostCenterName,
    b.YearMonth,
    b.MonthlyLimitUsd,
    b.WarningThresholdPct,
    b.BreachThresholdPct,
    ISNULL(SUM(cli.EffectiveCostUsd), 0.00) AS ActualSpendUsd,
    CASE
        WHEN b.MonthlyLimitUsd > 0
            THEN CAST((ISNULL(SUM(cli.EffectiveCostUsd), 0.00) / b.MonthlyLimitUsd) * 100.0 AS DECIMAL(7, 2))
        ELSE 0.00
    END AS UtilizationPct,
    CASE
        WHEN b.MonthlyLimitUsd > 0 AND (ISNULL(SUM(cli.EffectiveCostUsd), 0.00) / b.MonthlyLimitUsd) * 100.0 >= b.BreachThresholdPct
            THEN N'Breach'
        WHEN b.MonthlyLimitUsd > 0 AND (ISNULL(SUM(cli.EffectiveCostUsd), 0.00) / b.MonthlyLimitUsd) * 100.0 >= b.WarningThresholdPct
            THEN N'Warning'
        ELSE N'Healthy'
    END AS GovernanceStatus
FROM dbo.Budgets b
INNER JOIN dbo.CostCenters cc ON cc.Id = b.CostCenterId
LEFT JOIN dbo.CostLineItems cli
    ON cli.CostCenterId = b.CostCenterId
   AND CONVERT(CHAR(7), cli.BillingPeriodStart, 120) = b.YearMonth
GROUP BY
    b.Id,
    b.CostCenterId,
    cc.Code,
    cc.Name,
    b.YearMonth,
    b.MonthlyLimitUsd,
    b.WarningThresholdPct,
    b.BreachThresholdPct;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetExecutiveCostSummary
    @YearMonth CHAR(7) = NULL,
    @Provider NVARCHAR(16) = NULL,
    @CostCenterCode NVARCHAR(32) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        YearMonth,
        Provider,
        ServiceName,
        CostCenterId,
        CostCenterCode,
        CostCenterName,
        TotalEffectiveCostUsd,
        TotalListCostUsd,
        DiscountSavingsUsd,
        LineItemCount
    FROM dbo.vw_MonthlySpendSummary
    WHERE (@YearMonth IS NULL OR YearMonth = @YearMonth)
      AND (@Provider IS NULL OR Provider = @Provider)
      AND (@CostCenterCode IS NULL OR CostCenterCode = @CostCenterCode)
    ORDER BY TotalEffectiveCostUsd DESC;
END
GO
