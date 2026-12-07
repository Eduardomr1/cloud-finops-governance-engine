import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { DashboardComponent } from './dashboard.component';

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

  it('should load cost summary and compute export URL', () => {
    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();

    const req = httpMock.expectOne('/api/v1/costs/summary');
    req.flush({
      totalBilledCost: 1200,
      totalEffectiveCost: 1100,
      potentialMonthlySavingsUsd: 400,
      activeAlertsCount: 1,
      byProvider: [{ provider: 'AWS', billedCost: 1200, effectiveCost: 1100, sharePct: 100 }],
      topServices: [],
      byCostCenter: [{ costCenterId: '1', costCenterCode: 'CC-PLATFORM', costCenterName: 'Platform', effectiveCost: 1100 }],
    });

    fixture.detectChanges();
    expect(fixture.componentInstance.summary()?.totalEffectiveCost).toBe(1100);
    expect(fixture.componentInstance.costCenters()).toEqual(['CC-PLATFORM']);

    fixture.componentInstance.onProviderChange('AWS');
    const filteredReq = httpMock.expectOne('/api/v1/costs/summary?provider=AWS');
    filteredReq.flush({
      totalBilledCost: 1200,
      totalEffectiveCost: 1100,
      potentialMonthlySavingsUsd: 400,
      activeAlertsCount: 1,
      byProvider: [],
      topServices: [],
      byCostCenter: [],
    });
    expect(fixture.componentInstance.exportUrl()).toContain('provider=AWS');
  });
});
