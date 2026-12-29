import { RegistrationModel } from '../build-request';
import { phoneForRequest, yearsMonthsToIso } from '../format';
import { EMPLOYMENT_WITH_EMPLOYER, HOUSING_WITH_PAYMENT } from '../options';
import * as rules from './rules';

/**
 * Connects the form model (typed text) to the field rules (API-shaped values).
 * It converts the same way buildRequest does, but never changes the model or the payload.
 */

/** Field ids that have a rule. The months inputs belong to their years field. */
export const VALIDATED_FIELD_IDS = [
  'name.givenName',
  'name.middleName',
  'name.familyName',
  'name.suffix',
  'dateOfBirth',
  'ssn',
  'email',
  'phone',
  'address.street',
  'address.unit',
  'address.city',
  'address.state',
  'address.zip',
  'address.livingSince',
  'housing.status',
  'housing.monthlyPayment',
  'employment.status',
  'employment.employerName',
  'employment.jobTitle',
  'employment.startDate',
  'grossAnnualIncome',
  'governmentId.type',
  'governmentId.number',
  'governmentId.issuingAuthority',
  'governmentId.expirationDate',
  'creditInquiryConsent',
] as const;

/** Fields whose result can change when another field changes. */
export const DEPENDENTS: Readonly<Record<string, readonly string[]>> = {
  dateOfBirth: ['address.livingSince', 'employment.startDate'],
  'housing.status': ['housing.monthlyPayment'],
  'employment.status': ['employment.employerName', 'employment.jobTitle', 'employment.startDate'],
  'governmentId.type': ['governmentId.issuingAuthority'],
};

/** Maps the second input of a pair (the months box) to the id the API and the errors use. */
export function canonicalFieldId(id: string): string {
  return id.endsWith('.months') ? id.slice(0, -'.months'.length) : id;
}

/** True when the field is on screen for the current housing and employment choices. */
export function isFieldShown(id: string, m: RegistrationModel): boolean {
  if (id === 'housing.monthlyPayment') return HOUSING_WITH_PAYMENT.includes(m.housingStatus);
  if (id.startsWith('employment.') && id !== 'employment.status') {
    return EMPLOYMENT_WITH_EMPLOYER.includes(m.employmentStatus);
  }
  return true;
}

const pad = (n: number) => String(n).padStart(2, '0');

/** The browser's local date as YYYY-MM-DD. */
export function toIsoDate(d: Date): string {
  return `${String(d.getFullYear()).padStart(4, '0')}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

/** Empty text is "not provided", the same as buildRequest. */
const text = (v: string): string | null => (v === '' ? null : v);

type Dated = { iso: string | null; invalid: boolean };

/** Typed MM/DD/YYYY. Empty is not provided. Impossible or malformed text is invalid. */
function typedDate(value: string): Dated {
  if (value.trim() === '') return { iso: null, invalid: false };
  const iso = rules.usDateToIso(value);
  return { iso, invalid: iso === null };
}

/** Years and months converted like buildRequest. Text that gives no real date is invalid. */
function sinceDate(years: string, months: string, today: Date): Dated {
  const iso = yearsMonthsToIso(years, months, today);
  if (iso === '') return { iso: null, invalid: false };
  return rules.isIsoDate(iso) ? { iso, invalid: false } : { iso: null, invalid: true };
}

/**
 * Error code for one field, or null when it is valid or not shown.
 * `id` must be a canonical id from VALIDATED_FIELD_IDS.
 */
export function validateField(id: string, m: RegistrationModel, today: Date): string | null {
  if (!isFieldShown(id, m)) return null;

  const dob = typedDate(m.dateOfBirth);
  const ctx: rules.RuleContext = {
    today: toIsoDate(today),
    dateOfBirth: dob.iso,
    housingStatus: text(m.housingStatus),
    employmentStatus: text(m.employmentStatus),
    idType: text(m.idType),
  };
  const dated = (d: Dated, rule: (iso: string | null, c: rules.RuleContext) => string | null) =>
    d.invalid ? 'date.invalid' : rule(d.iso, ctx);

  switch (id) {
    case 'name.givenName':
      return rules.givenName(text(m.givenName));
    case 'name.middleName':
      return rules.middleName(text(m.middleName));
    case 'name.familyName':
      return rules.familyName(text(m.familyName));
    case 'name.suffix':
      return rules.suffix(text(m.suffix));
    case 'dateOfBirth':
      return dated(dob, rules.dateOfBirth);
    case 'ssn':
      return rules.ssn(text(m.ssn));
    case 'email':
      return rules.email(text(m.email));
    case 'phone':
      return rules.phone(text(phoneForRequest(m.phone)));
    case 'address.street':
      return rules.street(text(m.street));
    case 'address.unit':
      return rules.unit(text(m.unit));
    case 'address.city':
      return rules.city(text(m.city));
    case 'address.state':
      return rules.state(text(m.state));
    case 'address.zip':
      return rules.zip(text(m.zip));
    case 'address.livingSince':
      return dated(sinceDate(m.livingYears, m.livingMonths, today), rules.livingSince);
    case 'housing.status':
      return rules.housingStatus(text(m.housingStatus));
    case 'housing.monthlyPayment':
      return rules.monthlyPayment(text(m.monthlyPayment), ctx);
    case 'employment.status':
      return rules.employmentStatus(text(m.employmentStatus));
    case 'employment.employerName':
      return rules.employerName(text(m.employerName), ctx);
    case 'employment.jobTitle':
      return rules.jobTitle(text(m.jobTitle), ctx);
    case 'employment.startDate':
      return dated(sinceDate(m.employedYears, m.employedMonths, today), rules.startDate);
    case 'grossAnnualIncome':
      return rules.grossAnnualIncome(text(m.grossAnnualIncome));
    case 'governmentId.type':
      return rules.idType(text(m.idType));
    case 'governmentId.number':
      return rules.idNumber(text(m.idNumber));
    case 'governmentId.issuingAuthority':
      return rules.issuingAuthority(text(m.idIssuingAuthority), ctx);
    case 'governmentId.expirationDate':
      return dated(typedDate(m.idExpirationDate), rules.expirationDate);
    case 'creditInquiryConsent':
      return rules.creditInquiryConsent(m.consent);
    default:
      return null;
  }
}
