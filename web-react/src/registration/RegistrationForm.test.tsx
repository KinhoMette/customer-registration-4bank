import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { goToStep, next, toReview } from '../test-helpers'
import RegistrationForm from './RegistrationForm'
import { yearsMonthsToIsoDate, maskDate, maskMoney, maskPhone, maskSsn, usDateToIso } from './format'
import { maskIdNumberForReview, maskSsnForReview } from './ReviewStep'

const TODAY = new Date(2025, 5, 15) // 06/15/2025 local

function setup() {
  const onSubmit = vi.fn().mockResolvedValue({ kind: 'success', status: 201, data: {} })
  const user = userEvent.setup()
  render(<RegistrationForm submit={onSubmit} now={() => TODAY} />)
  return { onSubmit, user }
}

const SUBMIT = { name: 'Submit application' }

describe('RegistrationForm steps', () => {
  it('shows one section per step in design order, then a review step', async () => {
    const { user } = setup()
    const titles: string[] = []
    for (let i = 0; i < 7; i++) {
      titles.push(document.querySelector('form > fieldset > legend')!.textContent!)
      expect(document.querySelectorAll('form > fieldset')).toHaveLength(1)
      await next(user)
    }
    expect(titles).toEqual([
      'Personal',
      'Contact',
      'Residential address',
      'Housing',
      'Employment',
      'Government ID',
      'Consent',
    ])
    expect(screen.getByRole('heading', { name: 'Review', level: 2 })).toBeInTheDocument()
    expect(screen.getByRole('button', SUBMIT)).toBeInTheDocument()
  })

  it('marks the current step, announces it, and moves focus to its heading', async () => {
    const { user } = setup()
    const current = () => document.querySelector('[aria-current="step"]')!.textContent
    expect(current()).toContain('Personal')
    expect(screen.getAllByText('Step 1 of 8').length).toBeGreaterThan(0)
    await next(user)
    expect(current()).toContain('Contact')
    expect(screen.getByRole('status')).toHaveTextContent('Step 2 of 8: Contact')
    expect(screen.getByRole('heading', { name: 'Contact' })).toHaveFocus()
    await user.click(screen.getByRole('button', { name: 'Back' }))
    expect(current()).toContain('Personal')
    expect(screen.getByRole('heading', { name: 'Personal' })).toHaveFocus()
  })

  it('has no Back on the first step and uses Review as the label of the last Next', async () => {
    const { user } = setup()
    expect(screen.queryByRole('button', { name: 'Back' })).not.toBeInTheDocument()
    await goToStep(user, 6)
    expect(screen.getByRole('button', { name: 'Review' })).toBeInTheDocument()
    expect(screen.queryByRole('button', SUBMIT)).not.toBeInTheDocument()
  })

  it('does not block Next or Back when the step is empty, and keeps values across steps', async () => {
    const { user } = setup()
    await user.type(screen.getByLabelText('Given name'), 'Michael')
    await goToStep(user, 2)
    await user.type(screen.getByLabelText('City'), 'Austin')
    await user.click(screen.getByRole('button', { name: 'Back' }))
    await user.click(screen.getByRole('button', { name: 'Back' }))
    expect(screen.getByLabelText('Given name')).toHaveValue('Michael')
    await goToStep(user, 2)
    expect(screen.getByLabelText('City')).toHaveValue('Austin')
  })
})

