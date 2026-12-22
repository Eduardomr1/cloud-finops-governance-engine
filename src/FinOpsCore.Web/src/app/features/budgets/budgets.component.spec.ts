import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ToastService } from '../../core/services/toast.service';
import { BudgetsComponent } from './budgets.component';

describe('BudgetsComponent', () => {
  let httpMock: HttpTestingController;
  let toastService: ToastService;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BudgetsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
    toastService = TestBed.inject(ToastService);
  });

  afterEach(() => httpMock.verify());

  it('should load budgets overview and submit budget form', () => {
    const fixture = TestBed.createComponent(BudgetsComponent);
    fixture.detectChanges();

    httpMock.expectOne('/api/v1/budgets').flush({ budgets: [], alerts: [] });
    expect(fixture.componentInstance.form.valid).toBeTrue();

    fixture.componentInstance.saveBudget();
    httpMock.expectOne('/api/v1/budgets').flush({
      budgetId: 'b-1',
      costCenterId: 'cc-1',
      costCenterCode: 'CC-PLATFORM',
      costCenterName: 'Core Platform & SRE',
      periodYear: 2026,
      periodMonth: 12,
      monthlyLimitUsd: 5000,
      actualSpendUsd: 0,
      utilizationPct: 0,
      governanceStatus: 'Healthy',
    });
    httpMock.expectOne('/api/v1/budgets').flush({ budgets: [], alerts: [] });
  });

  it('should render utilization progress bars and acknowledge unacknowledged alerts', () => {
    const showSuccessSpy = spyOn(toastService, 'showSuccess');
    const fixture = TestBed.createComponent(BudgetsComponent);
    fixture.detectChanges();

    httpMock.expectOne('/api/v1/budgets').flush({
      budgets: [
        {
          budgetId: 'b-1',
          costCenterId: 'cc-1',
          costCenterCode: 'CC-PLATFORM',
          costCenterName: 'Platform',
          periodYear: 2026,
          periodMonth: 12,
          monthlyLimitUsd: 1000,
          actualSpendUsd: 850,
          utilizationPct: 85,
          governanceStatus: 'Warning',
        },
        {
          budgetId: 'b-2',
          costCenterId: 'cc-2',
          costCenterCode: 'CC-DATA',
          costCenterName: 'Data',
          periodYear: 2026,
          periodMonth: 12,
          monthlyLimitUsd: 1000,
          actualSpendUsd: 1200,
          utilizationPct: 120,
          governanceStatus: 'Breach',
        },
      ],
      alerts: [
        {
          id: 'alert-1',
          costCenterId: 'cc-1',
          costCenterCode: 'CC-PLATFORM',
          severity: 'Warning',
          consumedAmountUsd: 850,
          budgetLimitUsd: 1000,
          utilizationPct: 85,
          message: 'Platform exceeded 80% threshold',
          isAcknowledged: false,
          triggeredAtUtc: '2026-12-15T10:00:00Z',
        },
      ],
    });
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const warningFill = el.querySelector('.fill-warning') as HTMLElement;
    const breachFill = el.querySelector('.fill-breach') as HTMLElement;
    expect(warningFill).not.toBeNull();
    expect(warningFill.style.width).toBe('85%');
    expect(breachFill).not.toBeNull();
    expect(breachFill.style.width).toBe('100%');

    const ackBtn = Array.from(el.querySelectorAll('button')).find((b) =>
      b.textContent?.includes('Acknowledge')
    );
    expect(ackBtn).toBeDefined();
    ackBtn!.click();

    const ackReq = httpMock.expectOne('/api/v1/budgets/alerts/alert-1/acknowledge');
    expect(ackReq.request.method).toBe('POST');
    ackReq.flush({
      id: 'alert-1',
      costCenterId: 'cc-1',
      costCenterCode: 'CC-PLATFORM',
      severity: 'Warning',
      consumedAmountUsd: 850,
      budgetLimitUsd: 1000,
      utilizationPct: 85,
      message: 'Platform exceeded 80% threshold',
      isAcknowledged: true,
      triggeredAtUtc: '2026-12-15T10:00:00Z',
    });

    fixture.detectChanges();
    expect(fixture.componentInstance.overview()?.alerts[0].isAcknowledged).toBeTrue();
    expect(showSuccessSpy).toHaveBeenCalledWith('Alert acknowledged', 'CC-PLATFORM');
  });
});
