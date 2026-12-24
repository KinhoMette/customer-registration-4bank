# QA test plan: individual customer registration (US)

Spec: `.kiro/specs/individual-customer-registration/requirements.md` (draft, source of truth for rules and limits).
Decisions: `docs/open-questions.md` (`decision` = owner-approved, `decided-ai` = working rule).
Status of this plan: draft. No test has been written or run. Nothing in this document is a test result.

## 1. Scope, levels, and approach

### 1.1 Scope

In scope: requirements R1 to R14 for the ASP.NET Core API, the Angular front-end, and the React + TypeScript front-end.
Out of scope: everything in the "Out of scope" section of the requirements (credit mock, KYC, update/list/search, authentication, consent revocation, retention jobs, MCP server). Legal correctness of consent text is not tested.

The API is the only place for business rules. Rule tests (boundaries, enums, conditionals, duplicates, secrets) belong to the API levels. Front-end tests check UI behavior, accessibility, parity, and that the UI applies no business rules.

### 1.2 Test levels

| Code | Level | What it covers | Owner of the test code |
|---|---|---|---|
| UNIT | API unit | Validators, normalizers (name trim, email lowercase, phone E.164), SSN structure check, age calculation, masking (last4). Clock is injected. | API developer agent |
| INT | API integration | Real HTTP pipeline against a test database: status codes, problem-details body, persistence, encryption at rest, HMAC duplicate check, concurrency, headers (Cache-Control, CORS), log capture, missing keys. | API developer agent |
| FE | Front-end component | Angular and React components against a mocked API: labels, grouping, masks, payload, error display, focus, double submit, storage. Parity is checked by running the same case list in both. | Front-end agents |
| E2E | End to end | Browser (both front-ends) against the real API and test database. Cross-component flows and parity. | QA, in `tests/e2e/` |
| REV | Inspection | Static review of repository, fixtures, configuration, and DB contents. Not an automated level. Used only where no runtime test is possible (for example R14.1, R11.2). | QA |

QA reviews the tests the developer agents write at UNIT, INT, and FE and reports coverage gaps against section 3. QA writes only E2E tests (later, in `tests/e2e/`) and documents in `docs/qa/`. QA does not fix application code.

### 1.3 Date-dependent tests

- The API gets its "today" from an injected clock (R14.3). Every date-dependent test fixes the clock. No test reads the system clock.
- Reference clock for this plan: **T = 2025-06-15T12:00:00Z** (a fictitious fixed instant). Dates in cases are written as ISO `YYYY-MM-DD` on the wire and relative to T.
- Server date = UTC date of the clock, never the local date. Add cases with the clock at `2025-06-15T23:59:59Z` and `2025-06-16T00:00:00Z`, and run the suite under a non-UTC process time zone (for example UTC+14 and UTC-12) to prove the UTC date is used.
- Leap-year cases use a second clock: **T2 = 2024-02-29T12:00:00Z**, and **T3 = 2026-02-28T12:00:00Z** for the leap-day birthday question.
- The front-end years/months conversion (R5.6) needs a fixed clock in the front-end test too (fake timers). See the gap about which date it uses.

### 1.4 Test data

- Fictitious data only (steering, R14.1). Emails use `example.com`. Phones use `+1 (NPA) 555-01xx` with NPA 2 to 9 (for example `+1 (512) 555-0198`). ID numbers are dummy strings such as `DL0000001`. IPs come only from `192.0.2.0/24`, `198.51.100.0/24`, `203.0.113.0/24`, and `2001:db8::/32`.
- Base valid request (**BASE**): derived from the draft customer in the project steering, with the SSN replaced by a placeholder: Michael Robert Davis, DOB 1988-05-22, `<VALID_FICTITIOUS_SSN>`, `michael.davis@example.com`, `+1 (512) 555-0198`, 412 W 4th St, Apt 12, Austin, TX, 78701, address start 2021-12-15, RENT 1850.00, EMPLOYED_FULL_TIME, employer and title dummy values, employment start 2021-06-15, income 115000.00, DRIVERS_LICENSE `DL0000001` TX expiring 2029-05-31, consent true. Each case changes only the listed fields.
- **SSN fixtures.**
  - Structurally valid fictitious SSNs are written as `<VALID_FICTITIOUS_SSN>`, `<VALID_FICTITIOUS_SSN_2>`, and so on. **Their values are pending confirmation.** The range proposed in `docs/open-questions.md` (987-65-4320 to 987-65-4329) is listed there as unverified. No value is confirmed, and no test may hard-code one until the owner or a verified source confirms a range and the value is recorded in `docs/open-questions.md`.
  - Boundary placeholders for accepted values: `<SSN_AREA_001>`, `<SSN_AREA_665>`, `<SSN_AREA_667>`, `<SSN_AREA_899>`, `<SSN_AREA_900>`, `<SSN_AREA_999>`, `<SSN_GROUP_01>`, `<SSN_SERIAL_0001>`. Each is "a fictitious value with that structural feature", pending confirmation. The confirmed range may not cover every area. If it does not, the accepted-area cases run at UNIT level only, against the validator, using values that are never stored or sent to a real system.
  - Rejected structural values may be written literally because they are unissuable by structure: `000-12-3456`, `666-12-3456`, `123-00-4567`, `123-45-0000`, `000-00-0000`.
  - Leak checks need a unique sentinel for each sensitive field. The SSN sentinel is `<SENTINEL_SSN>` (a placeholder from the confirmed range). Other sentinels: ID number `SENTINELID9Z7Q`, income `7654321.09`, housing payment `4321.09`, DOB `1971-03-09`, IP `203.0.113.77`, plus unique strings in unknown fields and in the user agent.
- Each test creates its own customers with a fresh SSN fixture, or resets the test database. Duplicate and concurrency tests need several distinct valid SSN fixtures, so the confirmed range must hold at least 10 values.
- Test database: disposable, never shared with local development data. Test keys are generated per run and are never committed (R11.2).

### 1.5 Case notation

- Type: P = positive, N = negative, B = boundary.
- "Criterion" is the requirement criterion covered (for example R3.5). Cases derived by inference rather than stated text are marked **(inferred)**, and cases with no source are marked **Question**.
- **PC** = pending contract: cannot be finalized until `docs/api/openapi.yaml` or the design is approved (see section 4).
- Status of every case: Not run.

---

## 2. Traceability matrix

| Req | Topic | Test case IDs |
|---|---|---|
| R1 | Create a customer | TC-R1-001 to TC-R1-014 |
| R2 | Read a customer | TC-R2-001 to TC-R2-009 |
| R3 | Identity fields | TC-R3-001 to TC-R3-052 |
| R4 | Contact data | TC-R4-001 to TC-R4-030 |
| R5 | Address and time at address | TC-R5-001 to TC-R5-033 |
| R6 | Housing | TC-R6-001 to TC-R6-024 |
| R7 | Employment and income | TC-R7-001 to TC-R7-036 |
| R8 | Government ID | TC-R8-001 to TC-R8-033 |
| R9 | Credit inquiry consent | TC-R9-001 to TC-R9-017 |
| R10 | Duplicate detection | TC-R10-001 to TC-R10-010 |
| R11 | Protection of sensitive data | TC-R11-001 to TC-R11-025 |
| R12 | Error response format | TC-R12-001 to TC-R12-008 |
| R13 | Front-end behavior | TC-R13-001 to TC-R13-039 |
| R14 | Test data and constraints | TC-R14-001 to TC-R14-006 |

Criterion-level traceability:

