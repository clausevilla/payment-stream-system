import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { PaymentService } from './payment';
import { Payment } from '../models/payment';

describe('PaymentService', () => {
  let service: PaymentService;
  let http: HttpTestingController;

  const payment: Payment = {
    id: '1',
    sender: 'Alice',
    receiver: 'Bob',
    amount: 250,
    currency: 'SEK',
    status: 'Pending',
    createdAt: '2026-12-27T10:00:00Z',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(PaymentService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify()); // fails if a request was made that the test didn't expect

  it('getAll sends GET /api/payments and returns the payments', () => {
    let result: Payment[] | undefined;
    service.getAll().subscribe((p) => (result = p));

    const req = http.expectOne((r) => r.url.endsWith('/api/payments'));
    expect(req.request.method).toBe('GET');
    req.flush([payment]);

    expect(result).toEqual([payment]);
  });

  it('create sends POST /api/payments with the request body', () => {
    const body = { sender: 'Alice', receiver: 'Bob', amount: 250, currency: 'SEK' };
    let result: Payment | undefined;
    service.create(body).subscribe((p) => (result = p));

    const req = http.expectOne((r) => r.url.endsWith('/api/payments'));
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(body);
    req.flush(payment);

    expect(result).toEqual(payment);
  });
});
