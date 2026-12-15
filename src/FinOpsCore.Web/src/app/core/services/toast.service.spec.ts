import { fakeAsync, TestBed, tick } from '@angular/core/testing';
import { ToastService } from './toast.service';

describe('ToastService', () => {
  let service: ToastService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(ToastService);
  });

  it('should add and dismiss success and error toasts via signals', () => {
    const id1 = service.showSuccess('Saved', 'Batch imported', 0);
    const id2 = service.showError('Failed', 'Validation error', 0);

    expect(service.toasts().length).toBe(2);
    expect(service.toasts()[0]).toEqual({
      id: id1,
      type: 'success',
      title: 'Saved',
      detail: 'Batch imported',
    });
    expect(service.toasts()[1]).toEqual({
      id: id2,
      type: 'error',
      title: 'Failed',
      detail: 'Validation error',
    });

    service.dismiss(id1);
    expect(service.toasts().length).toBe(1);
    expect(service.toasts()[0].id).toBe(id2);
  });

  it('should auto-dismiss toasts after durationMs', fakeAsync(() => {
    service.showSuccess('Auto dismiss', undefined, 1000);
    expect(service.toasts().length).toBe(1);

    tick(999);
    expect(service.toasts().length).toBe(1);

    tick(1);
    expect(service.toasts().length).toBe(0);
  }));
});
