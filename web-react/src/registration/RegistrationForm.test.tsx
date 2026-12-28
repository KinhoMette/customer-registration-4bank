import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import RegistrationForm from './RegistrationForm'
import { yearsMonthsToIsoDate, maskDate, maskMoney, maskPhone, maskSsn, usDateToIso } from './format'

const TODAY = new Date(2025, 5, 15) // 06/15/2025 local

function setup() {
  const onSubmit = vi.fn().mockResolvedValue({ kind: 'success', status: 201, data: {} })
  const user = userEvent.setup()
  render(<RegistrationForm submit={onSubmit} now={() => TODAY} />)
  return { onSubmit, user }
}

describe('RegistrationForm labels and structure', () => {
  it('shows the sections in design order', () => {
    setup()
    const legends = Array.from(document.querySelectorAll('form > fieldset > legend')).map((l) => l.textContent)
    expect(legends).toEqual([
      'Personal',
      'Contact',
      'Residential address',
      'Housing',
      'Employment',
      'Government ID',
      'Consent',
    ])
  })

  it.each([
    'Given name',
    'Middle name (optional)',
    'Family name',
    'Suffix (optional)',
    'Date of birth',
    'Social Security number',
    'Email',
    'Phone',
    'Street address',
    'Apartment or unit (optional)',
    'City',
    'State',
    'ZIP code',
    'Gross annual income',
    'ID type',
    'ID number',
    'Issuing state or country',
    'Expiration date',
  ])('has a labeled field "%s"', (label) => {
    setup()
    expect(screen.getByLabelText(label)).toBeInTheDocument()
  })

  it('shows enum display names from the design', () => {
    setup()
    for (const name of [
      'Own, with mortgage',
      'Own, no mortgage',
      'Rent',
      'Living with family',
      'Other',
      'Employed full-time',
      'Employed part-time',
      'Self-employed',
      'Retired',
      'Student',
      'Military',
      'Homemaker',
      'Unemployed',
    ]) {
      expect(screen.getByRole('radio', { name })).toBeInTheDocument()
    }
    const idType = screen.getByLabelText('ID type')
    const options = within(idType).getAllByRole('option').map((o) => o.textContent)
    expect(options).toEqual([
      'Select',
      "Driver's license",
      'State ID card',
      'U.S. passport',
      'Foreign passport',
      'Permanent resident card',
      'Military ID',
    ])
  })

  it('groups radios and consent, and leaves consent unchecked', () => {
    setup()
    expect(screen.getByRole('group', { name: 'Housing status' })).toBeInTheDocument()
    expect(screen.getByRole('group', { name: 'Employment status' })).toBeInTheDocument()
    expect(screen.getByRole('group', { name: 'Consent' })).toBeInTheDocument()
    expect(screen.getByRole('checkbox')).not.toBeChecked()
  })

  it('turns autocomplete off for SSN and ID number', () => {
    setup()
    expect(screen.getByLabelText('Social Security number')).toHaveAttribute('autocomplete', 'off')
    expect(screen.getByLabelText('ID number')).toHaveAttribute('autocomplete', 'off')
  })
})

describe('RegistrationForm conditional fields', () => {
  it.each([
    ['Rent', true],
    ['Own, with mortgage', true],
    ['Other', true],
    ['Own, no mortgage', false],
    ['Living with family', false],
  ])('housing "%s" shows monthly payment: %s', async (label, shown) => {
    const { user } = setup()
    await user.click(screen.getByRole('radio', { name: label }))
    const field = screen.queryByLabelText('Monthly housing payment')
    expect(Boolean(field)).toBe(shown)
  })

  it.each([
    ['Employed full-time', true],
    ['Employed part-time', true],
    ['Self-employed', true],
    ['Military', true],
    ['Retired', false],
    ['Student', false],
    ['Homemaker', false],
    ['Unemployed', false],
  ])('employment "%s" shows employer fields: %s', async (label, shown) => {
    const { user } = setup()
    await user.click(screen.getByRole('radio', { name: label }))
    expect(Boolean(screen.queryByLabelText('Employer'))).toBe(shown)
    expect(Boolean(screen.queryByLabelText('Job title'))).toBe(shown)
    expect(Boolean(screen.queryByRole('group', { name: 'Working there since' }))).toBe(shown)
  })
})

