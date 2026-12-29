import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';

import { MESSAGES } from './messages';
import * as rules from './rules';

// The shared vectors are the same file the React app tests against. It lives in docs/qa/.
const VECTORS_PATH = resolve(process.cwd(), '../docs/qa/ui-validation-vectors.json');

interface Case {
  id: string;
  context?: Record<string, string | null>;
  input: unknown;
  expectedCode: string | null;
  apiOnly?: boolean;
}
interface Vectors {
  meta: { today: string };
  messages: Record<string, string>;
  fields: Record<string, Case[]>;
}

const vectors = JSON.parse(readFileSync(VECTORS_PATH, 'utf8')) as Vectors;

type Rule = (input: never, ctx: rules.RuleContext) => string | null;

/** One rule per vector field path. The context keys are the field paths used in the vectors. */
const RULES: Record<string, Rule> = {
  'name.givenName': rules.givenName,
  'name.middleName': rules.middleName,
  'name.familyName': rules.familyName,
  'name.suffix': rules.suffix,
  dateOfBirth: rules.dateOfBirth,
  ssn: rules.ssn,
  email: rules.email,
  phone: rules.phone,
  'address.street': rules.street,
  'address.unit': rules.unit,
  'address.city': rules.city,
  'address.state': rules.state,
  'address.zip': rules.zip,
  'address.livingSince': rules.livingSince,
  'housing.status': rules.housingStatus,
  'housing.monthlyPayment': rules.monthlyPayment,
  'employment.status': rules.employmentStatus,
  'employment.employerName': rules.employerName,
  'employment.jobTitle': rules.jobTitle,
  'employment.startDate': rules.startDate,
  grossAnnualIncome: rules.grossAnnualIncome,
  'governmentId.type': rules.idType,
  'governmentId.number': rules.idNumber,
  'governmentId.issuingAuthority': rules.issuingAuthority,
  'governmentId.expirationDate': rules.expirationDate,
  creditInquiryConsent: rules.creditInquiryConsent,
};

function contextOf(c: Case): rules.RuleContext {
  const x = c.context ?? {};
  return {
    today: vectors.meta.today,
    dateOfBirth: x['dateOfBirth'],
    housingStatus: x['housing.status'],
    employmentStatus: x['employment.status'],
    idType: x['governmentId.type'],
  };
}

describe('UI validation vectors (docs/qa/ui-validation-vectors.json)', () => {
  it('has a rule for every field in the vectors file', () => {
    expect(Object.keys(vectors.fields).sort()).toEqual(Object.keys(RULES).sort());
  });

  it('uses the fixed clock from the vectors file', () => {
    expect(vectors.meta.today).toBe('2025-06-15');
  });

  it('has a message for every expected code, copied exactly from the vectors file', () => {
    expect(MESSAGES).toEqual(vectors.messages);
    for (const cases of Object.values(vectors.fields)) {
      for (const c of cases) {
        if (c.expectedCode) expect(MESSAGES[c.expectedCode], c.id).toBeTruthy();
      }
    }
  });

  for (const [field, cases] of Object.entries(vectors.fields)) {
    describe(field, () => {
      // apiOnly cases are values the UI never sends (empty strings for optional fields, enum
      // values outside the select lists). They are skipped here and still run below as a
      // separate check where the rule has a defined answer.
      for (const c of cases.filter((x) => !x.apiOnly)) {
        it(c.id, () => {
          expect(RULES[field](c.input as never, contextOf(c))).toBe(c.expectedCode);
        });
      }
    });
  }

  it('also matches the apiOnly cases (extra check, not required of the UI)', () => {
    for (const [field, cases] of Object.entries(vectors.fields)) {
      for (const c of cases.filter((x) => x.apiOnly)) {
        expect(RULES[field](c.input as never, contextOf(c)), c.id).toBe(c.expectedCode);
      }
    }
  });
});

describe('typed MM/DD/YYYY dates (vector notes)', () => {
  const impossible = ['13/21/311', '02/30/2000', '2/3/2000', '05/22/88', '00/10/2000', '10/00/2000', '12/31/0000', '02/29/2001', '13/01/2000', '', '05/22/19'];

  it.each(impossible.filter((t) => t !== ''))('rejects %s', (text) => {
    expect(rules.usDateToIso(text)).toBeNull();
  });

  it('accepts real calendar dates, including 02/29 in a leap year', () => {
    expect(rules.usDateToIso('05/22/1988')).toBe('1988-05-22');
    expect(rules.usDateToIso('02/29/2000')).toBe('2000-02-29');
    expect(rules.usDateToIso('12/31/0001')).toBe('0001-12-31');
  });
});