| Criterion | Cases |
|---|---|
| R1.1 | TC-R1-001, 002 |
| R1.2 | TC-R1-003, 004, 005 |
| R1.3 | TC-R1-006 |
| R1.4 | TC-R1-007, 008 |
| R1.5 | TC-R1-009 to 014 |
| R2.1 | TC-R2-001, 002, 008, 009 |
| R2.2 | TC-R2-003 |
| R2.3 | TC-R2-004 |
| R2.4 | TC-R2-005, 006 |
| R2.5 | TC-R2-007 |
| R3.1 | TC-R3-001 to 004, 007, 008 |
| R3.2 | TC-R3-005, 006, 009 to 025 |
| R3.3 | TC-R3-026 to 033 |
| R3.4 | TC-R3-034 |
| R3.5 | TC-R3-035 to 042 |
| R3.6 | TC-R3-043, 044 |
| R3.7 | TC-R3-045 to 049 |
| R3.8 | TC-R3-050 to 052 |
| R4.1 | TC-R4-001 to 011 |
| R4.2 | TC-R4-012 |
| R4.3 | TC-R4-013 to 016, 021 to 027 |
| R4.4 | TC-R4-017 to 020 |
| R4.5 | TC-R4-021 to 030 |
| R5.1 | TC-R5-001 to 011 |
| R5.2 | TC-R5-012 to 018 |
| R5.3 | TC-R5-019 to 026 |
| R5.4 | TC-R5-027 |
| R5.5 | TC-R5-028 to 031 |
| R5.6 | TC-R5-032, 033 and TC-R13-017 to 019 |
| R6.1 | TC-R6-001, 002 |
| R6.2 | TC-R6-003 to 014 |
| R6.3 | TC-R6-015 to 018 |
| R6.4 | TC-R6-019 to 022 |
| R6.5 | TC-R6-023, 024 |
| R7.1 | TC-R7-001, 002 |
| R7.2 | TC-R7-003 to 013 |
| R7.3 | TC-R7-014 to 018 |
| R7.4 | TC-R7-019 to 023 |
| R7.5 | TC-R7-024 to 031 |
| R7.6 | TC-R7-032 to 036 |
| R8.1 | TC-R8-001, 002 |
| R8.2 | TC-R8-003 to 010 |
| R8.3 | TC-R8-011 to 015 |
| R8.4 | TC-R8-016 to 019 |
| R8.5 | TC-R8-020 to 024 |
| R8.6 | TC-R8-025 to 027 |
| R8.7 | TC-R8-028 to 033 |
| R9.1, R9.2 | TC-R9-001 to 006 |
| R9.3 | TC-R9-007 to 012 |
| R9.4 | TC-R9-013, 014 |
| R9.5 | TC-R9-015, 016 |
| R9.6 | TC-R9-017 |
| R10.1 | TC-R10-001 to 004 |
| R10.2 | TC-R10-005 to 007 |
| R10.3 | TC-R10-008 to 010 |
| R11.1 | TC-R11-001 to 004 |
| R11.2 | TC-R11-005 to 008 |
| R11.3 | TC-R11-009 to 012 |
| R11.4 | TC-R11-013 to 017 |
| R11.5 | TC-R11-018 |
| R11.6 | TC-R11-019, 020 |
| R11.7 | TC-R11-021 to 023 |
| R11.8 | TC-R11-024, 025 |
| R12.1 | TC-R12-001 to 003 |
| R12.2 | TC-R12-004 to 006 |
| R12.3 | TC-R12-007, 008 |
| R13.1 | TC-R13-001 to 006 |
| R13.2 | TC-R13-007 to 016 |
| R13.3 | TC-R13-020 to 023 |
| R13.4 | TC-R13-024 to 027 |
| R13.5 | TC-R13-028 to 031 |
| R13.6 | TC-R13-032, 033 |
| R13.7 | TC-R13-034 |
| R13.8 | TC-R13-035, 036 |
| R13.9 | TC-R13-037 |
| R13.10 | TC-R13-038 |
| R13.11 | TC-R13-039 |
| R14.1 | TC-R14-001 to 003 |
| R14.2 | TC-R14-004 |
| R14.3 | TC-R14-005, 006 |

---

## 3. Test cases

Conventions: unless stated, the request is BASE with the listed change, the clock is T, and "rejected" means a validation error response (HTTP 400, problem details) that names the failing field, nothing stored (no customer row, no consent row). "Accepted" means the customer is created (HTTP 201 with a GUID). Exact status codes and field paths are **PC** until the contract is approved.

### R1 Create a customer

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R1-001 | BASE request is accepted. Response holds a GUID. One customer row and one consent row exist. | P | INT | R1.1 | Status code and response shape PC. |
| TC-R1-002 | Same flow through each front-end with the draft customer data. Success screen appears. | P | E2E | R1.1 | Angular and React. |
| TC-R1-003 | Request with five invalid fields (for example under-18 DOB, bad SSN, bad ZIP, income -1, expired ID). All five are reported in one response. Nothing is stored. | N | INT | R1.2 | |
| TC-R1-004 | Remove each required field one at a time (given name, family name, DOB, SSN, email, phone, street, city, state, ZIP, address start date, housing status, employment status, income, ID type, ID number, ID authority, ID expiration, consent). Each is rejected and names that field. | N | INT | R1.2 | Parameterized. One run per field. |
| TC-R1-005 | Required field present as `null` and as empty string for each required field. Rejected, nothing stored. | N | UNIT | R1.2 | Null versus omitted is a gap (G8). |
| TC-R1-006 | Unknown top-level and nested fields (for example `"nickname"`, `"isAdmin": true`) are ignored. Customer is created. The fields are not stored or returned. | P | INT | R1.3 | |
| TC-R1-007 | Client supplies `id`, `createdAt`, `consent.timestamp`, `consent.ip`, `consent.version`. Response ID is a new server GUID and differs from the supplied one. Stored creation time equals the clock. Consent timestamp equals the clock. Consent IP is the connection IP. Consent version is the server value. | N | INT | R1.4 | Field names PC. |
| TC-R1-008 | Supplied `id` equal to an existing customer ID cannot overwrite or collide with that customer. | N | INT | R1.4 | Inferred from R1.4. |
| TC-R1-009 | Malformed JSON (truncated body, trailing comma). Rejected with an error body that contains none of the submitted values. | N | INT | R1.5 | Use sentinel values inside the body. |
| TC-R1-010 | Empty body with `Content-Type: application/json`, and no body at all. Rejected. | N | INT | R1.5 | |
| TC-R1-011 | Wrong content type: `text/plain`, `application/x-www-form-urlencoded`, `application/xml`, and a missing content type. Rejected (expected 415 or 400). | N | INT | R1.5 | Status PC. |
| TC-R1-012 | Body above the size limit is rejected. Body exactly at the limit is accepted when otherwise valid. | B | INT | R1.5 | **PC**: the limit value is not specified (G7). |
| TC-R1-013 | Wrong JSON types: string where a number is expected (income `"abc"`), number where a string is expected (given name `123`), array or object where a scalar is expected. Rejected with no submitted value in the error. | N | INT | R1.5 | |
| TC-R1-014 | The error body of every rejection in TC-R1-009 to 013 contains no sentinel substring. | N | INT | R1.5 | Overlaps R11.5 and R12.3. |

### R2 Read a customer

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R2-001 | GET an existing ID returns the stored data. SSN appears only as last4. ID number appears only as last4. | P | INT | R2.1 | Field names PC. |
| TC-R2-002 | GET returns values normalized on save: email in lowercase, phone in E.164, names trimmed, dates in ISO. | P | INT | R2.1 | PC for the exact representation. |
| TC-R2-003 | GET with a well-formed unknown GUID returns not found. The body has no data. | N | INT | R2.2 | |
| TC-R2-004 | GET with an invalid ID (`abc`, `123`, `12345678-1234-1234-1234-12345678901` (one digit short), SQL-like text, 200-character string) returns bad request. | N | INT | R2.3 | The all-zero GUID is a question (G21). |
| TC-R2-005 | For a customer created with `<SENTINEL_SSN>` and `SENTINELID9Z7Q`, the full GET body does not contain the full SSN, the full ID number, any consent field (version, timestamp, IP, user agent), any hash, or any ciphertext. Also check for base64 or hex blobs. | N | INT | R2.4 | |
| TC-R2-006 | The 201 response of the create call has the same leak check as TC-R2-005. | N | INT | R2.4 | R2.4 says "any response". |
| TC-R2-007 | `GET /customers` (list), a search query, `PUT`, `PATCH`, and `DELETE` on a customer ID return not found or method not allowed. No data changes. | N | INT | R2.5 | Routes PC. |
| TC-R2-008 | Last4 values are the last four characters of the SSN and of the ID number. | B | UNIT | R2.1 | |
| TC-R2-009 | ID number of exactly 4 characters: shows what in the response? | B | UNIT | R2.1 | **Question** (G9): the whole number would be shown. |

### R3 Identity fields

