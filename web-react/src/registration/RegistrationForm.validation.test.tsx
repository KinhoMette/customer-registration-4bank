import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { goToStep, next, toReview } from '../test-helpers'
import RegistrationForm from './RegistrationForm'
import { MESSAGES } from './validation/messages'

const TODAY = new Date(2025, 5, 15) // 06/15/2025 local, same date as the shared vectors

function setup(submit = vi.fn().mockResolvedValue({ kind: 'success', status: 201, data: {} })) {
  const user = userEvent.setup()
  render(<RegistrationForm submit={submit} now={() => TODAY} />)
  return { user, submit }
}

/** The text of the element(s) an input points to with aria-describedby, excluding the hint. */
function describedText(input: HTMLElement): string {
  const ids = (input.getAttribute('aria-describedby') ?? '').split(' ').filter(Boolean)
  return ids.map((id) => document.getElementById(id)?.textContent ?? '').join(' ')
}

describe('field validation on blur', () => {
  it('shows field.required under an empty required field after blur, with aria links, and keeps focus', async () => {
    const { user } = setup()
    const given = screen.getByLabelText('Given name')
    expect(given).not.toHaveAttribute('aria-invalid')
    await user.click(given)
    await user.tab() // moves to Middle name
    expect(given).toHaveAttribute('aria-invalid', 'true')
    expect(describedText(given)).toContain(MESSAGES['field.required'])
    expect(screen.getByLabelText('Middle name (optional)')).toHaveFocus()
    // The optional field that was only passed through is not judged until it is left.
    expect(screen.getByLabelText('Middle name (optional)')).not.toHaveAttribute('aria-invalid')
  })

  it('does not show an error before the first blur, even for an invalid value', async () => {
    const { user } = setup()
    await user.type(screen.getByLabelText('Given name'), 'Jo3')
    expect(screen.getByLabelText('Given name')).not.toHaveAttribute('aria-invalid')
  })

  it('clears the error as soon as the value becomes valid (re-validates on input after blur)', async () => {
    const { user } = setup()
    const given = screen.getByLabelText('Given name')
    await user.type(given, 'Jo3')
    await user.tab()
    expect(describedText(given)).toContain(MESSAGES['string.invalid_characters'])
    await user.click(given)
    await user.keyboard('{Backspace}')
    expect(given).not.toHaveAttribute('aria-invalid')
    expect(screen.queryByText(MESSAGES['string.invalid_characters'])).not.toBeInTheDocument()
    expect(given).not.toHaveAttribute('aria-describedby')
  })

  it('keeps the hint and the error together in aria-describedby', async () => {
    const { user } = setup()
    const dob = screen.getByLabelText('Date of birth')
    await user.type(dob, '06162007') // one day short of 18 on 06/15/2025
    await user.tab()
    expect(dob.getAttribute('aria-describedby')!.split(' ')).toHaveLength(2)
    expect(describedText(dob)).toContain('MM/DD/YYYY')
    expect(describedText(dob)).toContain(MESSAGES['dob.too_young'])
  })

  it('reports an impossible typed date such as 13/21/311 as date.invalid', async () => {
    const { user } = setup()
    const dob = screen.getByLabelText('Date of birth')
    await user.type(dob, '1321311')
    expect(dob).toHaveValue('13/21/311')
    await user.tab()
    expect(describedText(dob)).toContain(MESSAGES['date.invalid'])
  })

  it.each(['02/30/2000', '05/22/0000'])('reports %s as date.invalid', async (text) => {
    const { user } = setup()
    const dob = screen.getByLabelText('Date of birth')
    await user.type(dob, text.replace(/\D/g, ''))
    await user.tab()
    expect(describedText(dob)).toContain(MESSAGES['date.invalid'])
  })

  it('uses the injected clock for date rules', async () => {
    const { user } = setup()
    const dob = screen.getByLabelText('Date of birth')
    await user.type(dob, '06152007') // exactly 18 on 06/15/2025
    await user.tab()
    expect(dob).not.toHaveAttribute('aria-invalid')
  })

  it('validates the SSN and the email like the API (normalized, no value in the message)', async () => {
    const { user } = setup()
    const ssn = screen.getByLabelText('Social Security number')
    await user.type(ssn, '000000000')
    await user.tab()
    expect(describedText(ssn)).toContain(MESSAGES['ssn.invalid_number'])
    expect(describedText(ssn)).not.toContain('000-00-0000')
    await next(user)
    const email = screen.getByLabelText('Email')
    await user.type(email, '  Michael.Davis@Example.COM ')
    await user.tab()
    expect(email).not.toHaveAttribute('aria-invalid')
    await user.clear(email)
    await user.type(email, 'not-an-email')
    await user.tab()
    expect(describedText(email)).toContain(MESSAGES['email.invalid'])
  })

  it('validates the phone as the US number that would be sent', async () => {
    const { user } = setup()
    await goToStep(user, 1)
    const phone = screen.getByLabelText('Phone')
    await user.type(phone, '5125550198')
    await user.tab()
    expect(phone).not.toHaveAttribute('aria-invalid')
    await user.clear(phone)
    await user.type(phone, '512555')
    await user.tab()
    expect(describedText(phone)).toContain(MESSAGES['phone.invalid'])
  })

  it('judges a select on blur', async () => {
    const { user } = setup()
    await goToStep(user, 2)
    const state = screen.getByLabelText('State')
    await user.click(state)
    await user.tab()
    expect(describedText(state)).toContain(MESSAGES['field.required'])
    await user.selectOptions(state, 'TX')
    expect(state).not.toHaveAttribute('aria-invalid')
  })

  it('judges years and months as one value, only when focus leaves both', async () => {
    const { user } = setup()
    await goToStep(user, 2)
    const living = screen.getByRole('group', { name: 'Living here since' })
    const years = within(living).getByLabelText('Years')
    const months = within(living).getByLabelText('Months')
    await user.click(years)
    await user.tab() // Years -> Months: still inside the group
    expect(months).toHaveFocus()
    expect(years).not.toHaveAttribute('aria-invalid')
    await user.tab() // leaves the group
    expect(describedText(years)).toContain(MESSAGES['field.required'])
    await user.type(years, '3')
    expect(years).not.toHaveAttribute('aria-invalid')
  })

  it('judges the consent checkbox and the radio groups when focus leaves them', async () => {
    const { user } = setup()
    await goToStep(user, 3)
    const radios = screen.getAllByRole('radio')
    await user.tab() // from the step heading into the group (focus only, nothing selected)
    expect(radios[0]).toHaveFocus()
    await user.tab() // out of the group
    expect(radios[0]).toHaveAttribute('aria-invalid', 'true')
    expect(screen.getByRole('group', { name: 'Housing status' })).toHaveTextContent(MESSAGES['field.required'])
    await user.click(radios[1])
    expect(radios[0]).not.toHaveAttribute('aria-invalid')
    await next(user, 3)
    const consent = screen.getByRole('checkbox')
    await user.click(consent)
    await user.click(consent) // unchecked again
    await user.tab()
    expect(describedText(consent)).toContain(MESSAGES['consent.required'])
    await user.click(consent)
    expect(consent).not.toHaveAttribute('aria-invalid')
  })
})

