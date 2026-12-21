export type PaymentStatus = 'Pending' | 'Completed' | 'Failed';

export interface Payment {
  id: string;
  sender: string;
  receiver: string;
  amount: number;
  currency: string;
  status: PaymentStatus;
  createdAt: string;
}

export type CreatePaymentRequest = Omit<Payment, 'id' | 'status' | 'createdAt'>;
