# Open questions, assumptions, and decisions

Spec: individual customer registration, US format (draft).

## How to use this file

Status values:
- `decided-ai`: decided by the AI under the product owner's delegation. It is the working rule and can be changed by the owner at any time.
- `decision`: explicitly approved by the product owner.
- `question`: needs an owner answer.
- `assumption`: working guess, not approved.

Rules:
- The owner delegated routine business decisions to the AI. The AI decides, records the rationale here, and escalates only critical items or items with large impact.
- An owner answer changes the status to `decision`. Record important ones in `docs/decisions/`.
- Nothing here is a legal conclusion. Consent fields do not by themselves establish legal or regulatory compliance. References to CIP, ECOA, GLBA, CCPA, or retention periods are inputs to verify with legal review before any real use.
- This is a learning project. All data is fictitious. These decisions are not suitable for production use with real data.
- Limits below are working values chosen for the MVP. Legal and reference facts come from AI analysis and are unverified.

## Confirmed by the owner (high impact)

| ID | Status | Topic | Decision |
|---|---|---|---|
| C1 | decision | Who submits the form (Q2) | The applicant fills in their own data. No employee-assisted mode in the MVP. |
| C2 | decision | Authentication (Q3) | None for now. Local development only, fictitious data only, no deployment. Authentication becomes a separate spec before any deployment. |
| C3 | decision | Storing the full SSN and ID number (Q19) | Store them encrypted at rest, because the mock credit call and duplicate detection need them. Last4 is stored separately for display. |
| C4 | decision | Spec and contract approval (2026-12-28) | The owner approved requirements.md, design.md, and docs/api/openapi.yaml. The contract is frozen at version 0.1.0. Any later contract change goes back to the owner for approval. |
| C5 | decision | Field validation on blur in the front-ends (changes the rule "UI only, business rules only in the API") | Both front-ends (Angular and React) validate each field on blur, as a copy of the API field rules, for user feedback only (red field, error text below). The API stays the single authority: it always validates again on submit, and its errors override the UI. Back, Next, and submit are never blocked by UI validation. The rules are taken from the API validators and `ErrorCodes` in `api/src/CustomerRegistration.Api/` and from the frozen contract. UI error messages reuse the same English messages as the `ErrorCodes` catalog, and both UIs must show identical results. Risk: three copies of the rules can diverge. Mitigation: the same shared test-vector table is implemented in the tests of both UIs, and the e2e task 15.2 compares UI and API results. Rationale: faster feedback to the user. The owner can change this. |
| C6 | decision | Wording of the ssn.invalid_format message | The message text changed from "SSN must be 9 digits, with or without dashes." to "SSN must be in the format 123-45-6789." because the API accepts only ###-##-#### (R3.8). Wording only: no change to codes, fields, behavior, or the contract version 0.1.0 (docs/api/openapi.yaml does not contain the text). Approved by the owner. |
| C7 | decision | API architecture: tactical DDD | The API uses tactical DDD in one project (`api/src/CustomerRegistration.Api`), with folders `Domain/` (Customer aggregate root with its ConsentRecord entity; value objects such as PersonName, DateOfBirth, Ssn, Email, PhoneNumber, Address, Housing, Employment, Money, GovernmentId; domain error codes; no EF, ASP.NET, or crypto dependencies), `Application/` (use cases RegisterCustomer and GetCustomer; ports ICustomerRepository, ISsnHasher, ISensitiveDataProtector; clock via TimeProvider), `Infrastructure/` (EF Core DbContext and mappings, repository, crypto implementations), and `Api/` (minimal API endpoints, request and response DTOs, JSON binding and problem mapping). Dependency rule: Domain depends on nothing; Application on Domain; Infrastructure and Api on Application and Domain; enforced by a test (reflection over namespaces). It replaces the design statement "one project organized by feature folders, not by technical layers" and supersedes the "no repository layer" note in design.md for this API. Unchanged: the HTTP contract docs/api/openapi.yaml, error codes and messages, validation behavior (all errors returned together, same field paths and codes), the database schema (the migration must produce no schema change), and the security rules. Still no MediatR, AutoMapper, or FluentValidation, and no new dependency. Rationale: owner preference for DDD structure. The owner can change it. |

## Decided by AI (delegated), revisable

