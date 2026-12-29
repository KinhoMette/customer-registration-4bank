# Design Document

Status: draft for owner review. Implements `requirements.md` in this folder. Rules come from `docs/open-questions.md`. The API contract draft is `docs/api/openapi.yaml`.

Nothing in this design is built yet. Creating projects and adding dependencies require owner approval of this design and of the tasks.

## Overview

Individual customer registration in US format. One ASP.NET Core API owns all rules and data. An Angular UI and a React UI submit the same form to it.

## Architecture

```text
Angular UI (web-angular/) ──┐
                            ├── HTTPS/JSON ──> ASP.NET Core API (api/) ──> PostgreSQL (localhost)
React UI (web-react/) ──────┘
                                              future: MCP server ──> API
```

- One API owns all rules and data. The two UIs are clients of the same contract.
- Local development only (C2). The API listens on localhost.

### Technology choices

| Area | Choice | Why |
|---|---|---|
| API runtime | ASP.NET Core on .NET 10 LTS (`net10.0`), minimal APIs. SDK pinned with `global.json` (10.0.x, `rollForward: latestFeature`) | Owner decision. LTS release, supported until Nov 14, 2028, and already installed on the development machine (SDK 10.0.103). Two endpoints, so no controllers. |
| Node.js | Node.js 26 (Active LTS), pinned with `.nvmrc` and `engines` in each `package.json` | Latest LTS line, required range for Angular 22 includes `^26.0.0`. On the development machine it is a portable copy in `C:\Users\84961\tools\node-26`, added to `PATH` per terminal, so other projects keep Node 20. |
| Validation | Hand-written validator classes, no library | Rules are conditional and need exact error codes. Avoids a dependency. |
| Database | PostgreSQL 14 on localhost (port 5432) | Owner decision (installed: 14.24). Widely used with .NET, free, good portfolio value. Native `uuid`, `numeric`, `date`, `timestamptz`, `inet`, and `bytea` types, and a real unique index for duplicates. No feature newer than PostgreSQL 14 is used, so a later upgrade needs no design change. Note: PostgreSQL 14 reached end of life on Nov 12, 2026 and gets no more security fixes. Acceptable only because the database is local with fictitious data. |
| Persistence | EF Core 10 with `Npgsql.EntityFrameworkCore.PostgreSQL` 10.x | Official EF Core provider for PostgreSQL. Its major version must match EF Core 10. |
| Encryption | AES-GCM from `System.Security.Cryptography` | Authenticated encryption, built into .NET, no dependency. |
| Duplicate hash | HMAC-SHA256 from `System.Security.Cryptography` | Keyed hash, built in. |
| Clock | `TimeProvider` (built in) | Lets tests fix the date. |
| API tests | xUnit, `Microsoft.AspNetCore.Mvc.Testing` | Standard for ASP.NET Core integration tests. |
| Angular | Angular 22 (latest major), reactive forms, TypeScript as required by Angular 22 (6.0.x) | Latest stable major. Exact minor fixed by the CLI when task 8.1 starts. |
| React | Latest stable React with TypeScript, created with `create-vite` (`react-ts` template) | Exact versions fixed by the template when task 9.1 starts. |

Dependencies are listed for approval in `tasks.md`. Libraries such as FluentValidation, AutoMapper, MediatR, or a repository layer are intentionally not used.

> Note: decision C7 (`docs/open-questions.md`) supersedes the "no repository layer" statement above for the API. MediatR, AutoMapper, and FluentValidation are still not used.

### Repository layout

```text
customer-registration-4bank/
├── .kiro/                      steering, agents, specs (owner only)
├── docs/
│   ├── api/openapi.yaml        API contract: single source of truth for all clients
│   ├── open-questions.md       questions, assumptions, decisions
│   ├── decisions/              longer decision records, when needed
│   ├── qa/                     test plan and findings
│   └── security/               classification and reviews
├── api/
│   ├── global.json             pins the .NET 10 SDK
│   ├── CustomerRegistration.slnx
│   ├── src/CustomerRegistration.Api/
│   │   ├── Program.cs          host setup, middleware, endpoint mapping
│   │   ├── Customers/          endpoints, request and response records, validator, normalizer
│   │   ├── Consent/            consent record and placeholder text version
│   │   ├── Security/           key options, AES-GCM protector, SSN HMAC
│   │   ├── Data/               DbContext, entities, migrations
│   │   └── Errors/             error codes, messages, problem-details writer
│   ├── tests/CustomerRegistration.Api.Tests/
│   │   ├── Unit/               validators, normalizer, crypto
│   │   ├── Integration/        HTTP tests with WebApplicationFactory
│   │   └── Support/            request builder, fixed clock, test keys, log capture, test database
├── web-angular/                Angular 22 app
├── web-react/                  React + TypeScript app (Vite)
├── tests/e2e/                  cross-component tests (task 11)
├── .editorconfig
└── .gitignore
```

