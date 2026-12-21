import { Component, inject, OnInit, signal } from '@angular/core';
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


  ngOnInit() {
    this.load();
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
