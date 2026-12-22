import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { LineItemsComponent } from './line-items.component';

describe('LineItemsComponent', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LineItemsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should load paginated line items and render CPU/attachment badges', () => {
    const fixture = TestBed.createComponent(LineItemsComponent);
    fixture.detectChanges();

    const req = httpMock.expectOne('/api/v1/costs/line-items?page=1&pageSize=25');
    expect(req.request.method).toBe('GET');
    req.flush({
      items: [
        {
          id: 'li-1',
          importBatchId: 'batch-1',
          cloudAccountId: 'acc-1',
          costCenterId: 'cc-1',
          billingPeriodStart: '2026-12-01',
          billingPeriodEnd: '2026-12-31',
          provider: 'AWS',
          serviceName: 'Amazon EC2',
          serviceCategory: 'Compute',
          resourceId: 'i-123',
          resourceName: 'web-node-1',
          resourceType: 'm5.large',
          region: 'us-east-1',
          usageQuantity: 720,
          usageUnit: 'Hours',
          billedCost: 120.5,
          effectiveCost: 110.25,
          currency: 'USD',
          avgCpuUtilizationPct: 4.5,
          isAttached: false,
          createdAtUtc: '2026-12-01T00:00:00Z',
        },
        {
          id: 'li-2',
          importBatchId: 'batch-1',
          cloudAccountId: 'acc-2',
          costCenterId: 'cc-1',
          billingPeriodStart: '2026-12-01',
          billingPeriodEnd: '2026-12-31',
          provider: 'Azure',
          serviceName: 'Azure Storage',
          serviceCategory: 'Storage',
          resourceId: 'st-456',
          resourceName: 'archive-blob',
          resourceType: 'StorageAccount',
          region: 'eastus',
          usageQuantity: 500,
          usageUnit: 'GB',
          billedCost: 45,
          effectiveCost: 45,
          currency: 'USD',
          avgCpuUtilizationPct: null,
          isAttached: true,
          createdAtUtc: '2026-12-01T00:00:00Z',
        },
      ],
      page: 1,
      pageSize: 25,
      totalCount: 30,
      totalPages: 2,
    });

    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Amazon EC2');
    expect(text).toContain('CPU 4.5%');
    expect(text).toContain('Unattached');
    expect(text).toContain('CPU N/A');
    expect(text).toContain('Attached');
    expect(text).toContain('Page 1 of 2');
  });

  it('should filter by provider and paginate with Next/Previous controls', () => {
    const fixture = TestBed.createComponent(LineItemsComponent);
    fixture.detectChanges();

    httpMock.expectOne('/api/v1/costs/line-items?page=1&pageSize=25').flush({
      items: [],
      page: 1,
      pageSize: 25,
      totalCount: 50,
      totalPages: 2,
    });

    const component = fixture.componentInstance;
    component.nextPage();
    expect(component.page()).toBe(2);
    httpMock.expectOne('/api/v1/costs/line-items?page=2&pageSize=25').flush({
      items: [],
      page: 2,
      pageSize: 25,
      totalCount: 50,
      totalPages: 2,
    });

    component.onProviderChange('GCP');
    expect(component.page()).toBe(1);
    expect(component.providerFilter()).toBe('GCP');
    httpMock.expectOne('/api/v1/costs/line-items?page=1&pageSize=25&provider=GCP').flush({
      items: [],
      page: 1,
      pageSize: 25,
      totalCount: 10,
      totalPages: 1,
    });
  });
});
