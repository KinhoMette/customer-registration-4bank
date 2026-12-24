# Tasks: Individual customer registration (US)

Status: draft for owner review. Nothing here is started.

Before task 1, the owner approves `requirements.md`, `design.md`, and the contract `docs/api/openapi.yaml`. After approval the contract is frozen: any change goes back to the owner, and the API, Angular, and React tasks are re-synced.

Each task ends with a report: changed files, checks executed and not executed, pending items. Tests are counted as passed only when they were run.

Dependencies that need owner approval when their task starts:
- API: `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design` (migrations), `xunit`, `Microsoft.AspNetCore.Mvc.Testing`.
- Angular: Angular CLI defaults only.
- React: Vite React TypeScript template defaults, plus a component test library (proposed: Vitest with React Testing Library).

## Phase 1: API (agent: api-dev, folder: api/)

- [ ] 1. Create the API solution skeleton
  - `api/` with a minimal-API project and a test project, `.gitignore` for `bin/`, `obj/`, and `api/data/`.
  - Localhost-only binding, HTTPS dev certificate, 32 KB body limit, no-store and security headers, CORS allowlist from configuration.
  - Problem-details handler used in every environment.
  - _Requirements: R1.5, R11.6, R11.7, R11.8, R12_

- [ ] 2. Key configuration and crypto helpers
  - Read `Crypto:EncryptionKey` and `Crypto:HmacKey` from user-secrets or environment variables. Fail at startup when missing, shorter than 32 bytes, or equal.
  - AES-GCM encrypt and decrypt with a key version byte. HMAC-SHA256 of the normalized SSN.
  - Unit tests: round trip, different ciphertext for the same input, startup failure cases.
  - _Requirements: R10.2, R11.1, R11.2, R11.3_

- [ ] 3. Request model, normalization, and validation
  - Request records matching the contract. Normalization (trim, lowercase email, E.164 phone, uppercase ID number).
  - Validators for every field and conditional rule, collecting all errors with the contract error codes. Injected `TimeProvider`.
  - Unit tests for each rule and boundary in `docs/qa/test-plan.md` that belongs to the API unit level.
  - _Requirements: R1.2, R3 to R9, R12_

- [ ] 4. Persistence
  - EF Core SQLite context, `customers` and `consent_records` tables, unique index on `ssn_hmac`, decimals stored as text, first migration.
  - Sensitive data logging off. No update or delete path for consent records.
  - _Requirements: R9.3, R9.5, R10.3, R11.1, R11.4_

- [ ] 5. Endpoints
  - `POST /api/v1/customers`: validate, then hash and insert customer and consent in one transaction, 201 with Location. 409 on unique index violation.
  - `GET /api/v1/customers/{id}`: masked response, 400 for a malformed ID, 404 when not found.
  - _Requirements: R1, R2, R9, R10_

- [ ] 6. API integration tests
  - `WebApplicationFactory` with a temporary database, fixed clock (2025-06-15T12:00:00Z), and test keys.
  - Contract shape, status codes, error format, over-posting, size limit, content type, duplicate and concurrent duplicate, consent storage, CORS, headers.
  - Leak checks: sentinel SSN and ID number absent from responses, captured logs, and error bodies. No plaintext SSN or ID number in the database file.
  - _Requirements: R1, R2, R9 to R12, R14_

- [ ] 7. Checkpoint: owner review of the API
  - Run `dotnet build` and `dotnet test` and report the real results.

## Phase 2: Front-ends (can run in parallel after the contract is frozen)

Angular and React do not depend on each other or on the API code, only on the frozen contract. Both follow the form order, labels, enum names, and UI rules in `design.md`.

### Angular (agent: angular-dev, folder: web-angular/)

- [ ] 8. Create the Angular app skeleton with an API base URL setting and no analytics.
  - _Requirements: R13.8_
- [ ] 9. Registration form
  - Sections, labels, masks, conditional fields, years-and-months conversion, MM/DD/YYYY to ISO conversion. Hidden fields are not sent.
  - _Requirements: R5.6, R13.1 to R13.4, R13.7_
- [ ] 10. Submit and error handling
  - Single in-flight request, API errors mapped by `field`, summary for unmatched errors, focus to first error, live region, network failure keeps values. Success screen with masked data only.
  - _Requirements: R13.5, R13.6, R13.9 to R13.11_
- [ ] 11. Component tests and a basic accessibility check
  - _Requirements: R13_

### React (agent: react-dev, folder: web-react/)

- [ ] 12. Create the React and TypeScript app skeleton with an API base URL setting and no analytics.
  - _Requirements: R13.8_
- [ ] 13. Registration form (same behavior as task 9)
  - _Requirements: R5.6, R13.1 to R13.4, R13.7_
- [ ] 14. Submit and error handling (same behavior as task 10)
  - _Requirements: R13.5, R13.6, R13.9 to R13.11_
- [ ] 15. Component tests and a basic accessibility check
  - _Requirements: R13_

## Phase 3: Verification

- [ ] 16. Security review of the implemented code (agent: security-privacy, folder: docs/security/)
  - Check S01 to S21 in `docs/security/review.md` against the code. Report findings only.
- [ ] 17. Cross-component tests (agent: qa, folders: docs/qa/, tests/e2e/)
  - Happy path and error display in both UIs against the running API. Parity of request payloads.
  - Propose the e2e tool and its dependencies for approval first.
- [ ] 18. Checkpoint: owner acceptance
  - Consolidated report of executed and not executed tests, open findings, and pending items.
