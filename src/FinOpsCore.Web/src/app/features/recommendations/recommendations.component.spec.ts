import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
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
});
