# Design Document

Status: draft for owner review. Implements `requirements.md` in this folder. Rules come from `docs/open-questions.md`. The API contract draft is `docs/api/openapi.yaml`.

Nothing in this design is built yet. Creating projects and adding dependencies require owner approval of this design and of the tasks.

## Overview

Individual customer registration in US format. One ASP.NET Core API owns all rules and data. An Angular UI and a React UI submit the same form to it.

## Architecture

```text
Angular UI (web-angular/) ──┐
                            ├── HTTPS/JSON ──> ASP.NET Core API (api/) ──> SQLite file (local)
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
| Persistence | EF Core with SQLite | Single file, no server, enough for a local learning project. Supports a unique index for duplicates. |
| Encryption | AES-GCM from `System.Security.Cryptography` | Authenticated encryption, built into .NET, no dependency. |
| Duplicate hash | HMAC-SHA256 from `System.Security.Cryptography` | Keyed hash, built in. |
| Clock | `TimeProvider` (built in) | Lets tests fix the date. |
| API tests | xUnit, `Microsoft.AspNetCore.Mvc.Testing` | Standard for ASP.NET Core integration tests. |
| Angular | Angular 22 (latest major), reactive forms, TypeScript as required by Angular 22 (6.0.x) | Latest stable major. Exact minor fixed by the CLI when task 8.1 starts. |
| React | Latest stable React with TypeScript, created with `create-vite` (`react-ts` template) | Exact versions fixed by the template when task 9.1 starts. |

Dependencies are listed for approval in `tasks.md`. Libraries such as FluentValidation, AutoMapper, or a repository layer are intentionally not used.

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

SQLite file outside version control (`api/data/`, ignored by git).

**customers**

| Column | Type | Notes |
|---|---|---|
| id | GUID, PK | Generated by the API |
| created_at_utc | datetime | Server time |
| given_name, middle_name, family_name, suffix | text | middle_name and suffix nullable |
| date_of_birth | date | |
| ssn_encrypted | blob | AES-GCM: key version, nonce, ciphertext, tag |
| ssn_last4 | text(4) | Display only |
| ssn_hmac | blob(32), unique | Duplicate detection |
| email, phone_e164 | text | |
| street, unit, city, state, zip | text | unit nullable |
| address_start_date | date | |
| housing_status | text | Enum name |
| monthly_housing_payment | decimal, nullable | Stored as TEXT in SQLite to avoid float rounding |
| employment_status | text | Enum name |
| employer_name, job_title, employment_start_date | nullable | |
| gross_annual_income | decimal | Stored as TEXT |
| id_type, id_issuing_authority, id_expiration_date | | |
| id_number_encrypted | blob | AES-GCM |
| id_number_last4 | text(4) | Stored, never returned |

**consent_records** (append-only, no update or delete code path)

| Column | Type |
|---|---|
| id | GUID, PK |
| customer_id | GUID, FK |
| consent_type | text, `CREDIT_INQUIRY` |
| consent_version | text |
| accepted_at_utc | datetime |
| ip_address | text |
| user_agent | text(256), nullable |

## Sensitive Data Handling

- **Keys:** `Crypto:EncryptionKey` and `Crypto:HmacKey`, base64, at least 32 bytes each, from user-secrets in development or environment variables. Never in `appsettings*.json`. Startup fails when a key is missing, too short, or both keys are equal (R11.3, G12).
- **Key version:** one byte stored with each ciphertext, so a future rotation can tell keys apart. Rotation itself is out of scope.
- **Logging:** no request or response body logging, EF Core sensitive data logging off, exception messages are not logged with parameters. Log entries contain the route, status, duration, and customer ID only.
- **Response model:** `CustomerResponse` has `ssnLast4` and no field for the full SSN, ID number, consent record, hash, or ciphertext.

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

- API unit tests for each validator and the crypto helpers. API integration tests through `WebApplicationFactory` with a temporary SQLite database, fixed `TimeProvider`, and test keys.
- Component tests in each UI for field rendering, error display, and conditional fields.
- The full case list and traceability are in `docs/qa/test-plan.md`.
- SSN fixtures that must pass validation use `987-65-4320` to `987-65-4329`. Several secondary sources describe this range as reserved for advertising. The SSA page itself was not checked, so it is recorded as partly verified.

## Out of Scope

Authentication, rate limiting, deployment, key rotation, retention and purge, consent revocation, credit mock, MCP server. See `docs/security/review.md` for what changes before any deployment.
