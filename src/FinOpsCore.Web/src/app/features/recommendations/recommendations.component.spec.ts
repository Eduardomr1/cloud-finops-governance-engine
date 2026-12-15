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
    expect(fixture.componentInstance.totalPendingMonthly()).toBe(340);

    fixture.componentInstance.apply(rec);
    const applyReq = httpMock.expectOne('/api/v1/recommendations/rec-1/apply');
    applyReq.flush({ ...rec, status: 'Applied', appliedBy: 'finops-lead@finopscore.io' });

    expect(fixture.componentInstance.totalPendingMonthly()).toBe(0);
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
    fixture.detectChanges();
    const buttons = Array.from<HTMLButtonElement>(fixture.nativeElement.querySelectorAll('button')).map((b) => b.textContent?.trim());
    expect(buttons).toEqual(['Apply', 'Dismiss']);

    fixture.componentInstance.dismiss(rec);
    const req = httpMock.expectOne('/api/v1/recommendations/rec-2/dismiss');
    expect(req.request.method).toBe('POST');
    expect(req.request.body.dismissedBy).toBe('finops-lead@finopscore.io');
    req.flush({ ...rec, status: 'Dismissed', appliedBy: 'finops-lead@finopscore.io' });

    expect(fixture.componentInstance.recommendations()[0].status).toBe('Dismissed');
    expect(fixture.componentInstance.totalPendingMonthly()).toBe(0);
    expect(spy).toHaveBeenCalled();
  });
});
