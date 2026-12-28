import { useId, useState, type FormEvent } from 'react'
import type { CreateCustomerRequest } from '../api/customerApi'
import { buildRequest, EMPTY_VALUES, type FormValues } from './buildRequest'
import {
  maskAuthority,
  maskCount,
  maskDate,
  maskMoney,
  maskPhone,
  maskSsn,
  maskZip,
} from './format'
import {
  CONSENT_TEXT,
  EMPLOYMENT_OPTIONS,
  EMPLOYMENT_WITH_DETAILS,
  HOUSING_OPTIONS,
  HOUSING_WITH_PAYMENT,
  ID_TYPE_OPTIONS,
  US_STATES,
  type Option,
} from './options'
import './registration.css'

export interface RegistrationFormProps {
  /** Receives the request payload. Sending it to the API belongs to the submit task. */
  onSubmit?: (request: CreateCustomerRequest) => void
  /** Clock for the years-and-months conversion. Defaults to the browser's local date. */
  now?: () => Date
}

interface TextFieldProps {
  label: string
  value: string
  onChange: (value: string) => void
  optional?: boolean
  hint?: string
  autoComplete?: string
  inputMode?: 'text' | 'numeric' | 'decimal' | 'tel' | 'email'
  type?: 'text' | 'email' | 'tel'
  maxLength?: number
  prefix?: string
}

function TextField({
  label,
  value,
  onChange,
  optional,
  hint,
  autoComplete,
  inputMode,
  type = 'text',
  maxLength,
  prefix,
}: TextFieldProps) {
  const id = useId()
  const hintId = `${id}-hint`
  return (
    <div className="field">
      <label htmlFor={id}>
        {label}
        {optional ? <span className="optional"> (optional)</span> : null}
      </label>
      {hint ? (
        <span id={hintId} className="hint">
          {hint}
        </span>
      ) : null}
      <div className="input-row">
        {prefix ? <span aria-hidden="true">{prefix}</span> : null}
        <input
          id={id}
          type={type}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          autoComplete={autoComplete ?? 'off'}
          inputMode={inputMode}
          maxLength={maxLength}
          aria-describedby={hint ? hintId : undefined}
        />
      </div>
    </div>
  )
}

interface SelectFieldProps {
  label: string
  value: string
  options: Option<string>[]
  onChange: (value: string) => void
  autoComplete?: string
}

function SelectField({ label, value, options, onChange, autoComplete }: SelectFieldProps) {
  const id = useId()
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <select
        id={id}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        autoComplete={autoComplete ?? 'off'}
      >
        <option value="">Select</option>
        {options.map((o) => (
          <option key={o.value} value={o.value}>
            {o.label}
          </option>
        ))}
      </select>
    </div>
  )
}

interface RadioGroupProps {
  legend: string
  name: string
  value: string
  options: Option<string>[]
  onChange: (value: string) => void
}

function RadioGroup({ legend, name, value, options, onChange }: RadioGroupProps) {
  return (
    <fieldset className="radio-group">
      <legend>{legend}</legend>
      {options.map((o) => (
        <label key={o.value} className="radio">
          <input
            type="radio"
            name={name}
            value={o.value}
            checked={value === o.value}
            onChange={() => onChange(o.value)}
          />
          {o.label}
        </label>
      ))}
    </fieldset>
  )
}

interface DurationFieldProps {
  legend: string
  years: string
  months: string
  onYears: (value: string) => void
  onMonths: (value: string) => void
}

function DurationField({ legend, years, months, onYears, onMonths }: DurationFieldProps) {
  return (
    <fieldset className="duration">
      <legend>{legend}</legend>
      <TextField label="Years" value={years} onChange={(v) => onYears(maskCount(v))} inputMode="numeric" />
      <TextField label="Months" value={months} onChange={(v) => onMonths(maskCount(v))} inputMode="numeric" />
    </fieldset>
  )
}