- One API project organized by feature folders, not by technical layers. Two endpoints do not justify separate Domain, Application, and Infrastructure projects.
- Each component has its own folder, build, and dependencies, matching the agents' folder ownership.
- `docs/api/openapi.yaml` lives outside every component, because the API, both UIs, QA, and the future MCP server all read it.
- Note: decision C7 supersedes the single-feature-folder layout shown above and the line "One API project organized by feature folders". The API folders become the four described in "API structure (C7)". The tree above shows the layout before task 17.

#### API structure (C7)

Tactical DDD inside the single project `api/src/CustomerRegistration.Api`:

- `Domain/`: Customer aggregate root with its ConsentRecord entity, value objects (PersonName, DateOfBirth, Ssn, Email, PhoneNumber, Address, Housing, Employment, Money, GovernmentId), and domain error codes. No EF, ASP.NET, or crypto dependencies.
- `Application/`: use cases RegisterCustomer and GetCustomer, and ports ICustomerRepository, ISsnHasher, ISensitiveDataProtector. The clock is `TimeProvider`.
- `Infrastructure/`: EF Core DbContext and mappings, repository, crypto implementations, migrations.
- `Api/`: minimal API endpoints, request and response DTOs, JSON binding, problem mapping.

Dependency rule: Domain depends on nothing. Application depends on Domain. Infrastructure and Api depend on Application and Domain. A reflection test over namespaces enforces it.

Unchanged: the HTTP contract (`docs/api/openapi.yaml`), error codes and messages, validation behavior (all errors returned together, same field paths and codes), the database schema (the migration must produce no schema change), and the security rules. Task 17 carries out the refactor.

## Components and Interfaces

### API endpoints

| Method | Path | Success | Errors |
|---|---|---|---|
| POST | `/api/v1/customers` | 201, `Location: /api/v1/customers/{id}`, body `CustomerResponse` | 400 validation or malformed body, 409 duplicate SSN, 413 body too large, 415 wrong content type |
| GET | `/api/v1/customers/{id}` | 200, body `CustomerResponse` | 400 malformed ID, 404 not found |

No list, search, update, or delete endpoints (R2.5). Full schemas are in `docs/api/openapi.yaml`.

### Request processing order (POST)

1. Size and content-type checks (32 KB limit).
2. JSON parsing. Unknown properties are ignored. Server-owned properties are not in the request model, so they cannot be bound (R1.3, R1.4).
3. Normalization: trim strings, lowercase email, phone to E.164, SSN kept as `###-##-####`.
4. Validation of every field. All errors are collected and returned together (R1.2).
5. Only for a fully valid request: compute the SSN HMAC and insert. A unique index on the HMAC turns a duplicate into a 409, including the concurrent case (R10.3). Validation comes first, so a 409 is only possible for a valid request.
6. One database transaction stores the customer and the consent record.

### Validation strategy

- **Where:** only in the API. The UIs never decide whether data is valid (Requirement 13.6).
- **Shape:** one `CustomerRequestValidator` class with one method per section (name, identity, contact, address, housing, employment, government ID, consent). Each method appends `FieldError(field, code)` to a list. No exceptions for validation failures.
- **Steps:** the endpoint calls the normalizer, then the validator. A non-empty error list becomes a 400 problem response. An empty list continues to persistence.
- **Error catalog:** `Errors/ErrorCodes.cs` holds every code with its fixed English message. The same list appears as `x-error-codes` in the contract. A unit test fails if the two lists differ.
- **Dates:** all "today" checks use the injected `TimeProvider`, converted to a UTC `DateOnly` once per request.
- **Framework errors:** malformed JSON, wrong types, a wrong content type, and an oversized body are caught before the validator and mapped to the same problem format, with no submitted values.

### Validation details that refine the requirements

These close gaps G2 to G25 from `docs/qa/test-plan.md`. They are recorded as `decided-ai` in `docs/open-questions.md` (D1 to D16).

