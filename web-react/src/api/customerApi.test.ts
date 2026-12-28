import { afterEach, describe, expect, it, vi } from 'vitest'
import { createCustomer, getCustomer, type CreateCustomerRequest } from './customerApi'

function stubFetch(status: number, body: unknown) {
  const mock = vi.fn().mockResolvedValue(
    new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }),
  )
  vi.stubGlobal('fetch', mock)
  return mock
}

afterEach(() => vi.unstubAllGlobals())

describe('customerApi', () => {
  it('posts JSON and returns the created customer on 201', async () => {
    const mock = stubFetch(201, { id: 'abc' })
    const result = await createCustomer({} as CreateCustomerRequest)
    expect(result).toEqual({ kind: 'success', status: 201, data: { id: 'abc' } })
    const [url, init] = mock.mock.calls[0]
    expect(url).toBe('https://localhost:7001/api/v1/customers')
    expect(init.method).toBe('POST')
    expect(init.credentials).toBe('omit')
  })

  it('maps a 400 with errors to a validation result', async () => {
    const problem = { type: 't', title: 'Validation failed', status: 400, errors: [{ field: 'ssn', code: 'ssn.invalid_format', message: 'm' }] }
    stubFetch(400, problem)
    expect(await createCustomer({} as CreateCustomerRequest)).toEqual({ kind: 'validation', status: 400, problem })
  })

  it('maps 409 and 404 to a problem result', async () => {
    stubFetch(409, { type: 't', title: 'Duplicate', status: 409 })
    expect((await createCustomer({} as CreateCustomerRequest)).kind).toBe('problem')
    stubFetch(404, { type: 't', title: 'Not found', status: 404 })
    expect(await getCustomer('x')).toMatchObject({ kind: 'problem', status: 404 })
  })

  it('returns a network result when fetch rejects', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('failed')))
    expect(await getCustomer('x')).toEqual({ kind: 'network' })
  })
})
