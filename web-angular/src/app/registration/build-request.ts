import type { CreateCustomerRequest } from '../../api/customer-api';
import { dateToIso, moneyToNumber, phoneForRequest, yearsMonthsToIso } from './format';
import { EMPLOYMENT_WITH_EMPLOYER, HOUSING_WITH_PAYMENT } from './options';

/** Everything the applicant types, as text. Nothing here is validated. */
export interface RegistrationModel {
  givenName: string;
  middleName: string;
  familyName: string;
  suffix: string;
  dateOfBirth: string; // MM/DD/YYYY
  ssn: string; // ###-##-####
  email: string;
  phone: string; // (###) ###-####
  street: string;
  unit: string;
  city: string;
  state: string;
  zip: string;
  livingYears: string;
  livingMonths: string;
  housingStatus: string;
  monthlyPayment: string;
  employmentStatus: string;
  employerName: string;
  jobTitle: string;
  employedYears: string;
  employedMonths: string;
  grossAnnualIncome: string;
  idType: string;
  idNumber: string;
  idIssuingAuthority: string;
  idExpirationDate: string; // MM/DD/YYYY
  consent: boolean;
}

export function emptyModel(): RegistrationModel {
  return {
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
    employedYears: '',
    employedMonths: '',
    grossAnnualIncome: '',
    idType: '',
    idNumber: '',
    idIssuingAuthority: '',
    idExpirationDate: '',
    consent: false,
  };
}

/** Empty text means "not provided": the property is left out of the request. */
const text = (value: string): string | undefined => (value === '' ? undefined : value);
const date = (value: string): string | undefined => text(dateToIso(value));
const money = (value: string): number | undefined => moneyToNumber(value) ?? undefined;

/**
 * Maps the form to the API payload. Format conversions only: values are not
 * checked, and fields hidden by the current housing or employment choice are
 * not sent. The API decides what is valid.
 */
export function buildRequest(m: RegistrationModel, today: Date): CreateCustomerRequest {
  const showPayment = HOUSING_WITH_PAYMENT.includes(m.housingStatus);
  const showEmployer = EMPLOYMENT_WITH_EMPLOYER.includes(m.employmentStatus);

  const request = {
    name: {
      givenName: text(m.givenName),
      middleName: text(m.middleName),
      familyName: text(m.familyName),
      suffix: text(m.suffix),
    },
    dateOfBirth: date(m.dateOfBirth),
    ssn: text(m.ssn),
    email: text(m.email),
    phone: text(phoneForRequest(m.phone)),
    address: {
      street: text(m.street),
      unit: text(m.unit),
      city: text(m.city),
      state: text(m.state),
      zip: text(m.zip),
      livingSince: text(yearsMonthsToIso(m.livingYears, m.livingMonths, today)),
    },
    housing: {
      status: text(m.housingStatus),
      monthlyPayment: showPayment ? money(m.monthlyPayment) : undefined,
    },
    employment: {
      status: text(m.employmentStatus),
      employerName: showEmployer ? text(m.employerName) : undefined,
      jobTitle: showEmployer ? text(m.jobTitle) : undefined,
      startDate: showEmployer
        ? text(yearsMonthsToIso(m.employedYears, m.employedMonths, today))
        : undefined,
    },
    grossAnnualIncome: money(m.grossAnnualIncome),
    governmentId: {
      type: text(m.idType),
      number: text(m.idNumber),
      issuingAuthority: text(m.idIssuingAuthority),
      expirationDate: date(m.idExpirationDate),
    },
    creditInquiryConsent: m.consent,
  };

  // Properties set to undefined are dropped by JSON.stringify. The cast is needed
  // because an unfilled form does not match the contract types, by design.
  return request as unknown as CreateCustomerRequest;
}
