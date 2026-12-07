import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ImportComponent } from './import.component';

describe('ImportComponent', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ImportComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should load sample FOCUS CSV and submit import batch', () => {
    const fixture = TestBed.createComponent(ImportComponent);
    fixture.componentInstance.loadSample();
    expect(fixture.componentInstance.form.valid).toBeTrue();

    fixture.componentInstance.submit();
    const req = httpMock.expectOne('/api/v1/billing/import');
    req.flush({
      importBatchId: 'batch-1',
      idempotencyKey: 'k-1',
      wasDuplicate: false,
      recordsImported: 2,
      totalBilledCost: 1260,
      recommendationsGenerated: 2,
      alertsTriggered: 0,
    });

    expect(fixture.componentInstance.result()?.recordsImported).toBe(2);
  });
});
