/**
 * Field rules for instant feedback in the form (decision C5). Each function is a copy of one
 * API validator in api/src/CustomerRegistration.Api/Customers/Validation/*Rules.cs, after the
 * API normalizer (CustomerRequestNormalizer.cs) has run. The API stays the only authority.
 *
 * Every function takes the value in API shape (ISO dates, numbers for money, raw typed text for
 * strings, null when the field is empty) and returns an error code from ErrorCodes.cs, or null.
 * Rules never return the submitted value. The clock is injected through `RuleContext.today`.
 * The shared vectors in docs/qa/ui-validation-vectors.json are run against these functions.
 */
import { STATE_OPTIONS } from '../options';

export type Code = string | null;
export type Text = string | null | undefined;

/** Other values a rule depends on. `today` is an ISO date (YYYY-MM-DD). */
export interface RuleContext {
  today: string;
  dateOfBirth?: Text;
  housingStatus?: Text;
  employmentStatus?: Text;
  idType?: Text;
}

// ---------------------------------------------------------------- dates (ISO strings)

const ISO = /^(\d{4})-(\d{2})-(\d{2})$/;

function isLeap(year: number): boolean {
  return (year % 4 === 0 && year % 100 !== 0) || year % 400 === 0;
}

function daysInMonth(year: number, month: number): number {
  if (month === 2) return isLeap(year) ? 29 : 28;
  return [4, 6, 9, 11].includes(month) ? 30 : 31;
}

/** True when the text is YYYY-MM-DD and a real calendar date with year 0001 or later. */
export function isIsoDate(value: string): boolean {
  const m = ISO.exec(value);
  if (!m) return false;
  const [year, month, day] = [Number(m[1]), Number(m[2]), Number(m[3])];
  return year >= 1 && month >= 1 && month <= 12 && day >= 1 && day <= daysInMonth(year, month);
}

const pad = (n: number, size: number) => String(n).padStart(size, '0');

/** Adds whole years. A 02/29 date lands on 02/28 in a non-leap year (same as DateOnly.AddYears). */
function addYears(iso: string, years: number): string {
  const m = ISO.exec(iso)!;
  const year = Number(m[1]) + years;
  const month = Number(m[2]);
  const day = Math.min(Number(m[3]), daysInMonth(year, month));
  return `${pad(year, 4)}-${pad(month, 2)}-${pad(day, 2)}`;
}

function ageInWholeYears(dob: string, today: string): number {
  let age = Number(today.slice(0, 4)) - Number(dob.slice(0, 4));
  if (addYears(dob, age) > today) age--;
  return age;
}

/**
 * Typed MM/DD/YYYY to YYYY-MM-DD, or null when the text is not a real calendar date
 * (wrong digit count, month outside 1-12, day outside the month, year 0000, 02/29 in a
 * non-leap year). The API only receives ISO dates, so the UI must judge this itself.
 */
export function usDateToIso(text: string): string | null {
  const m = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(text.trim());
  if (!m) return null;
  const iso = `${m[3]}-${m[1]}-${m[2]}`;
  return isIsoDate(iso) ? iso : null;
}

// ---------------------------------------------------------------- shared text helpers

const trim = (value: Text): string | null => (value == null ? null : value.trim());

/** Required text after trimming: null or blank is missing. */
function missing(value: string | null): value is null {
  return value === null || value.length === 0;
}

const isLetter = (c: string) => /^\p{L}$/u.test(c);
const isControl = (c: string) => /^\p{Cc}$/u.test(c);
const chars = (s: string) => Array.from({ length: s.length }, (_, i) => s.charAt(i));

/** Normalizes names like the API: trim, typographic apostrophe to plain, NFC. */
function normalizeName(value: Text): string | null {
  const t = trim(value);
  return t === null ? null : t.replace(/\u2019/g, "'").normalize('NFC');
}

function nameRule(raw: Text, required: boolean, maxLength: number): Code {
  const value = normalizeName(raw);
  if (value === null) return required ? 'field.required' : null;
  if (value.length === 0) return required ? 'field.required' : 'string.empty';
  const allowed = chars(value).every((c) => isLetter(c) || c === ' ' || c === "'" || c === '-' || c === '.');
  if (!allowed || !chars(value).some(isLetter)) return 'string.invalid_characters';
  return value.length > maxLength ? 'string.too_long' : null;
}

/** Address, employer, and job title text: only control characters are rejected. */
function freeTextRule(raw: Text, required: boolean, maxLength: number): Code {
  const value = trim(raw);
  if (value === null) return required ? 'field.required' : null;
  if (value.length === 0) return required ? 'field.required' : 'string.empty';
  if (chars(value).some(isControl)) return 'string.invalid_characters';
  return value.length > maxLength ? 'string.too_long' : null;
}

