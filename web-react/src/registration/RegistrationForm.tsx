import {
  createContext,
  useContext,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
  type FocusEvent,
  type FormEvent,
  type MouseEvent,
} from 'react'
import {
  createCustomer,
  type ApiResult,
  type CreateCustomerRequest,
  type CustomerResponse,
  type FieldError,
} from '../api/customerApi'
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
import ReviewStep from './ReviewStep'
import Stepper from './Stepper'
import { REVIEW_STEP, STEP_TITLES, stepForField } from './steps'
import { messageForField, VALIDATED_FIELDS } from './validation/fieldValidation'
import './registration.css'

export interface RegistrationFormProps {
  /** Sends the request. Defaults to the typed API client; tests stub it. */
  submit?: (request: CreateCustomerRequest) => Promise<ApiResult<CustomerResponse>>
  /** Called with the created customer after a 201. */
  onSuccess?: (customer: CustomerResponse) => void
  /** Clock for the years-and-months conversion. Defaults to the browser's local date. */
  now?: () => Date
}

const FieldErrorsContext = createContext<Record<string, string[]>>({})

function useFieldErrors(field: string | undefined): string[] {
  const all = useContext(FieldErrorsContext)
  return field ? (all[field] ?? []) : []
}

/** `blur` marks a field as visited (its UI rule then runs). `change` drops the API error of that field. */
interface FieldEvents {
  blur: (field: string) => void
  change: (field: string) => void
}

const FieldEventsContext = createContext<FieldEvents>({ blur: () => {}, change: () => {} })

/** True when focus moved to something outside the group (or nowhere). */
function leftGroup(event: FocusEvent<HTMLElement>): boolean {
  return !event.currentTarget.contains(event.relatedTarget as Node | null)
}

function FieldErrors({ id, messages }: { id: string; messages: string[] }) {
  if (messages.length === 0) return null
  return (
    <div id={id} className="error-message">
      {messages.map((m, i) => (
        <p key={i}>
          <span className="visually-hidden">Error: </span>
          {m}
        </p>
      ))}
    </div>
  )
}

interface TextFieldProps {
  field?: string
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
  /** False when a parent group judges the blur (duration fields). */
  trackBlur?: boolean
}

function TextField({
  field,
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
  trackBlur = true,
}: TextFieldProps) {
  const id = useId()
  const hintId = `${id}-hint`
  const errorId = `${id}-error`
  const errors = useFieldErrors(field)
  const events = useContext(FieldEventsContext)
  const describedBy = [hint ? hintId : '', errors.length ? errorId : ''].filter(Boolean).join(' ')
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
          onChange={(e) => {
            onChange(e.target.value)
            if (field) events.change(field)
          }}
          onBlur={() => {
            if (field && trackBlur) events.blur(field)
          }}
          autoComplete={autoComplete ?? 'off'}
          inputMode={inputMode}
          maxLength={maxLength}
          aria-describedby={describedBy || undefined}
          aria-invalid={errors.length ? true : undefined}
          data-field={field}
        />
      </div>
      <FieldErrors id={errorId} messages={errors} />
    </div>
  )
}

interface SelectFieldProps {
  field?: string
  label: string
  value: string
  options: Option<string>[]
  onChange: (value: string) => void
  autoComplete?: string
}

function SelectField({ field, label, value, options, onChange, autoComplete }: SelectFieldProps) {
  const id = useId()
  const errorId = `${id}-error`
  const errors = useFieldErrors(field)
  const events = useContext(FieldEventsContext)
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <select
        id={id}
        value={value}
        onChange={(e) => {
          onChange(e.target.value)
          if (field) events.change(field)
        }}
        onBlur={() => {
          if (field) events.blur(field)
        }}
        autoComplete={autoComplete ?? 'off'}
        aria-describedby={errors.length ? errorId : undefined}
        aria-invalid={errors.length ? true : undefined}
        data-field={field}
      >
        <option value="">Select</option>
        {options.map((o) => (
          <option key={o.value} value={o.value}>
            {o.label}
          </option>
        ))}
      </select>
      <FieldErrors id={errorId} messages={errors} />
    </div>
  )
}

interface RadioGroupProps {
  field?: string
  legend: string
  name: string
  value: string
  options: Option<string>[]
  onChange: (value: string) => void
}

