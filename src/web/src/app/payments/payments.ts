import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, EMPTY, switchMap, timer } from 'rxjs';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Payment } from '../models/payment';
import { PaymentService } from '../services/payment';

@Component({
  selector: 'app-payments',
  imports: [DatePipe, ReactiveFormsModule],
  templateUrl: './payments.html',
})
export class Payments implements OnInit {
  private service = inject(PaymentService);
  private fb = inject(FormBuilder);

  payments = signal<Payment[]>([]);
  error = signal<string | null>(null);

  form = this.fb.nonNullable.group({
    sender: ['', Validators.required],
    receiver: ['', Validators.required],
    amount: [0, [Validators.required, Validators.min(0.01)]],
    currency: ['SEK', [Validators.required, Validators.minLength(3), Validators.maxLength(3)]],
  });

  private destroyRef = inject(DestroyRef);

  ngOnInit() {
    timer(0, 2000)
    .pipe(
      switchMap(() =>
        this.service.getAll().pipe(
          catchError(() => {
            this.error.set('Could not load payments. Is the API running?');
            return EMPTY;
          }),
        ),
      ),
      takeUntilDestroyed(this.destroyRef),
    )
    .subscribe((data) => {
      this.error.set(null);
      this.payments.set(data);
    });
  }

  load() {
    this.service.getAll().subscribe({
      next: (data) => this.payments.set(data),
      error: () => this.error.set('Could not load payments. Is the API running?'),
    });
  }

  submit() {
    if (this.form.invalid) return;
    this.service.create(this.form.getRawValue()).subscribe({
      next: () => {
        this.form.reset({ sender: '', receiver: '', amount: 0, currency: 'SEK' });
        this.load();
      },
      error: () => this.error.set('Could not create the payment.'),
    });
  }
}
