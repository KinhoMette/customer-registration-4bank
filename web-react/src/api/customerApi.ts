import type { components } from './schema'

export type CreateCustomerRequest = components['schemas']['CreateCustomerRequest']
export type CustomerResponse = components['schemas']['CustomerResponse']
export type Problem = components['schemas']['Problem']
export type ValidationProblem = components['schemas']['ValidationProblem']
export type FieldError = components['schemas']['FieldError']

export type ApiResult<T> =
  | { kind: 'success'; status: number; data: T }
  | { kind: 'validation'; status: 400; problem: ValidationProblem }
  | { kind: 'problem'; status: number; problem: Problem | null }
  | { kind: 'network' }

const DEFAULT_BASE_URL = 'https://localhost:7001'

function baseUrl(): string {
  const configured = import.meta.env.VITE_API_BASE_URL as string | undefined
  return (configured && configured.length > 0 ? configured : DEFAULT_BASE_URL).replace(/\/+$/, '')
}

async function readJson(response: Response): Promise<unknown> {
  try {
    return await response.json()
  } catch {
    return null
  }
}

function isValidationProblem(body: unknown): body is ValidationProblem {
  return typeof body === 'object' && body !== null && Array.isArray((body as { errors?: unknown }).errors)
}

async function send<T>(path: string, init: RequestInit, okStatus: number): Promise<ApiResult<T>> {
  let response: Response
  try {
    response = await fetch(`${baseUrl()}${path}`, {
      ...init,
      cache: 'no-store',
      credentials: 'omit',
      headers: { Accept: 'application/json, application/problem+json', ...init.headers },
    })
  } catch {
    return { kind: 'network' }
  }

  const body = await readJson(response)
  if (response.status === okStatus) {
    return { kind: 'success', status: response.status, data: body as T }
  }
  if (response.status === 400 && isValidationProblem(body)) {
    return { kind: 'validation', status: 400, problem: body }
  }
  const problem = typeof body === 'object' && body !== null ? (body as Problem) : null
  return { kind: 'problem', status: response.status, problem }
}

export function createCustomer(request: CreateCustomerRequest): Promise<ApiResult<CustomerResponse>> {
  return send<CustomerResponse>(
    '/api/v1/customers',
    {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    },
    201,
  )
}

export function getCustomer(id: string): Promise<ApiResult<CustomerResponse>> {
  return send<CustomerResponse>(`/api/v1/customers/${encodeURIComponent(id)}`, { method: 'GET' }, 200)
}
