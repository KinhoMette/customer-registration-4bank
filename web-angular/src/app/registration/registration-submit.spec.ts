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
  const submit = async () => {
    root.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  };
  async function type(id: string, value: string) {
    el(id).value = value;
    el(id).dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }
  it('sends one request for repeated submits and disables the button meanwhile', async () => {
    await type('name.givenName', 'Michael');
    await submit();
    await submit();
    const req = http.expectOne((r) => r.method === 'POST');
    expect((root.querySelector('button[type=submit]') as HTMLButtonElement).disabled).toBe(true);
    req.flush(created, { status: 201, statusText: 'Created' });
  });

  it('shows a masked success screen on 201', async () => {
    await type('ssn', '987654321');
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

  it('maps 400 errors to fields, lists the rest in the summary, and focuses the first field', async () => {
    await submit();
    http.expectOne((r) => r.method === 'POST').flush(
      {
        type: 't',
        title: 'Validation failed',
        status: 400,
        errors: [
          { field: 'address.zip', code: 'zip.invalid_format', message: 'ZIP code is not valid.' },
          { field: 'name.givenName', code: 'field.required', message: 'Given name is required.' },
          { field: 'unknown.path', code: 'x', message: 'Something else is wrong.' },
        ],
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    const given = el('name.givenName');
    expect(root.querySelector('[id="name.givenName-error"]')?.textContent).toContain('Given name is required.');
    expect(given.getAttribute('aria-invalid')).toBe('true');
    expect(given.getAttribute('aria-describedby')).toContain('name.givenName-error');
    expect(root.querySelector('[id="address.zip-error"]')?.textContent).toContain('ZIP code is not valid.');
    const status = root.querySelector('#form-status')!;
    expect(status.getAttribute('aria-live')).toBe('polite');
    expect(status.textContent).toContain('Something else is wrong.');
    expect(status.textContent).toContain('2 fields');
    expect(document.activeElement).toBe(given);
  });

  it('shows the problem title in the summary on 409 and keeps the values', async () => {
    await type('name.givenName', 'Michael');
    await submit();
    http.expectOne((r) => r.method === 'POST').flush(
      { type: 't', title: 'This SSN is already registered.', status: 409 },
      { status: 409, statusText: 'Conflict' },
    );
    await fixture.whenStable();
    expect(root.querySelector('#form-status')?.textContent).toContain('This SSN is already registered.');
    expect(el('name.givenName').value).toBe('Michael');
    expect((root.querySelector('button[type=submit]') as HTMLButtonElement).disabled).toBe(false);
    expect(document.activeElement).toBe(root.querySelector('#form-status'));
  });

  it('keeps values and shows an accessible error on network failure', async () => {
    await type('email', 'michael.davis@example.com');
    await submit();
    http.expectOne((r) => r.method === 'POST').error(new ProgressEvent('error'));
    await fixture.whenStable();
    expect(root.querySelector('#form-status')?.textContent).toContain('could not be reached');
    expect(el('email').value).toBe('michael.davis@example.com');
    // A new attempt is possible.
    await submit();
    http.expectOne((r) => r.method === 'POST').flush(created, { status: 201, statusText: 'Created' });
  });
});
