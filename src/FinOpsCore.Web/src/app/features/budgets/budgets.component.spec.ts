import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { BudgetsComponent } from './budgets.component';

describe('BudgetsComponent', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BudgetsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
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
});