### Scope and actors

| ID | Status | Decision | Rationale |
|---|---|---|---|
| Q1 | decided-ai | MVP operations: create a customer and read one customer by ID. No update, delete, list, or search. | Smallest surface that shows the full flow. Avoids more endpoints to secure. |
| Q4 | decided-ai | Only fictitious data is used, ever, including the owner's. | Matches the steering rule and the learning purpose. |
| Q5 | decided-ai | A duplicate is the same SSN. The API rejects it with a conflict response that reveals no data about the existing customer. Detection uses a keyed hash (HMAC) of the SSN, not the SSN itself. | Duplicate registration is the most basic data-quality rule. The keyed hash avoids searching encrypted values. |

### Field rules

| ID | Status | Decision | Rationale |
|---|---|---|---|
| Q6 | decided-ai | Name has three fields: given name (required), middle name (optional), family name (required), plus an optional suffix. Letters (including accented), space, apostrophe, hyphen, and period are allowed. Each part is 1 to 50 characters. Leading and trailing spaces are trimmed. | Credit systems match on name parts. The sample "Michael Robert Davis" fits. |
| Q7 | decided-ai | Minimum age is 18 on the server date. Maximum age is 120. | 18 is the usual adult threshold for credit. State-specific ages of majority are not modeled. |
| Q8 | decided-ai | SSN format is `###-##-####`. Reject area `000` and `666`, group `00`, and serial `0000`. Areas `900` to `999` are accepted. ITIN is not modeled as a separate type. Customers without an SSN are out of scope. The unissuable sample `000-00-0000` is rejected. | Keeps the structural check simple. Accepting 9xx lets fictitious fixtures from a reserved advertising range pass. Test fixtures must be confirmed before use (see Unverified references). |
| Q9 | decided-ai | Employer, job title, and start date are required for EMPLOYED_FULL_TIME, EMPLOYED_PART_TIME, SELF_EMPLOYED (employer = business name), and MILITARY (employer = branch or unit name). They are not accepted for RETIRED, STUDENT, HOMEMAKER, and UNEMPLOYED. Gross annual income is required for every status, zero allowed, and it is the total the applicant chooses to declare. | Conditional fields follow the status. A single income rule is simple and testable. |
| Q10 | decided-ai | Monthly housing payment is required and greater than 0 for RENT and OWN_MORTGAGE. It must be omitted for OWN_FREE_AND_CLEAR and LIVING_WITH_FAMILY. It is optional for OTHER. OTHER has no free-text description in the MVP. | Explicit rule per value, easy to test. |
| Q11 | decided-ai | Gross annual income: 0 to 10,000,000 USD, up to two decimals. Monthly housing payment: 0.01 to 100,000 USD, up to two decimals. | Generous bounds that still catch typos and overflow. |
| Q12 | decided-ai | State is one of the 50 states or DC. Territories and military addresses are out of scope. ZIP is `#####` or `#####-####`. No state and ZIP consistency check. PO Box is not detected. Unit is optional. | Avoids reference datasets in the MVP. |
| Q13 | decided-ai | One phone number is required. It must be a 10-digit US number with +1, area code and exchange starting with 2 to 9, stored as E.164. Email is required, up to 254 characters, valid syntax, stored in lowercase, and not unique. | Standard North American numbering rules. Uniqueness is handled by the SSN rule only. |
| Q14 | decided-ai | The six ID types are final: DRIVERS_LICENSE, STATE_ID, US_PASSPORT, FOREIGN_PASSPORT, PERMANENT_RESIDENT_CARD, MILITARY_ID. Expiration is required as a full date. The ID is valid through its expiration date and rejected the day after. ID number is 4 to 30 letters or digits, with no per-type format check. Issuing authority: a state or DC code for DRIVERS_LICENSE and STATE_ID, `US` for US_PASSPORT, PERMANENT_RESIDENT_CARD, and MILITARY_ID, and a two-letter country code other than `US` for FOREIGN_PASSPORT. | Per-state formats are too varied for the MVP. The authority rule is small and testable. |
| Q15 | decided-ai | The API receives and stores a start date for time at address and time at employer. The start date cannot be in the future. UIs may ask for years and months and convert them to a date by subtracting the period from today, with the day clamped to the month length. "Today" is the UTC date. No previous address is required. | A start date does not go stale. UTC avoids time zone rules in the MVP. |

