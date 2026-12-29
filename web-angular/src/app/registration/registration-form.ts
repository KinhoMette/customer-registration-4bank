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
  DEPENDENTS,
  canonicalFieldId,
  isFieldShown,
  validateField,
} from './validation/validate-field';
import { MESSAGES } from './validation/messages';
import {
  EMPLOYMENT_OPTIONS,
  EMPLOYMENT_WITH_EMPLOYER,
  HOUSING_OPTIONS,
  HOUSING_WITH_PAYMENT,
  ID_TYPE_OPTIONS,
  STATE_OPTIONS,
  type Option,
} from './options';

/** The browser's local "today". Tests provide a fixed date. */
export const TODAY = new InjectionToken<() => Date>('TODAY', {
  providedIn: 'root',
  factory: () => () => new Date(),
});

/** One screen per section, in form order, then the review screen. */
const STEP_TITLES = [
  'Personal',
  'Contact',
  'Residential address',
  'Housing',
  'Employment',
  'Government ID',
  'Credit inquiry consent',
  'Review',
] as const;
const REVIEW_STEP = STEP_TITLES.length - 1;

/** Field ids per step, in screen order. Used to find the step of an API error. */
const STEP_FIELDS: readonly (readonly string[])[] = [
  ['name.givenName', 'name.middleName', 'name.familyName', 'name.suffix', 'dateOfBirth', 'ssn'],
  ['email', 'phone'],
  [
    'address.street',
    'address.unit',
    'address.city',
    'address.state',
    'address.zip',
    'address.livingSince',
    'address.livingSince.months',
  ],
  ['housing.status', 'housing.monthlyPayment'],
  [
    'employment.status',
    'employment.employerName',
    'employment.jobTitle',
    'employment.startDate',
    'employment.startDate.months',
    'grossAnnualIncome',
  ],
  [
    'governmentId.type',
    'governmentId.number',
    'governmentId.issuingAuthority',
    'governmentId.expirationDate',
  ],
  ['creditInquiryConsent'],
];
const PAYMENT_FIELDS = ['housing.monthlyPayment'];
const EMPLOYER_FIELDS = [
  'employment.employerName',
  'employment.jobTitle',
  'employment.startDate',
  'employment.startDate.months',
];

interface SummaryRow {
  label: string;
  value: string;
}
interface SummarySection {
  step: number;
  title: string;
  rows: SummaryRow[];
}

/** Shows only the last 4 characters. Short values are fully masked. */
function maskLast4(value: string): string {
  if (value.length <= 4) return '*'.repeat(value.length);
  return '*'.repeat(Math.min(value.length - 4, 8)) + value.slice(-4);
}

function yearsMonths(years: string, months: string): string {
  const parts: string[] = [];
  if (years) parts.push(`${years} ${years === '1' ? 'year' : 'years'}`);
  if (months) parts.push(`${months} ${months === '1' ? 'month' : 'months'}`);
  return parts.join(', ');
}

