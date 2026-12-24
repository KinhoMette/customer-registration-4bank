# Implementation Plan

## Overview

Status: draft for owner review. Nothing here is started.

Before task 1, the owner approves `requirements.md`, `design.md`, and the contract `docs/api/openapi.yaml`. After approval the contract is frozen: any change goes back to the owner, and the API, Angular, and React work is re-synced.

Each task ends with a report: changed files, checks executed and not executed, pending items. Tests are counted as passed only when they were run.

Dependencies that need owner approval when their task starts:
- API: `Npgsql.EntityFrameworkCore.PostgreSQL` 10.x, `Microsoft.EntityFrameworkCore.Design` (migrations), the `dotnet-ef` local tool, `xunit`, `Microsoft.AspNetCore.Mvc.Testing`, and `YamlDotNet` (test project only, for the contract drift test).
- Angular: Angular CLI defaults, plus `openapi-typescript` and `axe-core` as dev dependencies.
- React: Vite React TypeScript template defaults, plus Vitest, React Testing Library, `openapi-typescript`, and `axe-core` as dev dependencies.

Agents and folders: tasks 1 to 7 use `api-dev` in `api/`. Task 8 uses `angular-dev` in `web-angular/`. Task 9 uses `react-dev` in `web-react/`. Task 10 uses `security-privacy` in `docs/security/`. Task 11 uses `qa` in `docs/qa/` and `tests/e2e/`. Tasks 8 and 9 can run in parallel once the contract is frozen.

## Tasks

- [ ] 1. Create the API solution skeleton
  - Prerequisite: .NET 10 SDK (installed: 10.0.103).
  - Create `api/` with a minimal-API project and a test project targeting `net10.0`, a `global.json` pinning the .NET 10 SDK, a `.gitignore` for `bin/` and `obj/`, and a `.gitattributes` with line-ending rules.
  - Configure localhost-only binding, the HTTPS dev certificate, a 32 KB body limit, `Cache-Control: no-store` and security headers, and a CORS allowlist from configuration.
  - Add the problem-details error handler for every environment.
  - _Requirements: 1.5, 11.6, 11.7, 11.8, 12.1, 12.3_

- [ ] 2. Implement key configuration and crypto helpers
  - [ ] 2.1 Load and check keys
    - Read `Crypto:EncryptionKey` and `Crypto:HmacKey` from user-secrets or environment variables.
    - Stop at startup when a key is missing, shorter than 32 bytes, or equal to the other key.
    - _Requirements: 11.2, 11.3_
  - [ ] 2.2 Implement AES-GCM encryption and the SSN HMAC
    - AES-GCM encrypt and decrypt with a key version byte. HMAC-SHA256 of the normalized SSN.
    - _Requirements: 10.2, 11.1_
  - [ ] 2.3 Write unit tests for the crypto helpers
    - Round trip, different ciphertext for the same input, startup failure cases.
    - _Requirements: 10.2, 11.1, 11.2, 11.3_

- [ ] 3. Implement the request model, normalization, and validation
  - [ ] 3.1 Create request records matching the contract and normalize input
    - Trim strings, lowercase email, phone to E.164, uppercase ID number.
    - _Requirements: 1.3, 1.4, 4.1, 4.4_
  - [ ] 3.2 Implement validators for every field and conditional rule
    - Collect all errors with the contract error codes. Use an injected `TimeProvider`.
    - _Requirements: 1.2, 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 3.7, 3.8, 4.3, 4.5, 5.1, 5.2, 5.3, 5.4, 5.5, 6.1, 6.2, 6.3, 6.4, 6.5, 7.1, 7.2, 7.3, 7.4, 7.5, 7.6, 8.1, 8.2, 8.3, 8.4, 8.5, 8.6, 8.7, 9.1, 9.2, 12.1, 12.3_
  - [ ] 3.3 Write unit tests for each rule and boundary
    - Cover the API unit cases in `docs/qa/test-plan.md`.
    - _Requirements: 3.1, 3.5, 3.7, 4.3, 5.3, 6.2, 7.2, 7.5, 8.7, 14.3_

- [ ] 4. Implement persistence
  - Prerequisite: PostgreSQL 14 running and listening on localhost only (installed: 14.24, service `postgresql-x64-14`).
  - Confirm that the Npgsql 10.x provider works with PostgreSQL 14 before writing the migration.
  - Write `api/db/setup-local.sql` (database and the owner and app roles, passwords passed as `psql` variables). The owner runs it once.
  - EF Core context on Npgsql with `customers` and `consent_records`, `numeric(12,2)` money, `bytea` ciphertext, a unique index on `ssn_hmac`, and the first migration. Apply grants so the app role has no `UPDATE` or `DELETE` on `consent_records`.
  - Connection strings from user-secrets only. Keep EF Core sensitive data logging off. Add no update or delete path for consent records.
  - Test support: create and drop a database per integration test class from `CUSTOMER_REGISTRATION_TEST_DB`.
  - _Requirements: 9.3, 9.5, 10.3, 11.1, 11.4_

- [ ] 5. Implement the endpoints
  - [ ] 5.1 Implement `POST /api/v1/customers`
    - Validate, then hash and insert the customer and the consent record in one transaction. Return 201 with Location. Return 409 on a unique index violation.
    - _Requirements: 1.1, 1.2, 9.2, 9.3, 9.4, 10.1, 10.3_
  - [ ] 5.2 Implement `GET /api/v1/customers/{id}`
    - Masked response, 400 for a malformed ID, 404 when not found.
    - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5_

