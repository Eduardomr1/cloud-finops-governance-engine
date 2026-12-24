import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ToastService } from '../../core/services/toast.service';
import { DashboardComponent } from './dashboard.component';

const summary = (overrides = {}) => ({
  totalBilledCost: 1200,
  totalEffectiveCost: 1100,
  potentialMonthlySavingsUsd: 400,
  activeAlertsCount: 1,
  byProvider: [{ provider: 'AWS', billedCost: 1200, effectiveCost: 1100, sharePct: 100 }],
  topServices: [],
  byCostCenter: [{ costCenterId: '1', costCenterCode: 'CC-PLATFORM', costCenterName: 'Platform', effectiveCost: 1100 }],
  ...overrides,
});

const forecast = {
  year: 2026,
  month: 12,
  provider: null,
  monthToDateSpendUsd: 500,
  elapsedDays: 10,
  totalDaysInMonth: 30,
  dailyRunRateUsd: 50,
  projectedMonthEndSpendUsd: 1500,
  remainingProjectedSpendUsd: 1000,
};

const anomaly = {
  date: '2026-12-10',
  provider: 'AWS',
  serviceName: 'Amazon EC2',
  actualSpendUsd: 900,
  meanUsd: 100,
  stdDevUsd: 20,
  zScore: 4.5,
  severity: 'Critical',
};

const leaderboard = [
  {
    costCenterCode: 'CC-PLATFORM',
    costCenterName: 'Platform Engineering',
    totalEffectiveSpendUsd: 1100,
    pendingWasteUsd: 40,
    wasteRatioPct: 3.6,
    budgetUtilizationPct: 55.0,
    efficiencyGrade: 'A',
  },
  {
    costCenterCode: 'CC-DATA',
    costCenterName: 'Data Analytics',
    totalEffectiveSpendUsd: 2400,
    pendingWasteUsd: 300,
    wasteRatioPct: 12.5,
    budgetUtilizationPct: 82.0,
    efficiencyGrade: 'B',
  },
  {
    costCenterCode: 'CC-ML',
    costCenterName: 'Machine Learning',
    totalEffectiveSpendUsd: 3200,
    pendingWasteUsd: 800,
    wasteRatioPct: 25.0,
    budgetUtilizationPct: 95.0,
    efficiencyGrade: 'C',
  },
  {
    costCenterCode: 'CC-LEGACY',
    costCenterName: 'Legacy Ops',
    totalEffectiveSpendUsd: 1800,
    pendingWasteUsd: 900,
    wasteRatioPct: 50.0,
    budgetUtilizationPct: 112.0,
    efficiencyGrade: 'D',
  },
];

describe('DashboardComponent', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  function flushAll(extra: { forecast?: unknown; anomalies?: unknown[]; leaderboard?: unknown[]; query?: string } = {}) {
    const q = extra.query ?? '';
    httpMock.expectOne(`/api/v1/costs/summary${q}`).flush(summary());
    httpMock.expectOne(`/api/v1/costs/forecast${q}`).flush(extra.forecast ?? forecast);
    httpMock.expectOne(`/api/v1/costs/anomalies${q}`).flush(extra.anomalies ?? [anomaly]);
    httpMock.expectOne('/api/v1/costs/efficiency-leaderboard').flush(extra.leaderboard ?? leaderboard);
  }

  it('should load cost summary and compute export URL', () => {
    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();
    flushAll();

    fixture.detectChanges();
    expect(fixture.componentInstance.summary()?.totalEffectiveCost).toBe(1100);
    expect(fixture.componentInstance.costCenters()).toEqual(['CC-PLATFORM']);

    fixture.componentInstance.onProviderChange('AWS');
    flushAll({ query: '?provider=AWS' });
    expect(fixture.componentInstance.exportUrl()).toContain('provider=AWS');
  });

  it('should render forecast card and anomalies table', () => {
    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();
    flushAll();
    fixture.detectChanges();

    expect(fixture.componentInstance.forecast()?.projectedMonthEndSpendUsd).toBe(1500);
    expect(fixture.componentInstance.anomalies().length).toBe(1);
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Monthly Spend Forecast');
    expect(el.querySelector('[data-testid="mtd"]')?.textContent).toContain('$500.00');
    expect(el.querySelector('[data-testid="projected"]')?.textContent).toContain('$1,500.00');
    expect(el.querySelector('[data-testid="burn"]')?.textContent).toContain('$50.00');
    expect(el.textContent).toContain('Amazon EC2');
    expect(el.textContent).toContain('4.50');
    expect(el.textContent).toContain('Critical');
  });

  it('should show empty anomalies and tolerate forecast/anomaly/leaderboard errors', () => {
    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();
    httpMock.expectOne('/api/v1/costs/summary').flush(summary());
    httpMock.expectOne('/api/v1/costs/forecast').flush('x', { status: 500, statusText: 'err' });
    httpMock.expectOne('/api/v1/costs/anomalies').flush('x', { status: 500, statusText: 'err' });
    httpMock.expectOne('/api/v1/costs/efficiency-leaderboard').flush('x', { status: 500, statusText: 'err' });
    fixture.detectChanges();

    expect(fixture.componentInstance.forecast()).toBeNull();
    expect(fixture.componentInstance.anomalies()).toEqual([]);
    expect(fixture.componentInstance.efficiencyLeaderboard()).toEqual([]);
    expect(fixture.nativeElement.textContent).toContain('No spend anomalies detected.');
    expect(fixture.nativeElement.textContent).toContain('No cost center efficiency data available.');
  });

  it('should load and render cost center efficiency leaderboard with grade badges', () => {
    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();
    flushAll();
    fixture.detectChanges();

    expect(fixture.componentInstance.efficiencyLeaderboard().length).toBe(4);
    const section: HTMLElement | null = fixture.nativeElement.querySelector('[data-testid="efficiency-leaderboard"]');
    expect(section).not.toBeNull();
    expect(section?.textContent).toContain('Cost Center Efficiency Leaderboard');
    expect(section?.textContent).toContain('CC-PLATFORM');
    expect(section?.textContent).toContain('Platform Engineering');
    expect(section?.textContent).toContain('$1,100.00');
    expect(section?.textContent).toContain('3.6%');
    expect(section?.textContent).toContain('55.0%');
    expect(section?.querySelector('.badge-grade-a')?.textContent?.trim()).toBe('A');
    expect(section?.querySelector('.badge-grade-b')?.textContent?.trim()).toBe('B');
    expect(section?.querySelector('.badge-grade-c')?.textContent?.trim()).toBe('C');
    expect(section?.querySelector('.badge-grade-d')?.textContent?.trim()).toBe('D');
  });

  it('should sync connector, show toast and reload data', () => {
    const toast = TestBed.inject(ToastService);
    const spy = spyOn(toast, 'showSuccess').and.callThrough();
    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();
    flushAll();

    fixture.componentInstance.syncConnector('Azure');
    expect(fixture.componentInstance.syncing()).toBe('Azure');
    const req = httpMock.expectOne('/api/v1/connectors/sync/Azure');
    expect(req.request.method).toBe('POST');
    req.flush({ recordsImported: 12 });

    expect(spy).toHaveBeenCalled();
    expect(fixture.componentInstance.syncing()).toBeNull();
    flushAll();
  });

  it('should reset syncing state when connector sync fails', () => {
    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();
    flushAll();

    fixture.componentInstance.syncConnector('GCP');
    httpMock.expectOne('/api/v1/connectors/sync/GCP').flush('x', { status: 500, statusText: 'err' });
    expect(fixture.componentInstance.syncing()).toBeNull();
  });
});