Name cases use the given name unless stated. The same set applies to the family name where marked "all parts".

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R3-001 | Given name missing, null, empty, or only spaces. Rejected. | N | UNIT | R3.1 | |
| TC-R3-002 | Family name missing, null, empty, or only spaces. Rejected. | N | UNIT | R3.1 | |
| TC-R3-003 | Middle name omitted is accepted. | P | UNIT | R3.1 | |
| TC-R3-004 | Suffix omitted is accepted. | P | UNIT | R3.1 | |
| TC-R3-005 | Given name of 1 character (`A`) accepted. | B | UNIT | R3.2 | |
| TC-R3-006 | Given name of 50 letters accepted. | B | UNIT | R3.2 | |
| TC-R3-007 | Given name of 51 letters rejected. | B | UNIT | R3.2 | |
| TC-R3-008 | Middle name empty string `""`: accepted as omitted or rejected? | B | UNIT | R3.1 | **Question** (G8). |
| TC-R3-009 | Family name of 50 accepted and of 51 rejected. | B | UNIT | R3.2 | |
| TC-R3-010 | Middle name of 50 accepted and of 51 rejected. | B | UNIT | R3.2 | |
| TC-R3-011 | 50 letters plus a leading and a trailing space accepted, and stored trimmed (50 characters). Length is counted after trim. | B | UNIT | R3.2 | |
| TC-R3-012 | 51 letters plus spaces rejected. | B | UNIT | R3.2 | |
| TC-R3-013 | Accented letters accepted: `José`, `Zoë`, `Łukasz`, `Müller`. | P | UNIT | R3.2 | |
| TC-R3-014 | Apostrophe accepted: `O'Brien`. Typographic apostrophe `O’Brien`: accepted or rejected? | P | UNIT | R3.2 | The second part is a **Question** (G14). |
| TC-R3-015 | Hyphen accepted: `Anne-Marie`. | P | UNIT | R3.2 | |
| TC-R3-016 | Period and inner space accepted: `St. John`, `De La Cruz`. | P | UNIT | R3.2 | |
| TC-R3-017 | Digits rejected: `Mich4el`. | N | UNIT | R3.2 | |
| TC-R3-018 | Symbols rejected: `Mike_`, `Mike@`, `Mike#`, `Mike/`, `<script>`. | N | UNIT | R3.2 | |
| TC-R3-019 | Emoji and control characters (tab, newline, NUL) rejected. | N | UNIT | R3.2 | |
| TC-R3-020 | Non-Latin letters (`李`, `Дмитрий`) accepted because they are Unicode letters. | P | UNIT | R3.2 | |
| TC-R3-021 | Internal multiple spaces (`Anne   Marie`): stored as given or collapsed? | B | UNIT | R3.2 | **Question** (G14). |
| TC-R3-022 | Suffix `Jr.` and `III` accepted. | P | UNIT | R3.2 | |
| TC-R3-023 | Suffix of 10 characters accepted, 11 rejected. | B | UNIT | R3.2 | |
| TC-R3-024 | Suffix with digits (`3rd`) rejected. | N | UNIT | R3.2 | |
| TC-R3-025 | Name part that is only punctuation (`-`, `'`, `.`) : accepted or rejected? Spec allows the characters, requires 1 to 50. | B | UNIT | R3.2 | **Question** (G14). |
| TC-R3-026 | DOB `1988-05-22` accepted. | P | UNIT | R3.3 | |
| TC-R3-027 | DOB `2000-02-29` accepted (leap year). | B | UNIT | R3.3 | |
| TC-R3-028 | DOB `1900-02-29` rejected (1900 is not a leap year). | B | UNIT | R3.3 | Also fails the age rule. Verify the calendar error independently with the age check disabled or at unit level (G4). |
| TC-R3-029 | DOB `2001-02-29` rejected (not a leap year). | N | UNIT | R3.3 | |
| TC-R3-030 | DOB `1988-02-30`, `1988-04-31`, `1988-13-01`, `1988-00-10`, `1988-01-00`, `1988-06-31` rejected. | N | UNIT | R3.3 | |
| TC-R3-031 | Dates in a wrong shape rejected by the API: `05/22/1988`, `1988-5-22`, `19880522`, `1988-05-22T00:00:00Z`, `22-05-1988`, `May 22 1988`. | N | INT | R3.3 | **PC**: wire format is ISO per Q21. Timestamp acceptance is a **Question**. |
| TC-R3-032 | DOB missing, null, or empty rejected. | N | UNIT | R3.3 | |
| TC-R3-033 | Year `0000`, `0001`, and `10000` rejected. | N | UNIT | R3.3 | |
| TC-R3-034 | DOB `2025-06-16` (tomorrow) rejected as a future date. DOB `2025-06-15` (today) rejected because age is 0. Each case names the right rule. | N | UNIT | R3.4 | Error code distinction PC. |
| TC-R3-035 | Age exactly 18 on the server date: DOB `2007-06-15` with clock T accepted. | B | UNIT | R3.5 | |
| TC-R3-036 | One day short of 18: DOB `2007-06-16` with clock T rejected. | B | UNIT | R3.5 | |
| TC-R3-037 | One day past 18: DOB `2007-06-14` accepted. | B | UNIT | R3.5 | |
| TC-R3-038 | Same DOB `2007-06-15` with clock `2025-06-14T23:59:59Z` rejected, and with clock `2025-06-15T00:00:00Z` accepted. Proves the server date, not a time of day, decides. | B | UNIT | R3.5 | |
| TC-R3-039 | Same DOB `2007-06-15` run in a process time zone of UTC+14 and UTC-12 with clock T. Same result as TC-R3-035. | B | INT | R3.5 | UTC server date. |
| TC-R3-040 | Age exactly 120: DOB `1905-06-15` with clock T accepted. DOB `1905-06-16` accepted. | B | UNIT | R3.5 | |
| TC-R3-041 | Turns 121 on the server date: DOB `1904-06-15` rejected. DOB `1904-06-16` (still 120) accepted. | B | UNIT | R3.5 | **Question** (G2): "older than 120" is ambiguous for the days after the 120th birthday. |
| TC-R3-042 | Leap-day birthday: DOB `2008-02-29`. With clock T3 (`2026-02-28`) and with clock `2026-03-01`, which day counts as 18? | B | UNIT | R3.5 | **Question** (G3). Expected value needs an owner rule. |
| TC-R3-043 | SSN `<VALID_FICTITIOUS_SSN>` accepted. | P | UNIT | R3.6 | Value pending confirmation. |
| TC-R3-044 | SSN missing, null, or empty rejected. | N | UNIT | R3.6 | |
| TC-R3-045 | Area `000` rejected: `000-12-3456`. | N | UNIT | R3.7 | |
| TC-R3-046 | Area `666` rejected: `666-12-3456`. Neighbors `<SSN_AREA_665>` and `<SSN_AREA_667>` accepted. | B | UNIT | R3.7 | Placeholders pending confirmation. |
| TC-R3-047 | Group `00` rejected: `123-00-4567`. `<SSN_GROUP_01>` accepted. | B | UNIT | R3.7 | |
| TC-R3-048 | Serial `0000` rejected: `123-45-0000`. `<SSN_SERIAL_0001>` accepted. | B | UNIT | R3.7 | |
| TC-R3-049 | Areas `<SSN_AREA_001>`, `<SSN_AREA_899>`, `<SSN_AREA_900>`, and `<SSN_AREA_999>` accepted. The sample `000-00-0000` rejected. | B | UNIT | R3.7 | Accepted values pending confirmation. 900 and above are explicitly accepted by R3.7. |
| TC-R3-050 | SSN without hyphens rejected: `123456789`. | N | UNIT | R3.8 | |
| TC-R3-051 | Other shapes rejected: `123-456-789`, `12-345-6789`, `123 45 6789`, `123-45-678`, `123-45-67890`, `ABC-DE-FGHI`, `123–45–6789` (en dash), fullwidth digits. | N | UNIT | R3.8 | |
| TC-R3-052 | SSN with leading or trailing spaces or newline. | N | UNIT | R3.8 | **Question** (G8): trim not specified. |

### R4 Contact data

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R4-001 | `michael.davis@example.com` accepted. | P | UNIT | R4.1 | |
| TC-R4-002 | `Michael.Davis@Example.COM` accepted and stored as `michael.davis@example.com`. | P | INT | R4.1 | |
| TC-R4-003 | Email of exactly 254 characters (valid syntax, local part within limits) accepted. | B | UNIT | R4.1 | Local-part limit is a gap (G13). |
| TC-R4-004 | Email of 255 characters rejected. | B | UNIT | R4.1 | |
| TC-R4-005 | Email missing, null, empty rejected. | N | UNIT | R4.1 | |
| TC-R4-006 | Invalid syntax rejected: `plainaddress`, `@example.com`, `a@`, `a@@example.com`, `a b@example.com`, `a@example`, `a@.com`, `a@example..com`. | N | UNIT | R4.1 | The syntax standard is unspecified (G13). |
| TC-R4-007 | Plus tag `a+b@example.com` and dot-local `a.b@example.com` accepted. | P | UNIT | R4.1 | |
| TC-R4-008 | Email with leading or trailing spaces: trimmed or rejected? | B | UNIT | R4.1 | **Question** (G8). |
| TC-R4-009 | Two emails or a list in one field (`a@example.com,b@example.com`) rejected. | N | UNIT | R4.1 | "One email address". |
| TC-R4-010 | Internationalized email (`josé@example.com`): accepted or rejected? | B | UNIT | R4.1 | **Question** (G13). |
| TC-R4-011 | Stored email lowercase, checked directly in the database. | P | INT | R4.1 | |
| TC-R4-012 | Two customers with the same email (different SSNs) are both created. | P | INT | R4.2 | |
| TC-R4-013 | Phone `+1 (512) 555-0198` accepted. | P | UNIT | R4.3 | |
| TC-R4-014 | Phone missing, null, empty rejected. | N | UNIT | R4.3 | |
| TC-R4-015 | Area code starting with 2 (`+1 (212) 555-0198`) and 9 (`+1 (912) 555-0198`) accepted. | B | UNIT | R4.3 | |
| TC-R4-016 | Exchange starting with 2 and 9 accepted. | B | UNIT | R4.3 | |
| TC-R4-017 | Shape `512-555-0198` accepted and stored as `+15125550198`. | P | UNIT | R4.4 | |
| TC-R4-018 | Shapes accepted and stored as E.164: `+1 (512) 555-0198`, `(512) 555-0198`, `512.555.0198`, `5125550198`, `+15125550198`, `+1 512 555 0198`, `1-512-555-0198`. | P | UNIT | R4.4 | The accepted list is "common shapes", not exhaustive (G13). `1-512...` and `5125550198` are inferred. |
| TC-R4-019 | Stored phone is E.164 in the database and in the GET response. | P | INT | R4.4 | |
| TC-R4-020 | Leading and trailing spaces around a valid phone. | B | UNIT | R4.4 | **Question** (G8). |
| TC-R4-021 | Area code starting with 0 (`+1 (012) 555-0198`) rejected. | N | UNIT | R4.5 | |
| TC-R4-022 | Area code starting with 1 (`+1 (112) 555-0198`) rejected. | N | UNIT | R4.5 | |
| TC-R4-023 | Exchange starting with 0 (`+1 (512) 055-0198`) rejected. | N | UNIT | R4.5 | |
| TC-R4-024 | Exchange starting with 1 (`+1 (512) 155-0198`) rejected. | N | UNIT | R4.5 | |
| TC-R4-025 | Other country code rejected: `+44 20 7946 0958`, `+52 55 5550 0198`. | N | UNIT | R4.5 | |
| TC-R4-026 | Wrong digit count rejected: 9 digits (`512-555-019`), 11 digits after +1 (`+1 512 555 01980`), 7 digits (`555-0198`). | N | UNIT | R4.5 | |
| TC-R4-027 | Letters, extensions, and symbols rejected: `512-555-CALL`, `512-555-0198 x12`, `512-555-0198;ext=1`. | N | UNIT | R4.5 | Extension handling is a **Question** (G13). |
| TC-R4-028 | Two numbers in one field rejected. | N | UNIT | R4.3 | "One US phone number". |
| TC-R4-029 | Unbalanced parentheses `+1 (512 555-0198` rejected. | N | UNIT | R4.5 | Inferred. |
| TC-R4-030 | Phone as JSON number (`5125550198`) instead of a string. | N | INT | R4.5 | **Question**: type handling not specified. |