- **Age (G2, G3):** age is computed in whole years on the server UTC date. Accepted when 18 to 120 inclusive. The birthday of someone born on 02/29 is 02/28 in non-leap years (the .NET `AddYears` behavior).
- **Distinct codes (G4):** an impossible date gets `date.invalid`. A real date that fails the age rule gets `dob.too_young` or `dob.too_old`.
- **Null and empty (G8):** omitted and `null` mean "not provided". For optional fields an empty or whitespace string is rejected (`string.empty`). For forbidden conditional fields any value, including an empty string, is rejected (`field.not_allowed`).
- **ID number (G9):** uppercased and stored without spaces. Never returned, not even last4.
- **Duplicate order (G10):** validation first, duplicate check second.
- **Email (G13):** one `@`, local part 1 to 64 characters, domain with at least one dot and labels of letters, digits, and hyphens, total at most 254. No quoted or internationalized addresses.
- **Phone input (G13):** digits are extracted. 10 digits, or 11 digits starting with `1`, are accepted. Anything else is rejected.
- **Names (G14):** typographic apostrophe `’` is accepted and normalized to `'`. Length is counted after NFC normalization in UTF-16 characters. A part must contain at least one letter.
- **Country codes (G15):** ISO 3166-1 alpha-2 list embedded in the API. ID expiration must be at most 20 years after the server date.
- **Consent (G16):** version `consent-v0-placeholder`. A missing user agent is stored as null.
- **Money (G20):** JSON number. Values with more than two decimals are rejected.
- **GUID (G21):** the all-zero GUID is a well-formed ID and returns 404.

### Error format (Requirement 12, G17)

RFC 9457 problem details:

```json
{
  "type": "https://example.com/problems/validation",
  "title": "Validation failed",
  "status": 400,
  "errors": [
    { "field": "address.zip", "code": "zip.invalid_format", "message": "ZIP code must be 5 digits or ZIP+4." }
  ]
}
```

- `field` uses the request JSON path. `code` is stable for tests. `message` is fixed English text that the UIs display as is.
- Messages never contain submitted values (R12.3).
- The same handler runs in Development. No developer exception page (G19).
- Error codes are listed in `docs/api/openapi.yaml`.

### Response headers

- `Cache-Control: no-store` on every response (G11).
- `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`.
- CORS: only the origins in configuration, by default `https://localhost:4200` (Angular) and `https://localhost:5173` (React).

## Data Models

PostgreSQL database `customer_registration` on localhost. Schema changes go through EF Core migrations in `Data/Migrations`.

Database access:
- **Roles:** a `customer_registration_owner` role owns the schema and runs migrations. A `customer_registration_app` role is used by the API at runtime, with `SELECT` and `INSERT` on both tables and no `UPDATE` or `DELETE` on `consent_records`. This makes consent append-only in the database too (S10).
- **Credentials:** connection strings in user-secrets (`ConnectionStrings:CustomerRegistration` for the app role, `ConnectionStrings:CustomerRegistrationMigrations` for the owner role). Never in `appsettings*.json` or the repository.
- **Setup script:** `api/db/setup-local.sql` creates the database and both roles. Passwords are not in the file: the owner passes them as `psql` variables when running it once (for example `psql -U postgres -v app_password=... -v owner_password=... -f api/db/setup-local.sql`). The app role's grants are applied by a step after the first migration.

Column types below use PostgreSQL names. Money uses `numeric(12,2)`, so there is no floating-point rounding.

**customers**

| Column | Type | Notes |
|---|---|---|
| id | uuid, PK | Generated by the API |
| created_at_utc | timestamptz | Server time |
| given_name, middle_name, family_name, suffix | text | middle_name and suffix nullable |
| date_of_birth | date | |
| ssn_encrypted | bytea | AES-GCM: key version, nonce, ciphertext, tag |
| ssn_last4 | char(4) | Display only |
| ssn_hmac | bytea (32 bytes), unique index | Duplicate detection |
| email, phone_e164 | text | |
| street, unit, city, state, zip | text | unit nullable |
| address_start_date | date | |
| housing_status | text | Enum name |
| monthly_housing_payment | numeric(12,2), nullable | |
| employment_status | text | Enum name |
| employer_name, job_title, employment_start_date | nullable | |
| gross_annual_income | numeric(12,2) | |
| id_type, id_issuing_authority | text | |
| id_expiration_date | date | |
| id_number_encrypted | bytea | AES-GCM |
| id_number_last4 | char(4) | Stored, never returned |

**consent_records** (append-only: no update or delete code path, and no `UPDATE` or `DELETE` grant for the app role)

| Column | Type |
|---|---|
| id | uuid, PK |
| customer_id | uuid, FK to customers |
| consent_type | text, `CREDIT_INQUIRY` |
| consent_version | text |
| accepted_at_utc | timestamptz |
| ip_address | inet |
| user_agent | varchar(256), nullable |

