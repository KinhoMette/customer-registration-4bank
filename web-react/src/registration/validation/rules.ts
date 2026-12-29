// Field rules copied from the API validators (decision C5). Feedback only: the API stays the
// authority and validates again on submit. Every function takes the value in API shape (ISO dates,
// numbers for money, raw typed text for strings), normalizes it like CustomerRequestNormalizer, and
// returns an error code or null. Dates use an ISO "today" so tests can freeze the clock.
// The shared test vectors in docs/qa/ui-validation-vectors.json are the contract for this file.
import { COUNTRY_CODES, STATE_CODES } from './codes'
import type { ErrorCode } from './messages'

export type Code = ErrorCode | null

export const NAME_MAX = 50
export const SUFFIX_MAX = 10

// ---------- helpers ----------

const trim = (value: string | null | undefined): string | null =>
  value === null || value === undefined ? null : value.trim()

function normalizeName(value: string | null | undefined): string | null {
  const t = trim(value)
  return t === null ? null : t.replace(/\u2019/g, "'").normalize('NFC')
}

const hasControlChar = (value: string): boolean => /\p{Cc}/u.test(value)

// ---------- ISO date helpers ----------

const ISO_PATTERN = /^(\d{4})-(\d{2})-(\d{2})$/

const isLeap = (year: number): boolean => (year % 4 === 0 && year % 100 !== 0) || year % 400 === 0

function daysInMonth(year: number, month: number): number {
  if (month === 2) return isLeap(year) ? 29 : 28
  return [4, 6, 9, 11].includes(month) ? 30 : 31
}

const pad = (n: number, length: number): string => String(n).padStart(length, '0')

/** True for a real calendar date written as YYYY-MM-DD with a year from 0001. */
export function isRealIsoDate(iso: string): boolean {
  const m = ISO_PATTERN.exec(iso)
  if (!m) return false
  const [year, month, day] = [Number(m[1]), Number(m[2]), Number(m[3])]
  return year >= 1 && month >= 1 && month <= 12 && day >= 1 && day <= daysInMonth(year, month)
}

/** Same as DateOnly.AddYears: 02/29 becomes 02/28 in a non-leap target year. */
export function addYears(iso: string, years: number): string {
  const m = ISO_PATTERN.exec(iso)!
  const year = Number(m[1]) + years
  const month = Number(m[2])
  const day = Math.min(Number(m[3]), daysInMonth(year, month))
  return `${pad(year, 4)}-${m[2]}-${pad(day, 2)}`
}

/** The browser-local calendar date of `now` as YYYY-MM-DD. */
export function toIsoToday(now: Date): string {
  return `${pad(now.getFullYear(), 4)}-${pad(now.getMonth() + 1, 2)}-${pad(now.getDate(), 2)}`
}

/**
 * Judges text typed as MM/DD/YYYY. The API only sees ISO dates, so impossible or malformed text
 * (13/21/311, 02/30/2000, year 0000) is date.invalid here. Blank text gives iso null, no error.
 */
export function checkUsDateText(text: string): { error: Code; iso: string | null } {
  const t = text.trim()
  if (t === '') return { error: null, iso: null }
  const m = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(t)
  if (m) {
    const iso = `${m[3]}-${m[1]}-${m[2]}`
    if (isRealIsoDate(iso)) return { error: null, iso }
  }
  return { error: 'date.invalid', iso: null }
}

// ---------- identity ----------