### R5 Residential address and time at address

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R5-001 | Street of 1 character accepted. Street of 100 accepted. Street of 101 rejected. | B | UNIT | R5.1 | |
| TC-R5-002 | Street missing, null, empty, or only spaces rejected. | N | UNIT | R5.1 | |
| TC-R5-003 | City of 1 and 60 accepted. City of 61 rejected. | B | UNIT | R5.1 | |
| TC-R5-004 | City missing, null, empty rejected. | N | UNIT | R5.1 | |
| TC-R5-005 | Unit omitted accepted. | P | UNIT | R5.1 | |
| TC-R5-006 | Unit of 1 and 30 accepted. Unit of 31 rejected. | B | UNIT | R5.1 | |
| TC-R5-007 | Unit empty string: accepted as omitted or rejected? | B | UNIT | R5.1 | **Question** (G8). |
| TC-R5-008 | Street `412 W 4th St`, unit `Apt 12`, city `Austin` accepted and stored as given. | P | INT | R5.1 | |
| TC-R5-009 | Street and city with Unicode letters and punctuation (`Cañon St`, `St. Paul`). | P | UNIT | R5.1 | **Question**: allowed characters for street and city are not specified (G14). |
| TC-R5-010 | Street, city, or unit with control characters rejected. | N | UNIT | R5.1 | Inferred. |
| TC-R5-011 | Leading and trailing spaces on street, city, unit: trimmed? | B | UNIT | R5.1 | **Question** (G8). |
| TC-R5-012 | State `TX` accepted. | P | UNIT | R5.2 | |
| TC-R5-013 | State `DC` accepted. | P | UNIT | R5.2 | |
| TC-R5-014 | All 50 state codes and `DC` accepted (51 values, table-driven). | P | UNIT | R5.2 | |
| TC-R5-015 | Territories rejected: `PR`, `GU`, `VI`, `AS`, `MP`. Military codes `AA`, `AE`, `AP` rejected. | N | UNIT | R5.2 | Q12: territories and military out of scope. |
| TC-R5-016 | Lowercase `tx` and mixed case `Tx` rejected. | N | UNIT | R5.2 | |
| TC-R5-017 | Unknown or wrong shape rejected: `XX`, `Texas`, `T`, `TXX`, `T1`, `12`. | N | UNIT | R5.2 | |
| TC-R5-018 | State missing, null, empty rejected. | N | UNIT | R5.2 | |
| TC-R5-019 | ZIP `78701` accepted. | P | UNIT | R5.3 | |
| TC-R5-020 | ZIP+4 `78701-1234` accepted. | P | UNIT | R5.3 | |
| TC-R5-021 | ZIP with 4 digits `7870` rejected. | N | UNIT | R5.3 | |
| TC-R5-022 | ZIP with 6 digits `787011` rejected. | N | UNIT | R5.3 | |
| TC-R5-023 | Malformed ZIP+4 rejected: `78701-123`, `78701-12345`, `78701-`, `-1234`, `78701 1234`, `787011234`, `78701_1234`. | N | UNIT | R5.3 | |
| TC-R5-024 | ZIP with letters rejected: `7870A`, `K1A 0B1`. | N | UNIT | R5.3 | |
| TC-R5-025 | ZIP missing, null, empty rejected. | N | UNIT | R5.3 | |
| TC-R5-026 | Mismatched state and ZIP (`TX` with `10001`) accepted, since there is no consistency check. PO Box street accepted. | P | UNIT | R5.3 | Q12 says no state-ZIP check and no PO Box check. |
| TC-R5-027 | Address start date missing, null, empty rejected. | N | UNIT | R5.4 | |
| TC-R5-028 | Start date equal to the server date (`2025-06-15`) accepted. | B | UNIT | R5.5 | |
| TC-R5-029 | Start date `2025-06-16` (one day in the future) rejected. | B | UNIT | R5.5 | |
| TC-R5-030 | Start date one day before the DOB rejected. Start date equal to the DOB: accepted. | B | UNIT | R5.5 | The "equal to DOB" half is **(inferred)**: the text says "before the date of birth". |
| TC-R5-031 | Start date `2025-06-15` with clock `2025-06-14T23:59:59Z` rejected (future). Same under UTC+14 process time zone. | B | UNIT | R5.5 | |
| TC-R5-032 | Front-end conversion with clock T: 3 years 6 months gives start date `2021-12-15`. 0 years 0 months gives `2025-06-15`. | P | FE | R5.6 | Both front-ends. Which clock the UI uses is a gap (G5). |
| TC-R5-033 | Clamping: with clock `2025-03-31`, 0 years 1 month gives `2025-02-28`. With clock `2024-02-29`, 1 year 0 months gives `2023-02-28`. With clock `2025-03-31`, 1 year 1 month gives `2024-02-29`. 12 months gives the same as 1 year. | B | FE | R5.6 | Order of year and month subtraction is a gap (G6). |

### R6 Housing

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R6-001 | Each of the five status values accepted with a suitable payment (`OWN_MORTGAGE` 1500.00, `OWN_FREE_AND_CLEAR` omitted, `RENT` 1850.00, `LIVING_WITH_FAMILY` omitted, `OTHER` omitted). | P | UNIT | R6.1 | |
| TC-R6-002 | Housing status missing, null, empty rejected. | N | UNIT | R6.1 | |
| TC-R6-003 | `RENT` with payment `0.01` accepted. | B | UNIT | R6.2 | |
| TC-R6-004 | `RENT` with payment `0.00` and `0` rejected. | B | UNIT | R6.2 | |
| TC-R6-005 | `RENT` with payment `100000.00` accepted. | B | UNIT | R6.2 | |
| TC-R6-006 | `RENT` with payment `100000.01` rejected. | B | UNIT | R6.2 | |
| TC-R6-007 | `RENT` with payment `1850` (no decimals) and `1850.5` accepted. | P | UNIT | R6.2 | |
| TC-R6-008 | `RENT` with payment `1850.001` and `0.001` rejected (more than two decimals). | N | UNIT | R6.2 | |
| TC-R6-009 | `RENT` with negative payment `-1` and `-0.01` rejected. | N | UNIT | R6.2 | |
| TC-R6-010 | `RENT` with payment missing or null rejected. | N | UNIT | R6.2 | |
| TC-R6-011 | `RENT` with non-numeric payment (`"abc"`, `"1,850.00"`, `"$1850"`) rejected. | N | UNIT | R6.2 | JSON type handling PC (G20). |
| TC-R6-012 | `OWN_MORTGAGE` repeats the cases `0.01` accepted, `0.00` rejected, `100000.00` accepted, `100000.01` rejected, missing rejected. | B | UNIT | R6.2 | Table-driven with TC-R6-003 to 010. |
| TC-R6-013 | Payment above range by a wide margin (`1e9`, `99999999999999999999`) rejected without error or overflow. | N | UNIT | R6.2 | |
| TC-R6-014 | Payment scientific notation `1.85e3`. | B | UNIT | R6.2 | **Question** (G20). |
| TC-R6-015 | `OWN_FREE_AND_CLEAR` with payment `1000.00` rejected. | N | UNIT | R6.3 | |
| TC-R6-016 | `LIVING_WITH_FAMILY` with payment `1000.00` rejected. | N | UNIT | R6.3 | |
| TC-R6-017 | `OWN_FREE_AND_CLEAR` and `LIVING_WITH_FAMILY` with payment omitted accepted. | P | UNIT | R6.3 | |
| TC-R6-018 | `OWN_FREE_AND_CLEAR` and `LIVING_WITH_FAMILY` with payment `0`, `0.00`, or explicit `null`. | B | UNIT | R6.3 | **Question** (G8). "Contains" is ambiguous. |
| TC-R6-019 | `OTHER` with payment omitted accepted. | P | UNIT | R6.4 | |
| TC-R6-020 | `OTHER` with `0.01` and `100000.00` accepted. | B | UNIT | R6.4 | |
| TC-R6-021 | `OTHER` with `100000.01` rejected. | B | UNIT | R6.4 | |
| TC-R6-022 | `OTHER` with `0.00`: rejected as outside the range? | B | UNIT | R6.4 | "Same range" implies rejected **(inferred)**. Confirm. |
| TC-R6-023 | Housing status in lowercase (`rent`), mixed case (`Rent`), padded (` RENT`), unknown (`MORTGAGE`, `OWN`), empty, and numeric (`2`, `0`) rejected. | N | UNIT | R6.5 | |
| TC-R6-024 | Numeric enum value sent as JSON number (`2`) rejected, and the enum serializer does not accept ordinals. | N | INT | R6.5 | Same check for employment status and ID type (TC-R7-002, TC-R8-002). |

