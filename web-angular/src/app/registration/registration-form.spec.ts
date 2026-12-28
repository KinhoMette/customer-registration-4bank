import { ComponentFixture, TestBed } from '@angular/core/testing';

import { RegistrationForm, TODAY } from './registration-form';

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

  async function choose(name: string, value: string) {
    const el = root.querySelector(`input[name="${name}"][value="${value}"]`) as HTMLInputElement;
    el.click();
    await fixture.whenStable();
  }

  it('gives every input a visible label', () => {
    const controls = root.querySelectorAll('input, select');
    expect(controls.length).toBeGreaterThan(20);
    controls.forEach((c) => {
      const label = root.querySelector(`label[for="${c.id}"]`);
      expect(label?.textContent?.trim(), `label for ${c.id}`).toBeTruthy();
    });
  });

  it('shows the sections in the design order', () => {
    const legends = Array.from(root.querySelectorAll('form > fieldset > legend')).map((l) =>
      l.textContent?.trim(),
    );
    expect(legends).toEqual([
      'Personal',
      'Contact',
      'Residential address',
      'Housing',
      'Employment',
      'Government ID',
      'Credit inquiry consent',
    ]);
  });

  it('uses the design display names', () => {
    const labels = Array.from(root.querySelectorAll('label')).map((l) => l.textContent?.trim());
    expect(labels).toContain('Own, with mortgage');
    expect(labels).toContain('Employed full-time');
    const idOptions = Array.from(root.querySelectorAll('#governmentId\\.type option')).map((o) =>
      o.textContent?.trim(),
    );
    expect(idOptions).toContain("Driver's license");
    expect(idOptions).toContain('U.S. passport');
  });

  it('leaves the consent checkbox unchecked and groups it', () => {
    const consent = input('creditInquiryConsent');
    expect(consent.checked).toBe(false);
    expect(consent.closest('fieldset')?.querySelector('legend')?.textContent).toContain('consent');
  });

  it('uses off for SSN and ID number autocomplete', () => {
    expect(input('ssn').getAttribute('autocomplete')).toBe('off');
    expect(input('governmentId.number').getAttribute('autocomplete')).toBe('off');
  });

  it('applies masks while typing', async () => {
    await type('dateOfBirth', '05221988');
    await type('ssn', '987654320');
    await type('phone', '5125550198');
    expect(input('dateOfBirth').value).toBe('05/22/1988');
    expect(input('ssn').value).toBe('987-65-4320');
    expect(input('phone').value).toBe('(512) 555-0198');
  });

  it('shows the payment field only for RENT, OWN_MORTGAGE, and OTHER', async () => {
    expect(input('housing.monthlyPayment')).toBeNull();
    await choose('housingStatus', 'RENT');
    expect(input('housing.monthlyPayment')).not.toBeNull();
    await choose('housingStatus', 'LIVING_WITH_FAMILY');
    expect(input('housing.monthlyPayment')).toBeNull();
    await choose('housingStatus', 'OTHER');
    expect(input('housing.monthlyPayment')).not.toBeNull();
  });

  it('shows employer fields only for employed statuses', async () => {
    expect(input('employment.employerName')).toBeNull();
    await choose('employmentStatus', 'MILITARY');
    expect(input('employment.employerName')).not.toBeNull();
    expect(input('employment.jobTitle')).not.toBeNull();
    await choose('employmentStatus', 'RETIRED');
    expect(input('employment.employerName')).toBeNull();
  });

  it('builds the request with ISO dates, E.164-ready phone, and numeric money', async () => {
    await type('name.givenName', 'Michael');
    await type('name.familyName', 'Davis');
    await type('dateOfBirth', '05221988');
    await type('ssn', '987654321');
    await type('email', 'michael.davis@example.com');
    await type('phone', '5125550198');
    await type('address.street', '412 W 4th St');
    await type('address.city', 'Austin');
    const state = input('address.state') as unknown as HTMLSelectElement;
    state.value = 'TX';
    state.dispatchEvent(new Event('change'));
    await type('address.zip', '78701');
    await type('address.livingSince', '3');
    await type('address.livingSince.months', '6');
    await choose('housingStatus', 'RENT');
    await type('housing.monthlyPayment', '1850');
    await choose('employmentStatus', 'EMPLOYED_FULL_TIME');
    await type('employment.employerName', 'Example Technologies');
    await type('employment.jobTitle', 'Senior Systems Analyst');
    await type('employment.startDate', '4');
    await type('grossAnnualIncome', '115000');
    await type('governmentId.number', '00000000');
    await type('governmentId.issuingAuthority', 'tx');
    await type('governmentId.expirationDate', '05312029');
    input('creditInquiryConsent').click();
    await fixture.whenStable();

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
    await choose('housingStatus', 'RENT');
    await type('housing.monthlyPayment', '1850');
    await choose('employmentStatus', 'EMPLOYED_FULL_TIME');
    await type('employment.employerName', 'Example Technologies');
    await type('employment.jobTitle', 'Analyst');
    await type('employment.startDate', '2');

    await choose('housingStatus', 'OWN_FREE_AND_CLEAR');
    await choose('employmentStatus', 'RETIRED');

    const request = fixture.componentInstance.buildRequest();
    expect(request.housing).toEqual({ status: 'OWN_FREE_AND_CLEAR' });
    expect(Object.keys(request.employment).filter((k) => request.employment[k as keyof typeof request.employment] !== undefined)).toEqual(['status']);
  });
});
