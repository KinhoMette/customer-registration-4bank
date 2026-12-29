// Connects the form values to the pure rules: converts typed values to API shape (the same
// conversions buildRequest uses, without changing the payload) and picks the rule per API field.
import type { FormValues } from '../buildRequest'
import { yearsMonthsToIsoDate } from '../format'
import { EMPLOYMENT_WITH_DETAILS, HOUSING_WITH_PAYMENT } from '../options'
import { MESSAGES } from './messages'
import * as rules from './rules'
import type { Code } from './rules'

/** Fields whose blur is judged. Hidden conditional fields are left out by `isFieldShown`. */
export const VALIDATED_FIELDS = [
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
] as const

export function isFieldShown(field: string, values: FormValues): boolean {
  if (field === 'housing.monthlyPayment') {
    return values.housingStatus !== '' && HOUSING_WITH_PAYMENT.includes(values.housingStatus)
  }
  if (field.startsWith('employment.') && field !== 'employment.status') {
    return values.employmentStatus !== '' && EMPLOYMENT_WITH_DETAILS.includes(values.employmentStatus)
  }
  return true
}

/** Blank (after trimming) becomes null, like an omitted field in the payload. */
const orNull = (text: string): string | null => (text.trim() === '' ? null : text)

/** Birth date as ISO, or null when blank or not a real date (that field reports it itself). */
const birthIso = (values: FormValues): string | null => rules.checkUsDateText(values.dateOfBirth).iso

function dateField(text: string, rule: (iso: string | null) => Code): Code {
  const { error, iso } = rules.checkUsDateText(text)
  return error ?? rule(iso)
}

/** Duration fields turn years and months into a date, as the payload does. */
function durationField(years: string, months: string, now: Date, rule: (iso: string | null) => Code): Code {
  const iso = yearsMonthsToIsoDate(years, months, now) ?? null
  return rule(iso)
}

/** Returns the error code for one API field, or null when valid (or not validated). */
export function validateField(field: string, values: FormValues, now: Date): Code {
  const today = rules.toIsoToday(now)
  const housing = values.housingStatus || null
  const employment = values.employmentStatus || null
  switch (field) {
    case 'name.givenName':
      return rules.validateGivenName(values.givenName)
    case 'name.middleName':
      return rules.validateMiddleName(orNull(values.middleName))
    case 'name.familyName':
      return rules.validateFamilyName(values.familyName)
    case 'name.suffix':
      return rules.validateSuffix(orNull(values.suffix))
    case 'dateOfBirth':
      return dateField(values.dateOfBirth, (iso) => rules.validateDateOfBirth(iso, today))
    case 'ssn':
      return rules.validateSsn(values.ssn)
    case 'email':
      return rules.validateEmail(values.email)
    case 'phone':
      return rules.validatePhone(values.phone === '' ? null : `+1 ${values.phone}`)
    case 'address.street':
      return rules.validateStreet(values.street)
    case 'address.unit':
      return rules.validateUnit(orNull(values.unit))
    case 'address.city':
      return rules.validateCity(values.city)
    case 'address.state':
      return rules.validateState(values.state)
    case 'address.zip':
      return rules.validateZip(values.zip)
    case 'address.livingSince':
      return durationField(values.livingYears, values.livingMonths, now, (iso) =>
        rules.validateLivingSince(iso, birthIso(values), today),
      )
    case 'housing.status':
      return rules.validateHousingStatus(housing)
    case 'housing.monthlyPayment':
      return rules.validateMonthlyPayment(orNull(values.monthlyPayment), housing)
    case 'employment.status':
      return rules.validateEmploymentStatus(employment)
    case 'employment.employerName':
      return rules.validateEmployerName(values.employerName, employment)
    case 'employment.jobTitle':
      return rules.validateJobTitle(values.jobTitle, employment)
    case 'employment.startDate':
      return durationField(values.workingYears, values.workingMonths, now, (iso) =>
        rules.validateStartDate(iso, birthIso(values), employment, today),
      )
    case 'grossAnnualIncome':
      return rules.validateGrossAnnualIncome(orNull(values.grossAnnualIncome))
    case 'governmentId.type':
      return rules.validateIdType(values.idType || null)
    case 'governmentId.number':
      return rules.validateIdNumber(values.idNumber)
    case 'governmentId.issuingAuthority':
      return rules.validateIdAuthority(values.idIssuingAuthority, values.idType || null)
    case 'governmentId.expirationDate':
      return dateField(values.idExpirationDate, (iso) => rules.validateIdExpiration(iso, today))
    case 'creditInquiryConsent':
      return rules.validateConsent(values.consent)
    default:
      return null
  }
}

/** The message for a field, or undefined when it is valid or hidden. */
export function messageForField(field: string, values: FormValues, now: Date): string | undefined {
  if (!isFieldShown(field, values)) return undefined
  const code = validateField(field, values, now)
  return code ? MESSAGES[code] : undefined
}
