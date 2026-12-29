# Implementation Plan

## Overview

Status: draft for owner review. No task is started.

The plan builds the API first, in small steps that each end with a build or a test run, and builds the two front-ends in parallel against the frozen contract. Every task ends with a report: changed files, checks executed and not executed, pending items. A test counts as passed only when it was run. Each task is committed with an English message when it is done (steering rule).

Common checks:
- API build: `dotnet build api/CustomerRegistration.slnx`
- API tests: `dotnet test api/CustomerRegistration.slnx` (with `--filter` for the task's tests)
- Front-ends: Node 26 on `PATH` for the terminal first (steering, Toolchain), then `npm run build` and `npm test` in the app folder, as single runs, never in watch mode.

Owner approval gates are marked **[OWNER]**. Dependencies listed in a task need owner approval before the task installs them.

## Tasks

- [x] 0. [OWNER] Approve the spec and freeze the contract
  - Objective: owner approves `requirements.md`, `design.md`, and `docs/api/openapi.yaml`. The contract becomes the fixed input for API and front-end work.
  - Depends on: nothing.
  - Files: `docs/api/openapi.yaml` (version `0.1.0-draft` becomes `0.1.0`), `docs/open-questions.md` (approval recorded).
  - Agent: orchestrator (records the approval), owner (decides).
  - Done when: the owner's approval is recorded and the contract version no longer says `draft`.
  - Verification: `git log` shows the freeze commit. Any later contract change goes back to the owner.
  - _Requirements: 12.1, 13.1_

- [x] 1. Add repository baseline files
  - Objective: shared repository settings, so components do not edit the same root files later.
  - Depends on: 0.
  - Files: `.gitattributes` (line-ending rules), `.gitignore` (root, with entries for `api/`, `web-angular/`, `web-react/`, and `tests/e2e/`), `.editorconfig`.
  - Agent: api-dev (one-time exception for root files).
  - Done when: the three files exist and the LF/CRLF warning no longer appears when a Markdown file is staged.
  - Verification: `git check-attr -a -- README.md` shows the rule. Stage a changed doc and confirm no line-ending warning.
  - _Requirements: 11.2, 14.1_

- [x] 2. Create the API skeleton
  - [x] 2.1 Create the solution and projects
    - Objective: an empty API and test project that build.
    - Depends on: 1. [OWNER] approves the API dependencies listed in Notes.
    - Files: `api/global.json`, `api/CustomerRegistration.slnx`, `api/src/CustomerRegistration.Api/`, `api/tests/CustomerRegistration.Api.Tests/`.
    - Agent: api-dev.
    - Done when: both projects target `net10.0` and the SDK is pinned to 10.0.x.
    - Verification: `dotnet --version` inside `api/` shows 10.0.x. API build succeeds. `dotnet test` runs with zero tests.
    - _Requirements: 11.2_
  - [x] 2.2 Configure the host
    - Objective: secure defaults before any endpoint exists.
    - Depends on: 2.1.
    - Files: `api/src/CustomerRegistration.Api/Program.cs`, `appsettings.json`, `appsettings.Development.json`, `Properties/launchSettings.json`.
    - Agent: api-dev.
    - Done when: the API listens on `https://localhost:7001` only, has a 32 KB body limit, sends `Cache-Control: no-store`, `X-Content-Type-Options: nosniff`, and `Referrer-Policy: no-referrer`, and allows CORS only from the configured origins.
    - Verification: integration test that calls an unknown route and checks the headers. Integration test that a preflight from a non-listed origin gets no CORS headers.
    - _Requirements: 1.5, 11.7, 11.8_
  - [x] 2.3 Add the problem-details error handler
    - Objective: one error format in every environment.
    - Depends on: 2.2.
    - Files: `api/src/CustomerRegistration.Api/Errors/`, `Program.cs`.
    - Agent: api-dev.
    - Done when: unhandled errors return a generic problem body with `traceId`, also in Development, with no stack trace.
    - Verification: integration test with a test-only endpoint that throws: 500, problem JSON, no exception text.
    - _Requirements: 11.6, 12.1_

- [x] 3. Implement keys and crypto
  - [x] 3.1 Load and check the keys at startup
    - Objective: the API cannot run with missing or weak keys.
    - Depends on: 2.3.
    - Files: `api/src/CustomerRegistration.Api/Security/CryptoOptions.cs`, `Program.cs`.
    - Agent: api-dev.
    - Done when: startup fails when a key is missing, shorter than 32 bytes, or equal to the other key. Keys come from user-secrets or environment variables only.
    - Verification: unit tests for each failure case. `git grep` finds no key values in the repository.
    - _Requirements: 11.2, 11.3_
  - [x] 3.2 Implement the AES-GCM protector
    - Objective: encrypt and decrypt the SSN and ID number.
    - Depends on: 3.1.
    - Files: `api/src/CustomerRegistration.Api/Security/SensitiveDataProtector.cs`.
    - Agent: api-dev.
    - Done when: the output contains a key version byte, nonce, ciphertext, and tag.
    - Verification: unit tests: round trip, different ciphertext for the same input, tampered ciphertext is rejected.
    - _Requirements: 11.1_
  - [x] 3.3 Implement the SSN HMAC
    - Objective: duplicate detection without searching encrypted values.
    - Depends on: 3.1.
    - Files: `api/src/CustomerRegistration.Api/Security/SsnHasher.cs`.
    - Agent: api-dev.
    - Done when: the same normalized SSN always gives the same 32-byte value, and different keys give different values.
    - Verification: unit tests for both properties.
    - _Requirements: 10.2_
  - [x] 3.4 Checkpoint: run all crypto tests
    - Depends on: 3.2, 3.3.
    - Agent: api-dev.
    - Done when: all tests under `Unit/Security` pass in a real run.
    - Verification: `dotnet test --filter Security`.
    - _Requirements: 10.2, 11.1, 11.3_

- [x] 4. Create the error catalog
  - [x] 4.1 Add error codes and messages
    - Objective: every validation code with its fixed English message, in one place.
    - Depends on: 2.3.
    - Files: `api/src/CustomerRegistration.Api/Errors/ErrorCodes.cs`.
    - Agent: api-dev.
    - Done when: every code in `x-error-codes` exists with a message that contains no placeholders for submitted values.
    - Verification: unit test that no message contains `{`.
    - _Requirements: 12.1, 12.3_
  - [x] 4.2 Test the catalog against the contract
    - Objective: catch drift between code and contract.
    - Depends on: 4.1.
    - Files: `api/tests/CustomerRegistration.Api.Tests/Unit/ErrorCatalogContractTests.cs`.
    - Agent: api-dev.
    - Done when: the test reads `docs/api/openapi.yaml` with `YamlDotNet` and fails if the code lists differ.
    - Verification: run the test. Temporarily remove one code locally to see it fail, then restore it.
    - _Requirements: 12.1_

- [x] 5. Create the request model and normalizer
  - [x] 5.1 Add request and response records
    - Objective: C# records that match the contract schemas.
    - Depends on: 2.3.
    - Files: `api/src/CustomerRegistration.Api/Customers/CreateCustomerRequest.cs`, `CustomerResponse.cs`.
    - Agent: api-dev.
    - Done when: the request has no server-owned fields and the response has no full SSN, ID number, consent, hash, or ciphertext field.
    - Verification: API build. Unit test with reflection that `CustomerResponse` has no property named like `Ssn`, `IdNumber`, `Hmac`, or `Encrypted` other than `SsnLast4`.
    - _Requirements: 1.3, 1.4, 2.4_
  - [x] 5.2 Implement the normalizer
    - Objective: one normalized form before validation.
    - Depends on: 5.1.
    - Files: `api/src/CustomerRegistration.Api/Customers/CustomerRequestNormalizer.cs`, tests in `Unit/Customers/`.
    - Agent: api-dev.
    - Done when: strings are trimmed, email lowercased, phone digits extracted to E.164 when possible, ID number uppercased without spaces, typographic apostrophes replaced, names NFC-normalized.
    - Verification: unit tests for each transformation.
    - _Requirements: 3.2, 4.1, 4.4_

- [x] 6. Implement validation, one section at a time
  - Shared files in all sub-tasks: `api/src/CustomerRegistration.Api/Customers/Validation/CustomerRequestValidator.cs` (orchestrates sections) and `api/tests/.../Support/RequestBuilder.cs`. Each sub-task adds its own rules file and test file. Run the sub-tasks in order.
  - [x] 6.1 Name, date of birth, and SSN
    - Objective: identity rules.
    - Depends on: 4.1, 5.2.
    - Files: `Validation/IdentityRules.cs`, `Unit/Validation/IdentityRulesTests.cs`, plus the shared files.
    - Agent: api-dev.
    - Done when: rules for name parts, real dates, age 18 to 120 with the 02/29 rule, and SSN format and invalid numbers return the contract codes.
    - Verification: unit tests for every boundary in `docs/qa/test-plan.md` under R3, using the fixed clock.
    - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 3.7, 3.8_
  - [x] 6.2 Email and phone
    - Depends on: 6.1.
    - Files: `Validation/ContactRules.cs`, `Unit/Validation/ContactRulesTests.cs`, plus the shared files.
    - Agent: api-dev.
    - Done when: email and phone rules return the contract codes.
    - Verification: unit tests for the R4 cases.
    - _Requirements: 4.1, 4.3, 4.5_
  - [x] 6.3 Address and time at address
    - Depends on: 6.2.
    - Files: `Validation/AddressRules.cs`, `Unit/Validation/AddressRulesTests.cs`, plus the shared files.
    - Agent: api-dev.
    - Done when: lengths, state list, ZIP formats, and start date rules return the contract codes.
    - Verification: unit tests for the R5 cases.
    - _Requirements: 5.1, 5.2, 5.3, 5.4, 5.5_
  - [x] 6.4 Housing, employment, and income
    - Depends on: 6.3.
    - Files: `Validation/HousingEmploymentRules.cs`, `Unit/Validation/HousingEmploymentRulesTests.cs`, plus the shared files.
    - Agent: api-dev.
    - Done when: the conditional required and not-allowed fields and the money ranges return the contract codes.
    - Verification: unit tests for every housing and employment status, and the money boundaries.
    - _Requirements: 6.1, 6.2, 6.3, 6.4, 6.5, 7.1, 7.2, 7.3, 7.4, 7.5, 7.6_
  - [x] 6.5 Government ID
    - Depends on: 6.4.
    - Files: `Validation/GovernmentIdRules.cs`, `Unit/Validation/GovernmentIdRulesTests.cs`, plus the shared files.
    - Agent: api-dev.
    - Done when: type, number, issuing authority per type, and expiration rules return the contract codes.
    - Verification: unit tests for the R8 cases, including expiration on the server date and one day before.
    - _Requirements: 8.1, 8.2, 8.3, 8.4, 8.5, 8.6, 8.7_
  - [x] 6.6 Consent and the full validator
    - Depends on: 6.5.
    - Files: `Validation/ConsentRules.cs`, `Unit/Validation/CustomerRequestValidatorTests.cs`, plus the shared files.
    - Agent: api-dev.
    - Done when: consent must be true, and one invalid request with errors in several sections returns all of them together.
    - Verification: all validation unit tests pass in one real run.
    - _Requirements: 1.2, 9.1, 9.2_

- [ ] 7. Set up the database and persistence
  - [-] 7.1 Check provider compatibility with PostgreSQL 14
    - Objective: confirm Npgsql 10.x works with the installed PostgreSQL 14.24 before writing the schema.
    - Depends on: 2.1.
    - Files: none committed, or a short note in `docs/decisions/` with the result.
    - Agent: api-dev.
    - Done when: the result is recorded. If it fails, stop and ask the owner.
    - Verification: a throwaway console check that connects with Npgsql 10.x and runs `SELECT version()`.
    - _Requirements: 11.1_
  - [ ] 7.2 [OWNER] Write and run the local setup script
    - Objective: database and roles without passwords in the repository.
    - Depends on: 7.1. Recommended before: `listen_addresses = 'localhost'` (security item S22).
    - Files: `api/db/setup-local.sql`, `api/db/README.md` (how to run it).
    - Agent: api-dev writes the script. The owner runs it with `psql` and sets the user-secrets.
    - Done when: database `customer_registration` and roles `customer_registration_owner` and `customer_registration_app` exist.
    - Verification: `psql` lists the database and roles. The script contains no password.
    - _Requirements: 11.2_
  - [ ] 7.3 Add the DbContext, entities, and first migration
    - Depends on: 7.2.
    - Files: `api/src/CustomerRegistration.Api/Data/`, `Data/Migrations/`, `api/.config/dotnet-tools.json` (`dotnet-ef`).
    - Agent: api-dev.
    - Done when: the migration creates both tables with the design column types and a unique index on `ssn_hmac`. EF Core sensitive data logging is off.
    - Verification: `dotnet ef database update` with the owner connection string. `psql \d customers` matches the design.
    - _Requirements: 9.3, 10.3, 11.1, 11.4_
  - [ ] 7.4 Apply the app role grants
    - Objective: consent records are append-only in the database.
    - Depends on: 7.3.
    - Files: `api/db/grants.sql` or a migration step.
    - Agent: api-dev.
    - Done when: the app role has `SELECT` and `INSERT` on both tables and nothing else on `consent_records`.
    - Verification: as the app role, an `UPDATE consent_records` fails with a permission error.
    - _Requirements: 9.5_
  - [ ] 7.5 Add the per-class test database
    - Depends on: 7.4.
    - Files: `api/tests/.../Support/TestDatabase.cs`.
    - Agent: api-dev.
    - Done when: each integration test class gets a new database from `CUSTOMER_REGISTRATION_TEST_DB`, with migrations applied, and drops it at the end.
    - Verification: run an empty integration test class twice and confirm no leftover databases in `psql \l`.
    - _Requirements: 14.3_

- [x] 8. Implement the endpoints
  - [x] 8.1 `POST /api/v1/customers`
    - Depends on: 3.4, 6.6, 7.5.
    - Files: `api/src/CustomerRegistration.Api/Customers/CustomerEndpoints.cs`, `Program.cs`.
    - Agent: api-dev.
    - Done when: normalize, validate, hash, encrypt, and insert the customer and the consent in one transaction. Return 201 with Location, 400 with all errors, 409 on a unique index violation. IP from the connection only.
    - Verification: integration tests for 201, 400, 409, and the stored consent row.
    - _Requirements: 1.1, 1.2, 9.3, 9.4, 10.1, 10.3_
  - [x] 8.2 `GET /api/v1/customers/{id}`
    - Depends on: 8.1.
    - Files: `Customers/CustomerEndpoints.cs`.
    - Agent: api-dev.
    - Done when: masked response, 400 for a malformed ID, 404 when not found, including the all-zero GUID.
    - Verification: integration tests for 200, 400, and 404.
    - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5_

- [ ] 9. Complete the API integration tests
  - Shared file: `api/tests/.../Support/` (builder, factory, log capture). Sub-tasks add separate test files.
  - [x] 9.1 Contract behavior
    - Depends on: 8.2.
    - Files: `Integration/CustomerApiTests.cs`.
    - Agent: api-dev.
    - Done when: over-posting, unknown properties, size limit, content type, malformed JSON, and concurrent duplicate submits are covered.
    - Verification: tests pass in a real run.
    - _Requirements: 1.3, 1.4, 1.5, 10.3, 12.2_
  - [x] 9.2 Sensitive data leak checks
    - Depends on: 8.2.
    - Files: `Integration/SensitiveDataLeakTests.cs`, `Support/LogCapture.cs`.
    - Agent: api-dev.
    - Done when: a sentinel SSN and ID number never appear in responses, error bodies, or captured logs, and the database has no plaintext SSN or ID number.
    - Verification: tests pass in a real run.
    - _Requirements: 2.4, 11.1, 11.4, 11.5_
  - [x] 9.3 Contract drift test
    - Depends on: 8.2, 4.2.
    - Files: `Integration/ContractDriftTests.cs`.
    - Agent: api-dev.
    - Done when: paths, operations, status codes, and response property names from `docs/api/openapi.yaml` all match the running API.
    - Verification: tests pass in a real run.
    - _Requirements: 12.1, 12.2_

- [ ] 10. [OWNER] API checkpoint
  - Objective: owner reviews the working API before UIs are connected to it.
  - Depends on: 9.1, 9.2, 9.3.
  - Files: none.
  - Agent: api-dev reports, orchestrator consolidates.
  - Done when: the owner accepts the report or opens fixes.
  - Verification: full `dotnet build` and `dotnet test` with real results. Manual `POST` and `GET` with the contract example.
  - _Requirements: 1.1, 2.1_

- [x] 11. Build the Angular front-end
  - [x] 11.1 Create the app skeleton and the API client
    - Depends on: 0, 1. [OWNER] approves the Angular dev dependencies.
    - Files: `web-angular/` (CLI output), `web-angular/.nvmrc`, `src/api/schema.ts` (generated), `src/api/customer-api.ts`, `src/environments/`.
    - Agent: angular-dev.
    - Done when: Angular 22 app with `engines` for Node 26, `npm run generate:api` produces the types from the contract, and a typed client for `createCustomer` and `getCustomer` exists. No analytics.
    - Verification: `npm run generate:api`, `npm run build`, `npm test`.
    - _Requirements: 13.8_
  - [x] 11.2 Build the registration form
    - Depends on: 11.1.
    - Files: `web-angular/src/app/registration/`.
    - Agent: angular-dev.
    - Done when: sections, labels, and display names match the design, masks and conditional fields work, MM/DD/YYYY and years-and-months convert to ISO dates, and hidden fields are not sent.
    - Verification: component tests for labels, conditional fields, and conversions.
    - _Requirements: 5.6, 13.1, 13.2, 13.3, 13.4, 13.7_
  - [x] 11.3 Implement submit and error handling
    - Depends on: 11.2.
    - Files: `web-angular/src/app/registration/`, `src/app/success/`.
    - Agent: angular-dev.
    - Done when: one request in flight, API errors mapped by `field`, summary for unmatched errors, focus to the first error, live region, values kept on network failure, and a masked success screen.
    - Verification: component tests with a stubbed client for 201, 400, 409, and network failure.
    - _Requirements: 13.5, 13.6, 13.9, 13.10, 13.11_
  - [x] 11.4 Add accessibility checks
    - Depends on: 11.3.
    - Files: `web-angular/src/app/**/*.spec.ts`.
    - Agent: angular-dev.
    - Done when: `axe-core` reports no critical or serious violations on the empty form and the error state.
    - Verification: `npm test` in a real run.
    - _Requirements: 13.3, 13.4, 13.5_
  - [x] 11.5 Style the form and add a dark theme
    - Objective: a sober banking look for the Angular form, with a light and a dark theme, using plain CSS only.
    - Depends on: 11.4.
    - Files: `web-angular/src/styles.css`, `web-angular/src/app/**/*.css`, small theme-switch component or logic under `web-angular/src/app/theme/` if needed.
    - Agent: angular-dev.
    - Done when: plain CSS only, no new UI library or dependency. Sober light look, banking style, navy blue as the primary color, English text. Centered form with a maximum width; each section in a card; fields in a responsive grid (one column on narrow screens, two on wide); clear heading hierarchy; styled inputs, buttons, field errors, error summary and success screen; visible focus kept. Colors defined as CSS custom properties. A dark theme: follows `prefers-color-scheme` by default, with a visible, keyboard-accessible toggle (light/dark/system or light/dark) whose choice is kept in `localStorage` (store only the theme value, nothing else). Both front-ends look the same. Text contrast meets WCAG AA in both themes. No business rules.
    - Verification: build and tests pass in a real run (existing tests and axe tests unchanged and still green). Owner checks the look and contrast in a real browser (jsdom cannot check contrast).
    - _Requirements: 13.3, 13.4, 13.5_
  - [x] 11.6 Redesign as a modern digital-bank stepped form
    - Objective: a modern digital-bank look and a stepped flow for the Angular form, using plain CSS only.
    - Depends on: 11.5.
    - Files: `web-angular/src/app/**`, `web-angular/src/styles.css`.
    - Agent: angular-dev.
    - Done when: vibrant purple fintech look (gradient header/hero, large bold type, very rounded cards and buttons, soft shadows, subtle transitions that respect `prefers-reduced-motion`). Light and dark themes kept, with the theme toggle. The seven sections become steps (one per screen) with a progress indicator, Back/Next buttons, and a final review step before submit. Form state is kept in memory when moving between steps. Next and Back never block or validate (the API decides). All existing field ids, labels, payload, and API behavior stay unchanged. When the API returns errors, the UI goes to the step holding the first error (in step order), shows the error summary, and focuses the first errored field. Unmatched errors stay in the summary. Focus moves to the step heading on step change. The progress indicator and step changes are announced accessibly (`aria-current="step"`, live region). Keyboard navigation works. WCAG AA contrast in both themes. No new UI library or dependency. Text in English. No business rules in the UI.
    - Shared design tokens (both apps use the same). Light: `--bg #f6f3fb`, `--surface #ffffff`, `--text #1d1530`, `--muted #5b5170`, `--primary #7a1fd6`, `--primary-strong #5a12a8`, `--primary-contrast #ffffff`, `--accent #b44cff`, `--border #d9d0e8`, `--error #b3261e`, `--focus #5a12a8`, `--success #1e6b3a`. Dark: `--bg #140b22`, `--surface #1e1330`, `--text #f1eafc`, `--muted #bfb2d6`, `--primary #b98cff`, `--primary-strong #d4b5ff`, `--primary-contrast #1a0b2e`, `--accent #d58bff`, `--border #3b2a57`, `--error #ff8f87`, `--focus #d4b5ff`, `--success #6fd08c`. Card radius 20px, button radius 999px.
    - Verification: build and tests pass in a real run (tests updated for the stepped flow; axe tests kept green for a step view, the review step, and an error state). Owner checks look and contrast in a real browser.
    - _Requirements: 13.1, 13.3, 13.4, 13.5, 13.6_
  - [x] 11.7 Add field validation on blur
    - Objective: give the user fast feedback by validating each Angular field when it loses focus, as a copy of the API field rules (feedback only; the API stays the single authority, see C5 in `docs/open-questions.md`).
    - Depends on: 11.6.
    - Files: `web-angular/src/app/registration/`.
    - Agent: angular-dev.
    - Done when: every field is validated when it loses focus (blur) with the same rules as the API validators (identity, contact, address, housing/employment/income, government ID, consent), using the same codes and English messages as `ErrorCodes`. An invalid field shows a red border and the message below it, linked with `aria-describedby` and `aria-invalid`. The error clears or updates when the value becomes valid. Conditional fields are validated only when shown. Validation uses the same injectable clock/today value as the existing date conversions. No UI validation blocks Back, Next, or Submit. The API response still overrides (API errors shown as today). A step with invalid fields may show a small indicator in the stepper without blocking. Error messages never repeat the submitted value. Accessible: errors are announced on blur through the field's description, and focus stays where the user is. No new dependency.
    - Verification: unit tests per rule using a shared test-vector table (same cases in both UIs, taken from the API unit tests: valid and invalid values with the expected code), component tests for blur showing and clearing errors, existing tests and axe still green, build passes.
    - _Requirements: 13.5, 13.6, 3.1 to 3.8, 4.1, 4.3, 5.1 to 5.5, 6.x, 7.x, 8.x, 9.1_

- [x] 12. Build the React front-end
  - [x] 12.1 Create the app skeleton and the API client
    - Depends on: 0, 1. [OWNER] approves the React dev dependencies.
    - Files: `web-react/` (Vite `react-ts` output), `web-react/.nvmrc`, `src/api/schema.ts` (generated), `src/api/customerApi.ts`, `.env.example`.
    - Agent: react-dev.
    - Done when: React and TypeScript app with `engines` for Node 26, `npm run generate:api` produces the types, and a typed `fetch` client exists. No analytics.
    - Verification: `npm run generate:api`, `npm run build`, `npx vitest run`.
    - _Requirements: 13.8_
  - [x] 12.2 Build the registration form (same behavior as 11.2)
    - Depends on: 12.1.
    - Files: `web-react/src/registration/`.
    - Agent: react-dev.
    - Done when: same as 11.2.
    - Verification: component tests for labels, conditional fields, and conversions.
    - _Requirements: 5.6, 13.1, 13.2, 13.3, 13.4, 13.7_
  - [x] 12.3 Implement submit and error handling (same behavior as 11.3)
    - Depends on: 12.2.
    - Files: `web-react/src/registration/`, `src/success/`.
    - Agent: react-dev.
    - Done when: same as 11.3.
    - Verification: component tests with a stubbed client for 201, 400, 409, and network failure.
    - _Requirements: 13.5, 13.6, 13.9, 13.10, 13.11_
  - [x] 12.4 Add accessibility checks
    - Depends on: 12.3.
    - Files: `web-react/src/**/*.test.tsx`.
    - Agent: react-dev.
    - Done when: `axe-core` reports no critical or serious violations on the empty form and the error state.
    - Verification: `npx vitest run` in a real run.
    - _Requirements: 13.3, 13.4, 13.5_
  - [x] 12.5 Style the form and add a dark theme (same look as 11.5)
    - Objective: a sober banking look for the React form, with a light and a dark theme, using plain CSS only.
    - Depends on: 12.4.
    - Files: `web-react/src/**/*.css`, small theme-switch component under `web-react/src/theme/` if needed.
    - Agent: react-dev.
    - Done when: plain CSS only, no new UI library or dependency. Sober light look, banking style, navy blue as the primary color, English text. Centered form with a maximum width; each section in a card; fields in a responsive grid (one column on narrow screens, two on wide); clear heading hierarchy; styled inputs, buttons, field errors, error summary and success screen; visible focus kept. Colors defined as CSS custom properties. A dark theme: follows `prefers-color-scheme` by default, with a visible, keyboard-accessible toggle (light/dark/system or light/dark) whose choice is kept in `localStorage` (store only the theme value, nothing else). Both front-ends look the same. Text contrast meets WCAG AA in both themes. No business rules.
    - Verification: build and tests pass in a real run (existing tests and axe tests unchanged and still green). Owner checks the look and contrast in a real browser (jsdom cannot check contrast).
    - _Requirements: 13.3, 13.4, 13.5_
  - [x] 12.6 Redesign as a modern digital-bank stepped form (same look and behavior as 11.6)
    - Objective: a modern digital-bank look and a stepped flow for the React form, using plain CSS only.
    - Depends on: 12.5.
    - Files: `web-react/src/**`.
    - Agent: react-dev.
    - Done when: vibrant purple fintech look (gradient header/hero, large bold type, very rounded cards and buttons, soft shadows, subtle transitions that respect `prefers-reduced-motion`). Light and dark themes kept, with the theme toggle. The seven sections become steps (one per screen) with a progress indicator, Back/Next buttons, and a final review step before submit. Form state is kept in memory when moving between steps. Next and Back never block or validate (the API decides). All existing field ids, labels, payload, and API behavior stay unchanged. When the API returns errors, the UI goes to the step holding the first error (in step order), shows the error summary, and focuses the first errored field. Unmatched errors stay in the summary. Focus moves to the step heading on step change. The progress indicator and step changes are announced accessibly (`aria-current="step"`, live region). Keyboard navigation works. WCAG AA contrast in both themes. No new UI library or dependency. Text in English. No business rules in the UI.
    - Shared design tokens (both apps use the same). Light: `--bg #f6f3fb`, `--surface #ffffff`, `--text #1d1530`, `--muted #5b5170`, `--primary #7a1fd6`, `--primary-strong #5a12a8`, `--primary-contrast #ffffff`, `--accent #b44cff`, `--border #d9d0e8`, `--error #b3261e`, `--focus #5a12a8`, `--success #1e6b3a`. Dark: `--bg #140b22`, `--surface #1e1330`, `--text #f1eafc`, `--muted #bfb2d6`, `--primary #b98cff`, `--primary-strong #d4b5ff`, `--primary-contrast #1a0b2e`, `--accent #d58bff`, `--border #3b2a57`, `--error #ff8f87`, `--focus #d4b5ff`, `--success #6fd08c`. Card radius 20px, button radius 999px.
    - Verification: build and tests pass in a real run (tests updated for the stepped flow; axe tests kept green for a step view, the review step, and an error state). Owner checks look and contrast in a real browser.
    - _Requirements: 13.1, 13.3, 13.4, 13.5, 13.6_
  - [x] 12.7 Add field validation on blur (same behavior as 11.7)
    - Objective: give the user fast feedback by validating each React field when it loses focus, as a copy of the API field rules (feedback only; the API stays the single authority, see C5 in `docs/open-questions.md`).
    - Depends on: 12.6.
    - Files: `web-react/src/registration/`.
    - Agent: react-dev.
    - Done when: every field is validated when it loses focus (blur) with the same rules as the API validators (identity, contact, address, housing/employment/income, government ID, consent), using the same codes and English messages as `ErrorCodes`. An invalid field shows a red border and the message below it, linked with `aria-describedby` and `aria-invalid`. The error clears or updates when the value becomes valid. Conditional fields are validated only when shown. Validation uses the same injectable clock/today value as the existing date conversions. No UI validation blocks Back, Next, or Submit. The API response still overrides (API errors shown as today). A step with invalid fields may show a small indicator in the stepper without blocking. Error messages never repeat the submitted value. Accessible: errors are announced on blur through the field's description, and focus stays where the user is. No new dependency.
    - Verification: unit tests per rule using a shared test-vector table (same cases in both UIs, taken from the API unit tests: valid and invalid values with the expected code), component tests for blur showing and clearing errors, existing tests and axe still green, build passes.
    - _Requirements: 13.5, 13.6, 3.1 to 3.8, 4.1, 4.3, 5.1 to 5.5, 6.x, 7.x, 8.x, 9.1_

- [ ] 13. [OWNER] Front-end checkpoint
  - Objective: owner tries both UIs against the running API.
  - Depends on: 10, 11.4, 11.5, 11.6, 11.7, 12.4, 12.5, 12.6, 12.7.
  - Files: none.
  - Agent: angular-dev and react-dev report, orchestrator consolidates.
  - Done when: the owner accepts both UIs or opens fixes.
  - Verification: manual run of each UI with the API, happy path and one validation error. Build and test results of both apps.
  - _Requirements: 13.1, 13.5_

- [ ] 14. Review the implemented code for security and privacy
  - Objective: check S01 to S22 against the code. Findings only, no code changes.
  - Depends on: 13.
  - Files: `docs/security/code-review-1.md`.
  - Agent: security-privacy.
  - Done when: each item is marked confirmed, partially covered, or missing, with file and line references. [OWNER] decides which findings to fix.
  - Verification: the review lists the files it read.
  - _Requirements: 11.1, 11.4, 11.5, 11.6, 13.8_

- [ ] 15. Write cross-component tests
  - [ ] 15.1 [OWNER] Propose the e2e tool
    - Depends on: 10.
    - Files: `docs/qa/e2e-proposal.md`.
    - Agent: qa.
    - Done when: the owner approves a tool (for example Playwright) and its dependencies.
    - Verification: approval recorded.
    - _Requirements: 13.1_
  - [ ] 15.2 Write and run the e2e tests
    - Depends on: 15.1, 13.
    - Files: `tests/e2e/`, `docs/qa/e2e-report.md`.
    - Agent: qa.
    - Done when: happy path and validation error display pass in both UIs against the running API, and both UIs send the same request payload.
    - Verification: e2e run with real results in the report.
    - _Requirements: 13.1, 13.5, 13.6_

- [ ] 16. [OWNER] Acceptance
  - Objective: close the spec.
  - Depends on: 14, 15.2.
  - Files: `docs/qa/acceptance-report.md`.
  - Agent: orchestrator consolidates, qa provides results.
  - Done when: the owner accepts. Open findings and pending items are listed.
  - Verification: the report lists every test suite with executed or not executed.
  - _Requirements: 14.1_

- [ ] 17. Refactor the API to tactical DDD (C7)
  - Decision C7 in `docs/open-questions.md`. Behavior, contract, error codes, and database schema do not change. No new dependency. Run the sub-tasks in order.
  - [ ] 17.1 Domain model: value objects and the Customer aggregate
    - Objective: move the business rules into a Domain folder with no framework dependencies.
    - Depends on: 9.1, 9.2, 9.3.
    - Files: `api/src/CustomerRegistration.Api/Domain/`.
    - Agent: api-dev.
    - Done when: value objects have factory methods that return the same field paths and error codes as today. The aggregate's factory collects all errors from every section and never yields an invalid Customer. Consent is created inside the aggregate. Domain references no EF, ASP.NET, or Security types. The existing rule unit tests run against the domain (moved or adapted, same cases).
    - Verification: `dotnet build` and `dotnet test --blame-hang-timeout 60s --blame-hang-dump-type none` in a real run, no database.
    - _Requirements: 1.2, 3.x, 4.x, 5.x, 6.x, 7.x, 8.x, 9.x, 12.1_
  - [ ] 17.2 Application layer: use cases and ports
    - Objective: use cases that orchestrate the domain through ports.
    - Depends on: 17.1.
    - Files: `api/src/CustomerRegistration.Api/Application/`.
    - Agent: api-dev.
    - Done when: RegisterCustomer and GetCustomer use cases exist, with ports ICustomerRepository, ISsnHasher, ISensitiveDataProtector, and TimeProvider. Duplicate detection returns a result. The masked response projection is in place. Unit tests use in-memory fakes.
    - Verification: `dotnet build` and `dotnet test --blame-hang-timeout 60s --blame-hang-dump-type none` in a real run, no database.
    - _Requirements: 1.1, 2.1, 2.2, 2.3, 2.4, 2.5, 10.2_
  - [ ] 17.3 Infrastructure: persistence and crypto adapters
    - Objective: implement the ports with EF Core and the existing crypto, with the same schema.
    - Depends on: 17.2.
    - Files: `api/src/CustomerRegistration.Api/Infrastructure/`, `Infrastructure/Persistence/Migrations/` (moved).
    - Agent: api-dev.
    - Done when: EF mappings of the aggregate (owned types for value objects) produce the SAME schema. `dotnet ef migrations add SchemaCheck` produces an empty migration that is then removed (no database connection, fake design-time host). The repository implements the port. The duplicate unique-violation mapping is kept. Crypto classes are moved behind the ports.
    - Verification: `dotnet build` and `dotnet test --blame-hang-timeout 60s --blame-hang-dump-type none` in a real run, no database.
    - _Requirements: 10.2, 11.1, 11.3, 14.3_
  - [ ] 17.4 Api layer and wiring
    - Objective: thin endpoints that call the use cases, with one composition point.
    - Depends on: 17.3.
    - Files: `api/src/CustomerRegistration.Api/Api/`, `api/src/CustomerRegistration.Api/Program.cs`.
    - Agent: api-dev.
    - Done when: endpoints call the use cases only. DTOs stay identical to the contract. JSON binding and problem mapping are unchanged. Program.cs composes the layers in one place.
    - Verification: `dotnet build` and `dotnet test --blame-hang-timeout 60s --blame-hang-dump-type none` in a real run, no database.
    - _Requirements: 2.1, 2.2, 12.1, 12.2_
  - [ ] 17.5 Architecture test and cleanup
    - Objective: enforce the dependency rule and remove the old structure.
    - Depends on: 17.4.
    - Files: `api/tests/CustomerRegistration.Api.Tests/Architecture/`.
    - Agent: api-dev.
    - Done when: a reflection test enforces the dependency rule. Old folders (Customers/, Data/, Security/, Errors/ as now) are gone or reduced to what the new structure needs. The full suite passes with the same number of tests or more and the same skipped DB tests. Contract drift and leak tests are unchanged and green.
    - Verification: `dotnet build` and `dotnet test --blame-hang-timeout 60s --blame-hang-dump-type none` in a real run, no database.
    - _Requirements: 11.6, 12.1_

## Task Dependency Graph

Tasks in the same wave do not depend on each other. Waves run in order.

```json
{
  "waves": [
    { "id": 0, "tasks": ["0"] },
    { "id": 1, "tasks": ["1"] },
    { "id": 2, "tasks": ["2.1", "11.1", "12.1"] },
    { "id": 3, "tasks": ["2.2", "7.1", "11.2", "12.2"] },
    { "id": 4, "tasks": ["2.3", "7.2", "11.3", "12.3"] },
    { "id": 5, "tasks": ["3.1", "4.1", "5.1", "7.3", "11.4", "12.4"] },
    { "id": 6, "tasks": ["11.5", "12.5"] },
    { "id": 7, "tasks": ["11.6", "12.6"] },
    { "id": 8, "tasks": ["11.7", "12.7"] },
    { "id": 9, "tasks": ["3.2", "3.3", "4.2", "5.2", "7.4"] },
    { "id": 10, "tasks": ["3.4", "6.1", "7.5"] },
    { "id": 11, "tasks": ["6.2"] },
    { "id": 12, "tasks": ["6.3"] },
    { "id": 13, "tasks": ["6.4"] },
    { "id": 14, "tasks": ["6.5"] },
    { "id": 15, "tasks": ["6.6"] },
    { "id": 16, "tasks": ["8.1"] },
    { "id": 17, "tasks": ["8.2"] },
    { "id": 18, "tasks": ["9.1", "9.2", "9.3"] },
    { "id": 19, "tasks": ["10"] },
    { "id": 20, "tasks": ["13", "15.1"] },
    { "id": 21, "tasks": ["14", "15.2"] },
    { "id": 22, "tasks": ["16"] },
    { "id": 23, "tasks": ["17.1"] },
    { "id": 24, "tasks": ["17.2"] },
    { "id": 25, "tasks": ["17.3"] },
    { "id": 26, "tasks": ["17.4"] },
    { "id": 27, "tasks": ["17.5"] }
  ]
}
```

## Notes

### Sequential work

- The API path is sequential: 2 → 3, 4, 5 → 6.1 to 6.6 → 8.1 → 8.2 → 9 → 10.
- Validation 6.1 to 6.6 is strictly in order, because every sub-task edits the same orchestrator class and test builder.
- The database path 7.1 → 7.5 is in order, and 7.2 waits for the owner to run the script.
- The closing path 13 → 14 and 15.2 → 16 is in order.
- 17.1 to 17.5 are strictly in order, because they move the same files.

### Parallel work

- The Angular track (11.x) and the React track (12.x) run in parallel with each other and with the whole API track. They only need the frozen contract (task 0) and the root files (task 1). Their component tests use a stubbed client.
- 11.5 and 12.5 (styling and dark theme) run in parallel with each other and with the API track. They touch only CSS and the theme folders of each app.
- 11.6 and 12.6 (stepped redesign) run in parallel with each other and with the API track.
- 11.7 and 12.7 (field validation on blur) run in parallel with each other and with the API track.
- Inside the API track, these groups touch different files and can run side by side: 3.x (Security), 4.x (Errors), 5.x (Customers records), and 7.x (Data, db scripts).
- 9.1, 9.2, and 9.3 add separate test files.
- 13 (UI checkpoint) and 15.1 (e2e tool proposal) are independent.

### Conflict risks (same files)

| File or folder | Edited by | How to avoid conflicts |
|---|---|---|
| `api/src/.../Program.cs` | 2.2, 2.3, 3.1, 7.3, 8.1 | Only api-dev edits it, one task at a time. Each task adds one clearly separated registration block. |
| `Validation/CustomerRequestValidator.cs`, `Support/RequestBuilder.cs` | 6.1 to 6.6 | Strict order. Section rules live in separate files. |
| `api/tests/.../Support/` | 7.5, 8.x, 9.x | Created in 7.5. Later tasks add files instead of rewriting shared ones. |
| `Customers/CustomerEndpoints.cs` | 8.1, 8.2 | Sequential. |
| Root `.gitignore`, `.gitattributes` | 1 only | Each app keeps its own `.gitignore` inside its folder. |
| `docs/api/openapi.yaml` | Frozen after 0 | Any change goes back to the owner, then 4.2, 9.3, 11.1, and 12.1 run again. |
| `docs/open-questions.md`, `tasks.md` checkboxes | product-domain and orchestrator | Developer agents report instead of editing them. |
| Git index and commits | every task | One commit per finished task, staged by file name. Parallel agents commit only their own folder. |

### Owner review and approval points

| When | What you review or approve |
|---|---|
| Task 0 | Requirements, design, and contract. Freezes the contract. |
| Before 2.1 | API dependencies: `Npgsql.EntityFrameworkCore.PostgreSQL` 10.x, `Microsoft.EntityFrameworkCore.Design`, `dotnet-ef` local tool, `xunit`, `Microsoft.AspNetCore.Mvc.Testing`, `YamlDotNet` (tests only). |
| 7.1 result | Only if Npgsql 10.x does not work with PostgreSQL 14. |
| Task 7.2 | You run `setup-local.sql` with your passwords and set the user-secrets. Recommended first: `listen_addresses = 'localhost'`. |
| Task 10 | Working API. |
| Before 11.1 and 12.1 | Front-end dev dependencies: `openapi-typescript`, `axe-core`, and for React also Vitest and React Testing Library. |
| Task 13 | Both UIs against the API. You also check the look and contrast of both themes (light and dark) in a real browser. |
| Task 14 | Which security findings get fixed. |
| Task 15.1 | E2E tool and its dependencies. |
| Task 16 | Acceptance of the spec. |

### References

- Requirement numbers follow `requirements.md` (for example 3.5 is Requirement 3, criterion 5). `docs/qa/test-plan.md` and `docs/security/review.md` use the older `R3.5` form.
