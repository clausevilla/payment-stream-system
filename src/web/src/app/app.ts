import { Component } from '@angular/core';
import { Payments } from './payments/payments';

@Component({
  selector: 'app-root',
  imports: [Payments],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {}
