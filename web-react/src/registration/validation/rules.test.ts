/// <reference types="node" />
// Runs the shared UI validation vectors (docs/qa/ui-validation-vectors.json) against the pure rules.
// The Angular front-end runs the same file. apiOnly cases are skipped (values a UI never sends).
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { MESSAGES } from './messages'
import * as rules from './rules'
import type { Code } from './rules'

interface Vector {
  id: string
  context?: Record<string, unknown>
  input: unknown
  expectedCode: string | null
  apiOnly?: boolean
}

interface VectorFile {
  meta: { today: string }
  messages: Record<string, string>
  fields: Record<string, Vector[]>
}

const vectors: VectorFile = JSON.parse(
  // Vitest runs from web-react/, so the repo's docs folder is one level up.
  readFileSync(resolve(process.cwd(), '../docs/qa/ui-validation-vectors.json'), 'utf8'),
)
const TODAY = vectors.meta.today

type Input = string | number | boolean | null
type Ctx = Record<string, unknown>

// One entry per JSON field path. Each takes the vector input and context in API shape.
const RUNNERS: Record<string, (input: Input, ctx: Ctx) => Code> = {
  'name.givenName': (v) => rules.validateGivenName(v as string | null),
  'name.middleName': (v) => rules.validateMiddleName(v as string | null),
  'name.familyName': (v) => rules.validateFamilyName(v as string | null),
  'name.suffix': (v) => rules.validateSuffix(v as string | null),
  dateOfBirth: (v) => rules.validateDateOfBirth(v as string | null, TODAY),
  ssn: (v) => rules.validateSsn(v as string | null),
  email: (v) => rules.validateEmail(v as string | null),
  phone: (v) => rules.validatePhone(v as string | null),
  'address.street': (v) => rules.validateStreet(v as string | null),
  'address.unit': (v) => rules.validateUnit(v as string | null),
  'address.city': (v) => rules.validateCity(v as string | null),
  'address.state': (v) => rules.validateState(v as string | null),
  'address.zip': (v) => rules.validateZip(v as string | null),
  'address.livingSince': (v, c) =>
    rules.validateLivingSince(v as string | null, c.dateOfBirth as string | null, TODAY),
  'housing.status': (v) => rules.validateHousingStatus(v as string | null),
  'housing.monthlyPayment': (v, c) =>
    rules.validateMonthlyPayment(v as number | string | null, c['housing.status'] as string | null),
  'employment.status': (v) => rules.validateEmploymentStatus(v as string | null),
  'employment.employerName': (v, c) =>
    rules.validateEmployerName(v as string | null, c['employment.status'] as string | null),
  'employment.jobTitle': (v, c) =>
    rules.validateJobTitle(v as string | null, c['employment.status'] as string | null),
  'employment.startDate': (v, c) =>
    rules.validateStartDate(
      v as string | null,
      c.dateOfBirth as string | null,
      c['employment.status'] as string | null,
      TODAY,
    ),
  grossAnnualIncome: (v) => rules.validateGrossAnnualIncome(v as number | string | null),
  'governmentId.type': (v) => rules.validateIdType(v as string | null),
  'governmentId.number': (v) => rules.validateIdNumber(v as string | null),
  'governmentId.issuingAuthority': (v, c) =>
    rules.validateIdAuthority(v as string | null, c['governmentId.type'] as string | null),
  'governmentId.expirationDate': (v) => rules.validateIdExpiration(v as string | null, TODAY),
  creditInquiryConsent: (v) => rules.validateConsent(v as boolean | null),
}

describe('shared validation vectors', () => {
  it('has a runner for every field in the vectors file and no extra runner', () => {
    expect(Object.keys(RUNNERS).sort()).toEqual(Object.keys(vectors.fields).sort())
  })

  it('uses exactly the messages of the vectors file', () => {
    expect(MESSAGES).toEqual(vectors.messages)
  })

  for (const [field, cases] of Object.entries(vectors.fields)) {
    describe(field, () => {
      const run = RUNNERS[field]
      for (const c of cases.filter((x) => !x.apiOnly)) {
        it(`${c.id} -> ${c.expectedCode ?? 'valid'}`, () => {
          expect(run(c.input as Input, c.context ?? {})).toBe(c.expectedCode)
        })
      }
    })
  }
})

describe('typed MM/DD/YYYY dates (notes of the vectors file)', () => {
  it.each(['13/21/311', '02/30/2000', '2/3/2000', '05/22/88', '05/22', '00/10/2000', '13/01/2000', '05/22/0000', '02/29/2023', '31/04/2000'])(
    '%s is date.invalid',
    (text) => {
      expect(rules.checkUsDateText(text).error).toBe('date.invalid')
    },
  )

  it.each([
    ['05/22/1988', '1988-05-22'],
    ['02/29/2000', '2000-02-29'],
    ['  12/31/1999 ', '1999-12-31'],
  ])('%s is a real date', (text, iso) => {
    expect(rules.checkUsDateText(text)).toEqual({ error: null, iso })
  })

  it('treats blank text as empty, not invalid', () => {
    expect(rules.checkUsDateText('   ')).toEqual({ error: null, iso: null })
  })
})
