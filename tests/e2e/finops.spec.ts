import { expect, Page, test } from '@playwright/test';

interface MockState {
  recommendationApplied: boolean;
  alertAcknowledged: boolean;
}

async function setupFinOpsApiMocks(page: Page, state: MockState): Promise<void> {
  await page.route('**/api/v1/**', async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;
    const method = request.method();

    if (path === '/api/v1/costs/summary' && method === 'GET') {
      const provider = url.searchParams.get('provider');
      const totalEffectiveCost = provider === 'AWS' ? 4200.5 : 8950.75;
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          totalBilledCost: provider === 'AWS' ? 4500.0 : 9400.0,
          totalEffectiveCost,
          potentialMonthlySavingsUsd: 1260.0,
          activeAlertsCount: state.alertAcknowledged ? 0 : 1,
          byProvider: [
            { provider: 'AWS', billedCost: 4500.0, effectiveCost: 4200.5, sharePct: 46.9 },
            { provider: 'Azure', billedCost: 2900.0, effectiveCost: 2750.25, sharePct: 30.7 },
            { provider: 'GCP', billedCost: 2000.0, effectiveCost: 2000.0, sharePct: 22.4 },
          ],
          topServices: [
            { provider: 'AWS', serviceName: 'Amazon EC2', effectiveCost: 2500.0, resourceCount: 12 },
            { provider: 'Azure', serviceName: 'Virtual Machines', effectiveCost: 1800.0, resourceCount: 8 },
          ],
          byCostCenter: [
            {
              costCenterId: 'cc-1',
              costCenterCode: 'CC-PLATFORM',
              costCenterName: 'Core Platform & SRE',
              effectiveCost: 5400.0,
            },
            {
              costCenterId: 'cc-2',
              costCenterCode: 'CC-DATA-AI',
              costCenterName: 'Data Engineering & ML',
              effectiveCost: 3550.75,
            },
          ],
        }),
      });
      return;
    }

    if (path === '/api/v1/costs/forecast' && method === 'GET') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          year: 2026,
          month: 12,
          provider: url.searchParams.get('provider'),
          monthToDateSpendUsd: 8950.75,
          elapsedDays: 24,
          totalDaysInMonth: 31,
          dailyRunRateUsd: 372.95,
          projectedMonthEndSpendUsd: 11561.39,
          remainingProjectedSpendUsd: 2610.64,
        }),
      });
      return;
    }

    if (path === '/api/v1/costs/anomalies' && method === 'GET') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([
          {
            date: '2026-12-20',
            provider: 'AWS',
            serviceName: 'Amazon EBS',
            actualSpendUsd: 980.0,
            meanUsd: 320.0,
            stdDevUsd: 110.0,
            zScore: 6.0,
            severity: 'High',
          },
        ]),
      });
      return;
    }

    if (path.startsWith('/api/v1/connectors/sync/') && method === 'POST') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          importBatchId: 'batch-sync-1',
          idempotencyKey: 'sync-aws-2026-12-24',
          wasDuplicate: false,
          recordsImported: 12,
          totalBilledCost: 1420.0,
          recommendationsGenerated: 2,
          alertsTriggered: 0,
        }),
      });
      return;
    }

    if (path === '/api/v1/costs/line-items' && method === 'GET') {
      const provider = url.searchParams.get('provider');
      const items = [
        {
          id: 'li-1',
          importBatchId: 'batch-1',
          cloudAccountId: 'acc-aws-1',
          costCenterId: 'cc-1',
          billingPeriodStart: '2026-12-01',
          billingPeriodEnd: '2026-12-31',
          provider: 'AWS',
          serviceName: 'Amazon EBS',
          serviceCategory: 'Storage',
          resourceId: 'vol-0abc9988',
          resourceName: 'orphan-etl-vol',
          resourceType: 'gp3-1TB',
          region: 'us-east-1',
          usageQuantity: 1024,
          usageUnit: 'GB-Month',
          billedCost: 340.0,
          effectiveCost: 340.0,
          currency: 'USD',
          avgCpuUtilizationPct: null,
          isAttached: false,
        },
        {
          id: 'li-2',
          importBatchId: 'batch-1',
          cloudAccountId: 'acc-gcp-1',
          costCenterId: 'cc-2',
          billingPeriodStart: '2026-12-01',
          billingPeriodEnd: '2026-12-31',
          provider: 'GCP',
          serviceName: 'Compute Engine',
          serviceCategory: 'Compute',
          resourceId: 'vm-ml-09',
          resourceName: 'ml-trainer-09',
          resourceType: 'n1-standard-8',
          region: 'us-central1',
          usageQuantity: 720,
          usageUnit: 'Hours',
          billedCost: 920.0,
          effectiveCost: 880.0,
          currency: 'USD',
          avgCpuUtilizationPct: 5.8,
          isAttached: true,
        },
      ].filter((item) => !provider || item.provider === provider);

      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          items,
          page: 1,
          pageSize: Number(url.searchParams.get('pageSize') ?? 10),
          totalCount: items.length,
          totalPages: 1,
        }),
      });
      return;
    }

    if (path === '/api/v1/recommendations' && method === 'GET') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([
          {
            id: 'rec-1',
            provider: 'AWS',
            costCenterCode: 'CC-PLATFORM',
            resourceId: 'vol-0abc9988',
            resourceName: 'orphan-etl-vol',
            resourceType: 'gp3-1TB',
            category: 'UnattachedVolume',
            title: 'Delete unattached EBS volume',
            rationale: 'Volume has been unattached for 30+ days.',
            estimatedMonthlySavingsUsd: 340.0,
            estimatedAnnualSavingsUsd: 4080.0,
            status: state.recommendationApplied ? 'Applied' : 'Pending',
            appliedBy: state.recommendationApplied ? 'finops-admin' : null,
            appliedAtUtc: state.recommendationApplied ? '2026-12-24T20:00:00Z' : null,
          },
        ]),
      });
      return;
    }

    if (path === '/api/v1/recommendations/savings-summary' && method === 'GET') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          pendingMonthlyUsd: state.recommendationApplied ? 0.0 : 340.0,
          realizedMonthlyUsd: state.recommendationApplied ? 340.0 : 0.0,
          realizedAnnualUsd: state.recommendationApplied ? 4080.0 : 0.0,
          pendingCount: state.recommendationApplied ? 0 : 1,
          appliedCount: state.recommendationApplied ? 1 : 0,
          dismissedCount: 0,
          captureRatePct: state.recommendationApplied ? 100.0 : 0.0,
        }),
      });
      return;
    }

    if (path === '/api/v1/recommendations/rec-1/apply' && method === 'POST') {
      state.recommendationApplied = true;
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          id: 'rec-1',
          provider: 'AWS',
          costCenterCode: 'CC-PLATFORM',
          resourceId: 'vol-0abc9988',
          resourceName: 'orphan-etl-vol',
          resourceType: 'gp3-1TB',
          category: 'UnattachedVolume',
          title: 'Delete unattached EBS volume',
          rationale: 'Volume has been unattached for 30+ days.',
          estimatedMonthlySavingsUsd: 340.0,
          estimatedAnnualSavingsUsd: 4080.0,
          status: 'Applied',
          appliedBy: 'finops-admin',
          appliedAtUtc: '2026-12-24T20:00:00Z',
        }),
      });
      return;
    }

    if (path === '/api/v1/budgets' && method === 'GET') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          budgets: [
            {
              budgetId: 'b-1',
              costCenterId: 'cc-1',
              costCenterCode: 'CC-PLATFORM',
              costCenterName: 'Core Platform & SRE',
              periodYear: 2026,
              periodMonth: 12,
              monthlyLimitUsd: 6000.0,
              actualSpendUsd: 5400.0,
              utilizationPct: 90.0,
              governanceStatus: 'Warning',
            },
          ],
          alerts: [
            {
              id: 'alert-1',
              costCenterId: 'cc-1',
              costCenterCode: 'CC-PLATFORM',
              severity: 'Warning',
              consumedAmountUsd: 5400.0,
              budgetLimitUsd: 6000.0,
              utilizationPct: 90.0,
              message: 'CC-PLATFORM reached 90.0% of monthly budget ($5,400 / $6,000).',
              isAcknowledged: state.alertAcknowledged,
              triggeredAtUtc: '2026-12-24T12:00:00Z',
            },
          ],
        }),
      });
      return;
    }

    if (path === '/api/v1/budgets' && method === 'POST') {
      await route.fulfill({
        status: 201,
        contentType: 'application/json',
        body: JSON.stringify({
          budgetId: 'b-2',
          costCenterId: 'cc-2',
          costCenterCode: 'CC-DATA-AI',
          costCenterName: 'Data Engineering & ML',
          periodYear: 2026,
          periodMonth: 12,
          monthlyLimitUsd: 8000.0,
          actualSpendUsd: 3550.75,
          utilizationPct: 44.38,
          governanceStatus: 'Healthy',
        }),
      });
      return;
    }

    if (path === '/api/v1/budgets/alerts/alert-1/acknowledge' && method === 'POST') {
      state.alertAcknowledged = true;
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          id: 'alert-1',
          costCenterId: 'cc-1',
          costCenterCode: 'CC-PLATFORM',
          severity: 'Warning',
          consumedAmountUsd: 5400.0,
          budgetLimitUsd: 6000.0,
          utilizationPct: 90.0,
          message: 'CC-PLATFORM reached 90.0% of monthly budget ($5,400 / $6,000).',
          isAcknowledged: true,
          triggeredAtUtc: '2026-12-24T12:00:00Z',
        }),
      });
      return;
    }

    if (path === '/api/v1/billing/import' && method === 'POST') {
      const body = request.postDataJSON() as { idempotencyKey?: string } | null;
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          importBatchId: 'batch-import-1',
          idempotencyKey: body?.idempotencyKey ?? 'focus-2026-12-batch-1',
          wasDuplicate: false,
          recordsImported: 2,
          totalBilledCost: 1260.0,
          recommendationsGenerated: 2,
          alertsTriggered: 1,
        }),
      });
      return;
    }

    await route.fulfill({
      status: 404,
      contentType: 'application/json',
      body: JSON.stringify({ title: 'Not Found', status: 404 }),
    });
  });
}