export default function RegistrationForm({ onSubmit, now = () => new Date() }: RegistrationFormProps) {
  const [values, setValues] = useState<FormValues>(EMPTY_VALUES)
  const set =
    <K extends keyof FormValues>(key: K) =>
    (value: FormValues[K]) =>
      setValues((current) => ({ ...current, [key]: value }))

  const showPayment = values.housingStatus !== '' && HOUSING_WITH_PAYMENT.includes(values.housingStatus)
  const showEmployment =
    values.employmentStatus !== '' && EMPLOYMENT_WITH_DETAILS.includes(values.employmentStatus)

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onSubmit?.(buildRequest(values, now()))
  }

  return (
    <form onSubmit={handleSubmit} noValidate aria-label="Customer registration">
      <fieldset>
        <legend>Personal</legend>
        <TextField label="Given name" value={values.givenName} onChange={set('givenName')} autoComplete="given-name" />
        <TextField label="Middle name" optional value={values.middleName} onChange={set('middleName')} autoComplete="additional-name" />
        <TextField label="Family name" value={values.familyName} onChange={set('familyName')} autoComplete="family-name" />
        <TextField label="Suffix" optional value={values.suffix} onChange={set('suffix')} autoComplete="honorific-suffix" />
        <TextField
          label="Date of birth"
          hint="MM/DD/YYYY"
          value={values.dateOfBirth}
          onChange={(v) => set('dateOfBirth')(maskDate(v))}
          inputMode="numeric"
          autoComplete="bday"
        />
        <TextField
          label="Social Security number"
          hint="###-##-####"
          value={values.ssn}
          onChange={(v) => set('ssn')(maskSsn(v))}
          inputMode="numeric"
          autoComplete="off"
        />
      </fieldset>

      <fieldset>
        <legend>Contact</legend>
        <TextField label="Email" type="email" inputMode="email" value={values.email} onChange={set('email')} autoComplete="email" />
        <TextField
          label="Phone"
          type="tel"
          hint="US number, for example (512) 555-0198"
          inputMode="tel"
          value={values.phone}
          onChange={(v) => set('phone')(maskPhone(v))}
          autoComplete="tel-national"
        />
      </fieldset>

      <fieldset>
        <legend>Residential address</legend>
        <TextField label="Street address" value={values.street} onChange={set('street')} autoComplete="address-line1" />
        <TextField label="Apartment or unit" optional value={values.unit} onChange={set('unit')} autoComplete="address-line2" />
        <TextField label="City" value={values.city} onChange={set('city')} autoComplete="address-level2" />
        <SelectField label="State" value={values.state} options={US_STATES} onChange={set('state')} autoComplete="address-level1" />
        <TextField
          label="ZIP code"
          hint="5 digits or ZIP+4"
          value={values.zip}
          onChange={(v) => set('zip')(maskZip(v))}
          inputMode="numeric"
          autoComplete="postal-code"
        />
        <DurationField
          legend="Living here since"
          years={values.livingYears}
          months={values.livingMonths}
          onYears={set('livingYears')}
          onMonths={set('livingMonths')}
        />
      </fieldset>

      <fieldset>
        <legend>Housing</legend>
        <RadioGroup
          legend="Housing status"
          name="housingStatus"
          value={values.housingStatus}
          options={HOUSING_OPTIONS}
          onChange={(v) => set('housingStatus')(v as FormValues['housingStatus'])}
        />
        {showPayment ? (
          <TextField
            label="Monthly housing payment"
            prefix="$"
            hint="US dollars"
            inputMode="decimal"
            value={values.monthlyPayment}
            onChange={(v) => set('monthlyPayment')(maskMoney(v))}
          />
        ) : null}
      </fieldset>

      <fieldset>
        <legend>Employment</legend>
        <RadioGroup
          legend="Employment status"
          name="employmentStatus"
          value={values.employmentStatus}
          options={EMPLOYMENT_OPTIONS}
          onChange={(v) => set('employmentStatus')(v as FormValues['employmentStatus'])}
        />
        {showEmployment ? (
          <>
            <TextField label="Employer" value={values.employerName} onChange={set('employerName')} autoComplete="organization" />
            <TextField label="Job title" value={values.jobTitle} onChange={set('jobTitle')} autoComplete="organization-title" />
            <DurationField
              legend="Working there since"
              years={values.workingYears}
              months={values.workingMonths}
              onYears={set('workingYears')}
              onMonths={set('workingMonths')}
            />
          </>
        ) : null}
        <TextField
          label="Gross annual income"
          prefix="$"
          hint="US dollars"
          inputMode="decimal"
          value={values.grossAnnualIncome}
          onChange={(v) => set('grossAnnualIncome')(maskMoney(v))}
        />
      </fieldset>

      <fieldset>
        <legend>Government ID</legend>
        <SelectField
          label="ID type"
          value={values.idType}
          options={ID_TYPE_OPTIONS}
          onChange={(v) => set('idType')(v as FormValues['idType'])}
        />
        <TextField label="ID number" value={values.idNumber} onChange={set('idNumber')} autoComplete="off" />
        <TextField
          label="Issuing state or country"
          hint="Two-letter code, for example TX or US"
          value={values.idIssuingAuthority}
          onChange={(v) => set('idIssuingAuthority')(maskAuthority(v))}
        />
        <TextField
          label="Expiration date"
          hint="MM/DD/YYYY"
          value={values.idExpirationDate}
          onChange={(v) => set('idExpirationDate')(maskDate(v))}
          inputMode="numeric"
        />
      </fieldset>

      <fieldset>
        <legend>Consent</legend>
        <label className="checkbox">
          <input
            type="checkbox"
            checked={values.consent}
            onChange={(e) => set('consent')(e.target.checked)}
          />
          {CONSENT_TEXT}
        </label>
      </fieldset>

      <button type="submit">Submit</button>
    </form>
  )
}
