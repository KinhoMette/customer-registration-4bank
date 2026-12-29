import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { App } from '../app';
import { TODAY } from './registration-form';
import { MESSAGES } from './validation/messages';

describe('Field validation on blur (C5)', () => {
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
  const error = (id: string) => root.querySelector(`[id="${id}-error"]`)?.textContent?.trim();
  const stepTitle = () => root.querySelector('#step-title')?.textContent?.trim();
  const button = (text: string) =>
    Array.from(root.querySelectorAll('button')).find((b) => b.textContent?.trim() === text) as
      | HTMLButtonElement
      | undefined;

  async function click(text: string) {
    button(text)!.click();
    await fixture.whenStable();
  }
  async function goTo(title: string) {
    for (let i = 0; i < 8 && stepTitle() !== title; i++) {
      await click(button('Next') ? 'Next' : 'Review');
    }
    expect(stepTitle()).toBe(title);
  }
  async function type(id: string, value: string) {
    el(id).value = value;
    el(id).dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }
  async function blur(id: string) {
    el(id).dispatchEvent(new FocusEvent('blur'));
    await fixture.whenStable();
  }
  async function choose(name: string, value: string) {
    (root.querySelector(`input[name="${name}"][value="${value}"]`) as HTMLInputElement).click();
    await fixture.whenStable();
  }
  const showsError = (id: string) => {
    const input = el(id);
    return (
      input.getAttribute('aria-invalid') === 'true' &&
      (input.getAttribute('aria-describedby') ?? '').split(' ').includes(`${id}-error`)
    );
  };

  it('shows nothing before any blur', () => {
    expect(root.querySelector('.error')).toBeNull();
    expect(el('name.givenName').getAttribute('aria-invalid')).toBeNull();
  });

  it('shows the required message when a required field is left empty', async () => {
    await blur('name.givenName');
    expect(error('name.givenName')).toBe(MESSAGES['field.required']);
    expect(showsError('name.givenName')).toBe(true);
  });

  it('does not flag an empty optional field', async () => {
    await blur('name.middleName');
    expect(error('name.middleName')).toBeUndefined();
    expect(el('name.middleName').getAttribute('aria-invalid')).toBeNull();
  });

  it('shows an error on blur and clears it when the value becomes valid', async () => {
    await type('name.givenName', 'Jo3');
    expect(error('name.givenName')).toBeUndefined(); // typing before the first blur stays quiet
    await blur('name.givenName');
    expect(error('name.givenName')).toBe(MESSAGES['string.invalid_characters']);
    await type('name.givenName', 'Joe');
    expect(error('name.givenName')).toBeUndefined();
    expect(el('name.givenName').getAttribute('aria-invalid')).toBeNull();
    expect(el('name.givenName').getAttribute('aria-describedby')).toBeNull();
  });

  it('never repeats the submitted value in the message', async () => {
    await goTo('Contact');
    await type('email', 'secret-value-123');
    await blur('email');
    expect(error('email')).toBe(MESSAGES['email.invalid']);
    expect(root.textContent).not.toContain('secret-value-123');
  });

  it('reports 13/21/311 and other impossible dates as date.invalid', async () => {
    for (const text of ['13/21/311', '02/30/2000', '12/31/0000']) {
      await type('dateOfBirth', text);
      await blur('dateOfBirth');
      expect(error('dateOfBirth'), text).toBe(MESSAGES['date.invalid']);
    }
    await type('dateOfBirth', '05221988');
    expect(el('dateOfBirth').value).toBe('05/22/1988');
    expect(error('dateOfBirth')).toBeUndefined();
  });

  it('keeps the describedby hint together with the error', async () => {
    await type('dateOfBirth', '1321311');
    await blur('dateOfBirth');
    expect(el('dateOfBirth').getAttribute('aria-describedby')).toBe('dateOfBirth-hint dateOfBirth-error');
  });

  it('does not move focus on blur', async () => {
    el('ssn').focus();
    const before = document.activeElement;
    await blur('ssn');
    expect(error('ssn')).toBe(MESSAGES['field.required']);
    expect(document.activeElement).toBe(before);
  });

  it('checks the SSN shape and number', async () => {
    await type('ssn', '123456');
    await blur('ssn');
    expect(error('ssn')).toBe(MESSAGES['ssn.invalid_format']);
    await type('ssn', '000000000');
    expect(error('ssn')).toBe(MESSAGES['ssn.invalid_number']);
    await type('ssn', '987654321');
    expect(error('ssn')).toBeUndefined();
  });

  it('validates conditional fields only when they are shown', async () => {
    await goTo('Housing');
    await choose('housingStatus', 'RENT');
    await blur('housing.monthlyPayment');
    expect(error('housing.monthlyPayment')).toBe(MESSAGES['field.required']);

    await choose('housingStatus', 'LIVING_WITH_FAMILY');
    expect(el('housing.monthlyPayment')).toBeNull();
    expect(root.querySelector('.stepper li .step-flag')).toBeNull();

    await goTo('Employment');
    await choose('employmentStatus', 'EMPLOYED_FULL_TIME');
    await blur('employment.employerName');
    expect(error('employment.employerName')).toBe(MESSAGES['field.required']);
    await choose('employmentStatus', 'RETIRED');
    expect(el('employment.employerName')).toBeNull();
    await choose('employmentStatus', 'MILITARY');
    // The hidden-then-shown field does not keep a stale error: it is validated again.
    expect(error('employment.employerName')).toBe(MESSAGES['field.required']);
  });

  it('formats and checks money on blur', async () => {
    await goTo('Employment');
    await type('grossAnnualIncome', '10000000.5');
    await blur('grossAnnualIncome');
    expect(error('grossAnnualIncome')).toBe(MESSAGES['money.out_of_range']);
    await type('grossAnnualIncome', '115000');
    expect(error('grossAnnualIncome')).toBeUndefined();
  });

  it('judges the issuing authority against the ID type', async () => {
    await goTo('Government ID');
    const type_ = el('governmentId.type') as unknown as HTMLSelectElement;
    type_.value = 'DRIVERS_LICENSE';
    type_.dispatchEvent(new Event('change'));
    await type('governmentId.issuingAuthority', 'us');
    await blur('governmentId.issuingAuthority');
    expect(error('governmentId.issuingAuthority')).toBe(MESSAGES['id.issuing_authority_invalid']);
    // Changing the ID type re-checks the authority.
    type_.value = 'US_PASSPORT';
    type_.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(error('governmentId.issuingAuthority')).toBeUndefined();
  });

  it('flags the consent checkbox when it is left unchecked', async () => {
    await goTo('Credit inquiry consent');
    await blur('creditInquiryConsent');
    expect(error('creditInquiryConsent')).toBe(MESSAGES['consent.required']);
    el('creditInquiryConsent').click();
    await fixture.whenStable();
    expect(error('creditInquiryConsent')).toBeUndefined();
  });

  it('does not block Back, Next, Review, or Submit, and marks the step', async () => {
    await blur('name.givenName');
    expect(root.querySelector('.stepper li:first-child .step-flag')).not.toBeNull();
    expect(root.querySelector('.stepper li:first-child .sr-only')?.textContent).toContain('correct');
    await goTo('Contact');
    await click('Back');
    expect(error('name.givenName')).toBe(MESSAGES['field.required']);
    await goTo('Review');
    expect(button('Submit application')!.disabled).toBe(false);
    await click('Back');
    expect(stepTitle()).toBe('Credit inquiry consent');
  });

  it('lets the API message replace the UI message and keeps it until the field changes', async () => {
    await blur('name.givenName');
    await goTo('Review');
    root.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
    http.expectOne((r) => r.method === 'POST').flush(
      {
        type: 't',
        title: 'Validation failed',
        status: 400,
        errors: [{ field: 'name.givenName', code: 'field.required', message: 'API says: given name is required.' }],
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    expect(stepTitle()).toBe('Personal');
    expect(error('name.givenName')).toBe('API says: given name is required.');

    // Blur without a change: the API message stays.
    await blur('name.givenName');
    expect(error('name.givenName')).toBe('API says: given name is required.');

    // A change drops the API message. The field is now valid, so nothing is shown.
    await type('name.givenName', 'Michael');
    expect(error('name.givenName')).toBeUndefined();
    expect(showsError('name.givenName')).toBe(false);
  });

  it('shows the UI message after a change makes the API-flagged field invalid in another way', async () => {
    await goTo('Review');
    root.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
    http.expectOne((r) => r.method === 'POST').flush(
      {
        type: 't',
        title: 'Validation failed',
        status: 400,
        errors: [{ field: 'name.givenName', code: 'field.required', message: 'API says: required.' }],
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    await blur('name.givenName'); // first blur: touched
    await type('name.givenName', 'Jo3');
    expect(error('name.givenName')).toBe(MESSAGES['string.invalid_characters']);
  });
});