## Sensitive Data Handling

- **Keys:** `Crypto:EncryptionKey` and `Crypto:HmacKey`, base64, at least 32 bytes each, from user-secrets in development or environment variables. Never in `appsettings*.json`. Startup fails when a key is missing, too short, or both keys are equal (R11.3, G12).
- **Key version:** one byte stored with each ciphertext, so a future rotation can tell keys apart. Rotation itself is out of scope.
- **Logging:** no request or response body logging, EF Core sensitive data logging off, exception messages are not logged with parameters. Log entries contain the route, status, duration, and customer ID only.
- **Response model:** `CustomerResponse` has `ssnLast4` and no field for the full SSN, ID number, consent record, hash, or ciphertext.

## Contract Consumption

The contract is written first (`docs/api/openapi.yaml`), approved, and frozen. The API implements it, and the UIs consume it.

- **Types in the UIs:** each UI generates its TypeScript types from `docs/api/openapi.yaml` with `openapi-typescript` (dev dependency, pending approval), through an `npm run generate:api` script. The generated file (`src/api/schema.ts` in each app) is committed. After a contract change, the script runs again and the TypeScript compiler shows every place that breaks.
- **HTTP calls:** each UI writes a small hand-made client with two functions, `createCustomer` and `getCustomer`, typed with the generated types. Angular uses `HttpClient`. React uses `fetch`. No generated client library.
- **Error handling in the UIs:** both read the same `ValidationProblem` shape and map `errors[].field` to form controls by the same JSON paths.
- **API base URL:** configuration per app (Angular environment file, Vite `VITE_API_BASE_URL`). Default `https://localhost:7001`.
- **API side:** the API does not generate the contract. An integration test reads `docs/api/openapi.yaml` and checks that every path, operation, status code, and response property name exists in the running API's responses (YAML parsing needs `YamlDotNet` as a test-only dependency, pending approval). This catches drift between the contract and the code.
- **Labels and display names:** they are UI concerns and are not in the contract. Each UI keeps its own copy of the table below. The e2e parity tests (task 11) compare both UIs against this design.

## Front-end Components

Both UIs implement the same screen. Shared definitions in this design are the oracle for parity tests (G18).

### Form order and labels

1. Personal: Given name, Middle name (optional), Family name, Suffix (optional), Date of birth (MM/DD/YYYY), Social Security number.
2. Contact: Email, Phone.
3. Residential address: Street address, Apartment or unit (optional), City, State (select), ZIP code, Living here since (years and months).
4. Housing: Housing status (radio group), Monthly housing payment (shown for RENT, OWN_MORTGAGE, OTHER).
5. Employment: Employment status (radio group), Employer, Job title, Working there since (years and months), shown for employed statuses. Gross annual income.
6. Government ID: ID type (select), ID number, Issuing state or country, Expiration date (MM/DD/YYYY).
7. Consent: one unchecked checkbox with the placeholder text, then Submit.

### Enum display names

| Value | Label |
|---|---|
| OWN_MORTGAGE | Own, with mortgage |
| OWN_FREE_AND_CLEAR | Own, no mortgage |
| RENT | Rent |
| LIVING_WITH_FAMILY | Living with family |
| OTHER | Other |
| EMPLOYED_FULL_TIME | Employed full-time |
| EMPLOYED_PART_TIME | Employed part-time |
| SELF_EMPLOYED | Self-employed |
| RETIRED | Retired |
| STUDENT | Student |
| MILITARY | Military |
| HOMEMAKER | Homemaker |
| UNEMPLOYED | Unemployed |
| DRIVERS_LICENSE | Driver's license |
| STATE_ID | State ID card |
| US_PASSPORT | U.S. passport |
| FOREIGN_PASSPORT | Foreign passport |
| PERMANENT_RESIDENT_CARD | Permanent resident card |
| MILITARY_ID | Military ID |

### UI rules

- **Format helpers allowed (G25):** input masks, showing or hiding conditional fields, required markers, and converting MM/DD/YYYY to ISO. Blocking submit on rule violations is not allowed. The API response decides.
- **Hidden conditional fields** are not sent.
- **Years and months (G5, G6):** the UI uses the browser's local date, subtracts years then months, and clamps the day to the month length. The API still validates the resulting date against its UTC date.
- **Errors (G17):** show `message` from the API next to the field matched by `field`. Errors without a matching field go to a summary at the top. Focus moves to the first error in visual order. Messages are announced through a live region.
- **Submit:** disabled while a request is in flight. On network failure the form keeps its values and shows an accessible error.
- **Success screen:** customer ID, name, and SSN as `***-**-1234`. Nothing else sensitive.
- **Storage:** form state in memory only. Nothing in local storage, session storage, URLs, or the console. No analytics or error tracking.
- **Autocomplete:** `off` for SSN and ID number. Standard tokens for name, email, phone, address, and birthday.

