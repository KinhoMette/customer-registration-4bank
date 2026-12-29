import { ComponentFixture, TestBed } from '@angular/core/testing';

import { RegistrationForm, TODAY } from './registration-form';

const SECTIONS = [
  'Personal',
  'Contact',
  'Residential address',
  'Housing',
  'Employment',
  'Government ID',
  'Credit inquiry consent',
];

describe('RegistrationForm', () => {
  let fixture: ComponentFixture<RegistrationForm>;
  let root: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RegistrationForm],
      providers: [{ provide: TODAY, useValue: () => new Date(2025, 5, 15) }],
    }).compileComponents();
    fixture = TestBed.createComponent(RegistrationForm);
    root = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  const input = (id: string) => root.querySelector(`[id="${id}"]`) as HTMLInputElement;

  async function type(id: string, value: string) {
    const el = input(id);
    el.value = value;
    el.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  const button = (text: string) =>
    Array.from(root.querySelectorAll('button')).find((b) => b.textContent?.trim() === text) as
      | HTMLButtonElement
      | undefined;
  const stepTitle = () => root.querySelector('#step-title')?.textContent?.trim();

  async function click(text: string) {
    button(text)!.click();
    await fixture.whenStable();
  }

  /** Moves forward with Next/Review until the step with this title is shown. */
  async function goTo(title: string) {
    for (let i = 0; i < 8 && stepTitle() !== title; i++) {
      await click(button('Next') ? 'Next' : 'Review');
    }
    expect(stepTitle()).toBe(title);
  }

  async function choose(name: string, value: string) {
    const el = root.querySelector(`input[name="${name}"][value="${value}"]`) as HTMLInputElement;
    el.click();
    await fixture.whenStable();
  }

  it('gives every input a visible label on every step', async () => {
    let total = 0;
    for (const title of SECTIONS) {
      await goTo(title);
      // Show the conditional fields too, where the step has them.
      if (title === 'Housing') await choose('housingStatus', 'RENT');
      if (title === 'Employment') await choose('employmentStatus', 'EMPLOYED_FULL_TIME');
      const controls = root.querySelectorAll('input, select');
      total += controls.length;
      controls.forEach((c) => {
        const label = root.querySelector(`label[for="${c.id}"]`);
        expect(label?.textContent?.trim(), `label for ${c.id}`).toBeTruthy();
      });
    }
    expect(total).toBeGreaterThan(20);
  });

  it('shows one section per step in the design order, then Review', async () => {
    const titles: (string | undefined)[] = [];
    for (let i = 0; i < 8; i++) {
      titles.push(stepTitle());
      if (i < 7) await click(button('Next') ? 'Next' : 'Review');
    }
    expect(titles).toEqual([
      'Personal',
      'Contact',
      'Residential address',
      'Housing',
      'Employment',
      'Government ID',
      'Credit inquiry consent',
      'Review',
    ]);
    // Exactly one section is on screen at a time.
    expect(root.querySelectorAll('h2#step-title').length).toBe(1);
  });

  it('uses the design display names', async () => {
    await goTo('Housing');
    await goTo('Employment');
    const labels = Array.from(root.querySelectorAll('label')).map((l) => l.textContent?.trim());
    expect(labels).toContain('Employed full-time');
    await goTo('Government ID');
    const idOptions = Array.from(root.querySelectorAll('#governmentId\\.type option')).map((o) =>
      o.textContent?.trim(),
    );
    expect(idOptions).toContain("Driver's license");
    expect(idOptions).toContain('U.S. passport');
    await click('Back');
    await click('Back');
    expect(Array.from(root.querySelectorAll('label')).map((l) => l.textContent?.trim())).toContain(
      'Own, with mortgage',
    );
  });

  it('leaves the consent checkbox unchecked and groups it', async () => {
    await goTo('Credit inquiry consent');
    const consent = input('creditInquiryConsent');
    expect(consent.checked).toBe(false);
    expect(consent.closest('fieldset')?.querySelector('legend')?.textContent).toContain('consent');
  });

  it('uses off for SSN and ID number autocomplete', async () => {
    expect(input('ssn').getAttribute('autocomplete')).toBe('off');
    await goTo('Government ID');
    expect(input('governmentId.number').getAttribute('autocomplete')).toBe('off');
  });

  it('applies masks while typing', async () => {
    await type('dateOfBirth', '05221988');
    await type('ssn', '987654320');
    expect(input('dateOfBirth').value).toBe('05/22/1988');
    expect(input('ssn').value).toBe('987-65-4320');
    await goTo('Contact');
    await type('phone', '5125550198');
    expect(input('phone').value).toBe('(512) 555-0198');
  });

  it('shows the payment field only for RENT, OWN_MORTGAGE, and OTHER', async () => {
    await goTo('Housing');
    expect(input('housing.monthlyPayment')).toBeNull();
    await choose('housingStatus', 'RENT');
    expect(input('housing.monthlyPayment')).not.toBeNull();
    await choose('housingStatus', 'LIVING_WITH_FAMILY');
    expect(input('housing.monthlyPayment')).toBeNull();
    await choose('housingStatus', 'OTHER');
    expect(input('housing.monthlyPayment')).not.toBeNull();
  });

  it('shows employer fields only for employed statuses', async () => {
    await goTo('Employment');
    expect(input('employment.employerName')).toBeNull();
    await choose('employmentStatus', 'MILITARY');
    expect(input('employment.employerName')).not.toBeNull();
    expect(input('employment.jobTitle')).not.toBeNull();
    await choose('employmentStatus', 'RETIRED');
    expect(input('employment.employerName')).toBeNull();
  });

  /** Fills the whole form, moving forward one step at a time. */
  async function fillAll() {
    await type('name.givenName', 'Michael');
    await type('name.familyName', 'Davis');
    await type('dateOfBirth', '05221988');
    await type('ssn', '987654321');
    await goTo('Contact');
    await type('email', 'michael.davis@example.com');
    await type('phone', '5125550198');
    await goTo('Residential address');
    await type('address.street', '412 W 4th St');
    await type('address.city', 'Austin');
    const state = input('address.state') as unknown as HTMLSelectElement;
    state.value = 'TX';
    state.dispatchEvent(new Event('change'));
    await type('address.zip', '78701');
    await type('address.livingSince', '3');
    await type('address.livingSince.months', '6');
    await goTo('Housing');
    await choose('housingStatus', 'RENT');
    await type('housing.monthlyPayment', '1850');
    await goTo('Employment');
    await choose('employmentStatus', 'EMPLOYED_FULL_TIME');
    await type('employment.employerName', 'Example Technologies');
    await type('employment.jobTitle', 'Senior Systems Analyst');
    await type('employment.startDate', '4');
    await type('grossAnnualIncome', '115000');
    await goTo('Government ID');
    await type('governmentId.number', '00000000');
    await type('governmentId.issuingAuthority', 'tx');
    await type('governmentId.expirationDate', '05312029');
    await goTo('Credit inquiry consent');
    input('creditInquiryConsent').click();
    await fixture.whenStable();
  }

  it('builds the request with ISO dates, E.164-ready phone, and numeric money', async () => {
    await fillAll();

    const request = fixture.componentInstance.buildRequest();
    expect(request.dateOfBirth).toBe('1988-05-22');
    expect(request.phone).toBe('+1 (512) 555-0198');
    expect(request.address.livingSince).toBe('2021-12-15');
    expect(request.address.state).toBe('TX');
    expect(request.housing).toEqual({ status: 'RENT', monthlyPayment: 1850 });
    expect(request.employment.startDate).toBe('2021-06-15');
    expect(request.grossAnnualIncome).toBe(115000);
    expect(request.governmentId.issuingAuthority).toBe('TX');
    expect(request.governmentId.expirationDate).toBe('2029-05-31');
    expect(request.creditInquiryConsent).toBe(true);
    // Optional fields left empty are omitted.
    expect(JSON.stringify(request)).not.toContain('middleName');
    expect(JSON.stringify(request)).not.toContain('"unit"');
  });

  it('does not send hidden conditional fields', async () => {
    await goTo('Housing');
    await choose('housingStatus', 'RENT');
    await type('housing.monthlyPayment', '1850');
    await goTo('Employment');
    await choose('employmentStatus', 'EMPLOYED_FULL_TIME');
    await type('employment.employerName', 'Example Technologies');
    await type('employment.jobTitle', 'Analyst');
    await type('employment.startDate', '2');

    await choose('employmentStatus', 'RETIRED');
    await click('Back');
    await choose('housingStatus', 'OWN_FREE_AND_CLEAR');

    const request = fixture.componentInstance.buildRequest();
    expect(request.housing).toEqual({ status: 'OWN_FREE_AND_CLEAR' });
    expect(Object.keys(request.employment).filter((k) => request.employment[k as keyof typeof request.employment] !== undefined)).toEqual(['status']);
  });

  describe('stepped flow', () => {
    it('keeps values when moving forward and back', async () => {
      await type('name.givenName', 'Michael');
      await goTo('Contact');
      await type('email', 'michael.davis@example.com');
      await click('Back');
      expect(input('name.givenName').value).toBe('Michael');
      await click('Next');
      expect(input('email').value).toBe('michael.davis@example.com');
    });

    it('lets Next and Back move on with empty fields and no errors', async () => {
      for (let i = 0; i < 7; i++) await click(button('Next') ? 'Next' : 'Review');
      expect(stepTitle()).toBe('Review');
      expect(root.querySelector('.error')).toBeNull();
      expect(root.querySelector('#form-status')?.textContent?.trim()).toBe('');
      await click('Back');
      expect(stepTitle()).toBe('Credit inquiry consent');
    });

    it('moves focus to the step heading and announces the step', async () => {
      await click('Next');
      expect(document.activeElement).toBe(root.querySelector('#step-title'));
      expect(root.querySelector('#step-announcer')?.textContent).toContain('Step 2 of 8: Contact');
    });

    it('marks the current step in the progress indicator', async () => {
      await click('Next');
      const current = root.querySelectorAll('.stepper li[aria-current="step"]');
      expect(current.length).toBe(1);
      expect(current[0].textContent).toContain('Contact');
      expect(root.querySelector('.step-count')?.textContent?.trim()).toBe('Step 2 of 8');
    });

    it('offers Submit application on the review step only', async () => {
      expect(root.querySelector('button[type=submit]')).toBeNull();
      expect(button('Back')).toBeUndefined();
      await goTo('Review');
      expect(button('Submit application')).toBeDefined();
      expect(button('Next')).toBeUndefined();
    });

    it('shows a read-only summary with SSN and ID number masked to the last 4', async () => {
      await fillAll();
      await goTo('Review');
      const text = root.querySelector('.review')?.textContent ?? '';
      expect(text).toContain('Michael Davis');
      expect(text).toContain('***-**-4321');
      expect(text).not.toContain('987-65-4321');
      expect(text).toContain('****0000');
      expect(text).not.toContain('00000000');
      expect(text).toContain('3 years, 6 months');
      expect(text).toContain('$1,850.00');
      expect(root.querySelector('.review input, .review select')).toBeNull();
    });

    it('goes back to a section from its Edit button and keeps the values', async () => {
      await type('name.givenName', 'Michael');
      await goTo('Review');
      (root.querySelector('button[aria-label="Edit Contact"]') as HTMLButtonElement).click();
      await fixture.whenStable();
      expect(stepTitle()).toBe('Contact');
      await click('Back');
      expect(input('name.givenName').value).toBe('Michael');
    });
  });
});
