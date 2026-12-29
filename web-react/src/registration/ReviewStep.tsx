import { forwardRef } from 'react'
import {
  EMPLOYMENT_OPTIONS,
  EMPLOYMENT_WITH_DETAILS,
  HOUSING_OPTIONS,
  HOUSING_WITH_PAYMENT,
  ID_TYPE_OPTIONS,
  US_STATES,
  type Option,
} from './options'
import type { FormValues } from './buildRequest'
import { STEP_TITLES } from './steps'

const NOT_PROVIDED = 'Not provided'

/** SSN is shown as ***-**-1234 only when complete; otherwise fully masked. */
export function maskSsnForReview(ssn: string): string {
  const digits = ssn.replace(/\D/g, '')
  return digits.length === 9 ? `***-**-${digits.slice(-4)}` : '***-**-****'
}

/** Only the last 4 characters are shown. */
export function maskIdNumberForReview(value: string): string {
  const text = value.trim()
  return text.length > 4 ? `${'*'.repeat(text.length - 4)}${text.slice(-4)}` : '*'.repeat(text.length)
}

function label<T extends string>(options: Option<T>[], value: string): string {
  return options.find((o) => o.value === value)?.label ?? value
}

function duration(years: string, months: string): string {
  const parts: string[] = []
  if (years !== '') parts.push(`${years} ${years === '1' ? 'year' : 'years'}`)
  if (months !== '') parts.push(`${months} ${months === '1' ? 'month' : 'months'}`)
  return parts.join(', ')
}

type Row = [string, string]

function sectionRows(v: FormValues): Row[][] {
  const showPayment = v.housingStatus !== '' && HOUSING_WITH_PAYMENT.includes(v.housingStatus)
  const showEmployment = v.employmentStatus !== '' && EMPLOYMENT_WITH_DETAILS.includes(v.employmentStatus)
  return [
    [
      ['Given name', v.givenName],
      ['Middle name', v.middleName],
      ['Family name', v.familyName],
      ['Suffix', v.suffix],
      ['Date of birth', v.dateOfBirth],
      ['Social Security number', v.ssn === '' ? '' : maskSsnForReview(v.ssn)],
    ],
    [
      ['Email', v.email],
      ['Phone', v.phone],
    ],
    [
      ['Street address', v.street],
      ['Apartment or unit', v.unit],
      ['City', v.city],
      ['State', v.state === '' ? '' : label(US_STATES, v.state)],
      ['ZIP code', v.zip],
      ['Living here since', duration(v.livingYears, v.livingMonths)],
    ],
    [
      ['Housing status', label(HOUSING_OPTIONS, v.housingStatus)],
      ...(showPayment ? ([['Monthly housing payment', v.monthlyPayment === '' ? '' : `$${v.monthlyPayment}`]] as Row[]) : []),
    ],
    [
      ['Employment status', label(EMPLOYMENT_OPTIONS, v.employmentStatus)],
      ...(showEmployment
        ? ([
            ['Employer', v.employerName],
            ['Job title', v.jobTitle],
            ['Working there since', duration(v.workingYears, v.workingMonths)],
          ] as Row[])
        : []),
      ['Gross annual income', v.grossAnnualIncome === '' ? '' : `$${v.grossAnnualIncome}`],
    ],
    [
      ['ID type', label(ID_TYPE_OPTIONS, v.idType)],
      ['ID number', v.idNumber === '' ? '' : maskIdNumberForReview(v.idNumber)],
      ['Issuing state or country', v.idIssuingAuthority],
      ['Expiration date', v.idExpirationDate],
    ],
    [['Credit inquiry consent', v.consent ? 'Accepted' : 'Not accepted']],
  ]
}

interface ReviewStepProps {
  values: FormValues
  onEdit: (step: number) => void
}

/** Read-only summary of the entered values. SSN and ID number show the last 4 only. */
const ReviewStep = forwardRef<HTMLHeadingElement, ReviewStepProps>(function ReviewStep({ values, onEdit }, ref) {
  const sections = sectionRows(values)
  return (
    <section className="review" aria-labelledby="step-heading">
      <h2 id="step-heading" ref={ref} tabIndex={-1} className="step-heading">
        Review
      </h2>
      <p className="review-intro">Check your answers, then submit your application.</p>
      {sections.map((rows, index) => (
        <section key={STEP_TITLES[index]} className="review-card" aria-labelledby={`review-${index}`}>
          <div className="review-card-header">
            <h3 id={`review-${index}`}>{STEP_TITLES[index]}</h3>
            <button type="button" className="link-button" onClick={() => onEdit(index)} aria-label={`Edit ${STEP_TITLES[index]}`}>
              Edit
            </button>
          </div>
          <dl>
            {rows.map(([name, value]) => (
              <div key={name} className="review-row">
                <dt>{name}</dt>
                <dd>{value === '' ? <span className="not-provided">{NOT_PROVIDED}</span> : value}</dd>
              </div>
            ))}
          </dl>
        </section>
      ))}
    </section>
  )
})

export default ReviewStep