### R7 Employment and income

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R7-001 | Each of the eight employment status values accepted with the right companion fields. | P | UNIT | R7.1 | |
| TC-R7-002 | Lowercase, unknown, padded, empty, missing, and numeric values rejected. | N | UNIT | R7.1 | |
| TC-R7-003 | `EMPLOYED_FULL_TIME` with employer, title, start date, accepted. | P | UNIT | R7.2 | |
| TC-R7-004 | Same three fields accepted for `EMPLOYED_PART_TIME`, `SELF_EMPLOYED` (employer = business name), and `MILITARY` (employer = unit name). | P | UNIT | R7.2 | |
| TC-R7-005 | For each of the four statuses, omit employer: rejected, field named. | N | UNIT | R7.2 | Table-driven. |
| TC-R7-006 | For each of the four statuses, omit job title: rejected. | N | UNIT | R7.2 | |
| TC-R7-007 | For each of the four statuses, omit employment start date: rejected. | N | UNIT | R7.2 | |
| TC-R7-008 | Employer of 1 and 100 characters accepted. 101 rejected. | B | UNIT | R7.2 | |
| TC-R7-009 | Job title of 1 and 100 characters accepted. 101 rejected. | B | UNIT | R7.2 | |
| TC-R7-010 | Employer or job title empty or whitespace only rejected. | N | UNIT | R7.2 | |
| TC-R7-011 | Employer with `&`, digits, apostrophe, and Unicode (`AT&T`, `Dell Technologies`, `3M`, `Ben & Jerry's`) accepted. | P | UNIT | R7.2 | Allowed characters not specified (G14). |
| TC-R7-012 | Employer or title with control characters rejected. | N | UNIT | R7.2 | Inferred. |
| TC-R7-013 | Employer or title with leading and trailing spaces. | B | UNIT | R7.2 | **Question** (G8). |
| TC-R7-014 | `RETIRED` with employer rejected. | N | UNIT | R7.3 | |
| TC-R7-015 | `STUDENT` with job title rejected. | N | UNIT | R7.3 | |
| TC-R7-016 | `HOMEMAKER` with employment start date rejected. | N | UNIT | R7.3 | |
| TC-R7-017 | `UNEMPLOYED` with all three rejected, and each is named in the error. | N | UNIT | R7.3 | |
| TC-R7-018 | The four statuses with none of the three fields accepted. With explicit `null` or empty string: **Question** (G8). | P | UNIT | R7.3 | |
| TC-R7-019 | Employment start date equal to the server date accepted. | B | UNIT | R7.4 | |
| TC-R7-020 | Start date `2025-06-16` rejected (future). | B | UNIT | R7.4 | |
| TC-R7-021 | Start date one day before the DOB rejected. Equal to DOB: accepted. | B | UNIT | R7.4 | "Equal" half **(inferred)**. |
| TC-R7-022 | Malformed start dates rejected (`2025-02-30`, `06/15/2025`, `abc`). | N | UNIT | R7.4 | Wire format PC. |
| TC-R7-023 | Start date `2025-06-15` with clock `2025-06-14T23:59:59Z` rejected. | B | UNIT | R7.4 | |
| TC-R7-024 | Income `0` and `0.00` accepted for every one of the eight statuses. | B | UNIT | R7.5 | |
| TC-R7-025 | Income `10000000.00` accepted. | B | UNIT | R7.5 | |
| TC-R7-026 | Income `10000000.01` rejected. | B | UNIT | R7.5 | |
| TC-R7-027 | Income `0.01` accepted. | B | UNIT | R7.5 | |
| TC-R7-028 | Income `115000` and `115000.5` accepted. | P | UNIT | R7.5 | |
| TC-R7-029 | Income missing or null rejected for every status (including `UNEMPLOYED`). | N | UNIT | R7.5 | |
| TC-R7-030 | Stored income equals the submitted value to the cent (`115000.10`, `0.07`), no floating-point drift. | P | INT | R7.5 | |
| TC-R7-031 | Income accepted and returned with no loss for `9999999.99`. | B | INT | R7.5 | |
| TC-R7-032 | Negative income `-0.01` and `-1` rejected. | N | UNIT | R7.6 | |
| TC-R7-033 | Non-numeric income (`"abc"`, `"1e3"`, `"1,000"`, `"$1000"`, `""`) rejected. | N | UNIT | R7.6 | Scientific notation is a **Question** (G20). |
| TC-R7-034 | Income with three decimals (`100.001`) and `0.001` rejected. | N | UNIT | R7.6 | |
| TC-R7-035 | Income above max by a wide margin (`1e20`, `99999999999999999999.99`) rejected without error. | N | UNIT | R7.6 | |
| TC-R7-036 | Income `NaN`, `Infinity`, or a string `"NaN"` rejected. | N | UNIT | R7.6 | |

### R8 Government ID

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R8-001 | Each of the six ID types accepted with a valid authority. | P | UNIT | R8.1 | |
| TC-R8-002 | Lowercase, unknown (`PASSPORT`), padded, empty, missing, and numeric ID type rejected. | N | UNIT | R8.1 | |
| TC-R8-003 | ID number of 4 characters (`AB12`) accepted. | B | UNIT | R8.2 | |
| TC-R8-004 | ID number of 3 characters rejected. | B | UNIT | R8.2 | |
| TC-R8-005 | ID number of 30 characters accepted. | B | UNIT | R8.2 | |
| TC-R8-006 | ID number of 31 characters rejected. | B | UNIT | R8.2 | |
| TC-R8-007 | ID number with a hyphen, space, slash, or symbol (`DL-0000001`, `DL 0000001`) rejected. | N | UNIT | R8.2 | |
| TC-R8-008 | ID number missing, null, empty rejected. | N | UNIT | R8.2 | |
| TC-R8-009 | Digits only (`00000000`), letters only, and mixed accepted. Lowercase letters accepted. Stored case: preserved or uppercased? | P | UNIT | R8.2 | Case handling is a **Question** (G9). |
| TC-R8-010 | Unicode letters or digits (`ÅÅÅÅ1234`, Arabic-Indic digits) in the ID number. | N | UNIT | R8.2 | **Question**: "letters or digits" may mean ASCII only (G14). |
| TC-R8-011 | `DRIVERS_LICENSE` with `TX` accepted. | P | UNIT | R8.3 | |
| TC-R8-012 | `STATE_ID` with `CA` and with `DC` accepted. | P | UNIT | R8.3 | |
| TC-R8-013 | `DRIVERS_LICENSE` with `US` rejected. | N | UNIT | R8.3 | |
| TC-R8-014 | `DRIVERS_LICENSE` or `STATE_ID` with `XX`, `tx`, `Texas`, `PR`, `MX`, empty, missing rejected. | N | UNIT | R8.3 | |
| TC-R8-015 | All 50 states and `DC` accepted for `DRIVERS_LICENSE` (51 values, table-driven). | P | UNIT | R8.3 | |
| TC-R8-016 | `US_PASSPORT` with `US` accepted. | P | UNIT | R8.4 | |
| TC-R8-017 | `PERMANENT_RESIDENT_CARD` with `US` accepted. | P | UNIT | R8.4 | |
| TC-R8-018 | `MILITARY_ID` with `US` accepted. | P | UNIT | R8.4 | |
| TC-R8-019 | `US_PASSPORT`, `PERMANENT_RESIDENT_CARD`, and `MILITARY_ID` each with `TX`, `MX`, `us`, empty, missing rejected. | N | UNIT | R8.4 | |
| TC-R8-020 | `FOREIGN_PASSPORT` with `MX` accepted. Also `CA`, `GB`. | P | UNIT | R8.5 | `CA` here is a country (Canada), not a state. |
| TC-R8-021 | `FOREIGN_PASSPORT` with `US` rejected. | N | UNIT | R8.5 | |
| TC-R8-022 | `FOREIGN_PASSPORT` with `mx` (lowercase), `M`, `MEX`, `M1`, empty, missing rejected. | N | UNIT | R8.5 | |
| TC-R8-023 | `FOREIGN_PASSPORT` with `ZZ`, `XX`, `AA` (two uppercase letters that are not assigned country codes). | B | UNIT | R8.5 | **Question** (G15). |
| TC-R8-024 | `FOREIGN_PASSPORT` with a US state code (`TX`) : accepted as a country code, since `TX` is not `US`? | B | UNIT | R8.5 | **Question** (G15). |
| TC-R8-025 | Expiration date missing, null, empty rejected. | N | UNIT | R8.6 | |
| TC-R8-026 | Partial dates `2029-05`, `05/2029`, `2029` rejected. | N | UNIT | R8.6 | The draft customer data says `05/2029`. The spec requires a full date. |
| TC-R8-027 | Invalid calendar dates (`2029-02-29`, `2029-13-01`) rejected. | N | UNIT | R8.6 | |
| TC-R8-028 | Expiration equal to the server date (`2025-06-15`) accepted. | B | UNIT | R8.7 | |
| TC-R8-029 | Expiration `2025-06-14` (day before) rejected. | B | UNIT | R8.7 | |
| TC-R8-030 | Expiration `2025-06-16` accepted. | B | UNIT | R8.7 | |
| TC-R8-031 | Expiration `2025-06-15` with clock `2025-06-15T23:59:59Z` accepted, and with clock `2025-06-16T00:00:00Z` rejected. | B | UNIT | R8.7 | |
| TC-R8-032 | Same as TC-R8-028 and 029 under UTC+14 and UTC-12 process time zones. | B | INT | R8.7 | UTC server date. |
| TC-R8-033 | Far-future expiration (`9999-12-31`) accepted or rejected? | B | UNIT | R8.7 | **Question** (G15): no upper bound is specified. |

