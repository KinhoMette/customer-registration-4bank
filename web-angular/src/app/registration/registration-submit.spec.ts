import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import type { CustomerResponse } from '../../api/customer-api';
import { App } from '../app';
import { RegistrationForm, TODAY } from './registration-form';

const created = {
  id: '3f2b8c0e-1111-4222-8333-444455556666',
  createdAtUtc: '2025-06-15T12:00:00Z',
  name: { givenName: 'Michael', familyName: 'Davis' },
  ssnLast4: '4321',
} as unknown as CustomerResponse;

describe('Registration submit and error handling', () => {
  let fixture: ComponentFixture<App>;
  let root: HTMLElement;
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: TODAY, useValue: () => new Date(2025, 5, 15) },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(App);
    root = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  const el = (id: string) => root.querySelector(`[id="${id}"]`) as HTMLInputElement;
  const stepTitle = () => root.querySelector('#step-title')?.textContent?.trim();
  const submit = async () => {
    root.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };
  const button = (text: string) =>
    Array.from(root.querySelectorAll('button')).find((b) => b.textContent?.trim() === text);
  async function click(text: string) {
    (button(text) as HTMLButtonElement).click();
    await fixture.whenStable();
  }
  async function toReview() {
    for (let i = 0; i < 8 && stepTitle() !== 'Review'; i++) {
      await click(button('Next') ? 'Next' : 'Review');
    }
  }
  async function type(id: string, value: string) {
    el(id).value = value;
    el(id).dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }
  const validationProblem = (errors: { field: string; code: string; message: string }[]) => ({
    type: 't',
    title: 'Validation failed',
    status: 400,
    errors,
  });

  it('does not submit from a step before the review step', async () => {
    await submit();
    http.expectNone((r) => r.method === 'POST');
    expect(stepTitle()).toBe('Personal');
  });

  it('sends one request for repeated submits and disables the button meanwhile', async () => {
    await type('name.givenName', 'Michael');
    await toReview();
    await submit();
    await submit();
    const req = http.expectOne((r) => r.method === 'POST');
    expect((root.querySelector('button[type=submit]') as HTMLButtonElement).disabled).toBe(true);
    req.flush(created, { status: 201, statusText: 'Created' });
  });

  it('shows a masked success screen on 201', async () => {
    await type('ssn', '987654321');
    await toReview();
    await submit();
    http.expectOne((r) => r.method === 'POST').flush(created, { status: 201, statusText: 'Created' });
    await fixture.whenStable();
    expect(root.querySelector('form')).toBeNull();
    const text = root.textContent ?? '';
    expect(text).toContain('***-**-4321');
    expect(text).toContain('Michael Davis');
    expect(text).toContain(created.id);
    expect(text).not.toContain('987-65-4321');
  });

  it('maps 400 errors to fields, goes to the first errored step, and focuses the field', async () => {
    await toReview();
    await submit();
    http.expectOne((r) => r.method === 'POST').flush(
      validationProblem([
        { field: 'address.zip', code: 'zip.invalid_format', message: 'ZIP code is not valid.' },
        { field: 'name.givenName', code: 'field.required', message: 'Given name is required.' },
        { field: 'unknown.path', code: 'x', message: 'Something else is wrong.' },
      ]),
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    // Step order, not API order: Personal comes before Residential address.
    expect(stepTitle()).toBe('Personal');
    const given = el('name.givenName');
    expect(root.querySelector('[id="name.givenName-error"]')?.textContent).toContain('Given name is required.');
    expect(given.getAttribute('aria-invalid')).toBe('true');
    expect(given.getAttribute('aria-describedby')).toContain('name.givenName-error');
    const status = root.querySelector('#form-status')!;
    expect(status.getAttribute('aria-live')).toBe('polite');
    expect(status.textContent).toContain('Something else is wrong.');
    expect(status.textContent).toContain('2 fields');
    expect(document.activeElement).toBe(given);

    // The other error is on its own step.
    await click('Next');
    await click('Next');
    expect(stepTitle()).toBe('Residential address');
    expect(root.querySelector('[id="address.zip-error"]')?.textContent).toContain('ZIP code is not valid.');
    expect(status.textContent).toContain('Something else is wrong.');
  });

  it('goes to a later step when it holds the first error', async () => {
    await toReview();
    await submit();
    http.expectOne((r) => r.method === 'POST').flush(
      validationProblem([
        { field: 'governmentId.number', code: 'x', message: 'ID number is not valid.' },
        { field: 'address.zip', code: 'zip.invalid_format', message: 'ZIP code is not valid.' },
      ]),
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    expect(stepTitle()).toBe('Residential address');
    expect(document.activeElement).toBe(el('address.zip'));
  });

  it('keeps errors for a hidden conditional field in the summary', async () => {
    await toReview();
    await submit();
    http.expectOne((r) => r.method === 'POST').flush(
      validationProblem([
        { field: 'housing.monthlyPayment', code: 'x', message: 'Payment is not allowed.' },
      ]),
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    expect(stepTitle()).toBe('Review');
    expect(root.querySelector('#form-status')?.textContent).toContain('Payment is not allowed.');
  });

  it('shows the problem title in the summary on the review step on 409 and keeps the values', async () => {
    await type('name.givenName', 'Michael');
    await toReview();
    await submit();
    http.expectOne((r) => r.method === 'POST').flush(
      { type: 't', title: 'This SSN is already registered.', status: 409 },
      { status: 409, statusText: 'Conflict' },
    );
    await fixture.whenStable();
    expect(stepTitle()).toBe('Review');
    expect(root.querySelector('#form-status')?.textContent).toContain('This SSN is already registered.');
    expect(root.querySelector('.review')?.textContent).toContain('Michael');
    expect((root.querySelector('button[type=submit]') as HTMLButtonElement).disabled).toBe(false);
    expect(document.activeElement).toBe(root.querySelector('#form-status'));
  });

  it('keeps values and shows an accessible error on network failure', async () => {
    await click('Next');
    await type('email', 'michael.davis@example.com');
    await toReview();
    await submit();
    http.expectOne((r) => r.method === 'POST').error(new ProgressEvent('error'));
    await fixture.whenStable();
    expect(root.querySelector('#form-status')?.textContent).toContain('could not be reached');
    expect(root.querySelector('.review')?.textContent).toContain('michael.davis@example.com');
    // A new attempt is possible.
    await submit();
    http.expectOne((r) => r.method === 'POST').flush(created, { status: 201, statusText: 'Created' });
  });
});
