import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import axe from 'axe-core'
import { vi } from 'vitest'
import type { ApiResult, CustomerResponse } from './api/customerApi'
import App from './App'
import { goToStep, toReview } from './test-helpers'
import RegistrationForm from './registration/RegistrationForm'

// jsdom has no layout engine, so the color-contrast rule cannot run here.
async function criticalOrSerious(container: HTMLElement) {
  const results = await axe.run(container, { rules: { 'color-contrast': { enabled: false } } })
  return results.violations
    .filter((v) => v.impact === 'critical' || v.impact === 'serious')
    .map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)
}

describe('accessibility (axe-core)', () => {
  it('has no critical or serious violations on the first step', async () => {
    const { container } = render(<App />)
    expect(await criticalOrSerious(container)).toEqual([])
  })

  it('has no critical or serious violations on a conditional step', async () => {
    const user = userEvent.setup()
    const { container } = render(<App />)
    await goToStep(user, 4)
    await user.click(screen.getByRole('radio', { name: 'Employed full-time' }))
    expect(await criticalOrSerious(container)).toEqual([])
  })

  it('has no critical or serious violations on the review step', async () => {
    const user = userEvent.setup()
    const { container } = render(<App />)
    await toReview(user)
    expect(await criticalOrSerious(container)).toEqual([])
  })

  it('has no critical or serious violations with a field invalid after blur and a flagged step', async () => {
    const user = userEvent.setup()
    const { container } = render(<App />)
    await user.type(screen.getByLabelText('Date of birth'), '1321311')
    await user.tab()
    expect(screen.getByLabelText('Date of birth')).toHaveAttribute('aria-invalid', 'true')
    expect(await criticalOrSerious(container)).toEqual([])
    await goToStep(user, 1)
    expect(screen.getByRole('navigation', { name: 'Progress' })).toHaveTextContent('has fields to fix')
    expect(await criticalOrSerious(container)).toEqual([])
  })

  it('has no critical or serious violations in the error state', async () => {
    const result: ApiResult<CustomerResponse> = {
      kind: 'validation',
      status: 400,
      problem: {
        type: 'validation',
        title: 'Validation failed',
        status: 400,
        errors: [
          { field: 'email', code: 'email.invalid', message: 'Enter a valid email address.' },
          { field: 'name.givenName', code: 'field.required', message: 'Given name is required.' },
          { field: 'address', code: 'field.required', message: 'Address is required.' },
        ],
      },
    }
    const user = userEvent.setup()
    const { container } = render(<RegistrationForm submit={vi.fn().mockReturnValue(result)} onSuccess={vi.fn()} />)
    await toReview(user)
    await user.click(screen.getByRole('button', { name: /^Submit/ }))
    await screen.findByRole('group', { name: 'There is a problem' })
    await waitFor(() => expect(screen.getByLabelText('Given name')).toHaveAttribute('aria-invalid', 'true'))
    expect(await criticalOrSerious(container)).toEqual([])
  })
})