describe('conditional fields', () => {
  it('judges the monthly payment only while it is shown', async () => {
    const { user } = setup()
    await goToStep(user, 3)
    await user.click(screen.getByRole('radio', { name: 'Rent' }))
    const payment = screen.getByLabelText('Monthly housing payment')
    await user.click(payment)
    await user.tab()
    expect(describedText(payment)).toContain(MESSAGES['field.required'])
    // Hidden again: no field, no error, and the stepper has nothing to flag for it.
    await user.click(screen.getByRole('radio', { name: 'Own, no mortgage' }))
    expect(screen.queryByLabelText('Monthly housing payment')).not.toBeInTheDocument()
    expect(screen.queryByText(MESSAGES['field.required'])).not.toBeInTheDocument()
    await user.click(screen.getByRole('radio', { name: 'Rent' }))
    await user.type(screen.getByLabelText('Monthly housing payment'), '1850')
    expect(screen.getByLabelText('Monthly housing payment')).not.toHaveAttribute('aria-invalid')
  })

  it('judges employer fields only for employed statuses', async () => {
    const { user } = setup()
    await goToStep(user, 4)
    await user.click(screen.getByRole('radio', { name: 'Employed full-time' }))
    const employer = screen.getByLabelText('Employer')
    await user.click(employer)
    await user.tab()
    expect(describedText(employer)).toContain(MESSAGES['field.required'])
    await user.click(screen.getByRole('radio', { name: 'Retired' }))
    expect(screen.queryByLabelText('Employer')).not.toBeInTheDocument()
    expect(document.querySelectorAll('[aria-invalid="true"]')).toHaveLength(0)
  })

  it('checks the ID issuing authority against the selected ID type', async () => {
    const { user } = setup()
    await goToStep(user, 5)
    await user.selectOptions(screen.getByLabelText('ID type'), 'US_PASSPORT')
    const authority = screen.getByLabelText('Issuing state or country')
    await user.type(authority, 'tx')
    await user.tab()
    expect(describedText(authority)).toContain(MESSAGES['id.issuing_authority_invalid'])
    await user.selectOptions(screen.getByLabelText('ID type'), 'DRIVERS_LICENSE')
    expect(authority).not.toHaveAttribute('aria-invalid')
  })
})

