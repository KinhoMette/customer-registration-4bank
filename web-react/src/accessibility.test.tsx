import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import axe from 'axe-core'
import { vi } from 'vitest'
import type { ApiResult, CustomerResponse } from './api/customerApi'
import App from './App'
import RegistrationForm from './registration/RegistrationForm'

// jsdom has no layout engine, so the color-contrast rule cannot run here.
async function criticalOrSerious(container: HTMLElement) {
  const results = await axe.run(container, { rules: { 'color-contrast': { enabled: false } } })
  return results.violations
    .filter((v) => v.impact === 'critical' || v.impact === 'serious')
    .map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)
}

describe('accessibility (axe-core)', () => {
  it('has no critical or serious violations on the empty form', async () => {
    const { container } = render(<App />)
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
    await user.click(screen.getByRole('button', { name: /^Submit/ }))
    await screen.findByRole('group', { name: 'There is a problem' })
    await waitFor(() => expect(screen.getByLabelText('Given name')).toHaveAttribute('aria-invalid', 'true'))
    expect(await criticalOrSerious(container)).toEqual([])
  })
})