// ---------------------------------------------------------------- identity (IdentityRules.cs)

export const givenName = (v: Text): Code => nameRule(v, true, 50);
export const middleName = (v: Text): Code => nameRule(v, false, 50);
export const familyName = (v: Text): Code => nameRule(v, true, 50);
export const suffix = (v: Text): Code => nameRule(v, false, 10);

export function dateOfBirth(iso: Text, ctx: RuleContext): Code {
  if (iso == null) return 'field.required';
  if (!isIsoDate(iso)) return 'date.invalid';
  if (iso > ctx.today) return 'date.in_future';
  const age = ageInWholeYears(iso, ctx.today);
  if (age < 18) return 'dob.too_young';
  return age > 120 ? 'dob.too_old' : null;
}

/** Expects ###-##-#### (the field masks 9 typed digits). Anything else is ssn.invalid_format. */
export function ssn(raw: Text): Code {
  const value = trim(raw);
  if (missing(value)) return 'field.required';
  if (!/^\d{3}-\d{2}-\d{4}$/.test(value)) return 'ssn.invalid_format'; // \d is ASCII-only here
  const bad =
    value.startsWith('000') || value.startsWith('666') || value.slice(4, 6) === '00' || value.slice(7) === '0000';
  return bad ? 'ssn.invalid_number' : null;
}

// ---------------------------------------------------------------- contact (ContactRules.cs)

const LOCAL_SPECIALS = "!#$%&'*+-/=?^_`{|}~";
const isAsciiAlnum = (c: string) => /^[A-Za-z0-9]$/.test(c);

function validLocalPart(local: string): boolean {
  if (local.length === 0 || local.length > 64) return false;
  if (local.startsWith('.') || local.endsWith('.')) return false;
  let previousWasDot = false;
  for (const c of local) {
    const dot = c === '.';
    if (dot && previousWasDot) return false;
    if (!dot && !isAsciiAlnum(c) && !LOCAL_SPECIALS.includes(c)) return false;
    previousWasDot = dot;
  }
  return true;
}

function validDomain(domain: string): boolean {
  const labels = domain.split('.');
  if (labels.length < 2) return false;
  return labels.every(
    (l) => l.length > 0 && l.length <= 63 && !l.startsWith('-') && !l.endsWith('-') && /^[A-Za-z0-9-]+$/.test(l),
  );
}

export function email(raw: Text): Code {
  const value = trim(raw)?.toLowerCase() ?? null;
  if (missing(value)) return 'field.required';
  const at = value.indexOf('@');
  const ok =
    value.length <= 254 &&
    at >= 0 &&
    at === value.lastIndexOf('@') &&
    validLocalPart(value.slice(0, at)) &&
    validDomain(value.slice(at + 1));
  return ok ? null : 'email.invalid';
}

/** 10 digits, or 11 starting with 1, with common separators become +1XXXXXXXXXX. Else unchanged. */
function normalizePhone(raw: Text): string | null {
  const value = trim(raw);
  if (value === null) return null;
  let depth = 0;
  for (let i = 0; i < value.length; i++) {
    const c = value[i];
    if (/[0-9 .-]/.test(c)) continue;
    if (c === '+' && i === 0) continue;
    if (c === '(') depth++;
    else if (c === ')') {
      if (--depth < 0) return value;
    } else return value;
  }
  if (depth !== 0) return value;
  const digits = value.replace(/\D/g, '');
  if (digits.length === 10) return `+1${digits}`;
  if (digits.length === 11 && digits[0] === '1') return `+${digits}`;
  return value;
}

export function phone(raw: Text): Code {
  const value = normalizePhone(raw);
  if (missing(value)) return 'field.required';
  const ok = /^\+1\d{10}$/.test(value) && value[2] >= '2' && value[5] >= '2';
  return ok ? null : 'phone.invalid';
}

// ---------------------------------------------------------------- address (AddressRules.cs)

const STATE_CODES = new Set(STATE_OPTIONS.map((o) => o.value));

export const street = (v: Text): Code => freeTextRule(v, true, 100);
export const unit = (v: Text): Code => freeTextRule(v, false, 30);
export const city = (v: Text): Code => freeTextRule(v, true, 60);

export function state(raw: Text): Code {
  const value = trim(raw);
  if (missing(value)) return 'field.required';
  return STATE_CODES.has(value) ? null : 'state.invalid';
}

export function zip(raw: Text): Code {
  const value = trim(raw);
  if (missing(value)) return 'field.required';
  return /^(\d{5}|\d{5}-\d{4})$/.test(value) ? null : 'zip.invalid_format';
}

