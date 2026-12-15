import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ToastService } from '../../core/services/toast.service';
import { ImportComponent } from './import.component';

describe('ImportComponent', () => {
  let httpMock: HttpTestingController;
  let toastService: ToastService;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ImportComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
    toastService = TestBed.inject(ToastService);
  });

  afterEach(() => httpMock.verify());

  it('should load sample FOCUS CSV, submit import batch, and show success toast', () => {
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
    const toasts = toastService.toasts();
    expect(toasts.some((t) => t.type === 'success' && t.title === 'Billing import completed')).toBeTrue();
  });

  it('should reject non-csv files and show error toast', () => {
    const fixture = TestBed.createComponent(ImportComponent);
    const badFile = new File(['hello'], 'notes.txt', { type: 'text/plain' });

    fixture.componentInstance.handleFile(badFile);

    expect(fixture.componentInstance.fileError()).toBe('Only .csv FOCUS billing files are supported.');
    expect(toastService.toasts().some((t) => t.type === 'error' && t.title === 'Invalid file type')).toBeTrue();
  });

  it('should read dropped .csv file via FileReader and populate focusCsvContent', (done) => {
    const fixture = TestBed.createComponent(ImportComponent);
    const csvContent = 'ProviderName,BilledCost\nAWS,100.00';
    const csvFile = new File([csvContent], 'focus-december.csv', { type: 'text/csv' });

    const dataTransfer = new DataTransfer();
    dataTransfer.items.add(csvFile);
    const dropEvent = new DragEvent('drop', { dataTransfer });

    fixture.componentInstance.onDrop(dropEvent);

    setTimeout(() => {
      expect(fixture.componentInstance.selectedFileName()).toBe('focus-december.csv');
      expect(fixture.componentInstance.form.controls.focusCsvContent.value).toBe(csvContent);
      expect(toastService.toasts().some((t) => t.type === 'success' && t.title === 'CSV loaded')).toBeTrue();
      done();
    }, 50);
  });
});
