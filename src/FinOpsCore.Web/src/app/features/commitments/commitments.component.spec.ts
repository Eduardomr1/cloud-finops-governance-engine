import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommitmentUtilizationReport } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';
import { CommitmentsComponent } from './commitments.component';

describe('CommitmentsComponent', () => {
  const mockReport: CommitmentUtilizationReport = {
    totalEligibleEffectiveSpendUsd: 1200,
    committedSpendUsd: 700,
    onDemandSpendUsd: 500,
    totalCommittedCapacityUsd: 800,
    totalCommitmentWasteUsd: 100,
    totalRealizedDiscountUsd: 300,
    overallCoveragePct: 58.33,
    overallUtilizationPct: 87.5,
    breakdown: [
      {
        provider: 'AWS',
        serviceCategory: 'Compute',
        costCenterCode: 'CC-CORE',
        costCenterName: 'Core Platform',
        eligibleEffectiveSpendUsd: 1200,
        committedSpendUsd: 700,
        onDemandSpendUsd: 500,
        committedCapacityUsd: 800,
        unusedCommitmentUsd: 100,
        realizedDiscountUsd: 300,
        coveragePct: 58.33,
        utilizationPct: 87.5,
        recommendedAction: 'PurchaseSavingsPlan',
        estimatedMonthlySavingsOpportunityUsd: 100,
      },
    ],
    reallocationRecommendations: [
      {
        provider: 'AWS',
        serviceCategory: 'Compute',
        sourceCostCenterCode: 'CC-CORE',
        targetCostCenterCode: 'CC-AI',
        reallocatableMonthlyUsd: 100,
        actionSummary: 'Reallocate $100.00/mo of unused AWS Compute commitment from CC-CORE to CC-AI.',
      },
    ],
  };

  it('renders commitment KPIs and reallocation recommendations', () => {
    const apiSpy = jasmine.createSpyObj<FinOpsApiService>('FinOpsApiService', ['getCommitmentUtilization']);
    apiSpy.getCommitmentUtilization.and.returnValue(of(mockReport));

    TestBed.configureTestingModule({
      imports: [CommitmentsComponent],
      providers: [{ provide: FinOpsApiService, useValue: apiSpy }],
    });

    const fixture = TestBed.createComponent(CommitmentsComponent);
    fixture.detectChanges();

    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelector('[data-testid="coverage-pct"]')?.textContent).toContain('58.33%');
    expect(el.querySelector('[data-testid="utilization-pct"]')?.textContent).toContain('87.5');
    expect(el.textContent).toContain('CC-AI');
    expect(apiSpy.getCommitmentUtilization).toHaveBeenCalledWith('ALL');
  });
});
