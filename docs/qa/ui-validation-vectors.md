# UI validation vectors

`ui-validation-vectors.json` is a shared list of test cases for field-level validation in the UI (decision C5; tasks 11.7 and 12.7). Each case gives a field value and the error code the API returns for it. All data is fictitious.

## Who uses it

The Angular and React front-ends load the file in their unit tests. For every case, the UI validator for that field must return `expectedCode` (or no error when it is `null`). The error text shown to the user comes from `messages`, which is copied from `ErrorCodes.cs`.

## File layout

- `meta`: description, `today` (fixed date `2025-06-15`, the same clock as the API tests), and the source files. UI tests must freeze the current date to `today`.
- `messages`: error code to English message.
- `fields`: JSON field path to a list of cases `{ id, context?, input, expectedCode, apiOnly? }`.
  - `input` is the value after the UI converts it to API shape: ISO dates (`YYYY-MM-DD`), numbers for money, raw typed text for strings.
  - `context` holds other field values the rule depends on (for example `housing.status` for `housing.monthlyPayment`).
  - `apiOnly` marks values a UI normally never sends. UIs may skip them.
- `notes`: cases the UI must judge itself, for example impossible dates typed as MM/DD/YYYY (`date.invalid`).

## How to extend

1. Change the API rule first, with its unit test.
2. Add or edit cases in the JSON using the codes the API returns. Keep ids unique (`<field>.<name>`).
3. Check that every `expectedCode` exists in `messages`.
4. Run both front-end test suites.

## Authority

The API is the authority. If a case disagrees with the API, the API wins and the JSON must be fixed. At creation, all cases were run through the API normalizer and validator with the fixed clock and matched.
