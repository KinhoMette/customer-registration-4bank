import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import type { ApiResult, CustomerResponse } from '../api/customerApi'
import App from '../App'
import RegistrationForm from './RegistrationForm'

const CUSTOMER = {
  id: '3f2b8c1e-0000-4000-8000-000000000001',
  createdAtUtc: '2025-06-15T12:00:00Z',
  name: { givenName: 'Michael', familyName: 'Davis' },
  ssnLast4: '0000',
} as unknown as CustomerResponse

function validation(errors: { field: string; code: string; message: string }[]): ApiResult<CustomerResponse> {
  return {
    kind: 'validation',
    status: 400,
    problem: { type: 'validation', title: 'Validation failed', status: 400, errors },
  }
}

function setup(result: ApiResult<CustomerResponse> | Promise<ApiResult<CustomerResponse>>) {
  const submit = vi.fn().mockReturnValue(result)
  const onSuccess = vi.fn()
  const user = userEvent.setup()
  render(<RegistrationForm submit={submit} onSuccess={onSuccess} />)
  return { submit, onSuccess, user }
}

const submitButton = () => screen.getByRole('button', { name: /^Submit/ })

describe('RegistrationForm submit', () => {
  it('reports success with the created customer on 201', async () => {
    const { user, onSuccess } = setup({ kind: 'success', status: 201, data: CUSTOMER })
    await user.click(submitButton())
    await waitFor(() => expect(onSuccess).toHaveBeenCalledWith(CUSTOMER))
  })

  it('maps 400 errors by field, focuses the first one, and sends the rest to a summary', async () => {
    const { user } = setup(
      validation([
        { field: 'email', code: 'email.invalid', message: 'Enter a valid email address.' },
        { field: 'name.givenName', code: 'field.required', message: 'Given name is required.' },
        { field: 'address', code: 'field.required', message: 'Address is required.' },
      ]),
    )
    await user.click(submitButton())

    const given = await screen.findByLabelText('Given name')
    await waitFor(() => expect(given).toHaveFocus())
    expect(given).toHaveAttribute('aria-invalid', 'true')
    expect(given).toHaveAccessibleDescription(/Given name is required\./)
    expect(screen.getByLabelText('Email')).toHaveAccessibleDescription(/Enter a valid email address\./)
    expect(screen.getByRole('group', { name: 'There is a problem' })).toHaveTextContent('Address is required.')
    expect(screen.getByRole('status')).toHaveTextContent('3 errors')
  })

  it('focuses the summary when no error matches a field', async () => {
    const { user } = setup(validation([{ field: 'employment.employerName', code: 'field.not_allowed', message: 'Not allowed.' }]))
    await user.click(submitButton())
    const summary = await screen.findByRole('group', { name: 'There is a problem' })
    await waitFor(() => expect(summary).toHaveFocus())
  })

  it('shows a duplicate message on 409', async () => {
    const { user } = setup({ kind: 'problem', status: 409, problem: { type: 'duplicate', title: 'Conflict', status: 409 } })
    await user.click(submitButton())
    expect(await screen.findByText(/already registered/)).toBeInTheDocument()
  })

  it('keeps entered values and shows an error on network failure', async () => {
    const { user } = setup({ kind: 'network' })
    await user.type(screen.getByLabelText('Given name'), 'Michael')
    await user.click(submitButton())
    expect(await screen.findByText(/could not reach the server/)).toBeInTheDocument()
    expect(screen.getByLabelText('Given name')).toHaveValue('Michael')
  })

  it('allows one request in flight and disables the button meanwhile', async () => {
    let resolve!: (value: ApiResult<CustomerResponse>) => void
    const pending = new Promise<ApiResult<CustomerResponse>>((r) => (resolve = r))
    const { user, submit } = setup(pending)
    await user.click(submitButton())
    expect(submitButton()).toBeDisabled()
    await user.click(submitButton())
    expect(submit).toHaveBeenCalledTimes(1)
    resolve({ kind: 'network' })
    await waitFor(() => expect(submitButton()).toBeEnabled())
  })
})

describe('App success screen', () => {
  it('shows ID, name, and a masked SSN only', async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(JSON.stringify(CUSTOMER), { status: 201, headers: { 'Content-Type': 'application/json' } }),
    )
    vi.stubGlobal('fetch', fetchMock)
    const user = userEvent.setup()
    render(<App />)
    await user.click(screen.getByRole('button', { name: 'Submit' }))
    expect(await screen.findByRole('heading', { name: 'Registration complete' })).toHaveFocus()
    expect(screen.getByText(CUSTOMER.id)).toBeInTheDocument()
    expect(screen.getByText('Michael Davis')).toBeInTheDocument()
    expect(screen.getByText('***-**-0000')).toBeInTheDocument()
    expect(screen.queryByRole('form')).not.toBeInTheDocument()
    vi.unstubAllGlobals()
  })
})
