# Requirements Document

## Introduction

Individual customer registration in US format, for credit analysis. Credit analysis calls are mocked in later specs.

Status: draft for owner review. Rules marked `Qn`, `Cn` or `Pn` come from `docs/open-questions.md`, where each has a status and rationale. `decided-ai` rules are working rules that the owner can change. `decision` rules are owner-approved.

Constraints that apply to everything below:
- Learning project. All data is fictitious. Not suitable for real customer data.
- No authentication in this spec (C2). The API runs in local development only and must not be deployed.
- The applicant fills in their own data (C1). There is no employee-assisted mode.
- Consent fields do not by themselves establish legal or regulatory compliance. Consent text and retention need legal review before any real use.
- The API owns all business rules. The Angular and React front-ends contain none.

## Glossary

- **API**: the ASP.NET Core service.
- **Applicant**: the person who fills in the form.
- **Sensitive values**: SSN, government ID number, date of birth, income, housing payment, IP address.
- **Server date**: the current UTC date on the API server.

## Out of Scope

Credit mock call, credit scoring or decisions, identity verification (KYC, OFAC), update, delete, list and search of customers, joint or business customers, document upload, email or phone verification, authentication and roles, consent revocation, retention and purge jobs, territories and military addresses, ITIN as a distinct type, MCP server.

## Requirements

### Requirement 1: Create a customer

**User Story:** As an applicant, I want to submit my data, so that I am registered as an individual customer.

#### Acceptance Criteria

1. WHEN the API receives a complete valid registration request, THEN the system SHALL create the customer, store the data, and return the new customer ID (a GUID).
2. WHEN any field is invalid or a required field is missing, THEN the system SHALL store nothing and SHALL return every failing field in one response.
3. WHEN the request contains fields the API does not define, THEN the system SHALL ignore them.
4. WHEN the request contains server-owned values (ID, creation time, consent timestamp, consent IP, consent version), THEN the system SHALL ignore them and use its own values.
5. WHEN the request body is malformed, empty, has the wrong content type, or exceeds the size limit, THEN the system SHALL reject it with an error that contains no submitted values.

### Requirement 2: Read a customer

**User Story:** As an applicant, I want to view the registered data, so that I can confirm it was saved correctly.

#### Acceptance Criteria

1. WHEN a customer ID exists, THEN the system SHALL return the customer data with the SSN shown only as last4 and without the ID number in any form. (D4)
2. WHEN a customer ID does not exist, THEN the system SHALL return a not-found response.
3. WHEN the ID is not a valid GUID, THEN the system SHALL return a bad-request response.
4. The system SHALL NOT return the full SSN, the full ID number, the consent record, or any hash or encrypted value in any response.
5. The system SHALL NOT provide any endpoint that lists, searches, updates, or deletes customers.

### Requirement 3: Identity fields (name, date of birth, SSN)

**User Story:** As an applicant, I want to enter my identity data in US format, so that I can be identified for credit analysis.

#### Acceptance Criteria

1. The system SHALL require given name and family name, and SHALL accept an optional middle name and an optional suffix. (Q6)
2. WHEN a name part is trimmed, THEN the system SHALL require 1 to 50 characters of Unicode letters, spaces, apostrophes, hyphens, and periods. A suffix SHALL be 1 to 10 characters from the same set.
3. The system SHALL require a date of birth that is a real calendar date (including 02/29 only in leap years).
4. WHEN the date of birth is in the future, THEN the system SHALL reject it.
5. WHEN the applicant is younger than 18 or older than 120 on the server date, THEN the system SHALL reject the date of birth. A person who turns 18 on the server date is accepted. (Q7)
6. The system SHALL require an SSN in the format `###-##-####`.
7. WHEN the SSN area is `000` or `666`, the group is `00`, or the serial is `0000`, THEN the system SHALL reject it. Areas `900` to `999` are accepted. (Q8)
8. WHEN the SSN has no hyphens or a different shape, THEN the system SHALL reject it.

### Requirement 4: Contact data

**User Story:** As an applicant, I want to give my email and phone, so that the bank can contact me.

#### Acceptance Criteria

1. The system SHALL require one email address of at most 254 characters with valid syntax, and SHALL store it in lowercase.
2. The system SHALL NOT require emails to be unique. (Q13)
3. The system SHALL require one US phone number with +1 and 10 digits, where the area code and the exchange each start with a digit from 2 to 9.
4. The system SHALL accept common input shapes (for example `+1 (512) 555-0198`, `512-555-0198`) and SHALL store the number in E.164 form.
5. WHEN the number has another country code, the wrong number of digits, or an invalid area code or exchange, THEN the system SHALL reject it.