### Consent, retention, privacy

| ID | Status | Decision | Rationale |
|---|---|---|---|
| Q16 | decided-ai | Consent is required. If it is false or missing, the request is rejected and nothing is stored. The record stores a consent text version identifier, a server UTC timestamp, and the requester IP. The MVP text is a placeholder, not legal text. Revocation is out of scope. | Simple and testable. Real wording and revocation need legal review before any real use. |
| Q17 | decided-ai | The IP comes from the connection. Forwarded headers are not trusted in the MVP. User agent is stored, cut to 256 characters. The consent record is not readable through the API in the MVP. | Prevents spoofed IP evidence. No read endpoint means no read access to restrict yet. |
| Q18 | decided-ai | No retention or purge logic is built. The proposed 5 years after closure or decision stays a documentation placeholder, pending legal review. Deletion requests are out of scope. | A purge job and deletion rules need a legal answer first. |
| Q20 | decided-ai | Field-level encryption for SSN and ID number only. The encryption key and the HMAC key are separate and come from environment variables or user-secrets. DOB and income are not field-encrypted. They rely on database controls and are not logged. A missing key stops the operation. | Covers the two critical fields without making key handling larger than needed. |

### UI and neighbors

| ID | Status | Decision | Rationale |
|---|---|---|---|
| Q21 | decided-ai | Angular and React deliver the same fields, order, labels, behavior, and request payload. Dates are typed as MM/DD/YYYY with an input mask. No date picker in the MVP. The wire format for dates is ISO 8601 (`YYYY-MM-DD`). | Parity makes the two approaches comparable. One format on the wire avoids locale bugs. |
| Q22 | decided-ai | Registration does not call the credit mock. The mock is a separate later spec. | Keeps this spec small. |
| Q23 | decided-ai | The MCP server is out of scope. When it comes, it is read-only, returns masked or minimal fields, and has no bulk list tool. The LLM provider decision is deferred. | The decision is not needed now. These limits guide today's masking. |
| Q24 | decided-ai | No third-party analytics, error tracking, or session replay in the front-ends. | Avoids copying form data to third parties. |

### Earlier proposals from the product owner

| ID | Status | Outcome |
|---|---|---|
| P1 | decided-ai | Accepted as proposed for SSN and ID number, with last4 stored separately (see C3 and Q20). |
| P2 | decided-ai | Accepted for SSN only, as a keyed HMAC (see Q5). |
| P3 | decided-ai | Append-only consent accepted. Retention stays a placeholder (Q18). Reads are not exposed through the API (Q17). |
| P4 | decided-ai | Accepted (Q15). |
| P5 | decided-ai | Accepted with the payment rules in Q10. |
| P6 | decided-ai | Accepted with the conditional rules in Q9. |
| P7 | decided-ai | Accepted with the rules in Q14. |

### Refinements from the QA gap list (`docs/qa/test-plan.md`, G1 to G25)

