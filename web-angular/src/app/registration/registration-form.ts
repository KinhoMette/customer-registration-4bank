import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  ElementRef,
  Injector,
  InjectionToken,
  afterNextRender,
  computed,
  inject,
  output,
  signal,
} from '@angular/core';

import {
  CustomerApi,
  type CreateCustomerRequest,
  type CustomerResponse,
  type Problem,
  type ValidationProblem,
} from '../../api/customer-api';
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
  private readonly api = inject(CustomerApi);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Emits the created customer so the page can show the success screen. */
  readonly registered = output<CustomerResponse>();

  /** True while a request is in flight. Only one request is sent at a time. */
  protected readonly submitting = signal(false);
  /** API messages by field path (for example ddress.zip). */
  protected readonly fieldErrors = signal<Record<string, string[]>>({});
  /** Status text announced in the live region. */
  protected readonly statusMessage = signal('');
  /** API messages that match no field on the form. */
  protected readonly summaryErrors = signal<string[]>([]);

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

  /** Request for the current form values. */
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

  protected errText(id: string): string {
    return (this.fieldErrors()[id] ?? []).join(' ');
  }

  protected invalid(id: string): 'true' | null {
    return this.errText(id) ? 'true' : null;
  }

  /** Hint and error element ids for ria-describedby. */
  protected desc(id: string, hint?: string): string | null {
    const ids = [hint, this.errText(id) ? `${id}-error` : undefined].filter(Boolean);
    return ids.length ? ids.join(' ') : null;
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.submitting()) return;

    this.submitting.set(true);
    this.fieldErrors.set({});
    this.summaryErrors.set([]);
    this.statusMessage.set('Submitting the registration.');

    this.api.createCustomer(this.buildRequest()).subscribe({
      next: (customer) => {
        this.submitting.set(false);
        this.statusMessage.set('');
        this.registered.emit(customer);
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.showError(error);
      },
    });
  }

  private showError(error: unknown): void {
    const http = error instanceof HttpErrorResponse ? error : null;
    const body = (http?.error ?? null) as Partial<ValidationProblem> | null;

    if (!http || http.status === 0) {
      this.summaryErrors.set([
        'The service could not be reached. Your entries were kept. Check your connection and try again.',
      ]);
      this.statusMessage.set('The registration could not be sent.');
      this.focusFirstError();
      return;
    }

    const visible = new Set(this.visibleFieldIds());
    const byField: Record<string, string[]> = {};
    const unmatched: string[] = [];
    const items = Array.isArray(body?.errors) ? body.errors : [];
    for (const e of items) {
      if (visible.has(e.field)) (byField[e.field] ??= []).push(e.message);
      else unmatched.push(e.message);
    }

    if (items.length === 0) {
      const title = (body as Problem | null)?.title;
      unmatched.push(title || 'The registration could not be completed. Try again later.');
    }

    this.fieldErrors.set(byField);
    this.summaryErrors.set(unmatched);
    const count = Object.keys(byField).length;
    this.statusMessage.set(
      count > 0
        ? `Please correct ${count} field${count === 1 ? '' : 's'} below.`
        : 'The registration could not be completed.',
    );
    this.focusFirstError();
  }

  /** Ids of the inputs on screen. Conditional fields count only while shown. */
  private visibleFieldIds(): string[] {
    return Array.from(this.host.nativeElement.querySelectorAll('form [id]')).map((e) => e.id);
  }

  /** Moves focus to the first field with an error in page order, else to the summary. */
  private focusFirstError(): void {
    afterNextRender(
      () => {
        const root = this.host.nativeElement;
        const targets = Object.keys(this.fieldErrors())
          .map((id) => root.querySelector<HTMLElement>(`[id="${id}"]`))
          .filter((e): e is HTMLElement => e !== null)
          .sort((a, b) =>
            a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING ? -1 : 1,
          );
        (targets[0] ?? root.querySelector<HTMLElement>('#form-status'))?.focus();
      },
      { injector: this.injector },
    );
  }
  protected readonly maskDate = maskDate;
  protected readonly maskSsn = maskSsn;
  protected readonly maskPhone = maskPhone;
  protected readonly maskMoney = maskMoney;
}