/** The field id (API path) each model key belongs to, for validation and API-error clearing. */
const KEY_FIELD: Record<keyof RegistrationModel, string> = {
  givenName: 'name.givenName',
  middleName: 'name.middleName',
  familyName: 'name.familyName',
  suffix: 'name.suffix',
  dateOfBirth: 'dateOfBirth',
  ssn: 'ssn',
  email: 'email',
  phone: 'phone',
  street: 'address.street',
  unit: 'address.unit',
  city: 'address.city',
  state: 'address.state',
  zip: 'address.zip',
  livingYears: 'address.livingSince',
  livingMonths: 'address.livingSince',
  housingStatus: 'housing.status',
  monthlyPayment: 'housing.monthlyPayment',
  employmentStatus: 'employment.status',
  employerName: 'employment.employerName',
  jobTitle: 'employment.jobTitle',
  employedYears: 'employment.startDate',
  employedMonths: 'employment.startDate',
  grossAnnualIncome: 'grossAnnualIncome',
  idType: 'governmentId.type',
  idNumber: 'governmentId.number',
  idIssuingAuthority: 'governmentId.issuingAuthority',
  idExpirationDate: 'governmentId.expirationDate',
  consent: 'creditInquiryConsent',
};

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
  /**
   * Instant-feedback error codes by field id (decision C5). Feedback only: the API always
   * validates again, and its messages (fieldErrors) replace these on the same field.
   */
  protected readonly uiErrors = signal<Record<string, string>>({});
  /** Fields the user has left at least once. Only these are re-validated while typing. */
  private readonly touched = new Set<string>();
  /** Status text announced in the live region. */
  protected readonly statusMessage = signal('');
  /** API messages that match no field on the form. */
  protected readonly summaryErrors = signal<string[]>([]);

  protected readonly housingOptions = HOUSING_OPTIONS;
  protected readonly employmentOptions = EMPLOYMENT_OPTIONS;
  protected readonly idTypeOptions = ID_TYPE_OPTIONS;
  protected readonly stateOptions = STATE_OPTIONS;

  /** Form state lives in memory only, so values survive step changes. */
  protected readonly model = signal<RegistrationModel>(emptyModel());

  protected readonly stepTitles = STEP_TITLES;
  protected readonly reviewStep = REVIEW_STEP;
  /** Zero-based index of the current step. The last one is the review step. */
  protected readonly step = signal(0);
  /** Text for the polite live region on step changes. */
  protected readonly stepAnnouncement = signal('');
  protected readonly stepProgress = computed(
    () => Math.round(((this.step() + 1) / STEP_TITLES.length) * 100),
  );

  protected readonly summary = computed<SummarySection[]>(() => {
    const m = this.model();
    const labelOf = (options: Option[], value: string) =>
      options.find((o) => o.value === value)?.label ?? value;
    const usd = (v: string) => (v ? `$${formatMoney(v)}` : '');
    const fullName = [m.givenName, m.middleName, m.familyName, m.suffix]
      .filter(Boolean)
      .join(' ');
    const digits = m.ssn.replace(/\D/g, '');
    const address = [m.street, m.unit, m.city, m.state, m.zip].filter(Boolean).join(', ');

    const employment: SummaryRow[] = [
      { label: 'Employment status', value: labelOf(this.employmentOptions, m.employmentStatus) },
    ];
    if (this.showEmployer()) {
      employment.push(
        { label: 'Employer', value: m.employerName },
        { label: 'Job title', value: m.jobTitle },
        { label: 'Working there since', value: yearsMonths(m.employedYears, m.employedMonths) },
      );
    }
    employment.push({ label: 'Gross annual income', value: usd(m.grossAnnualIncome) });

    const housing: SummaryRow[] = [
      { label: 'Housing status', value: labelOf(this.housingOptions, m.housingStatus) },
    ];
    if (this.showPayment()) {
      housing.push({ label: 'Monthly housing payment', value: usd(m.monthlyPayment) });
    }

    return [
      {
        step: 0,
        title: STEP_TITLES[0],
        rows: [
          { label: 'Name', value: fullName },
          { label: 'Date of birth', value: m.dateOfBirth },
          { label: 'Social Security number', value: digits ? `***-**-${digits.slice(-4)}` : '' },
        ],
      },
      {
        step: 1,
        title: STEP_TITLES[1],
        rows: [
          { label: 'Email', value: m.email },
          { label: 'Phone', value: m.phone ? `+1 ${m.phone}` : '' },
        ],
      },
      {
        step: 2,
        title: STEP_TITLES[2],
        rows: [
          { label: 'Address', value: address },
          { label: 'Living here since', value: yearsMonths(m.livingYears, m.livingMonths) },
        ],
      },
      { step: 3, title: STEP_TITLES[3], rows: housing },
      { step: 4, title: STEP_TITLES[4], rows: employment },
      {
        step: 5,
        title: STEP_TITLES[5],
        rows: [
          { label: 'ID type', value: labelOf(this.idTypeOptions, m.idType) },
          { label: 'ID number', value: maskLast4(m.idNumber) },
          { label: 'Issuing state or country', value: m.idIssuingAuthority },
          { label: 'Expiration date', value: m.idExpirationDate },
        ],
      },
      {
        step: 6,
        title: STEP_TITLES[6],
        rows: [
          {
            label: 'Credit inquiry consent',
            value: m.consent ? 'Accepted' : 'Not accepted',
          },
        ],
      },
    ];
  });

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
    this.changed(key);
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
    this.onBlur(KEY_FIELD[key]);
  }

  /** The API message for a field if it has one, else the instant-feedback message. */
  protected errText(id: string): string {
    const fromApi = (this.fieldErrors()[id] ?? []).join(' ');
    if (fromApi) return fromApi;
    const code = this.uiErrors()[id];
    return code ? (MESSAGES[code] ?? '') : '';
  }

  /** Validates a field when the user leaves it. Never moves focus or blocks anything. */
  protected onBlur(id: string): void {
    const field = canonicalFieldId(id);
    this.touched.add(field);
    this.validate(field);
    this.revalidateDependents(field);
  }

  /** Radio groups: skip the blur that only moves focus to another radio of the same group. */
  protected onRadioBlur(id: string, event: FocusEvent): void {
    const from = event.target as HTMLInputElement;
    const to = event.relatedTarget as HTMLInputElement | null;
    if (to?.type === 'radio' && to.name === from.name) return;
    this.onBlur(id);
  }

  /** A value changed: the API error on that field is stale, the instant feedback may be too. */
  private changed(key: keyof RegistrationModel): void {
    const field = KEY_FIELD[key];
    if (this.fieldErrors()[field]) {
      this.fieldErrors.update(({ [field]: _removed, ...rest }) => rest);
    }
    if (this.touched.has(field)) this.validate(field);
    this.revalidateDependents(field);
  }

  private revalidateDependents(field: string): void {
    for (const dependent of DEPENDENTS[field] ?? []) {
      if (this.touched.has(dependent) || this.uiErrors()[dependent]) this.validate(dependent);
    }
  }

  private validate(field: string): void {
    const code = validateField(field, this.model(), this.today());
    this.uiErrors.update((errors) => {
      if ((errors[field] ?? null) === code) return errors;
      const { [field]: _old, ...rest } = errors;
      return code ? { ...rest, [field]: code } : rest;
    });
  }

  /** True for steps that have a field with an error (API or instant feedback). Not blocking. */
  protected readonly stepHasErrors = computed(() => {
    const m = this.model();
    return STEP_FIELDS.map((ids) =>
      ids.some((id) => isFieldShown(id, m) && this.errText(canonicalFieldId(id)) !== ''),
    );
  });

  protected onConsent(event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.model.update((m) => ({ ...m, consent: checked }));
    this.changed('consent');
  }

  protected invalid(id: string): 'true' | null {
    return this.errText(id) ? 'true' : null;
  }

  /** Hint and error element ids for ria-describedby. */
  protected desc(id: string, hint?: string): string | null {
    const ids = [hint, this.errText(id) ? `${id}-error` : undefined].filter(Boolean);
    return ids.length ? ids.join(' ') : null;
  }

  /** Moves to a step and then focuses its heading. Never validates or blocks. */
  protected go(target: number): void {
    this.setStep(target);
    afterNextRender(
      () => this.host.nativeElement.querySelector<HTMLElement>('#step-title')?.focus(),
      { injector: this.injector },
    );
  }

  protected next(): void {
    this.go(Math.min(this.step() + 1, REVIEW_STEP));
  }

  protected back(): void {
    this.go(Math.max(this.step() - 1, 0));
  }

  private setStep(target: number): void {
    this.step.set(target);
    this.stepAnnouncement.set(`Step ${target + 1} of ${STEP_TITLES.length}: ${STEP_TITLES[target]}`);
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    // Submit exists only on the review step. Enter on another step does nothing.
    if (this.step() !== REVIEW_STEP) return;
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
    const stepOf = (id: string) => STEP_FIELDS.findIndex((ids) => ids.includes(id));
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
    // Go to the first step (in step order) that holds a field error, else stay on review.
    const steps = Object.keys(byField).map(stepOf);
    const target = steps.length ? Math.min(...steps) : REVIEW_STEP;
    this.statusMessage.set(
      count > 0
        ? `Please correct ${count} field${count === 1 ? '' : 's'}. The first one is on step ${target + 1} of ${STEP_TITLES.length}.`
        : 'The registration could not be completed.',
    );
    this.setStep(target);
    this.focusFirstError();
  }

  /** Ids of the fields that exist on the form. Conditional fields count only while shown. */
  private visibleFieldIds(): string[] {
    const hidden = [
      ...(this.showPayment() ? [] : PAYMENT_FIELDS),
      ...(this.showEmployer() ? [] : EMPLOYER_FIELDS),
    ];
    return STEP_FIELDS.flat().filter((id) => !hidden.includes(id));
  }

  /** Moves focus to the first field with an error on the current step, else to the summary. */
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