- [ ] 6. Write API integration tests
  - Use `WebApplicationFactory` with a temporary database, a fixed clock (2025-06-15T12:00:00Z), and test keys.
  - Cover contract shape, status codes, error format, over-posting, size limit, content type, duplicate and concurrent duplicate, consent storage, CORS, and headers.
  - Leak checks: sentinel SSN and ID number absent from responses, captured logs, and error bodies. No plaintext SSN or ID number in the database file.
  - Contract drift test: read `docs/api/openapi.yaml` and check paths, operations, status codes, and response property names against the running API. Check that the error code catalog matches `x-error-codes`.
  - _Requirements: 1.1, 1.3, 1.4, 1.5, 2.1, 2.4, 9.3, 10.1, 10.3, 11.4, 11.5, 11.7, 11.8, 12.2, 14.1_

- [ ] 7. Checkpoint: owner review of the API
  - Run `dotnet build` and `dotnet test` and report the real results. Ask the owner before continuing.

- [ ] 8. Build the Angular front-end
  - [ ] 8.1 Create the Angular 22 app skeleton with an API base URL setting and no analytics
    - Prerequisite: Node.js 26 on `PATH` for the terminal (portable copy in `C:\Users\84961\tools\node-26`). Add `.nvmrc` and `engines` for Node 26.
    - Add `npm run generate:api` with `openapi-typescript`, generate `src/api/schema.ts` from `docs/api/openapi.yaml`, and write the typed `createCustomer` and `getCustomer` client with `HttpClient`.
    - _Requirements: 13.8_
  - [ ] 8.2 Build the registration form
    - Sections, labels, masks, conditional fields, years-and-months conversion, MM/DD/YYYY to ISO conversion. Hidden fields are not sent.
    - _Requirements: 5.6, 13.1, 13.2, 13.3, 13.4, 13.7_
  - [ ] 8.3 Implement submit and error handling
    - One in-flight request, API errors mapped by `field`, a summary for unmatched errors, focus to the first error, a live region, values kept on network failure, and a success screen with masked data only.
    - _Requirements: 13.5, 13.6, 13.9, 13.10, 13.11_
  - [ ] 8.4 Write component tests and a basic accessibility check
    - _Requirements: 13.3, 13.4, 13.5, 13.7_

- [ ] 9. Build the React front-end
  - [ ] 9.1 Create the React and TypeScript app skeleton with Vite, an API base URL setting, and no analytics
    - Prerequisite: Node.js 26 on `PATH` for the terminal (portable copy in `C:\Users\84961\tools\node-26`). Add `.nvmrc` and `engines` for Node 26.
    - Add `npm run generate:api` with `openapi-typescript`, generate `src/api/schema.ts` from `docs/api/openapi.yaml`, and write the typed `createCustomer` and `getCustomer` client with `fetch`.
    - _Requirements: 13.8_
  - [ ] 9.2 Build the registration form with the same behavior as task 8.2
    - _Requirements: 5.6, 13.1, 13.2, 13.3, 13.4, 13.7_
  - [ ] 9.3 Implement submit and error handling with the same behavior as task 8.3
    - _Requirements: 13.5, 13.6, 13.9, 13.10, 13.11_
  - [ ] 9.4 Write component tests and a basic accessibility check
    - _Requirements: 13.3, 13.4, 13.5, 13.7_

- [ ] 10. Review the implemented code for security and privacy
  - Check S01 to S21 in `docs/security/review.md` against the code. Report findings only.
  - _Requirements: 11.1, 11.4, 11.5, 11.6, 13.8_

- [ ] 11. Write cross-component tests
  - Propose the e2e tool and its dependencies for approval first.
  - Happy path and error display in both UIs against the running API. Parity of request payloads.
  - _Requirements: 13.1, 13.5, 13.6_

- [ ] 12. Checkpoint: owner acceptance
  - Consolidated report of executed and not executed tests, open findings, and pending items. Ask the owner before closing the spec.

## Task Dependency Graph

Tasks in the same wave do not depend on each other and can run in parallel. The front-end tasks depend only on the frozen contract, not on the API code.

```json
{
  "waves": [
    { "id": 0, "tasks": ["1", "8.1", "9.1"] },
    { "id": 1, "tasks": ["2.1", "3.1", "8.2", "9.2"] },
    { "id": 2, "tasks": ["2.2", "3.2", "8.3", "9.3"] },
    { "id": 3, "tasks": ["2.3", "3.3", "4", "8.4", "9.4"] },
    { "id": 4, "tasks": ["5.1", "5.2"] },
    { "id": 5, "tasks": ["6"] },
    { "id": 6, "tasks": ["7"] },
    { "id": 7, "tasks": ["10", "11"] },
    { "id": 8, "tasks": ["12"] }
  ]
}
```

Dependencies:
- 2.1 and 3.1 depend on 1. Inside tasks 2, 3, 8, and 9, each sub-task depends on the previous one.
- 4 depends on 1 and 2.2.
- 5.1 depends on 3.2 and 4. 5.2 depends on 4.
- 6 depends on 5.1 and 5.2. 7 depends on 2.3, 3.3, and 6.
- 10 depends on 7, 8.4, and 9.4. 11 depends on 7, 8.3, and 9.3.
- 12 depends on 10 and 11.

## Notes

- Requirement references use the numbering in `requirements.md` (for example 3.5 is Requirement 3, criterion 5).
- `docs/security/review.md` and `docs/qa/test-plan.md` use the older `R3.5` form for the same references.
