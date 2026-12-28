import { Component, ElementRef, inject, signal } from '@angular/core';

import type { CustomerResponse } from '../api/customer-api';
import { RegistrationForm } from './registration/registration-form';
import { Success } from './success/success';
import { ThemeSwitch } from './theme/theme-switch';

@Component({
  imports: [RegistrationForm, Success, ThemeSwitch],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Set after a 201. The form is removed, so entered values are not kept on screen. */
  protected readonly created = signal<CustomerResponse | null>(null);

  protected onRegistered(customer: CustomerResponse): void {
    this.created.set(customer);
    queueMicrotask(() => setTimeout(() => this.host.nativeElement.querySelector<HTMLElement>('#success-title')?.focus()));
  }
}