function validateNamePart(value: string | null, required: boolean, max: number): Code {
  const v = normalizeName(value)
  if (v === null || (v === '' && required)) return required ? 'field.required' : null
  if (v === '') return 'string.empty'
  if (!/^[\p{L} '.-]+$/u.test(v) || !/\p{L}/u.test(v)) return 'string.invalid_characters'
  if (v.length > max) return 'string.too_long'
  return null
}

export const validateGivenName = (v: string | null): Code => validateNamePart(v, true, NAME_MAX)
export const validateMiddleName = (v: string | null): Code => validateNamePart(v, false, NAME_MAX)
export const validateFamilyName = (v: string | null): Code => validateNamePart(v, true, NAME_MAX)
export const validateSuffix = (v: string | null): Code => validateNamePart(v, false, SUFFIX_MAX)

export function validateDateOfBirth(iso: string | null, today: string): Code {
  if (iso === null) return 'field.required'
  if (!isRealIsoDate(iso)) return 'date.invalid'
  if (iso > today) return 'date.in_future'
  let age = Number(today.slice(0, 4)) - Number(iso.slice(0, 4))
  if (addYears(iso, age) > today) age--
  if (age < 18) return 'dob.too_young'
  if (age > 120) return 'dob.too_old'
  return null
}

export function validateSsn(value: string | null): Code {
  const v = trim(value)
  if (!v) return 'field.required'
  if (!/^\d{3}-\d{2}-\d{4}$/.test(v)) return 'ssn.invalid_format'
  if (v.startsWith('000') || v.startsWith('666') || v.slice(4, 6) === '00' || v.slice(7) === '0000') {
    return 'ssn.invalid_number'
  }
  return null
}

// ---------- contact ----------

const EMAIL_LOCAL_CHARS = /^[A-Za-z0-9!#$%&'*+/=?^_`{|}~.-]+$/

function isValidEmail(email: string): boolean {
  if (email.length > 254) return false
  const at = email.indexOf('@')
  if (at < 0 || at !== email.lastIndexOf('@')) return false
  const local = email.slice(0, at)
  const domain = email.slice(at + 1)
  if (local.length === 0 || local.length > 64) return false
  if (local.startsWith('.') || local.endsWith('.') || local.includes('..')) return false
  if (!EMAIL_LOCAL_CHARS.test(local)) return false
  const labels = domain.split('.')
  if (labels.length < 2) return false
  return labels.every(
    (label) =>
      label.length > 0 &&
      label.length <= 63 &&
      !label.startsWith('-') &&
      !label.endsWith('-') &&
      /^[A-Za-z0-9-]+$/.test(label),
  )
}

export function validateEmail(value: string | null): Code {
  const v = trim(value)?.toLowerCase()
  if (!v) return 'field.required'
  return isValidEmail(v) ? null : 'email.invalid'
}

/** Mirrors the API phone normalizer: 10 digits, or 11 starting with 1, become +1XXXXXXXXXX. */
export function normalizePhone(value: string | null): string | null {
  const t = trim(value)
  if (t === null) return null
  let depth = 0
  for (let i = 0; i < t.length; i++) {
    const c = t[i]
    if (c === '(') depth++
    else if (c === ')') {
      if (--depth < 0) return t
    } else if (!/[0-9 .-]/.test(c) && !(c === '+' && i === 0)) return t
  }
  if (depth !== 0) return t
  const digits = t.replace(/\D/g, '')
  if (digits.length === 10) return `+1${digits}`
  if (digits.length === 11 && digits[0] === '1') return `+${digits}`
  return t
}

export function validatePhone(value: string | null): Code {
  const v = normalizePhone(value)
  if (!v) return 'field.required'
  return /^\+1[2-9]\d{2}[2-9]\d{6}$/.test(v) ? null : 'phone.invalid'
}

// ---------- address ----------

function validateFreeText(value: string | null, required: boolean, max: number): Code {
  const v = trim(value)
  if (v === null || (v === '' && required)) return required ? 'field.required' : null
  if (v === '') return 'string.empty'
  if (hasControlChar(v)) return 'string.invalid_characters'
  if (v.length > max) return 'string.too_long'
  return null
}

export const validateStreet = (v: string | null): Code => validateFreeText(v, true, 100)
export const validateUnit = (v: string | null): Code => validateFreeText(v, false, 30)
export const validateCity = (v: string | null): Code => validateFreeText(v, true, 60)

export function validateState(value: string | null): Code {
  const v = trim(value)
  if (!v) return 'field.required'
  return STATE_CODES.has(v) ? null : 'state.invalid'
}

export function validateZip(value: string | null): Code {
  const v = trim(value)
  if (!v) return 'field.required'
  return /^\d{5}(-\d{4})?$/.test(v) ? null : 'zip.invalid_format'
}

/** Shared by address.livingSince and employment.startDate. A null birth date skips that check. */
function validatePastDate(iso: string | null, dateOfBirth: string | null, today: string): Code {
  if (iso === null) return 'field.required'
  if (!isRealIsoDate(iso)) return 'date.invalid'
  if (iso > today) return 'date.in_future'
  if (dateOfBirth !== null && iso < dateOfBirth) return 'date.before_birth'
  return null
}

export const validateLivingSince = (iso: string | null, dateOfBirth: string | null, today: string): Code =>
  validatePastDate(iso, dateOfBirth, today)

// ---------- housing, employment, income ----------

export function validateHousingStatus(value: string | null): Code {
  return value ? null : 'field.required'
}

/**
 * Amounts are numbers. Text (the UI judges it before conversion) must be a plain decimal number,
 * otherwise money.invalid. More than 2 decimals is money.invalid, outside the range is money.out_of_range.
 */
function validateMoney(input: number | string | null, required: boolean, min: number, max: number): Code {
  let amount: number
  if (input === null) return required ? 'field.required' : null
  if (typeof input === 'string') {
    const t = input.trim().replace(/,/g, '')
    if (t === '') return required ? 'field.required' : null
    if (!/^-?(\d+\.?\d*|\.\d+)$/.test(t)) return 'money.invalid'
    amount = Number(t)
  } else {
    amount = input
  }
  if (!Number.isFinite(amount)) return 'money.invalid'
  if (Math.round(amount * 100) / 100 !== amount) return 'money.invalid'
  return amount < min || amount > max ? 'money.out_of_range' : null
}

export function validateMonthlyPayment(input: number | string | null, housingStatus: string | null): Code {
  switch (housingStatus) {
    case 'RENT':
    case 'OWN_MORTGAGE':
      return validateMoney(input, true, 0.01, 100_000)
    case 'OWN_FREE_AND_CLEAR':
    case 'LIVING_WITH_FAMILY':
      return input === null ? null : 'field.not_allowed'
    case 'OTHER':
      return validateMoney(input, false, 0.01, 100_000)
    default:
      return null
  }
}

export function validateEmploymentStatus(value: string | null): Code {
  return value ? null : 'field.required'
}

const EMPLOYER_STATUSES = ['EMPLOYED_FULL_TIME', 'EMPLOYED_PART_TIME', 'SELF_EMPLOYED', 'MILITARY']
const requiresEmployer = (status: string | null): boolean => status !== null && EMPLOYER_STATUSES.includes(status)

function validateEmploymentText(value: string | null, status: string | null): Code {
  if (!requiresEmployer(status)) return value === null ? null : 'field.not_allowed'
  const v = trim(value)
  if (!v) return 'field.required'
  if (hasControlChar(v)) return 'string.invalid_characters'
  return v.length > 100 ? 'string.too_long' : null
}

export const validateEmployerName = validateEmploymentText
export const validateJobTitle = validateEmploymentText

export function validateStartDate(
  iso: string | null,
  dateOfBirth: string | null,
  employmentStatus: string | null,
  today: string,
): Code {
  if (!requiresEmployer(employmentStatus)) return iso === null ? null : 'field.not_allowed'
  return validatePastDate(iso, dateOfBirth, today)
}

export const validateGrossAnnualIncome = (input: number | string | null): Code =>
  validateMoney(input, true, 0, 10_000_000)

// ---------- government ID ----------

export function validateIdType(value: string | null): Code {
  return value ? null : 'field.required'
}

export function validateIdNumber(value: string | null): Code {
  // The API uppercases too; letter case does not change the result for ASCII letters.
  const v = trim(value)?.replace(/\s/g, '')
  if (!v) return 'field.required'
  return /^[A-Za-z0-9]{4,30}$/.test(v) ? null : 'id.number_invalid'
}

export function validateIdAuthority(value: string | null, idType: string | null): Code {
  const v = trim(value)
  if (!v) return 'field.required'
  if (idType === null) return null
  let valid: boolean
  switch (idType) {
    case 'DRIVERS_LICENSE':
    case 'STATE_ID':
      valid = STATE_CODES.has(v)
      break
    case 'FOREIGN_PASSPORT':
      valid = v !== 'US' && COUNTRY_CODES.has(v)
      break
    default:
      valid = v === 'US'
  }
  return valid ? null : 'id.issuing_authority_invalid'
}

export function validateIdExpiration(iso: string | null, today: string): Code {
  if (iso === null) return 'field.required'
  if (!isRealIsoDate(iso)) return 'date.invalid'
  if (iso < today) return 'id.expired'
  if (iso > addYears(today, 20)) return 'id.expiration_too_far'
  return null
}

// ---------- consent ----------

export function validateConsent(value: boolean | null): Code {
  return value === true ? null : 'consent.required'
}