/** Future is rejected. Before the date of birth is rejected when the birth date is known. */
function startedRule(iso: Text, ctx: RuleContext): Code {
  if (iso == null) return 'field.required';
  if (!isIsoDate(iso)) return 'date.invalid';
  if (iso > ctx.today) return 'date.in_future';
  const dob = ctx.dateOfBirth;
  if (dob != null && isIsoDate(dob) && iso < dob) return 'date.before_birth';
  return null;
}

export const livingSince = startedRule;

// ---------------------------------------------------------------- housing, employment, income (HousingEmploymentRules.cs)

const HOUSING = ['OWN_MORTGAGE', 'OWN_FREE_AND_CLEAR', 'RENT', 'LIVING_WITH_FAMILY', 'OTHER'];
const EMPLOYMENT = [
  'EMPLOYED_FULL_TIME',
  'EMPLOYED_PART_TIME',
  'SELF_EMPLOYED',
  'RETIRED',
  'STUDENT',
  'MILITARY',
  'HOMEMAKER',
  'UNEMPLOYED',
];
const EMPLOYER_STATUSES = ['EMPLOYED_FULL_TIME', 'EMPLOYED_PART_TIME', 'SELF_EMPLOYED', 'MILITARY'];

function enumRule(raw: Text, allowed: readonly string[]): Code {
  if (raw == null) return 'field.required';
  return allowed.includes(raw) ? null : 'enum.invalid';
}

export const housingStatus = (v: Text): Code => enumRule(v, HOUSING);
export const employmentStatus = (v: Text): Code => enumRule(v, EMPLOYMENT);
export const idType = (v: Text): Code => enumRule(v, ID_TYPES);

/** Amount as a number, or as typed text (for example "1,850.00" or "-5"). null means not provided. */
export type Money = number | string | null | undefined;

function moneyRule(raw: Money, required: boolean, min: number, max: number): Code {
  let value: number;
  if (raw == null) return required ? 'field.required' : null;
  if (typeof raw === 'string') {
    const cleaned = raw.replace(/[$,\s]/g, '');
    if (cleaned === '') return required ? 'field.required' : null;
    if (!/^-?(\d+\.?\d*|\.\d+)$/.test(cleaned)) return 'money.invalid';
    value = Number(cleaned);
  } else {
    value = raw;
  }
  if (!Number.isFinite(value)) return 'money.invalid';
  if (Math.abs(value * 100 - Math.round(value * 100)) > 1e-6) return 'money.invalid';
  return value < min || value > max ? 'money.out_of_range' : null;
}

/** Depends on ctx.housingStatus. With no known status there is nothing to check. */
export function monthlyPayment(raw: Money, ctx: RuleContext): Code {
  const status = ctx.housingStatus;
  if (status == null || !HOUSING.includes(status)) return null;
  switch (status) {
    case 'RENT':
    case 'OWN_MORTGAGE':
      return moneyRule(raw, true, 0.01, 100_000);
    case 'OTHER':
      return moneyRule(raw, false, 0.01, 100_000);
    default:
      // Any value, including 0, is rejected. Only "not provided" is accepted.
      return raw == null ? null : 'field.not_allowed';
  }
}

export const grossAnnualIncome = (raw: Money): Code => moneyRule(raw, true, 0, 10_000_000);

function employerField(raw: Text, ctx: RuleContext, maxLength: number): Code {
  const status = ctx.employmentStatus;
  if (status == null || !EMPLOYMENT.includes(status)) return null;
  if (EMPLOYER_STATUSES.includes(status)) return freeTextRule(raw, true, maxLength);
  return raw == null ? null : 'field.not_allowed';
}

export const employerName = (v: Text, ctx: RuleContext): Code => employerField(v, ctx, 100);
export const jobTitle = (v: Text, ctx: RuleContext): Code => employerField(v, ctx, 100);

export function startDate(iso: Text, ctx: RuleContext): Code {
  const status = ctx.employmentStatus;
  if (status == null || !EMPLOYMENT.includes(status)) return null;
  if (EMPLOYER_STATUSES.includes(status)) return startedRule(iso, ctx);
  return iso == null ? null : 'field.not_allowed';
}

// ---------------------------------------------------------------- government ID (GovernmentIdRules.cs)

const ID_TYPES = [
  'DRIVERS_LICENSE',
  'STATE_ID',
  'US_PASSPORT',
  'FOREIGN_PASSPORT',
  'PERMANENT_RESIDENT_CARD',
  'MILITARY_ID',
];

