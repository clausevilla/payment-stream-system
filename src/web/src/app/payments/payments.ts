import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, EMPTY, switchMap, timer } from 'rxjs';
import { Payment, PaymentStatus } from '../models/payment';
import { PaymentService } from '../services/payment';

type Filter = 'All' | PaymentStatus;

@Component({
  selector: 'app-payments',
  imports: [DatePipe, DecimalPipe, ReactiveFormsModule],
  templateUrl: './payments.html',
  styleUrl: './payments.css',
})
export class Payments implements OnInit {
  private service = inject(PaymentService);
  private fb = inject(FormBuilder);
  private destroyRef = inject(DestroyRef);
  private noticeTimer?: ReturnType<typeof setTimeout>;

  readonly filters: Filter[] = ['All', 'Pending', 'Completed', 'Failed'];

  payments = signal<Payment[]>([]);
  error = signal<string | null>(null);
  notice = signal<string | null>(null);
  lastUpdated = signal<Date | null>(null);
  filter = signal<Filter>('All');

  // Derived state: recalculated automatically whenever payments() or filter() changes
  counts = computed(() => {
    const list = this.payments();
    const count = (s: PaymentStatus) => list.filter((p) => p.status === s).length;
    return {
      All: list.length,
      Pending: count('Pending'),
      Completed: count('Completed'),
      Failed: count('Failed'),
    };
  });

  visible = computed(() => {
    const f = this.filter();
    return f === 'All' ? this.payments() : this.payments().filter((p) => p.status === f);
  });

  // Completed volume per currency: amounts in different currencies are never added together
  volume = computed(() => {
    const totals = new Map<string, number>();
    for (const p of this.payments()) {
      if (p.status === 'Completed') {
        totals.set(p.currency, (totals.get(p.currency) ?? 0) + p.amount);
      }
    }
    return [...totals].map(([currency, total]) => ({ currency, total }));
  });

  form = this.fb.nonNullable.group({
    sender: ['', Validators.required],
    receiver: ['', Validators.required],
    amount: [0, [Validators.required, Validators.min(0.01)]],
    currency: ['SEK', [Validators.required, Validators.minLength(3), Validators.maxLength(3)]],
  });

  ngOnInit() {
    this.destroyRef.onDestroy(() => clearTimeout(this.noticeTimer));

    timer(0, 2000)
      .pipe(
        switchMap(() =>
          this.service.getAll().pipe(
            catchError(() => {
              this.error.set('Cannot reach the API. Make sure it is running. Retrying every 2 seconds.');
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((data) => this.apply(data));
  }

  pct(status: PaymentStatus): number {
    const total = this.counts().All;
    return total === 0 ? 0 : (this.counts()[status] / total) * 100;
  }

  initials(name: string): string {
    const parts = name.trim().split(/\s+/).filter(Boolean);
    const first = parts[0]?.[0] ?? '';
    const last = parts.length > 1 ? parts[parts.length - 1][0] : '';
    return (first + last).toUpperCase();
  }

  submit() {
    if (this.form.invalid) return;
    const request = this.form.getRawValue();

    this.service.create(request).subscribe({
      next: () => {
        this.form.reset({ sender: '', receiver: '', amount: 0, currency: 'SEK' });
        this.showNotice(`Payment to ${request.receiver} sent. Its status updates below once it is processed.`);
        // refresh now instead of waiting for the next poll; the poll reports connection errors
        this.service.getAll().subscribe({ next: (data) => this.apply(data), error: () => {} });
      },
      error: () => this.error.set('The payment could not be sent. Please try again.'),
    });
  }

  private apply(data: Payment[]) {
    this.error.set(null);
    this.payments.set(data);
    this.lastUpdated.set(new Date());
  }

  private showNotice(message: string) {
    this.notice.set(message);
    clearTimeout(this.noticeTimer);
    this.noticeTimer = setTimeout(() => this.notice.set(null), 5000);
  }
}