describe('validation never blocks', () => {
  it('lets Next, Back, Review, and Submit work with invalid fields, and flags the step', async () => {
    const { user, submit } = setup()
    await user.type(screen.getByLabelText('Given name'), 'Jo3')
    await next(user) // blur happens first, then the step changes
    expect(screen.getByRole('heading', { name: 'Contact' })).toHaveFocus()
    const nav = screen.getByRole('navigation', { name: 'Progress' })
    expect(within(nav).getByText('(has fields to fix)')).toBeInTheDocument()
    expect(within(nav).getByText('Personal').closest('li')).toHaveTextContent('has fields to fix')
    await user.click(screen.getByRole('button', { name: 'Back' }))
    expect(screen.getByLabelText('Given name')).toHaveAttribute('aria-invalid', 'true')
    await toReview(user)
    await user.click(screen.getByRole('button', { name: 'Submit application' }))
    await waitFor(() => expect(submit).toHaveBeenCalledTimes(1))
  })

  it('sends the typed values unchanged (normalization is for checking only)', async () => {
    const { user, submit } = setup()
    await user.type(screen.getByLabelText('Given name'), '  Ann ')
    await next(user)
    await user.type(screen.getByLabelText('Email'), 'Michael.Davis@Example.COM')
    await toReview(user)
    await user.click(screen.getByRole('button', { name: 'Submit application' }))
    await waitFor(() => expect(submit).toHaveBeenCalledTimes(1))
    const payload = submit.mock.calls[0][0]
    expect(payload.name.givenName).toBe('  Ann ')
    expect(payload.email).toBe('Michael.Davis@Example.COM')
  })
})

describe('API errors override UI errors', () => {
  const apiResult = {
    kind: 'validation',
    status: 400,
    problem: {
      type: 'validation',
      title: 'Validation failed',
      status: 400,
      errors: [{ field: 'email', code: 'email.invalid', message: 'The server did not accept this email.' }],
    },
  }

  it('shows the API message instead of the UI one until the field changes', async () => {
    const { user } = setup(vi.fn().mockResolvedValue(apiResult))
    await next(user)
    const email = screen.getByLabelText('Email')
    await user.type(email, 'bad')
    await user.tab()
    expect(describedText(email)).toContain(MESSAGES['email.invalid'])
    await toReview(user)
    await user.click(screen.getByRole('button', { name: 'Submit application' }))

    const field = await screen.findByLabelText('Email')
    await waitFor(() => expect(field).toHaveFocus())
    expect(describedText(field)).toContain('The server did not accept this email.')
    expect(describedText(field)).not.toContain(MESSAGES['email.invalid'])

    // Leaving the field again keeps the API message.
    await user.tab()
    expect(describedText(field)).toContain('The server did not accept this email.')

    // Changing the field drops the API error; the UI rule judges the new value.
    await user.type(field, 'x')
    expect(describedText(field)).not.toContain('The server did not accept')
    expect(describedText(field)).toContain(MESSAGES['email.invalid'])
    await user.clear(field)
    await user.type(field, 'michael.davis@example.com')
    expect(field).not.toHaveAttribute('aria-invalid')
  })
})