/** ISO 3166-1 alpha-2 officially assigned codes (copy of GovernmentIdRules.CountryCodes). */
const COUNTRY_CODES = new Set([
  'AD', 'AE', 'AF', 'AG', 'AI', 'AL', 'AM', 'AO', 'AQ', 'AR', 'AS', 'AT', 'AU', 'AW', 'AX', 'AZ',
  'BA', 'BB', 'BD', 'BE', 'BF', 'BG', 'BH', 'BI', 'BJ', 'BL', 'BM', 'BN', 'BO', 'BQ', 'BR', 'BS',
  'BT', 'BV', 'BW', 'BY', 'BZ', 'CA', 'CC', 'CD', 'CF', 'CG', 'CH', 'CI', 'CK', 'CL', 'CM', 'CN',
  'CO', 'CR', 'CU', 'CV', 'CW', 'CX', 'CY', 'CZ', 'DE', 'DJ', 'DK', 'DM', 'DO', 'DZ', 'EC', 'EE',
  'EG', 'EH', 'ER', 'ES', 'ET', 'FI', 'FJ', 'FK', 'FM', 'FO', 'FR', 'GA', 'GB', 'GD', 'GE', 'GF',
  'GG', 'GH', 'GI', 'GL', 'GM', 'GN', 'GP', 'GQ', 'GR', 'GS', 'GT', 'GU', 'GW', 'GY', 'HK', 'HM',
  'HN', 'HR', 'HT', 'HU', 'ID', 'IE', 'IL', 'IM', 'IN', 'IO', 'IQ', 'IR', 'IS', 'IT', 'JE', 'JM',
  'JO', 'JP', 'KE', 'KG', 'KH', 'KI', 'KM', 'KN', 'KP', 'KR', 'KW', 'KY', 'KZ', 'LA', 'LB', 'LC',
  'LI', 'LK', 'LR', 'LS', 'LT', 'LU', 'LV', 'LY', 'MA', 'MC', 'MD', 'ME', 'MF', 'MG', 'MH', 'MK',
  'ML', 'MM', 'MN', 'MO', 'MP', 'MQ', 'MR', 'MS', 'MT', 'MU', 'MV', 'MW', 'MX', 'MY', 'MZ', 'NA',
  'NC', 'NE', 'NF', 'NG', 'NI', 'NL', 'NO', 'NP', 'NR', 'NU', 'NZ', 'OM', 'PA', 'PE', 'PF', 'PG',
  'PH', 'PK', 'PL', 'PM', 'PN', 'PR', 'PS', 'PT', 'PW', 'PY', 'QA', 'RE', 'RO', 'RS', 'RU', 'RW',
  'SA', 'SB', 'SC', 'SD', 'SE', 'SG', 'SH', 'SI', 'SJ', 'SK', 'SL', 'SM', 'SN', 'SO', 'SR', 'SS',
  'ST', 'SV', 'SX', 'SY', 'SZ', 'TC', 'TD', 'TF', 'TG', 'TH', 'TJ', 'TK', 'TL', 'TM', 'TN', 'TO',
  'TR', 'TT', 'TV', 'TW', 'TZ', 'UA', 'UG', 'UM', 'US', 'UY', 'UZ', 'VA', 'VC', 'VE', 'VG', 'VI',
  'VN', 'VU', 'WF', 'WS', 'YE', 'YT', 'ZA', 'ZM', 'ZW',
]);

/** Trims and removes all whitespace. The API also uppercases, which does not change validity. */
function normalizeIdNumber(raw: Text): string | null {
  const t = trim(raw);
  return t === null ? null : t.replace(/\s/g, '');
}

export function idNumber(raw: Text): Code {
  const value = normalizeIdNumber(raw);
  if (missing(value)) return 'field.required';
  return /^[A-Za-z0-9]{4,30}$/.test(value) ? null : 'id.number_invalid';
}

/** Depends on ctx.idType. Without a usable type only presence is checked. */
export function issuingAuthority(raw: Text, ctx: RuleContext): Code {
  const value = trim(raw);
  if (missing(value)) return 'field.required';
  const type = ctx.idType;
  if (type == null || !ID_TYPES.includes(type)) return null;
  let valid: boolean;
  switch (type) {
    case 'DRIVERS_LICENSE':
    case 'STATE_ID':
      valid = STATE_CODES.has(value);
      break;
    case 'FOREIGN_PASSPORT':
      valid = value !== 'US' && COUNTRY_CODES.has(value);
      break;
    default:
      valid = value === 'US';
  }
  return valid ? null : 'id.issuing_authority_invalid';
}

export function expirationDate(iso: Text, ctx: RuleContext): Code {
  if (iso == null) return 'field.required';
  if (!isIsoDate(iso)) return 'date.invalid';
  if (iso < ctx.today) return 'id.expired';
  return iso > addYears(ctx.today, 20) ? 'id.expiration_too_far' : null;
}

// ---------------------------------------------------------------- consent (ConsentRules.cs)

export const creditInquiryConsent = (v: boolean | null | undefined): Code =>
  v === true ? null : 'consent.required';
