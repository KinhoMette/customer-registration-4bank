import type { CreateCustomerRequest } from '../api/customerApi'
import { parseMoney, usDateToIso, yearsMonthsToIsoDate } from './format'
import {
  EMPLOYMENT_WITH_DETAILS,
  HOUSING_WITH_PAYMENT,
  type EmploymentStatus,
  type GovernmentIdType,
  type HousingStatus,
} from './options'

export interface FormValues {
  givenName: string
  middleName: string
  familyName: string
  suffix: string
  dateOfBirth: string
  ssn: string
  email: string
  phone: string
  street: string
  unit: string
  city: string
  state: string
  zip: string
  livingYears: string
  livingMonths: string
  housingStatus: HousingStatus | ''
  monthlyPayment: string
  employmentStatus: EmploymentStatus | ''
  employerName: string
  jobTitle: string
  workingYears: string
  workingMonths: string
  grossAnnualIncome: string
  idType: GovernmentIdType | ''
  idNumber: string
  idIssuingAuthority: string
  idExpirationDate: string
  consent: boolean
}

export const EMPTY_VALUES: FormValues = {
  givenName: '',
  middleName: '',
  familyName: '',
  suffix: '',
  dateOfBirth: '',
  ssn: '',
  email: '',
  phone: '',
  street: '',
  unit: '',
  city: '',
  state: '',
  zip: '',
  livingYears: '',
  livingMonths: '',
  housingStatus: '',
  monthlyPayment: '',
  employmentStatus: '',
  employerName: '',
  jobTitle: '',
  workingYears: '',
  workingMonths: '',
  grossAnnualIncome: '',
  idType: '',
  idNumber: '',
  idIssuingAuthority: '',
  idExpirationDate: '',
  consent: false,
}

/** Empty optional values are omitted: the API rejects empty strings. */
function omitEmpty<T extends object>(value: T): T {
  return Object.fromEntries(Object.entries(value).filter(([, v]) => v !== undefined && v !== '')) as T
}

/**
 * Builds the request payload. Only format conversion happens here: no rule decides
 * whether a value is valid, so missing values are left out and the API reports them.
 * Hidden conditional fields are never included.
 */
export function buildRequest(values: FormValues, today: Date): CreateCustomerRequest {
  const showPayment = values.housingStatus !== '' && HOUSING_WITH_PAYMENT.includes(values.housingStatus)
  const showEmployment =
    values.employmentStatus !== '' && EMPLOYMENT_WITH_DETAILS.includes(values.employmentStatus)

  const request = {
    name: omitEmpty({
      givenName: values.givenName,
      middleName: values.middleName,
      familyName: values.familyName,
      suffix: values.suffix,
    }),
    dateOfBirth: usDateToIso(values.dateOfBirth),
    ssn: values.ssn,
    email: values.email,
    // Same shape as the contract example and the Angular form: "+1 (512) 555-0198".
    phone: values.phone === '' ? undefined : `+1 ${values.phone}`,
    address: omitEmpty({
      street: values.street,
      unit: values.unit,
      city: values.city,
      state: values.state,
      zip: values.zip,
      livingSince: yearsMonthsToIsoDate(values.livingYears, values.livingMonths, today),
    }),
    housing: omitEmpty({
      status: values.housingStatus,
      monthlyPayment: showPayment ? parseMoney(values.monthlyPayment) : undefined,
    }),
    employment: omitEmpty({
      status: values.employmentStatus,
      employerName: showEmployment ? values.employerName : undefined,
      jobTitle: showEmployment ? values.jobTitle : undefined,
      startDate: showEmployment
        ? yearsMonthsToIsoDate(values.workingYears, values.workingMonths, today)
        : undefined,
    }),
    grossAnnualIncome: parseMoney(values.grossAnnualIncome),
    governmentId: omitEmpty({
      type: values.idType,
      number: values.idNumber,
      issuingAuthority: values.idIssuingAuthority,
      expirationDate: usDateToIso(values.idExpirationDate),
    }),
    creditInquiryConsent: values.consent,
  }

  // Required fields left blank stay out of the payload so the API reports field.required.
  return omitEmpty(request) as unknown as CreateCustomerRequest
}