### Requirement 5: Residential address and time at address

**User Story:** As an applicant, I want to enter my address and how long I have lived there, so that my residence can be assessed.

#### Acceptance Criteria

1. The system SHALL require street (1 to 100 characters), city (1 to 60 characters), state, and ZIP, and SHALL accept an optional unit (1 to 30 characters).
2. WHEN the state is not one of the 50 states or DC, THEN the system SHALL reject it. State SHALL be given as an uppercase two-letter code. (Q12)
3. The system SHALL accept ZIP as `#####` or `#####-####`, and SHALL reject other shapes.
4. The system SHALL require the date the applicant started living at the address.
5. WHEN that date is in the future or before the date of birth, THEN the system SHALL reject it. A date equal to the server date is accepted.
6. WHEN the UI collects years and months, THEN the UI SHALL convert them to a start date by subtracting the years, then the months, from the browser's local date, clamping the day to the month length, before sending the request. The API still validates the date against its UTC date. (Q15, D3)

### Requirement 6: Housing

**User Story:** As an applicant, I want to state my housing situation, so that my monthly obligations are known.

#### Acceptance Criteria

1. The system SHALL require a housing status that is exactly one of `OWN_MORTGAGE`, `OWN_FREE_AND_CLEAR`, `RENT`, `LIVING_WITH_FAMILY`, `OTHER`.
2. WHEN the status is `RENT` or `OWN_MORTGAGE`, THEN the system SHALL require a monthly housing payment from 0.01 to 100,000.00 USD with at most two decimals.
3. WHEN the status is `OWN_FREE_AND_CLEAR` or `LIVING_WITH_FAMILY`, THEN the system SHALL reject a request that contains a monthly housing payment.
4. WHEN the status is `OTHER`, THEN the system SHALL accept an optional monthly housing payment within the same range. (Q10)
5. The system SHALL reject lowercase, unknown, or numeric status values.

### Requirement 7: Employment and income

**User Story:** As an applicant, I want to describe my employment and income, so that my ability to repay can be assessed.

#### Acceptance Criteria

1. The system SHALL require an employment status that is exactly one of `EMPLOYED_FULL_TIME`, `EMPLOYED_PART_TIME`, `SELF_EMPLOYED`, `RETIRED`, `STUDENT`, `MILITARY`, `HOMEMAKER`, `UNEMPLOYED`.
2. WHEN the status is `EMPLOYED_FULL_TIME`, `EMPLOYED_PART_TIME`, `SELF_EMPLOYED`, or `MILITARY`, THEN the system SHALL require employer name (1 to 100 characters), job title (1 to 100 characters), and the employment start date. For `SELF_EMPLOYED` the employer name is the business name. For `MILITARY` it is the branch or unit name.
3. WHEN the status is `RETIRED`, `STUDENT`, `HOMEMAKER`, or `UNEMPLOYED`, THEN the system SHALL reject a request that contains employer, job title, or employment start date. (Q9)
4. WHEN the employment start date is in the future or before the date of birth, THEN the system SHALL reject it. A date equal to the server date is accepted.
5. The system SHALL require gross annual income in USD from 0 to 10,000,000.00 with at most two decimals. Zero is accepted for every status. (Q11)
6. WHEN income is negative, not numeric, has more than two decimals, or exceeds the maximum, THEN the system SHALL reject it.

### Requirement 8: Government ID

**User Story:** As an applicant, I want to provide a government-issued ID, so that my identity can be checked.

#### Acceptance Criteria

1. The system SHALL require an ID type that is exactly one of `DRIVERS_LICENSE`, `STATE_ID`, `US_PASSPORT`, `FOREIGN_PASSPORT`, `PERMANENT_RESIDENT_CARD`, `MILITARY_ID`. (Q14)
2. The system SHALL require an ID number of 4 to 30 letters or digits, with no per-type format check.
3. WHEN the type is `DRIVERS_LICENSE` or `STATE_ID`, THEN the system SHALL require the issuing authority to be a US state code or `DC`.
4. WHEN the type is `US_PASSPORT`, `PERMANENT_RESIDENT_CARD`, or `MILITARY_ID`, THEN the system SHALL require the issuing authority to be `US`.
5. WHEN the type is `FOREIGN_PASSPORT`, THEN the system SHALL require the issuing authority to be a two-letter uppercase country code other than `US`.
6. The system SHALL require an expiration date as a full date.
7. WHEN the expiration date is before the server date, THEN the system SHALL reject it. An ID that expires on the server date is accepted.

### Requirement 9: Credit inquiry consent

**User Story:** As an applicant, I want to authorize a credit inquiry, so that my application can be analyzed.