### R9 Credit inquiry consent

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R9-001 | Consent `true` accepted. | P | INT | R9.1 | |
| TC-R9-002 | Consent `false` rejected. No customer row, no consent row. | N | INT | R9.2 | |
| TC-R9-003 | Consent missing rejected. No rows. | N | INT | R9.2 | |
| TC-R9-004 | Consent `null` rejected. | N | UNIT | R9.2 | |
| TC-R9-005 | Consent as `"true"`, `"yes"`, `1`, `"on"`, and `{}` rejected. | N | UNIT | R9.1 | Inferred: field is a boolean. |
| TC-R9-006 | Request valid except consent `false`: the only error is the consent field. | N | INT | R9.2 | |
| TC-R9-007 | Consent row holds: customer link, a consent version identifier, the server UTC timestamp, the requester IP, and the user agent. | P | INT | R9.3 | Checked directly in the database (not readable via API, R2.4). |
| TC-R9-008 | Consent timestamp equals the fixed clock instant and is UTC (offset zero). | P | INT | R9.3 | |
| TC-R9-009 | Requester IP from the connection is stored: IPv4 `203.0.113.10` and IPv6 `2001:db8::10`. | P | INT | R9.3 | Test host must bind a fake remote address. |
| TC-R9-010 | User agent of 256 characters stored whole. 257 characters stored as the first 256. 1000 characters stored as 256. | B | INT | R9.3 | |
| TC-R9-011 | Missing user agent header: request accepted and the field stored as empty or null. | B | INT | R9.3 | **Question** (G16). |
| TC-R9-012 | Consent version stored is the server placeholder identifier, not a client value (see TC-R1-007). | P | INT | R9.3 | Identifier format PC. |
| TC-R9-013 | Request with `X-Forwarded-For: 198.51.100.5` and `Forwarded: for=198.51.100.6` from connection `203.0.113.10`. Stored IP is `203.0.113.10`. | N | INT | R9.4 | |
| TC-R9-014 | Request with `X-Real-IP` and `X-Client-IP` headers. Stored IP is the connection IP. | N | INT | R9.4 | |
| TC-R9-015 | No API route can update or delete a consent row (route enumeration from the OpenAPI document and a probe of `PUT`, `PATCH`, `DELETE` on plausible paths). | N | INT | R9.5 | PC. |
| TC-R9-016 | Consent persistence is append-only: no code path or database permission changes a stored row. | N | REV | R9.5 | **Question** (G16): the enforcement mechanism is not stated. Review the code and the schema. |
| TC-R9-017 | Consent text version and any consent text shown in the UI are marked as a placeholder. | P | REV | R9.6 | Document and UI inspection. |

### R10 Duplicate detection

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R10-001 | Create with `<VALID_FICTITIOUS_SSN>`, then create again with the same SSN. Second returns conflict. Customer count stays 1. No consent row for the second. | N | INT | R10.1 | |
| TC-R10-002 | The conflict body has no data about the existing customer (ID, name, email, any field, created time). The body is the same shape as other errors. | N | INT | R10.1 | |
| TC-R10-003 | Same SSN with entirely different other fields (name, email, DOB) still conflicts. | N | INT | R10.1 | |
| TC-R10-004 | Same SSN, second request also has other invalid fields. Which error is returned: validation (400) or conflict (409)? | N | INT | R10.1 | **Question** (G10). |
| TC-R10-005 | The database holds an HMAC value for the SSN and no plain SSN. Uniqueness is enforced on the HMAC column (unique index or constraint). | P | REV | R10.2 | Schema and database inspection. |
| TC-R10-006 | Duplicate detection works without decrypting any stored SSN. With the encryption key removed, the duplicate check still returns conflict, and the create is refused for a different reason, or the order of checks is documented. | P | INT | R10.2 | **Question** (G12): behavior with a missing key. |
| TC-R10-007 | Two different valid SSNs from the fixture range produce different HMACs. The same SSN produces the same HMAC across two requests. Changing the HMAC key changes the stored value. | P | UNIT | R10.2 | |
| TC-R10-008 | Concurrent double submit: send two identical BASE requests at the same instant (barrier-synchronized). Exactly one 201 and one 409. One customer row, one consent row. Repeat 50 times. | N | INT | R10.3 | Requires a real database with a uniqueness constraint. An in-memory fake may hide the race. |
| TC-R10-009 | Concurrent burst of 20 identical requests. Exactly one 201, nineteen 409, no 500. | N | INT | R10.3 | |
| TC-R10-010 | Concurrent requests with the same SSN and different other fields. Exactly one wins. No partial customer (no customer without consent, no orphan rows). | N | INT | R10.3 | |

### R11 Protection of sensitive data

Sentinels are defined in section 1.4. "Log capture" means an in-memory or file logger attached to the test host at the lowest level (trace), so that all categories are captured.

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R11-001 | Create a customer with `<SENTINEL_SSN>`. Search the raw database (all columns, text and binary, including write-ahead log and temp files where available) for the sentinel in plain text, hyphenless text, and UTF-16. Not found. | N | INT | R11.1 | |
| TC-R11-002 | Same for the ID number sentinel `SENTINELID9Z7Q`, in upper and lower case. | N | INT | R11.1 | |
| TC-R11-003 | Last4 of SSN and ID number are stored in separate fields and equal the last four characters. | P | INT | R11.1 | |
| TC-R11-004 | Ciphertext differs for two customers who have the same ID number (non-deterministic encryption), and decrypts to the original with the test key. | P | UNIT | R11.1 | **Question**: the spec does not require randomized encryption (G12). Treat as optional until confirmed. |
| TC-R11-005 | The encryption key and the HMAC key are read from configuration or environment. Setting the two to the same value is detected or refused. | N | INT | R11.2 | **Question** (G12): enforcement not stated. |
| TC-R11-006 | Rotating only the HMAC key does not change decryptability, and rotating only the encryption key does not change the HMAC. Proves two separate keys. | P | INT | R11.2 | |
| TC-R11-007 | Repository scan for committed keys: `appsettings*.json`, `.env`, launch settings, source, tests, and git history for key-like strings and base64 blobs. None. | N | REV | R11.2 | Run when code exists. |
| TC-R11-008 | The default configuration in the repository contains no usable key value (placeholders or empty only). | N | REV | R11.2 | |
| TC-R11-009 | Encryption key missing: create request fails. HTTP 5xx (or documented status) with a generic body. Zero rows written. | N | INT | R11.3 | Status PC. |
| TC-R11-010 | HMAC key missing: create request fails. Zero rows written. | N | INT | R11.3 | |
| TC-R11-011 | Both keys missing: fails, zero rows. API start-up: does it fail fast or fail per request? Either way no plain-text storage. | N | INT | R11.3 | Start-up behavior is a **Question** (G12). |
| TC-R11-012 | Key present but empty, whitespace, or the wrong length: fails safe, zero rows, nothing logged about the key. | N | INT | R11.3 | Inferred. |
| TC-R11-013 | Log capture across a successful create: no sentinel for SSN, ID number, DOB, income, housing payment, IP, and no request body. | N | INT | R11.4 | IP sentinel `203.0.113.77` as the connection address. |
| TC-R11-014 | Log capture across validation failures that fail on the SSN, DOB, income, payment, and ID number fields (use sentinel values that are invalid). No sentinel in any log line, including framework categories (model binding, ASP.NET Core, EF Core with sensitive data logging off). | N | INT | R11.4 | |
| TC-R11-015 | Log capture across a forced exception (for example missing key, database failure) with a valid body containing sentinels. No sentinel in log message, exception message, or stack trace text. | N | INT | R11.4 | |
| TC-R11-016 | Log capture across malformed JSON containing sentinels, across a duplicate (409), and across a GET. No sentinel. | N | INT | R11.4 | |
| TC-R11-017 | Log configuration check: no request or response body logging, no EF Core `EnableSensitiveDataLogging`, no HTTP logging of bodies, at the default and the Development settings. | N | REV | R11.4 | |
| TC-R11-018 | Every error response in R1, R2, R10, R11 cases contains no sentinel (SSN, ID number, income, payment, DOB, IP, name, email, and sentinel text in unknown fields). | N | INT | R11.5 | Run as a shared assertion helper over all negative cases. |
| TC-R11-019 | Forced unhandled exception returns a generic problem body: no stack trace, no file paths, no connection string, no exception type names, no assembly names, no SQL text. Test in both Production and Development environment settings. | N | INT | R11.6 | The Development exception page is a gap (G19). |
| TC-R11-020 | Database unavailable (wrong connection string) returns a generic body without the connection string or server name. | N | INT | R11.6 | |
| TC-R11-021 | `Cache-Control: no-store` on the 201 create response. | P | INT | R11.7 | |
| TC-R11-022 | `Cache-Control: no-store` on the 200 GET response. | P | INT | R11.7 | |
| TC-R11-023 | `Cache-Control` on 400, 404, and 409 responses. | P | INT | R11.7 | **Question** (G11): error responses are not named by R11.7. Recommend no-store, mark as an expectation to confirm. |
| TC-R11-024 | CORS allowlist: request with `Origin` equal to each configured front-end origin gets the matching `Access-Control-Allow-Origin` (the exact origin, not `*`). A preflight (`OPTIONS`) for `POST` and `Content-Type: application/json` is answered. | P | INT | R11.8 | Origin values and ports PC. |
| TC-R11-025 | Origins not on the list get no `Access-Control-Allow-Origin` header: `https://evil.example.com`, `null`, a different port on localhost, a subdomain or prefix lookalike of an allowed origin, a different scheme. No wildcard anywhere. The request body is still not processed for a disallowed preflight. | N | INT | R11.8 | |