## Error Handling

- 400 with one entry per failing field, all errors returned together.
- 409 for a duplicate SSN, with no data about the existing customer.
- 404 for an unknown customer, 400 for a malformed ID, 413 for a body over 32 KB, 415 for a wrong content type.
- 500 with a generic problem body. No stack traces or internal details in any environment.
- The API does not start when a key is missing, shorter than 32 bytes, or equal to the other key.
- The UIs keep the entered values on network failure and show an accessible error.

## Testing Strategy

The full case list and traceability are in `docs/qa/test-plan.md`. Most tests sit in the API, because the API owns the rules.

| Level | Where | Tool | What it covers |
|---|---|---|---|
| API unit | `api/tests/.../Unit` | xUnit | Every validation rule and boundary, normalizer, AES-GCM and HMAC helpers, error catalog matches the contract |
| API integration | `api/tests/.../Integration` | xUnit, `WebApplicationFactory` | HTTP status codes and bodies, problem format, duplicate and concurrent duplicate, consent row stored, headers, CORS, size limit, contract drift test |
| API leak checks | integration | log capture provider, DB inspection | A sentinel SSN and ID number never appear in responses, logs, or error bodies, and never as plaintext in the database file |
| UI component | each UI | CLI default runner for Angular, Vitest + React Testing Library for React (pending approval) | Labels, conditional fields, date and years-and-months conversion, error mapping by `field`, focus to first error, single submit, masked success screen |
| UI accessibility | each UI | `axe-core` in component tests (pending approval) | No critical or serious violations on the form and the error state |
| End to end | `tests/e2e/` | Proposed in task 11 (for example Playwright), pending approval | Happy path and error display in both UIs against the running API, payload parity |

Rules:
- A fixed clock (2025-06-15T12:00:00Z), test keys, and a fresh PostgreSQL database for every integration test class. The test support code creates `customer_registration_test_<random>` with the migrations applied and drops it at the end. Tests use the real PostgreSQL, not an in-memory provider, so the unique index and the grants behave as in development. The test connection string comes from the `CUSTOMER_REGISTRATION_TEST_DB` environment variable and needs a role allowed to create databases.
- One request builder with a valid default and per-test overrides, so each test changes one field.
- UI component tests stub the HTTP client with responses that follow the contract examples. They do not call the real API.
- Only fictitious data (Requirement 14). Tests are reported as passed only when they were run.
- SSN fixtures that must pass validation use `987-65-4320` to `987-65-4329`. Several secondary sources describe this range as reserved for advertising. The SSA page itself was not checked, so it is recorded as partly verified.

## Future MCP Readiness

The MCP server is not built in this spec. The following choices let it consume the API later without changing the API's shape. None of them adds code beyond what this spec already needs.

- **Contract as the tool source:** every operation has a stable `operationId` (`createCustomer`, `getCustomer`) and a plain `summary` and `description`. A future MCP tool can map one-to-one to an operation.
- **Data classification in the contract:** response fields carry `x-data-classification` (`public`, `personal`, `sensitive`). The MCP server can use it to decide what may reach an LLM context.
- **Safe by default:** responses are already masked, and there is no list or search endpoint, so the API cannot return customer data in bulk.
- **Stable errors:** `code` values do not change once frozen, so a tool can react to them without parsing English messages.
- **Versioned path:** `/api/v1`. A breaking change becomes `/api/v2`, so an MCP client is not broken silently.
- **Safe retries:** a repeated `createCustomer` with the same SSN returns 409 and creates nothing, so a retrying client cannot create duplicates.
- **Trace ID:** every problem response carries the request `traceId`, which an MCP server can log instead of customer data.
- **Prerequisites recorded for the MCP spec:** API authentication with separate scopes (for example `customers:read` and `customers:create`), a read-only MCP client by default, rate limiting, and treating every customer text field as untrusted input (prompt injection). See S19 and S20 in `docs/security/review.md`.

## Out of Scope

Authentication, rate limiting, deployment, key rotation, retention and purge, consent revocation, credit mock, MCP server. See `docs/security/review.md` for what changes before any deployment.