describe('RegistrationForm labels and structure', () => {
  it.each([
    [0, 'Given name'],
    [0, 'Middle name (optional)'],
    [0, 'Family name'],
    [0, 'Suffix (optional)'],
    [0, 'Date of birth'],
    [0, 'Social Security number'],
    [1, 'Email'],
    [1, 'Phone'],
    [2, 'Street address'],
    [2, 'Apartment or unit (optional)'],
    [2, 'City'],
    [2, 'State'],
    [2, 'ZIP code'],
    [4, 'Gross annual income'],
    [5, 'ID type'],
    [5, 'ID number'],
    [5, 'Issuing state or country'],
    [5, 'Expiration date'],
  ])('step %i has a labeled field "%s"', async (index, label) => {
    const { user } = setup()
    await goToStep(user, index)
    expect(screen.getByLabelText(label)).toBeInTheDocument()
  })

  it('shows enum display names from the design', async () => {
    const { user } = setup()
    await goToStep(user, 3)
    for (const name of ['Own, with mortgage', 'Own, no mortgage', 'Rent', 'Living with family', 'Other']) {
      expect(screen.getByRole('radio', { name })).toBeInTheDocument()
    }
    await next(user)
    for (const name of [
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
    await next(user)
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

  it('groups radios and consent, and leaves consent unchecked', async () => {
    const { user } = setup()
    await goToStep(user, 3)
    expect(screen.getByRole('group', { name: 'Housing status' })).toBeInTheDocument()
    await next(user)
    expect(screen.getByRole('group', { name: 'Employment status' })).toBeInTheDocument()
    await next(user, 2)
    expect(screen.getByRole('group', { name: 'Consent' })).toBeInTheDocument()
    expect(screen.getByRole('checkbox')).not.toBeChecked()
  })

  it('turns autocomplete off for SSN and ID number', async () => {
    const { user } = setup()
    expect(screen.getByLabelText('Social Security number')).toHaveAttribute('autocomplete', 'off')
    await goToStep(user, 5)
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
    await goToStep(user, 3)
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
    await goToStep(user, 4)
    await user.click(screen.getByRole('radio', { name: label }))
    expect(Boolean(screen.queryByLabelText('Employer'))).toBe(shown)
    expect(Boolean(screen.queryByLabelText('Job title'))).toBe(shown)
    expect(Boolean(screen.queryByRole('group', { name: 'Working there since' }))).toBe(shown)
  })
})

describe('RegistrationForm masks and payload', () => {
  /** Fills every step in order. Housing and employment first show conditional fields, then hide them. */
  async function fillAll(user: ReturnType<typeof userEvent.setup>, hideConditional: boolean) {
    await user.type(screen.getByLabelText('Given name'), 'Michael')
    await user.type(screen.getByLabelText('Family name'), 'Davis')
    await user.type(screen.getByLabelText('Date of birth'), '05221988')
    await user.type(screen.getByLabelText('Social Security number'), '000000000')
    await next(user)
    await user.type(screen.getByLabelText('Email'), 'michael.davis@example.com')
    await user.type(screen.getByLabelText('Phone'), '5125550198')
    await next(user)
    await user.type(screen.getByLabelText('Street address'), '412 W 4th St')
    await user.type(screen.getByLabelText('City'), 'Austin')
    await user.selectOptions(screen.getByLabelText('State'), 'TX')
    await user.type(screen.getByLabelText('ZIP code'), '78701')
    const living = screen.getByRole('group', { name: 'Living here since' })
    await user.type(within(living).getByLabelText('Years'), '3')
    await user.type(within(living).getByLabelText('Months'), '6')
    await next(user)
    await user.click(screen.getByRole('radio', { name: 'Rent' }))
    await user.type(screen.getByLabelText('Monthly housing payment'), '1850')
    if (hideConditional) await user.click(screen.getByRole('radio', { name: 'Own, no mortgage' }))
    await next(user)
    if (hideConditional) {
      await user.click(screen.getByRole('radio', { name: 'Employed full-time' }))
      await user.type(screen.getByLabelText('Employer'), 'Example Corp')
      await user.type(screen.getByLabelText('Job title'), 'Analyst')
      await user.click(screen.getByRole('radio', { name: 'Retired' }))
    }
    await user.type(screen.getByLabelText('Gross annual income'), '115000')
    await next(user)
    await user.selectOptions(screen.getByLabelText('ID type'), 'DRIVERS_LICENSE')
    await user.type(screen.getByLabelText('ID number'), '00000000')
    await user.type(screen.getByLabelText('Issuing state or country'), 'tx')
    await user.type(screen.getByLabelText('Expiration date'), '05012029')
    await next(user)
    await user.click(screen.getByRole('checkbox'))
    await next(user)
  }

  it('applies masks while typing', async () => {
    const { user } = setup()
    await user.type(screen.getByLabelText('Date of birth'), '05221988')
    await user.type(screen.getByLabelText('Social Security number'), '000000000')
    expect(screen.getByLabelText('Date of birth')).toHaveValue('05/22/1988')
    expect(screen.getByLabelText('Social Security number')).toHaveValue('000-00-0000')
    await next(user)
    await user.type(screen.getByLabelText('Phone'), '5125550198')
    expect(screen.getByLabelText('Phone')).toHaveValue('(512) 555-0198')
    await next(user, 3)
    await user.click(screen.getByRole('radio', { name: 'Employed part-time' }))
    await user.type(screen.getByLabelText('Gross annual income'), '115000')
    expect(screen.getByLabelText('Gross annual income')).toHaveValue('115,000')
    await next(user)
    await user.type(screen.getByLabelText('Issuing state or country'), 'tx')
    expect(screen.getByLabelText('Issuing state or country')).toHaveValue('TX')
  }, 30000)

  it('sends ISO dates, converted durations, numbers, and omits hidden and empty fields', async () => {
    const { user, onSubmit } = setup()
    await fillAll(user, true)
    await user.click(screen.getByRole('button', SUBMIT))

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
  }, 60000)

  it('sends employer fields and a numeric payment when they are shown', async () => {
    const { user, onSubmit } = setup()
    await goToStep(user, 3)
    await user.click(screen.getByRole('radio', { name: 'Rent' }))
    await user.type(screen.getByLabelText('Monthly housing payment'), '1,850.50')
    await next(user)
    await user.click(screen.getByRole('radio', { name: 'Employed full-time' }))
    await user.type(screen.getByLabelText('Employer'), 'Example Corp')
    await user.type(screen.getByLabelText('Job title'), 'Analyst')
    const working = screen.getByRole('group', { name: 'Working there since' })
    await user.type(within(working).getByLabelText('Years'), '4')
    await toReview(user)
    await user.click(screen.getByRole('button', SUBMIT))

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
    await toReview(user)
    await user.click(screen.getByRole('button', SUBMIT))
    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1))
    expect(onSubmit.mock.calls[0][0]).toEqual({ name: {}, address: {}, housing: {}, employment: {}, governmentId: {}, creditInquiryConsent: false })
  })

  it('does not submit when Enter is pressed in a field before the review step', async () => {
    const { user, onSubmit } = setup()
    await user.type(screen.getByLabelText('Given name'), 'Michael{Enter}')
    expect(onSubmit).not.toHaveBeenCalled()
    expect(screen.getByRole('heading', { name: 'Personal' })).toBeInTheDocument()
  })
})

describe('RegistrationForm review step', () => {
  it('shows a read-only summary with SSN and ID number masked to the last 4', async () => {
    const { user } = setup()
    await fillReviewValues(user)
    await toReview(user)
    expect(screen.getByText('***-**-6789')).toBeInTheDocument()
    expect(screen.getByText('*****4321')).toBeInTheDocument()
    expect(screen.queryByText('123-45-6789')).not.toBeInTheDocument()
    expect(screen.queryByText('987654321')).not.toBeInTheDocument()
    expect(screen.getByText('Michael')).toBeInTheDocument()
    expect(screen.queryAllByRole('textbox')).toHaveLength(0)
    expect(screen.getAllByRole('button', { name: /^Edit / })).toHaveLength(7)
  }, 30000)

  it('opens the matching step from an Edit button and keeps the values', async () => {
    const { user } = setup()
    await fillReviewValues(user)
    await toReview(user)
    await user.click(screen.getByRole('button', { name: 'Edit Personal' }))
    expect(screen.getByRole('heading', { name: 'Personal' })).toHaveFocus()
    expect(screen.getByLabelText('Given name')).toHaveValue('Michael')
    expect(screen.getByLabelText('Social Security number')).toHaveValue('123-45-6789')
  }, 30000)

  it('hides conditional values that are not sent', async () => {
    const { user } = setup()
    await goToStep(user, 3)
    await user.click(screen.getByRole('radio', { name: 'Rent' }))
    await user.type(screen.getByLabelText('Monthly housing payment'), '1850')
    await user.click(screen.getByRole('radio', { name: 'Own, no mortgage' }))
    await toReview(user)
    expect(screen.getByText('Own, no mortgage')).toBeInTheDocument()
    expect(screen.queryByText('Monthly housing payment')).not.toBeInTheDocument()
  })

  it('masks SSN and ID number', () => {
    expect(maskSsnForReview('123-45-6789')).toBe('***-**-6789')
    expect(maskSsnForReview('123-45')).toBe('***-**-****')
    expect(maskIdNumberForReview('987654321')).toBe('*****4321')
    expect(maskIdNumberForReview('123')).toBe('***')
  })

  async function fillReviewValues(user: ReturnType<typeof userEvent.setup>) {
    await user.type(screen.getByLabelText('Given name'), 'Michael')
    await user.type(screen.getByLabelText('Social Security number'), '123456789')
    await goToStep(user, 5)
    await user.type(screen.getByLabelText('ID number'), '987654321')
  }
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