### R12 Error response format

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R12-001 | A validation failure returns problem details (`application/problem+json`) with `type`, `title`, `status`, and a list of errors. | P | INT | R12.1 | Shape PC. |
| TC-R12-002 | Each error item has a field path and a message code. Check three failing fields, including a nested one (for example the address ZIP) and a conditional one (housing payment). | P | INT | R12.1 | Path syntax PC. |
| TC-R12-003 | Message codes are stable identifiers (not free text) and the same code is returned for the same failure across runs. Each rule from R3 to R8 has a distinct code. | P | INT | R12.1 | Code catalog PC. |
| TC-R12-004 | Duplicate returns 409. | N | INT | R12.2 | |
| TC-R12-005 | Unknown customer returns 404. | N | INT | R12.2 | |
| TC-R12-006 | Malformed customer ID returns 400. | N | INT | R12.2 | |
| TC-R12-007 | Messages contain no submitted value. Submit each sentinel in an invalid field and search all `title`, `detail`, and message strings. | N | INT | R12.3 | |
| TC-R12-008 | Messages describe the problem (non-empty, human-readable English). | P | INT | R12.3 | Wording PC. |

### R13 Front-end behavior (Angular and React)

All FE cases run for both Angular and React unless marked otherwise. A failure in one is a defect for that front-end only. Parity cases compare the two. Field order, label text, and enum display names come from the approved design (**PC**).

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R13-001 | Fields appear in the same order in both front-ends (compare the ordered list of accessible names). | P | E2E | R13.1 | PC: expected order from design. |
| TC-R13-002 | Visible label text is identical in both. | P | E2E | R13.1 | PC. |
| TC-R13-003 | Enum display names are identical in both for housing, employment, and ID type, and each maps to the right wire value. | P | E2E | R13.1 | PC. |
| TC-R13-004 | The request payload from filling the same data in both front-ends is equal (deep compare, ignoring key order). Record the request with a network spy. | P | E2E | R13.1 | |
| TC-R13-005 | Same API error response produces the same visible messages and the same field mapping in both. | P | E2E | R13.1 | |
| TC-R13-006 | Conditional fields (payment, employer, title, start date) show and hide the same way in both. | P | FE | R13.1 | **Question** (G25): behavior not specified. |
| TC-R13-007 | Date field accepts `05/22/1988` typed digits only (`05221988`) and shows the mask `MM/DD/YYYY`. | P | FE | R13.2 | |
| TC-R13-008 | Date field sends `1988-05-22` in the payload for typed `05/22/1988`. | P | FE | R13.2 | |
| TC-R13-009 | Mask rejects letters and symbols while typing. Pasting `05/22/1988` and `5/22/1988` : behavior defined. | N | FE | R13.2 | Paste of other formats is a **Question**. |
| TC-R13-010 | Same mask and conversion for every date field: DOB, address start, employment start, ID expiration. | P | FE | R13.2 | |
| TC-R13-011 | An impossible date typed (`02/30/2024`, `13/01/2024`) is sent or blocked? If sent, the API error is shown. | N | FE | R13.2, R13.6 | **Question** (G25): "format helpers" versus "business rule". |
| TC-R13-012 | Phone shown in US format `(512) 555-0198` after typing digits, and sent in a shape the API accepts. | P | FE | R13.2 | Sent shape PC. |
| TC-R13-013 | Money fields show US format with `$` and thousands separators (`$115,000.00`) and send a plain decimal. | P | FE | R13.2 | |
| TC-R13-014 | Money input `1,850.5` and `1850.50` both produce `1850.50` in the payload. | B | FE | R13.2 | |
| TC-R13-015 | Money input with three decimals is not silently rounded by the UI. The API decides. | N | FE | R13.2, R13.6 | |
| TC-R13-016 | SSN field masks `###-##-####` while typing and sends the hyphenated form. | P | FE | R13.2 | |
| TC-R13-017 | Years/months conversion: 3 years 6 months with clock T sends `2021-12-15` as address start. | P | FE | R13.2, R5.6 | Both front-ends, fake timers. |
| TC-R13-018 | Years/months conversion clamps the day to the month length (cases of TC-R5-033). | B | FE | R5.6 | |
| TC-R13-019 | Parity: both front-ends send the same start date for the same years/months at the same clock. | P | E2E | R5.6, R13.1 | |
| TC-R13-020 | Every input has a visible label associated through `for/id` or wrapping. No input relies only on a placeholder. Automated accessibility scan (axe) reports no label violations. | P | FE | R13.3 | |
| TC-R13-021 | Housing, employment, ID type are grouped with `fieldset` and `legend` (or `role=radiogroup` with a name). | P | FE | R13.3 | |
| TC-R13-022 | The consent control is grouped with its text and has an accessible name. | P | FE | R13.3 | |
| TC-R13-023 | Page has one `h1`, landmarks, and a language attribute (`lang="en"`). Automated scan shows no critical or serious violations on the form, the error state, and the success screen. | P | FE | R13.3 | Inferred from "semantic HTML" in the steering. |
| TC-R13-024 | Complete the whole form and submit using only the keyboard (Tab, Shift+Tab, arrows, space, Enter). | P | E2E | R13.4 | |
| TC-R13-025 | Tab order follows the visual order. No keyboard trap. | P | FE | R13.4 | |
| TC-R13-026 | A visible focus indicator on every control, with at least 3:1 contrast against its surroundings. | P | FE | R13.4 | The 3:1 figure is **(inferred)** from WCAG. R13.4 states only visible focus. |
| TC-R13-027 | Text contrast of at least 4.5:1 for labels, input text, errors, and buttons, in normal, focus, disabled, and error states. | B | FE | R13.4 | Automated check plus manual spot check. |
| TC-R13-028 | After an API validation error, each message appears next to its field, in text (not color alone). | P | FE | R13.5 | |
| TC-R13-029 | Each message is linked to its field (`aria-describedby` or equivalent) and the field has `aria-invalid="true"`. | P | FE | R13.5 | |
| TC-R13-030 | Errors are announced: a live region or alert is present. Verify with a screen reader at least once per front-end (manual). | P | E2E | R13.5 | Manual NVDA or VoiceOver check recorded in `docs/qa/`. |
| TC-R13-031 | Focus moves to the first error field. With three errors, "first" is the first in visual order. | P | FE | R13.5 | "First" definition is a gap (G17). |
| TC-R13-032 | The UI shows the API message text for each error (use a mock with custom message strings and verify they are shown unchanged). | P | FE | R13.6 | PC: message text versus code (G17). |
| TC-R13-033 | The UI applies no business rule: submit under-18 DOB, bad ZIP, expired ID, and income above max. The request is sent and the API error is shown. No client-side blocking beyond masks and format helpers. | N | FE | R13.6 | Relationship with required-field marking is a **Question** (G25). |
| TC-R13-034 | The consent control is unchecked on first load, after an error, and after reload. | P | FE | R13.7 | |
| TC-R13-035 | After a successful and a failed submit, `localStorage`, `sessionStorage`, `IndexedDB`, cookies, URL (path, query, hash), and browser history state contain no sentinel value. | N | FE | R13.8 | |
| TC-R13-036 | The console shows no sentinel values (log, warn, error) and the network log has no request to any host other than the API and the front-end's own origin. No analytics, error tracking, or session replay scripts. Production build bundle scan for known vendors (analytics, session replay, error-tracking SDK names). | N | E2E | R13.8 | |
| TC-R13-037 | API unreachable (mock offline, connection refused, timeout, 500, 503). An accessible error is shown (role alert or live region) and all entered values remain in the fields. Retrying works. | N | FE | R13.9 | |
| TC-R13-038 | Double click and double Enter on submit send one request. Submit control is disabled or ignored while pending. After a failed response it works again. | N | FE | R13.10 | |
| TC-R13-039 | The success screen shows only masked data (SSN last4 as `***-**-1234` or equivalent, ID number masked) and no full SSN, ID number, DOB, income. | P | FE | R13.11 | Whether DOB and income may appear is **Question** (G25). The text "only masked data" suggests none of the sensitive values in full. |

### R14 Test data and constraints

| ID | Description | Type | Level | Criterion | Notes |
|---|---|---|---|---|---|
| TC-R14-001 | Scan all test files, fixtures, examples, docs, seed data: every email ends in `@example.com` (or `.org`, `.net` reserved). | N | REV | R14.1 | Run when code exists. |
| TC-R14-002 | Every phone number in tests, fixtures, and docs matches `555-01xx`. | N | REV | R14.1 | |
| TC-R14-003 | Every IP address is inside the four documentation ranges. No real-looking ID number or real name. | N | REV | R14.1 | |
| TC-R14-004 | Every structurally valid SSN fixture comes from a range recorded as confirmed in `docs/open-questions.md`. No range is confirmed today, so this case **cannot pass** until the owner records one. | N | REV | R14.2 | Blocking for accepted-SSN cases (see section 4). |
| TC-R14-005 | All date-dependent tests use an injected clock fixed in the test. Static scan for direct use of the system clock in test code and in the API validators (for example `DateTime.UtcNow`, `DateTime.Now`, `DateTimeOffset.UtcNow`, `Date.now()`, `new Date()`). | N | REV | R14.3 | |
| TC-R14-006 | The full API suite passes when the system clock is advanced by one year and when the time zone is changed. Detects hidden clock dependency. | N | INT | R14.3 | Run only when the suite exists. |