describe('RegistrationForm masks and payload', () => {
  async function fillAll(user: ReturnType<typeof userEvent.setup>) {
    await user.type(screen.getByLabelText('Given name'), 'Michael')
    await user.type(screen.getByLabelText('Family name'), 'Davis')
    await user.type(screen.getByLabelText('Date of birth'), '05221988')
    await user.type(screen.getByLabelText('Social Security number'), '000000000')
    await user.type(screen.getByLabelText('Email'), 'michael.davis@example.com')
    await user.type(screen.getByLabelText('Phone'), '5125550198')
    await user.type(screen.getByLabelText('Street address'), '412 W 4th St')
    await user.type(screen.getByLabelText('City'), 'Austin')
    await user.selectOptions(screen.getByLabelText('State'), 'TX')
    await user.type(screen.getByLabelText('ZIP code'), '78701')
    const living = screen.getByRole('group', { name: 'Living here since' })
    await user.type(within(living).getByLabelText('Years'), '3')
    await user.type(within(living).getByLabelText('Months'), '6')
    await user.click(screen.getByRole('radio', { name: 'Rent' }))
    await user.type(screen.getByLabelText('Monthly housing payment'), '1850')
    await user.type(screen.getByLabelText('Gross annual income'), '115000')
    await user.selectOptions(screen.getByLabelText('ID type'), 'DRIVERS_LICENSE')
    await user.type(screen.getByLabelText('ID number'), '00000000')
    await user.type(screen.getByLabelText('Issuing state or country'), 'tx')
    await user.type(screen.getByLabelText('Expiration date'), '05012029')
    await user.click(screen.getByRole('checkbox'))
  }

  it('applies masks while typing', async () => {
    const { user } = setup()
    await fillAll(user)
    expect(screen.getByLabelText('Date of birth')).toHaveValue('05/22/1988')
    expect(screen.getByLabelText('Social Security number')).toHaveValue('000-00-0000')
    expect(screen.getByLabelText('Phone')).toHaveValue('(512) 555-0198')
    expect(screen.getByLabelText('Gross annual income')).toHaveValue('115,000')
    expect(screen.getByLabelText('Issuing state or country')).toHaveValue('TX')
  }, 30000)

  it('sends ISO dates, converted durations, numbers, and omits hidden and empty fields', async () => {
    const { user, onSubmit } = setup()
    await fillAll(user)
    // Fill employer fields, then switch to a status that hides them.
    await user.click(screen.getByRole('radio', { name: 'Employed full-time' }))
    await user.type(screen.getByLabelText('Employer'), 'Example Corp')
    await user.type(screen.getByLabelText('Job title'), 'Analyst')
    await user.click(screen.getByRole('radio', { name: 'Retired' }))
    // Switch housing to a status that hides the payment.
    await user.click(screen.getByRole('radio', { name: 'Own, no mortgage' }))
    await user.click(screen.getByRole('button', { name: 'Submit' }))

    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1))
    expect(onSubmit.mock.calls[0][0]).toEqual({
      name: { givenName: 'Michael', familyName: 'Davis' },
      dateOfBirth: '1988-05-22',
      ssn: '000-00-0000',
      email: 'michael.davis@example.com',
      phone: '+1 (512) 555-0198',
      address: {
        street: '412 W 4th St',
        city: 'Austin',
        state: 'TX',
        zip: '78701',
        livingSince: '2021-12-15',
      },
      housing: { status: 'OWN_FREE_AND_CLEAR' },
      employment: { status: 'RETIRED' },
      grossAnnualIncome: 115000,
      governmentId: {
        type: 'DRIVERS_LICENSE',
        number: '00000000',
        issuingAuthority: 'TX',
        expirationDate: '2029-05-01',
      },
      creditInquiryConsent: true,
    })
  }, 30000)

  it('sends employer fields and a numeric payment when they are shown', async () => {
    const { user, onSubmit } = setup()
    await user.click(screen.getByRole('radio', { name: 'Rent' }))
    await user.type(screen.getByLabelText('Monthly housing payment'), '1,850.50')
    await user.click(screen.getByRole('radio', { name: 'Employed full-time' }))
    await user.type(screen.getByLabelText('Employer'), 'Example Corp')
    await user.type(screen.getByLabelText('Job title'), 'Analyst')
    const working = screen.getByRole('group', { name: 'Working there since' })
    await user.type(within(working).getByLabelText('Years'), '4')
    await user.click(screen.getByRole('button', { name: 'Submit' }))

    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1))
    const payload = onSubmit.mock.calls[0][0]
    expect(payload.housing).toEqual({ status: 'RENT', monthlyPayment: 1850.5 })
    expect(payload.employment).toEqual({
      status: 'EMPLOYED_FULL_TIME',
      employerName: 'Example Corp',
      jobTitle: 'Analyst',
      startDate: '2021-06-15',
    })
  }, 30000)

  it('does not block submit when the form is empty', async () => {
    const { user, onSubmit } = setup()
    await user.click(screen.getByRole('button', { name: 'Submit' }))
    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1))
    expect(onSubmit.mock.calls[0][0]).toEqual({ name: {}, address: {}, housing: {}, employment: {}, governmentId: {}, creditInquiryConsent: false })
  })
})

describe('format helpers', () => {
  it('converts MM/DD/YYYY to ISO and leaves incomplete values alone', () => {
    expect(usDateToIso('05/22/1988')).toBe('1988-05-22')
    expect(usDateToIso('05/22')).toBe('05/22')
  })

  it('masks date, SSN, phone, and money', () => {
    expect(maskDate('0522')).toBe('05/22')
    expect(maskSsn('1234567')).toBe('123-45-67')
    expect(maskPhone('+1 512 555 0198')).toBe('(512) 555-0198')
    expect(maskMoney('1234567.891')).toBe('1,234,567.89')
  })

  it('subtracts years then months and clamps the day', () => {
    expect(yearsMonthsToIsoDate('3', '6', new Date(2025, 5, 15))).toBe('2021-12-15')
    expect(yearsMonthsToIsoDate('', '', TODAY)).toBeUndefined()
    expect(yearsMonthsToIsoDate('0', '0', TODAY)).toBe('2025-06-15')
    expect(yearsMonthsToIsoDate('1', '', new Date(2024, 1, 29))).toBe('2023-02-28')
    expect(yearsMonthsToIsoDate('', '1', new Date(2025, 2, 31))).toBe('2025-02-28')
    expect(yearsMonthsToIsoDate('', '14', new Date(2025, 0, 10))).toBe('2023-11-10')
  })
})
