import { Component, InjectionToken, computed, inject, signal } from '@angular/core';

import type { CreateCustomerRequest } from '../../api/customer-api';
import { RegistrationModel, buildRequest, emptyModel } from './build-request';
import {
  formatMoney,
  maskDate,
  maskMoney,
  maskPhone,
  maskSsn,
} from './format';
import {
  EMPLOYMENT_OPTIONS,
  EMPLOYMENT_WITH_EMPLOYER,
  HOUSING_OPTIONS,
  HOUSING_WITH_PAYMENT,
  ID_TYPE_OPTIONS,
  STATE_OPTIONS,
} from './options';

/** The browser's local "today". Tests provide a fixed date. */
export const TODAY = new InjectionToken<() => Date>('TODAY', {
  providedIn: 'root',
  factory: () => () => new Date(),
});

type TextKey = {
  [K in keyof RegistrationModel]: RegistrationModel[K] extends string ? K : never;
}[keyof RegistrationModel];

@Component({
  selector: 'app-registration-form',
  templateUrl: './registration-form.html',
  styleUrl: './registration-form.css',
})
export class RegistrationForm {
  private readonly today = inject(TODAY);

  protected readonly housingOptions = HOUSING_OPTIONS;
  protected readonly employmentOptions = EMPLOYMENT_OPTIONS;
  protected readonly idTypeOptions = ID_TYPE_OPTIONS;
  protected readonly stateOptions = STATE_OPTIONS;

  /** Form state lives in memory only. */
  protected readonly model = signal<RegistrationModel>(emptyModel());

  protected readonly showPayment = computed(() =>
    HOUSING_WITH_PAYMENT.includes(this.model().housingStatus),
  );
  protected readonly showEmployer = computed(() =>
    EMPLOYMENT_WITH_EMPLOYER.includes(this.model().employmentStatus),
  );

  /** Request for the current form values. Used by the submit step (task 11.3). */
  buildRequest(): CreateCustomerRequest {
    return buildRequest(this.model(), this.today());
  }

  protected set<K extends TextKey>(key: K, value: string): void {
    this.model.update((m) => ({ ...m, [key]: value }));
  }

  protected onInput(key: TextKey, event: Event): void {
    this.set(key, (event.target as HTMLInputElement).value);
  }

  /** Applies a mask while typing and writes the masked text back to the input. */
  protected onMasked(key: TextKey, event: Event, mask: (value: string) => string): void {
    const input = event.target as HTMLInputElement;
    const masked = mask(input.value);
    input.value = masked;
    this.set(key, masked);
  }

  protected onUpper(key: TextKey, event: Event): void {
    this.onMasked(key, event, (v) => v.toUpperCase());
  }

  protected onMoneyBlur(key: TextKey, event: Event): void {
    const input = event.target as HTMLInputElement;
    const formatted = formatMoney(input.value);
    input.value = formatted;
    this.set(key, formatted);
  }

  protected onConsent(event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.model.update((m) => ({ ...m, consent: checked }));
  }

  protected onSubmit(event: Event): void {
    // Sending the request and showing API errors are task 11.3.
    event.preventDefault();
  }

  protected readonly maskDate = maskDate;
  protected readonly maskSsn = maskSsn;
  protected readonly maskPhone = maskPhone;
  protected readonly maskMoney = maskMoney;
}