function RadioGroup({ field, legend, name, value, options, onChange }: RadioGroupProps) {
  const id = useId()
  const errors = useFieldErrors(field)
  const events = useContext(FieldEventsContext)
  return (
    <fieldset
      className="radio-group"
      aria-describedby={errors.length ? id : undefined}
      onBlur={(e) => {
        if (field && leftGroup(e)) events.blur(field)
      }}
    >
      <legend>{legend}</legend>
      <FieldErrors id={id} messages={errors} />
      {options.map((o, index) => (
        <label key={o.value} className="radio">
          <input
            type="radio"
            name={name}
            value={o.value}
            checked={value === o.value}
            onChange={() => {
              onChange(o.value)
              if (field) events.change(field)
            }}
            data-field={index === 0 ? field : undefined}
            aria-invalid={errors.length ? true : undefined}
          />
          {o.label}
        </label>
      ))}
    </fieldset>
  )
}

interface DurationFieldProps {
  field?: string
  legend: string
  years: string
  months: string
  onYears: (value: string) => void
  onMonths: (value: string) => void
}

function DurationField({ field, legend, years, months, onYears, onMonths }: DurationFieldProps) {
  const events = useContext(FieldEventsContext)
  // Years and Months are one value: it is judged when focus leaves both, not between them.
  return (
    <fieldset
      className="duration"
      onBlur={(e) => {
        if (field && leftGroup(e)) events.blur(field)
      }}
    >
      <legend>{legend}</legend>
      <TextField
        field={field}
        label="Years"
        value={years}
        onChange={(v) => onYears(maskCount(v))}
        inputMode="numeric"
        trackBlur={false}
      />
      <TextField
        label="Months"
        value={months}
        onChange={(v) => {
          onMonths(maskCount(v))
          if (field) events.change(field)
        }}
        inputMode="numeric"
      />
    </fieldset>
  )
}

const ALWAYS_SHOWN_FIELDS = [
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
  'employment.status',
  'grossAnnualIncome',
  'governmentId.type',
  'governmentId.number',
  'governmentId.issuingAuthority',
  'governmentId.expirationDate',
  'creditInquiryConsent',
]

const MESSAGE_DUPLICATE = 'A customer with this Social Security number is already registered.'
const MESSAGE_NETWORK = 'We could not reach the server. Your entries were kept. Please try again.'
const MESSAGE_GENERIC = 'Something went wrong and the registration was not saved. Please try again.'

