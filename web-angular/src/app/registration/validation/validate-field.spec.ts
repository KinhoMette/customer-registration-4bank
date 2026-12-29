import { RegistrationModel, emptyModel } from '../build-request';
import { canonicalFieldId, isFieldShown, toIsoDate, validateField } from './validate-field';

const TODAY = new Date(2025, 5, 15);

const model = (patch: Partial<RegistrationModel> = {}): RegistrationModel => ({
  ...emptyModel(),
  ...patch,
});

describe('validateField (model text to rules)', () => {
  it('formats the injected date as ISO', () => {
    expect(toIsoDate(TODAY)).toBe('2025-06-15');
  });

  it('gives date.invalid for impossible or malformed typed dates', () => {
    for (const text of ['13/21/311', '02/30/2000', '05/22/19', '05/22/88', '12/31/0000']) {
      expect(validateField('dateOfBirth', model({ dateOfBirth: text }), TODAY), text).toBe('date.invalid');
      expect(
        validateField('governmentId.expirationDate', model({ idExpirationDate: text }), TODAY),
        text,
      ).toBe('date.invalid');
    }
  });

  it('applies the date rules to a real date', () => {
    expect(validateField('dateOfBirth', model({ dateOfBirth: '05/22/1988' }), TODAY)).toBeNull();
    expect(validateField('dateOfBirth', model({ dateOfBirth: '06/16/2007' }), TODAY)).toBe('dob.too_young');
    expect(validateField('dateOfBirth', model({ dateOfBirth: '' }), TODAY)).toBe('field.required');
  });

  it('checks the since-dates against the date of birth', () => {
    const m = model({ dateOfBirth: '05/22/1988', livingYears: '3', livingMonths: '6' });
    expect(validateField('address.livingSince', m, TODAY)).toBeNull();
    expect(validateField('address.livingSince', { ...m, livingYears: '60' }, TODAY)).toBe('date.before_birth');
    expect(validateField('address.livingSince', model(), TODAY)).toBe('field.required');
  });

  it('reads the phone as the payload does', () => {
    expect(validateField('phone', model({ phone: '(512) 555-0198' }), TODAY)).toBeNull();
    expect(validateField('phone', model({ phone: '(512) 555' }), TODAY)).toBe('phone.invalid');
    expect(validateField('phone', model({ phone: '' }), TODAY)).toBe('field.required');
  });

  it('validates conditional fields only when shown', () => {
    const hidden = model({ housingStatus: 'LIVING_WITH_FAMILY', employmentStatus: 'RETIRED' });
    expect(isFieldShown('housing.monthlyPayment', hidden)).toBe(false);
    expect(validateField('housing.monthlyPayment', hidden, TODAY)).toBeNull();
    expect(validateField('employment.employerName', hidden, TODAY)).toBeNull();
    expect(validateField('employment.startDate', hidden, TODAY)).toBeNull();

    const shown = model({ housingStatus: 'RENT', employmentStatus: 'EMPLOYED_FULL_TIME' });
    expect(validateField('housing.monthlyPayment', shown, TODAY)).toBe('field.required');
    expect(validateField('employment.employerName', shown, TODAY)).toBe('field.required');
    expect(validateField('employment.startDate', shown, TODAY)).toBe('field.required');
    expect(validateField('housing.monthlyPayment', { ...shown, monthlyPayment: '0.00' }, TODAY)).toBe(
      'money.out_of_range',
    );
    expect(validateField('housing.monthlyPayment', { ...shown, monthlyPayment: '1,850.00' }, TODAY)).toBeNull();
  });

  it('judges the ID number and authority like the API', () => {
    expect(validateField('governmentId.number', model({ idNumber: ' ab 12 34 ' }), TODAY)).toBeNull();
    expect(
      validateField('governmentId.issuingAuthority', model({ idType: 'DRIVERS_LICENSE', idIssuingAuthority: 'US' }), TODAY),
    ).toBe('id.issuing_authority_invalid');
  });

  it('requires consent', () => {
    expect(validateField('creditInquiryConsent', model(), TODAY)).toBe('consent.required');
    expect(validateField('creditInquiryConsent', model({ consent: true }), TODAY)).toBeNull();
  });

  it('maps the months box to its years field', () => {
    expect(canonicalFieldId('address.livingSince.months')).toBe('address.livingSince');
    expect(canonicalFieldId('employment.startDate.months')).toBe('employment.startDate');
    expect(canonicalFieldId('ssn')).toBe('ssn');
  });
});