test.describe('FinOpsCore E2E Smoke Suite', () => {
  let state: MockState;

  test.beforeEach(async ({ page }) => {
    state = { recommendationApplied: false, alertAcknowledged: false };
    await setupFinOpsApiMocks(page, state);
  });

  test('Dashboard loads KPIs, forecast, anomalies, and filters by provider', async ({ page }) => {
    await page.goto('/dashboard');

    await expect(page.getByRole('heading', { name: 'Multi-Cloud FinOps Overview' })).toBeVisible();
    await expect(page.getByText('Total Effective Spend')).toBeVisible();
    await expect(page.getByText('$8,950.75')).toBeVisible();
    await expect(page.getByTestId('projected')).toContainText('$11,561.39');
    await expect(page.getByText('Amazon EBS')).toBeVisible();

    await page.getByLabel('Provider filter').selectOption('AWS');
    await expect(page.getByText('$4,200.50')).toBeVisible();
  });

  test('Cost Explorer displays FOCUS line items and filters by provider', async ({ page }) => {
    await page.goto('/line-items');

    await expect(page.getByRole('heading', { name: 'FOCUS Cost Line Items Explorer' })).toBeVisible();
    await expect(page.getByText('orphan-etl-vol')).toBeVisible();
    await expect(page.getByText('ml-trainer-09')).toBeVisible();

    await page.getByLabel('Provider filter').selectOption('AWS');
    await expect(page.getByText('orphan-etl-vol')).toBeVisible();
    await expect(page.getByText('ml-trainer-09')).toHaveCount(0);
  });

  test('Recommendations displays savings summary and applies a recommendation', async ({ page }) => {
    await page.goto('/recommendations');

    await expect(page.getByRole('heading', { name: 'Idle Resource Optimization' })).toBeVisible();
    await expect(page.getByTestId('kpi-pending-monthly')).toContainText('$340.00');
    await expect(page.getByTestId('kpi-capture-rate')).toContainText('0.0%');

    await page.getByRole('button', { name: 'Apply' }).click();

    await expect(page.getByTestId('kpi-realized-monthly')).toContainText('$340.00');
    await expect(page.getByTestId('kpi-capture-rate')).toContainText('100.0%');
  });

  test('Budgets displays utilization, acknowledges alert, and creates a budget', async ({ page }) => {
    await page.goto('/budgets');

    await expect(page.getByRole('heading', { name: 'Budgets & Spend Governance' })).toBeVisible();
    await expect(page.getByText('CC-PLATFORM')).toBeVisible();
    await expect(page.getByText('90.0%')).toBeVisible();

    await page.getByRole('button', { name: 'Acknowledge' }).click();
    await expect(page.getByText('Acknowledged')).toBeVisible();

    await page.getByPlaceholder('Cost Center Code (e.g. CC-PLATFORM)').fill('CC-DATA-AI');
    await page.getByPlaceholder('Cost Center Name').fill('Data Engineering & ML');
    await page.getByPlaceholder('Monthly Limit (USD)').fill('8000');
    await page.getByRole('button', { name: 'Save Budget' }).click();
  });

  test('FOCUS Import loads sample CSV and submits a billing batch', async ({ page }) => {
    await page.goto('/import');

    await expect(page.getByRole('heading', { name: 'FOCUS Billing Ingestion' })).toBeVisible();

    await page.getByRole('button', { name: 'Load Sample FOCUS CSV' }).click();
    await expect(page.getByPlaceholder('Paste FOCUS CSV content here...')).toHaveValue(/Amazon EBS/);

    await page.getByRole('button', { name: 'Import Billing Batch' }).click();

    await expect(page.getByRole('heading', { name: /Import Completed/ })).toBeVisible();
    await expect(page.getByText(/Records:\s*2/)).toBeVisible();
  });
});