export default function RegistrationForm({
  submit = createCustomer,
  onSuccess,
  now = () => new Date(),
}: RegistrationFormProps) {
  // All values live here, so they survive step changes. Only the current step is rendered.
  const [values, setValues] = useState<FormValues>(EMPTY_VALUES)
  const [step, setStep] = useState(0)
  // Errors from the API, by field. They replace the UI error of the same field until it changes.
  const [apiErrors, setApiErrors] = useState<Record<string, string[]>>({})
  // Fields the user has left at least once. Only these show UI errors (feedback only, never blocking).
  const [visited, setVisited] = useState<ReadonlySet<string>>(new Set())
  const [summary, setSummary] = useState<string[]>([])
  const [announcement, setAnnouncement] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [focusTick, setFocusTick] = useState(0)
  const pendingFocus = useRef<'heading' | 'error'>('heading')
  const inFlight = useRef(false)
  const formRef = useRef<HTMLFormElement>(null)
  const summaryRef = useRef<HTMLDivElement>(null)
  const headingRef = useRef<HTMLHeadingElement>(null)
  const set =
    <K extends keyof FormValues>(key: K) =>
    (value: FormValues[K]) =>
      setValues((current) => ({ ...current, [key]: value }))

  const showPayment = values.housingStatus !== '' && HOUSING_WITH_PAYMENT.includes(values.housingStatus)
  const showEmployment =
    values.employmentStatus !== '' && EMPLOYMENT_WITH_DETAILS.includes(values.employmentStatus)

  // Visited fields are re-judged on every change, so an error clears as soon as the value is valid.
  // The date part of `now` is the clock for the rules, like for the years-and-months conversion.
  const todayKey = now().toDateString()
  const uiErrors = useMemo(() => {
    const result: Record<string, string[]> = {}
    for (const field of VALIDATED_FIELDS) {
      if (!visited.has(field)) continue
      const message = messageForField(field, values, now())
      if (message) result[field] = [message]
    }
    return result
    // `now` is a prop that may change identity every render, so the memo is keyed on its date.
  }, [values, visited, todayKey])

  // API errors win over UI errors on the same field.
  const fieldErrors = useMemo(() => ({ ...uiErrors, ...apiErrors }), [uiErrors, apiErrors])

  const fieldEvents = useMemo<FieldEvents>(
    () => ({
      blur: (field) => setVisited((current) => (current.has(field) ? current : new Set(current).add(field))),
      change: (field) =>
        setApiErrors((current) => {
          if (!(field in current)) return current
          const { [field]: _removed, ...rest } = current
          return rest
        }),
    }),
    [],
  )

  // Steps holding a field with an error, for the stepper marker.
  const stepsWithErrors = useMemo(() => {
    const steps = new Set<number>()
    for (const field of Object.keys(fieldErrors)) {
      const index = stepForField(field)
      if (index !== undefined) steps.add(index)
    }
    return steps
  }, [fieldErrors])

  // After a step change focus goes to the step heading. After API errors it goes to the
  // first errored field of the step, or to the summary when no field is shown.
  useEffect(() => {
    if (focusTick === 0) return
    if (pendingFocus.current === 'heading') {
      headingRef.current?.focus()
      return
    }
    // Only fields with an API error take focus, not fields that merely failed a UI check.
    const firstInvalid = [
      ...(formRef.current?.querySelectorAll<HTMLElement>('[data-field][aria-invalid="true"]') ?? []),
    ].find((el) => (el.dataset.field ?? '') in apiErrors)
    if (firstInvalid) firstInvalid.focus()
    else summaryRef.current?.focus()
  }, [focusTick])

  // Back and Next keep the focus where it is on mouse down, so an error that appears under the
  // field cannot move the button before the click lands. The click then leaves the field (which
  // validates it) and changes step.
  function navButton(target: number) {
    return {
      onMouseDown: (e: MouseEvent<HTMLButtonElement>) => e.preventDefault(),
      onClick: () => {
        if (document.activeElement instanceof HTMLElement && formRef.current?.contains(document.activeElement)) {
          document.activeElement.blur()
        }
        goTo(target)
      },
    }
  }

  // Back, Next, and Edit never validate or block: the API decides.
  function goTo(next: number) {
    pendingFocus.current = 'heading'
    setStep(next)
    setAnnouncement(`Step ${next + 1} of ${STEP_TITLES.length}: ${STEP_TITLES[next]}`)
    setFocusTick((n) => n + 1)
  }

  function applyErrors(errors: FieldError[], extra: string[]) {
    const shown = new Set(ALWAYS_SHOWN_FIELDS)
    if (showPayment) shown.add('housing.monthlyPayment')
    if (showEmployment) {
      shown.add('employment.employerName')
      shown.add('employment.jobTitle')
      shown.add('employment.startDate')
    }
    const matched: Record<string, string[]> = {}
    const unmatched = [...extra]
    for (const error of errors) {
      if (shown.has(error.field)) (matched[error.field] ??= []).push(error.message)
      else unmatched.push(error.message)
    }
    setApiErrors(matched)
    setSummary(unmatched)
    const steps = Object.keys(matched).map((f) => stepForField(f) ?? REVIEW_STEP)
    setStep(steps.length > 0 ? Math.min(...steps) : REVIEW_STEP)
    const count = Object.values(matched).reduce((n, list) => n + list.length, 0) + unmatched.length
    setAnnouncement(
      count === 1 ? '1 error. Please review the form.' : `${count} errors. Please review the form.`,
    )
    pendingFocus.current = 'error'
    setFocusTick((n) => n + 1)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    // Enter inside a field on an earlier step moves on instead of submitting.
    if (step !== REVIEW_STEP) {
      goTo(step + 1)
      return
    }
    if (inFlight.current) return
    inFlight.current = true
    setSubmitting(true)
    setApiErrors({})
    setSummary([])
    setAnnouncement('Submitting.')
    try {
      const result = await submit(buildRequest(values, now()))
      if (result.kind === 'success') {
        setAnnouncement('Registration complete.')
        onSuccess?.(result.data)
      } else if (result.kind === 'validation') {
        applyErrors(result.problem.errors, [])
      } else if (result.kind === 'network') {
        applyErrors([], [MESSAGE_NETWORK])
      } else if (result.status === 409) {
        applyErrors([], [MESSAGE_DUPLICATE])
      } else {
        const trace = result.problem?.traceId
        applyErrors([], [trace ? `${MESSAGE_GENERIC} Reference: ${trace}` : MESSAGE_GENERIC])
      }
    } catch {
      applyErrors([], [MESSAGE_NETWORK])
    } finally {
      inFlight.current = false
      setSubmitting(false)
    }
  }

  const heading = (title: string) => (
    <legend>
      <h2 ref={headingRef} tabIndex={-1} className="step-heading">
        {title}
      </h2>
    </legend>
  )

  return (
    <form ref={formRef} onSubmit={handleSubmit} noValidate aria-label="Customer registration" className="wizard">
      <Stepper step={step} stepsWithErrors={stepsWithErrors} />
      <div role="status" aria-live="polite" className="visually-hidden">
        {announcement}
      </div>
      {summary.length > 0 ? (
        <div ref={summaryRef} tabIndex={-1} role="group" aria-labelledby="error-summary-title" className="error-summary">
          <h2 id="error-summary-title">There is a problem</h2>
          <ul>
            {summary.map((m, i) => (
              <li key={i}>{m}</li>
            ))}
          </ul>
        </div>
      ) : null}
      <FieldEventsContext.Provider value={fieldEvents}>
      <FieldErrorsContext.Provider value={fieldErrors}>
        {step === 0 ? (
          <fieldset key="personal" className="step">
            {heading('Personal')}
            <TextField field="name.givenName" label="Given name" value={values.givenName} onChange={set('givenName')} autoComplete="given-name" />
            <TextField field="name.middleName" label="Middle name" optional value={values.middleName} onChange={set('middleName')} autoComplete="additional-name" />
            <TextField field="name.familyName" label="Family name" value={values.familyName} onChange={set('familyName')} autoComplete="family-name" />
            <TextField field="name.suffix" label="Suffix" optional value={values.suffix} onChange={set('suffix')} autoComplete="honorific-suffix" />
            <TextField
              field="dateOfBirth" label="Date of birth"
              hint="MM/DD/YYYY"
              value={values.dateOfBirth}
              onChange={(v) => set('dateOfBirth')(maskDate(v))}
              inputMode="numeric"
              autoComplete="bday"
            />
            <TextField
              field="ssn" label="Social Security number"
              hint="###-##-####"
              value={values.ssn}
              onChange={(v) => set('ssn')(maskSsn(v))}
              inputMode="numeric"
              autoComplete="off"
            />
          </fieldset>
        ) : null}

        {step === 1 ? (
          <fieldset key="contact" className="step">
            {heading('Contact')}
            <TextField field="email" label="Email" type="email" inputMode="email" value={values.email} onChange={set('email')} autoComplete="email" />
            <TextField
              field="phone" label="Phone"
              type="tel"
              hint="US number, for example (512) 555-0198"
              inputMode="tel"
              value={values.phone}
              onChange={(v) => set('phone')(maskPhone(v))}
              autoComplete="tel-national"
            />
          </fieldset>
        ) : null}

        {step === 2 ? (
          <fieldset key="address" className="step">
            {heading('Residential address')}
            <TextField field="address.street" label="Street address" value={values.street} onChange={set('street')} autoComplete="address-line1" />
            <TextField field="address.unit" label="Apartment or unit" optional value={values.unit} onChange={set('unit')} autoComplete="address-line2" />
            <TextField field="address.city" label="City" value={values.city} onChange={set('city')} autoComplete="address-level2" />
            <SelectField field="address.state" label="State" value={values.state} options={US_STATES} onChange={set('state')} autoComplete="address-level1" />
            <TextField
              field="address.zip" label="ZIP code"
              hint="5 digits or ZIP+4"
              value={values.zip}
              onChange={(v) => set('zip')(maskZip(v))}
              inputMode="numeric"
              autoComplete="postal-code"
            />
            <DurationField
              field="address.livingSince" legend="Living here since"
              years={values.livingYears}
              months={values.livingMonths}
              onYears={set('livingYears')}
              onMonths={set('livingMonths')}
            />
          </fieldset>
        ) : null}

        {step === 3 ? (
          <fieldset key="housing" className="step">
            {heading('Housing')}
            <RadioGroup
              field="housing.status" legend="Housing status"
              name="housingStatus"
              value={values.housingStatus}
              options={HOUSING_OPTIONS}
              onChange={(v) => set('housingStatus')(v as FormValues['housingStatus'])}
            />
            {showPayment ? (
              <TextField
                field="housing.monthlyPayment" label="Monthly housing payment"
                prefix="$"
                hint="US dollars"
                inputMode="decimal"
                value={values.monthlyPayment}
                onChange={(v) => set('monthlyPayment')(maskMoney(v))}
              />
            ) : null}
          </fieldset>
        ) : null}

        {step === 4 ? (
          <fieldset key="employment" className="step">
            {heading('Employment')}
            <RadioGroup
              field="employment.status" legend="Employment status"
              name="employmentStatus"
              value={values.employmentStatus}
              options={EMPLOYMENT_OPTIONS}
              onChange={(v) => set('employmentStatus')(v as FormValues['employmentStatus'])}
            />
            {showEmployment ? (
              <>
                <TextField field="employment.employerName" label="Employer" value={values.employerName} onChange={set('employerName')} autoComplete="organization" />
                <TextField field="employment.jobTitle" label="Job title" value={values.jobTitle} onChange={set('jobTitle')} autoComplete="organization-title" />
                <DurationField
                  field="employment.startDate"
                  legend="Working there since"
                  years={values.workingYears}
                  months={values.workingMonths}
                  onYears={set('workingYears')}
                  onMonths={set('workingMonths')}
                />
              </>
            ) : null}
            <TextField
              field="grossAnnualIncome" label="Gross annual income"
              prefix="$"
              hint="US dollars"
              inputMode="decimal"
              value={values.grossAnnualIncome}
              onChange={(v) => set('grossAnnualIncome')(maskMoney(v))}
            />
          </fieldset>
        ) : null}

        {step === 5 ? (
          <fieldset key="government-id" className="step">
            {heading('Government ID')}
            <SelectField
              field="governmentId.type" label="ID type"
              value={values.idType}
              options={ID_TYPE_OPTIONS}
              onChange={(v) => set('idType')(v as FormValues['idType'])}
            />
            <TextField field="governmentId.number" label="ID number" value={values.idNumber} onChange={set('idNumber')} autoComplete="off" />
            <TextField
              field="governmentId.issuingAuthority" label="Issuing state or country"
              hint="Two-letter code, for example TX or US"
              value={values.idIssuingAuthority}
              onChange={(v) => set('idIssuingAuthority')(maskAuthority(v))}
            />
            <TextField
              field="governmentId.expirationDate" label="Expiration date"
              hint="MM/DD/YYYY"
              value={values.idExpirationDate}
              onChange={(v) => set('idExpirationDate')(maskDate(v))}
              inputMode="numeric"
            />
          </fieldset>
        ) : null}

        {step === 6 ? (
          <fieldset key="consent" className="step">
            {heading('Consent')}
            <label className="checkbox">
              <input
                type="checkbox"
                checked={values.consent}
                onChange={(e) => {
                  set('consent')(e.target.checked)
                  fieldEvents.change('creditInquiryConsent')
                }}
                onBlur={() => fieldEvents.blur('creditInquiryConsent')}
                data-field="creditInquiryConsent"
                aria-describedby={fieldErrors.creditInquiryConsent ? 'consent-error' : undefined}
                aria-invalid={fieldErrors.creditInquiryConsent ? true : undefined}
              />
              {CONSENT_TEXT}
            </label>
            <FieldErrors id="consent-error" messages={fieldErrors.creditInquiryConsent ?? []} />
          </fieldset>
        ) : null}

        {step === REVIEW_STEP ? <ReviewStep ref={headingRef} values={values} onEdit={goTo} /> : null}
      </FieldErrorsContext.Provider>
      </FieldEventsContext.Provider>

      <div className="actions">
        {step > 0 ? (
          <button key="back" type="button" className="secondary" {...navButton(step - 1)}>
            Back
          </button>
        ) : (
          <span />
        )}
        {step < REVIEW_STEP ? (
          <button key="next" type="button" className="primary" {...navButton(step + 1)}>
            {step === REVIEW_STEP - 1 ? 'Review' : 'Next'}
          </button>
        ) : (
          <button key="submit" type="submit" className="primary" disabled={submitting}>
            {submitting ? 'Submitting...' : 'Submit application'}
          </button>
        )}
      </div>
    </form>
  )
}