---

## 4. Cases pending contract or design

These cases cannot be finalized until `docs/api/openapi.yaml` (draft in progress) or the design is approved. QA drafts the intent now and finalizes values after approval.

| Pending item | Affected cases |
|---|---|
| Endpoint paths, methods, and status codes (201, 400, 404, 409, 415, 5xx) | TC-R1-001, 011; TC-R2-003, 004, 007; TC-R9-015; TC-R11-009; TC-R12-004 to 006 |
| Request and response field names, nesting, and field-path syntax in errors | TC-R1-007; TC-R2-001, 002, 005; TC-R12-002 |
| Date wire format details (date only vs timestamp), JSON types for money and enums | TC-R3-031; TC-R6-011, 014; TC-R7-022, 033; TC-R4-030 |
| Request size limit value | TC-R1-012 |
| Problem-details shape and the message code catalog | TC-R12-001 to 003, 008; TC-R13-032 |
| Consent version identifier format and consent field names in the request | TC-R1-007; TC-R9-007, 012 |
| Configured CORS origins and ports | TC-R11-024, 025 |
| Configuration names for the two keys | TC-R11-005 to 012 |
| Phone representation in the response and the request shapes the UI sends | TC-R2-002; TC-R13-012 |
| Front-end field order, labels, enum display names, conditional field behavior | TC-R13-001 to 006, 011, 033, 039 |
| Confirmed SSN fixture range (owner decision in `docs/open-questions.md`) | TC-R3-043, 046 to 049; all positive create cases; TC-R10 cases; TC-R11-001, 013 to 016; TC-R14-004 |

Cases marked **Question** in section 3 also need an owner or design answer. They are listed as gaps in section 6.

---

## 5. Exit criteria and reporting rules

### 5.1 Exit criteria (for declaring the spec ready for owner review)

1. Every criterion in R1 to R14 has at least one case in section 3, and every case has a source or is marked Question.
2. All cases at UNIT, INT, FE, and E2E levels have been implemented and run, in the final form after contract approval. No case is left "pending contract".
3. Zero failing cases, or each failing case is a documented defect with steps to reproduce, expected result, and actual result, and the owner has accepted or deferred it.
4. No open defect that exposes sensitive data (any leak case R2.4, R11.1, R11.4, R11.5, R11.6 failing) and no open defect in duplicate detection (R10) or consent (R9).
5. The accessibility cases in R13.3 to R13.5 pass in both front-ends, including the manual screen reader check.
6. Parity cases R13.1 pass: payloads equal, labels and order equal.
7. The SSN fixture range is confirmed and recorded in `docs/open-questions.md`, and TC-R14-004 passes.
8. All REV cases are completed and recorded.
9. All gaps in section 6 have an answer (a recorded decision, or "accepted as is" by the owner), or the related cases are explicitly left out of scope by the owner.

### 5.2 Reporting rules

- Never state that a test passed unless it was run. A case that was not run is reported as "not run", with the reason.
- Every report lists, separately: tests executed (with command, environment, clock and time zone used, and result), tests not executed (with reason), and tests that cannot be run yet (pending contract, missing fixture, missing component).
- A result is recorded as Passed, Failed, Blocked, or Not run. "Passed" requires an actual run in the stated environment.
- Each defect gets: ID, title, requirement criterion, steps to reproduce, expected result, actual result, environment, and severity. Defects are sent to the owner. QA does not fix application code and does not weaken, skip, or delete a test to make it pass.
- Defects and test changes in a developer's test suite are reported as findings. QA reports coverage gaps against this plan after reading those tests.
- Manual checks (screen reader, visual contrast) are recorded with tool, version, and date.
- Reports contain no real data and no sentinel values beyond the fictitious ones defined here. Test logs that contain sentinels stay out of the repository.
- A final report states: changed files, checks executed (and not run), pending items.
- Current status of this plan: no case has been implemented or run.

---

## 6. Testability gaps and ambiguities in the requirements

The requirements are not changed here. Each item needs an answer from the owner or the design, and the related cases are marked **Question**.

| ID | Where | Gap |
|---|---|---|
| G1 | R14.2, open-questions | No SSN fixture range is confirmed. Accepted-SSN cases, duplicate, concurrency, and leak cases need valid fictitious SSNs. The proposed range 987-65-4320 to 987-65-4329 holds 10 values, which may be too few for large parameterized runs and covers only area 987, so area boundary cases (001, 665, 667, 899, 999) have no confirmed fixture. |
| G2 | R3.5 | "Older than 120" is not defined. The day after the 120th birthday (age is 120 years and 1 day) is ambiguous: age in whole years is still 120, so it is accepted under a whole-year reading. TC-R3-040 and 041 assume whole-year age. Confirm. |
| G3 | R3.5 | A person born on 02/29 turns 18 on 02/28 or 03/01 in non-leap years. The rule is not stated. |
| G4 | R3.3 | `1900-02-29` fails both the calendar rule and the age rule (age above 120). The test cannot show which rule fired unless the error codes differ. Define separate codes. |
| G5 | R5.6, R13.6 | The UI converts years and months by subtracting from the "server date", but the UI has no server date and no endpoint gives it. The UI would use the browser clock and local time zone, which can differ from the UTC server date near midnight. A start date computed by the UI could be rejected as a future date. Also this is a business calculation in the UI. |
| G6 | R5.6 | Order of subtraction (years first, then months, then clamp) is not stated. Results can differ near month ends. |
| G7 | R1.5 | The request size limit is not specified. The boundary case cannot be written. |
| G8 | R1, R3 to R8 | Null versus omitted versus empty string is not specified, for both optional fields (middle name, unit, suffix) and forbidden fields ("contains a payment" for `OWN_FREE_AND_CLEAR`, with `0` or `null`). Trimming rules are stated for names only, not for SSN, email, phone, ZIP, state, street, city, employer, title, ID number. |
| G9 | R2.1, R8.2 | An ID number of 4 characters shown as last4 reveals the whole number. Case handling (store as typed or uppercase) of ID numbers is not stated. |
| G10 | R10.1 | Order of checks is not stated: a request that has both validation errors and a duplicate SSN. A 409 for a payload that is otherwise invalid is also a confirmation that the SSN exists (acceptable under C2, noted for any later deployment). |
| G11 | R11.7 | `Cache-Control: no-store` is required only for responses with customer data. Error responses (409, 404, 400) and the preflight are not covered. |
| G12 | R11.2, R11.3, R10.2 | Not stated: whether equal values for the two keys are refused, whether a missing key stops start-up or fails per request, the HTTP status for a missing key, whether GET works without the encryption key (it needs only last4), whether duplicate detection runs before the key check, and whether encryption must be randomized. |
| G13 | R4.1, R4.4 | "Valid syntax" for email is undefined (local-part length 64, quoted strings, internationalized addresses). "Common input shapes" for phone is not an exhaustive list (leading `1` without `+`, extensions, dots). |
| G14 | R3.2, R5.1, R7.2, R8.2 | "Unicode letters" leaves open: typographic apostrophe, combining marks, normalization form, counting by code points or graphemes, name part made only of punctuation, repeated internal spaces. Allowed characters for street, city, unit, employer, title are not stated. "Letters or digits" for ID number may mean ASCII or Unicode. |
| G15 | R8.5, R8.7 | "Two-letter uppercase country code" is not tied to the ISO 3166 list, so `ZZ` and `TX` are ambiguous. No upper bound on the ID expiration date. No relation between expiration and DOB. |
| G16 | R9.3, R9.5 | The consent version identifier format is not defined. Behavior with a missing user agent or an unavailable IP is not stated. How immutability is enforced (no endpoint only, or database permissions) is not stated, so R9.5 is testable only by inspection. |
| G17 | R13.5, R13.6 | "First error" is not defined (visual order or response order). The UI shows the "message text from the API", but R12.1 says the API returns a message code, not text. Where the text comes from is not defined. |
| G18 | R13.1 | The labels, field order, and enum display names are not in the requirements. Parity can be compared between the two front-ends, but not checked against an oracle until the design defines them. |
| G19 | R11.6 | The ASP.NET Core Development environment shows a developer exception page. The spec says local development only, so the requirement may conflict with the default Development behavior. State which environment R11.6 applies to. |
| G20 | R6.2, R7.5 | JSON representation of money (number or string), scientific notation, and trailing zeros are not stated. |
| G21 | R2.3 | Whether the all-zero GUID counts as a valid GUID is not stated. |
| G22 | R3.5, R5.5, R8.7 | "Server date" is evaluated once per request or per check. Behavior for a request that crosses UTC midnight is not stated. Low risk, noted for completeness. |
| G23 | R10.3 | The requirement states the behavior but not the mechanism. A unique index on the HMAC is the usual one. Without it the concurrent case will fail intermittently. Confirm the design includes one. |
| G24 | R13.8 | "Console" and "browser storage" are specified. Memory-only state (the entered form values in component state) is allowed, but the success screen may keep the response data. No rule on browser autofill or the browser's own form restore. Suggest `autocomplete` attributes policy. |
| G25 | R13.2, R13.6, R13.11 | The boundary between "format helper" and "business rule" is not defined (blocking an impossible date such as `02/30/2024`, required-field markers, hiding conditional fields by status). What the success screen may show beyond masked SSN and ID number is not defined (DOB, income, name). |
