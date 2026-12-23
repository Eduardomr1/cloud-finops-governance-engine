import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ToastService } from '../../core/services/toast.service';
import { RecommendationsComponent } from './recommendations.component';

describe('RecommendationsComponent', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RecommendationsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should compute pending savings and update signal when applied', () => {
    const fixture = TestBed.createComponent(RecommendationsComponent);
    fixture.detectChanges();

    const rec = {
      id: 'rec-1',
      provider: 'AWS',
      costCenterCode: 'CC-PLATFORM',
      resourceId: 'vol-1',
      resourceName: 'orphan-vol',
      resourceType: 'gp3',
      category: 'UnattachedVolume',
      title: 'Delete unattached EBS volume',
      rationale: 'Detached',
      estimatedMonthlySavingsUsd: 340,
      estimatedAnnualSavingsUsd: 4080,
      status: 'Pending' as const,
    };

    httpMock.expectOne('/api/v1/recommendations').flush([rec]);
    httpMock.expectOne('/api/v1/recommendations/savings-summary').flush({
      pendingMonthlyUsd: 340,
      realizedMonthlyUsd: 0,
      realizedAnnualUsd: 0,
      pendingCount: 1,
      appliedCount: 0,
      dismissedCount: 0,
      captureRatePct: 0,
    });
    fixture.detectChanges();

    expect(fixture.componentInstance.totalPendingMonthly()).toBe(340);
    expect(fixture.nativeElement.querySelector('[data-testid="kpi-pending-monthly"]')?.textContent).toContain('$340.00');
    expect(fixture.nativeElement.querySelector('[data-testid="kpi-capture-rate"]')?.textContent).toContain('0.0%');

    fixture.componentInstance.apply(rec);
    const applyReq = httpMock.expectOne('/api/v1/recommendations/rec-1/apply');
    applyReq.flush({ ...rec, status: 'Applied', appliedBy: 'finops-lead@finopscore.io' });
    httpMock.expectOne('/api/v1/recommendations/savings-summary').flush({
      pendingMonthlyUsd: 0,
      realizedMonthlyUsd: 340,
      realizedAnnualUsd: 4080,
      pendingCount: 0,
      appliedCount: 1,
      dismissedCount: 0,
      captureRatePct: 100,
    });
    fixture.detectChanges();

    expect(fixture.componentInstance.totalPendingMonthly()).toBe(0);
    expect(fixture.nativeElement.querySelector('[data-testid="kpi-realized-monthly"]')?.textContent).toContain('$340.00');
    expect(fixture.nativeElement.querySelector('[data-testid="kpi-realized-annual"]')?.textContent).toContain('$4,080.00');
    expect(fixture.nativeElement.querySelector('[data-testid="kpi-capture-rate"]')?.textContent).toContain('100.0%');
  });

  it('should dismiss a pending recommendation, update signal and show toast', () => {
    const toast = TestBed.inject(ToastService);
    const spy = spyOn(toast, 'showSuccess').and.callThrough();
    const fixture = TestBed.createComponent(RecommendationsComponent);
    fixture.detectChanges();

    const rec = {
      id: 'rec-2',
      provider: 'Azure',
      costCenterCode: 'CC-PLATFORM',
      resourceId: 'vm-1',
      resourceName: 'idle-vm',
      resourceType: 'VM',
      category: 'IdleVm',
      title: 'Shut down idle VM',
      rationale: 'Idle',
      estimatedMonthlySavingsUsd: 100,
      estimatedAnnualSavingsUsd: 1200,
      status: 'Pending' as const,
    };
    httpMock.expectOne('/api/v1/recommendations').flush([rec]);
    httpMock.expectOne('/api/v1/recommendations/savings-summary').flush({
      pendingMonthlyUsd: 100,
      realizedMonthlyUsd: 200,
      realizedAnnualUsd: 2400,
      pendingCount: 1,
      appliedCount: 1,
      dismissedCount: 0,
      captureRatePct: 66.7,
    });
    fixture.detectChanges();
    const buttons = Array.from<HTMLButtonElement>(fixture.nativeElement.querySelectorAll('button')).map((b) => b.textContent?.trim());
    expect(buttons).toEqual(['Apply', 'Dismiss']);

    fixture.componentInstance.dismiss(rec);
    const req = httpMock.expectOne('/api/v1/recommendations/rec-2/dismiss');
    expect(req.request.method).toBe('POST');
    expect(req.request.body.dismissedBy).toBe('finops-lead@finopscore.io');
    req.flush({ ...rec, status: 'Dismissed', appliedBy: 'finops-lead@finopscore.io' });
    httpMock.expectOne('/api/v1/recommendations/savings-summary').flush({
      pendingMonthlyUsd: 0,
      realizedMonthlyUsd: 200,
      realizedAnnualUsd: 2400,
      pendingCount: 0,
      appliedCount: 1,
      dismissedCount: 1,
      captureRatePct: 100,
    });
    fixture.detectChanges();

    expect(fixture.componentInstance.recommendations()[0].status).toBe('Dismissed');
    expect(fixture.componentInstance.totalPendingMonthly()).toBe(0);
    expect(fixture.nativeElement.querySelector('[data-testid="kpi-pending-monthly"]')?.textContent).toContain('$0.00');
    expect(fixture.nativeElement.querySelector('[data-testid="kpi-capture-rate"]')?.textContent).toContain('100.0%');
    expect(spy).toHaveBeenCalled();
  });

  it('should render all four savings summary KPI cards from getSavingsSummary()', () => {
    const fixture = TestBed.createComponent(RecommendationsComponent);
    fixture.detectChanges();

    httpMock.expectOne('/api/v1/recommendations').flush([]);
    httpMock.expectOne('/api/v1/recommendations/savings-summary').flush({
      pendingMonthlyUsd: 525.5,
      realizedMonthlyUsd: 175.25,
      realizedAnnualUsd: 2103,
      pendingCount: 2,
      appliedCount: 1,
      dismissedCount: 1,
      captureRatePct: 25,
    });
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Pending Monthly Savings');
    expect(text).toContain('$525.50');
    expect(text).toContain('Realized Monthly Savings');
    expect(text).toContain('$175.25');
    expect(text).toContain('Realized Annual Savings');
    expect(text).toContain('$2,103.00');
    expect(text).toContain('Savings Capture Rate %');
    expect(text).toContain('25.0%');
  });
});