| ID | Status | Gap | Decision |
|---|---|---|---|
| D1 | decided-ai | G2, G3 | Age in whole years on the server UTC date, accepted from 18 to 120 inclusive. A person born on 02/29 has the birthday on 02/28 in non-leap years. |
| D2 | decided-ai | G4 | An impossible date returns `date.invalid`. A real date failing the age rule returns `dob.too_young` or `dob.too_old`. |
| D3 | decided-ai | G5, G6 | UIs convert years and months using the browser's local date: subtract years, then months, then clamp the day. The API validates against its UTC date. |
| D4 | decided-ai | G9 | The ID number is never returned, not even last4. It is stored uppercased and without spaces. |
| D5 | decided-ai | G7 | Request body limit is 32 KB. |
| D6 | decided-ai | G8 | Omitted and null mean "not provided". An empty or whitespace string in an optional field is rejected. Any value in a forbidden conditional field is rejected. |
| D7 | decided-ai | G10 | Validation runs before the duplicate check. A 409 is only returned for an otherwise valid request. |
| D8 | decided-ai | G11 | `Cache-Control: no-store` on every API response. |
| D9 | decided-ai | G12 | Keys are checked at startup: present, at least 32 bytes, and different from each other. Otherwise the API does not start. |
| D10 | decided-ai | G13 | Email: one `@`, local part 1 to 64 characters, dotted domain, total at most 254. Phone: digits extracted, 10 digits or 11 starting with 1. |
| D11 | decided-ai | G14 | Typographic apostrophe normalized to `'`. Length counted after NFC normalization. Each name part needs at least one letter. |
| D12 | decided-ai | G15 | Foreign issuing authority uses ISO 3166-1 alpha-2. ID expiration at most 20 years after the server date. |
| D13 | decided-ai | G16 | Consent version is `consent-v0-placeholder`. A missing user agent is stored as null. |
| D14 | decided-ai | G17, G25 | Errors carry `field`, `code`, and a fixed English `message`. UIs show `message`. UIs may use masks, conditional display, and required markers, but never block submit on business rules. |
| D15 | decided-ai | G19, G20, G21 | Same error handler in Development (no developer exception page). Money is a JSON number. The all-zero GUID returns 404. |
| D16 | decided-ai | G23 | Duplicates are enforced by a unique index on the SSN HMAC. |
| D17 | decided-ai | R4.4, refines D10 | Phone accepted shapes: the text may contain only digits, spaces, hyphens, dots, parentheses, and an optional leading `+`, with parentheses balanced and never closed before opened. Such text is converted to E.164 when it has 10 digits, or 11 starting with 1. Any other text (letters, stray symbols, unbalanced parentheses) is kept trimmed and rejected as `phone.invalid`. Rationale: extracting digits from any text let garbage like `512-555-0198abc` pass. The owner can change this. |
| D18 | decided-ai | Task 6.2, refines D10 | Email syntax: ASCII only, unquoted dot-atom local part (no leading, trailing, or doubled dots), local part up to 64 characters, total up to 254. Domain has at least 2 labels, each label has letters, digits, and inner hyphens, up to 63 characters. Rationale: covers real-world addresses and stays testable without a full RFC 5322 parser. Internationalized and quoted addresses are rejected. The owner can change this. |
| D19 | decided-ai | Task 6.2 | Phone extensions (for example `x123`) are rejected as `phone.invalid`. Rationale: one plain 10-digit number is the MVP rule (Q13), and an extension would need its own field. The owner can change this. |
| D20 | decided-ai | Task 6.1, refines Q6 and D11 | The name suffix also needs at least one letter. Repeated internal spaces in names are stored as given, not collapsed. Rationale: keeps the rule consistent with other name parts. Collapsing spaces is cosmetic and adds a rule to test. The owner can change this. |
| D21 | decided-ai | Task 6.4 | Money with more than two decimals returns `money.invalid`. A negative value or a value outside the range returns `money.out_of_range`. Rationale: separates a malformed amount from a well-formed amount that breaks the Q11 limits. The owner can change this. |
| D22 | decided-ai | Task 6.4 | Employer name and job title reject only control characters (`string.invalid_characters`), like address text. Rationale: business names and titles use many symbols (`&`, `/`, digits), and a narrow whitelist would reject real values. The owner can change this. |
| D23 | decided-ai | Task 6.3, G14 | Street and city reject only control characters. Accented letters, digits, and punctuation are accepted. Rationale: same as D22, and keeps the rule small. The owner can change this. |
| D24 | decided-ai | Task 6.3, 6.4 | An employment start date or living-since date equal to the date of birth is accepted. Only a date before the date of birth returns `date.before_birth`. Rationale: the requirement says "before", so equal is not before. The owner can change this. |

Remaining QA gaps not listed here are covered by `design.md` or are low impact and stay open in the test plan.

## Unverified references

- SSN range 987-65-4320 to 987-65-4329 is described as reserved for advertising by several secondary sources (for example [collectionadvisor.com](https://collectionadvisor.com/skip-tracing-advisor-articles/35-ron-brown-columns/1042-differentiate-between-fake-and-real-social-security-numbers) and [prioritylaw.com](https://prioritylaw.com/law/whats-in-your-social-security-number/)). An SSA page was not checked. Status: partly verified, used for test fixtures (resolves QA gap G1 for this learning project).
- State ages of majority (for example 19 in AL and NE, 21 in MS) were mentioned in the analysis. They are not used, since Q7 sets a single age of 18.