#### Acceptance Criteria

1. The system SHALL require the consent field to be true.
2. WHEN consent is false or missing, THEN the system SHALL reject the request and store nothing. (Q16)
3. WHEN consent is true, THEN the system SHALL store a consent record with the customer, the consent text version in effect (a placeholder identifier), the server UTC timestamp, the requester IP from the connection, and the user agent cut to 256 characters.
4. The system SHALL NOT trust forwarded headers for the IP in this spec. (Q17)
5. The system SHALL NOT update or delete a stored consent record.
6. The consent text is a placeholder and not legal text. Real wording, revocation, and retention need legal review.

### Requirement 10: Duplicate detection

**User Story:** As the business, I want to avoid registering the same person twice, so that data stays consistent.

#### Acceptance Criteria

1. WHEN a request carries an SSN that is already registered, THEN the system SHALL store nothing and SHALL return a conflict response that contains no data about the existing customer. (Q5)
2. The system SHALL detect duplicates through a keyed hash (HMAC) of the normalized SSN, and SHALL NOT search encrypted values.
3. WHEN two identical requests arrive at the same time, THEN the system SHALL create exactly one customer and SHALL return a conflict for the other.

### Requirement 11: Protection of sensitive data

**User Story:** As the product owner, I want sensitive data protected, so that mistakes in this project build safe habits.

#### Acceptance Criteria

1. The system SHALL store the SSN and the ID number only in encrypted form, and SHALL store last4 of each in a separate field. (C3, Q20)
2. The system SHALL read the encryption key and the HMAC key from environment variables or user-secrets, SHALL use different keys for the two purposes, and SHALL NOT commit keys.
3. WHEN a required key is missing, THEN the system SHALL fail without storing any data in plain text.
4. The system SHALL NOT write sensitive values to logs, including request bodies, validation failures, and exceptions.
5. The system SHALL NOT include submitted values in any error response.
6. The system SHALL NOT expose stack traces, connection strings, or internal types in error responses.
7. The system SHALL send `Cache-Control: no-store` on responses that contain customer data.
8. The API SHALL allow cross-origin requests only from the configured front-end origins.

### Requirement 12: Error response format

**User Story:** As a front-end developer, I want one consistent error format, so that both UIs can show errors the same way.

#### Acceptance Criteria

1. WHEN validation fails, THEN the system SHALL return a problem-details response with, for each failing field, the field path, a stable code, and a fixed English message.
2. The system SHALL return a conflict status for duplicates, not found for an unknown customer, and bad request for a malformed ID.
3. The messages SHALL describe the problem and SHALL NOT contain the submitted value.

### Requirement 13: Front-end behavior (Angular and React)

**User Story:** As an applicant, I want an accessible form that works the same in both front-ends, so that I can register without help.

#### Acceptance Criteria

1. Both front-ends SHALL offer the same fields, order, labels, enum display names, and request payload. (Q21)
2. Both front-ends SHALL accept dates typed as MM/DD/YYYY with an input mask, SHALL send ISO 8601 dates (`YYYY-MM-DD`), and SHALL show phone and money in US formats.
3. Every input SHALL have a visible label. Related options (housing, employment, ID type) and the consent control SHALL be grouped for assistive technology.
4. The whole form SHALL be usable with the keyboard only, with a visible focus indicator and text contrast of at least 4.5:1.
5. WHEN the API returns validation errors, THEN the front-end SHALL show each message next to its field, link it to the field for assistive technology, announce it, and move focus to the first error.
6. The front-end SHALL show the `message` text from the API error response and SHALL NOT apply its own business rules beyond input masks and format helpers (see design, UI rules).
7. The consent control SHALL NOT be pre-checked.
8. The front-end SHALL NOT store sensitive values in browser storage, URLs, or the console, and SHALL NOT use third-party analytics, error tracking, or session replay. (Q24)
9. WHEN the API is unreachable, THEN the front-end SHALL show an accessible error and SHALL keep the entered data.
10. A repeated click on submit SHALL send only one request.
11. The success screen SHALL show only masked data.

### Requirement 14: Test data and constraints

**User Story:** As a developer, I want a safe test data policy, so that no real data enters the repository.

#### Acceptance Criteria

1. All examples, tests, and fixtures SHALL use fictitious values: example.com emails, 555-01xx phone numbers, dummy ID numbers, and documentation IP ranges.
2. SSN fixtures that must pass validation SHALL use structurally valid fictitious values from a range confirmed before use (see `docs/open-questions.md`, Unverified references).
3. Tests that depend on the current date SHALL use an injected clock fixed in the test.
