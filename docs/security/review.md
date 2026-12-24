# Security and privacy review: individual customer registration

Status: draft for owner review. Written by the orchestrator from the earlier security-privacy analysis, because the security-privacy agent failed twice with a network error in this session.

Sources: `.kiro/steering/project.md`, `.kiro/specs/individual-customer-registration/requirements.md` (cited as `Rx.y`), `.kiro/specs/individual-customer-registration/design.md`, `docs/open-questions.md`.

## Legal note

Consent fields do not establish legal or regulatory compliance. References to CIP, ECOA, GLBA, CCPA, or retention periods are inputs to verify with legal review, not confirmed requirements. This review makes no compliance claim.

## 1. Assumptions and constraints

- Learning project. Only fictitious data, ever (Q4).
- No authentication (C2). The API runs on the developer machine only and must not be deployed or exposed on a network.
- The applicant fills in the form (C1).
- Full SSN and ID number are stored encrypted (C3).

The moment real data or any deployment is considered, this review is void. At minimum the following become required: authentication and authorization, rate limiting, a managed key store (KMS or vault), audit logging of reads, retention rules approved by legal review, HTTPS with HSTS on a real host, and a new security review.

## 2. Data classification

| Field | Level | Why | Handling in this spec |
|---|---|---|---|
| SSN | Critical | Permanent identity key, enables identity theft | AES-GCM encrypted, last4 separate, HMAC for duplicates, never returned in full (R11.1, R2.4) |
| ID number | Critical | Enables document fraud | AES-GCM encrypted, never returned in any form (R2.4) |
| Date of birth | High | Identity factor, combined with SSN enables theft | Not field-encrypted (Q20), not logged (R11.4) |
| Gross income, housing payment | High | Financial data | Not field-encrypted (Q20), not logged |
| Consent IP, user agent | Medium-High | Personal data and evidence | Stored, never returned (R2.4), not logged |
| Name, address, phone, email | Medium, High combined | Direct identifiers | Not logged, returned only to the read endpoint |
| Employer, job title, statuses, ID type, issuer, expiry | Medium | Linkable, social engineering | Not logged |

Any combination of name, DOB, SSN, and address is treated as Critical.

## 3. Risk register

Severity reflects what would happen with real data. With fictitious data the impact today is low, but these habits carry over.

| ID | Risk | Component | Severity | Mitigation |
|---|---|---|---|---|
| S01 | Full SSN or ID number returned in a response | API, UIs | High: one endpoint leaks every record | Covered by R2.1, R2.4. Response model has no full-value fields. |
| S02 | Sensitive values in logs (request bodies, EF Core parameter logging, exceptions, validation failures) | API, logs | High: logs are broadly readable and long-lived | Covered by R11.4. Recommendation, pending approval: never enable request body logging or `EnableSensitiveDataLogging`, and add a sentinel test that searches captured logs. |
| S03 | Error responses echo submitted values or internals | API | High: data leak and enumeration aid | Covered by R11.5, R11.6, R12.3. Design returns codes and fixed messages, even in Development. |
| S04 | Encryption or HMAC key committed, reused for both purposes, too short, or lost | Repo, config | High: defeats encryption | Covered by R11.2, R11.3. Design validates keys at startup (32 bytes minimum, keys must differ). Recommendation, pending approval: secret scanning in the repo (for example a pre-commit hook or GitHub secret scanning). |
| S05 | Plain hash of the SSN is brute-forceable (about 10^9 values) | Database | High if plain | Covered by R10.2: keyed HMAC-SHA256. The HMAC key must stay outside the database. |
| S06 | Last4 is a quasi-identifier and narrows guessing | Database, API | Low-Medium | Last4 only for display. No search by last4. |
| S07 | Short ID numbers fully revealed by last4 | API | Medium | Resolved in design: the ID number is never returned, not even last4. Last4 is stored for future support use only. |
| S08 | Duplicate check is an oracle: a 409 confirms that an SSN is registered, and there is no authentication or rate limiting | API | Medium-High with real data, Low now | Partly covered: validation runs before the duplicate check, so only fully valid requests get a 409. Recommendation, pending approval: built-in ASP.NET Core rate limiting on POST. Not required while the API stays local. |
| S09 | No authentication: anyone who can reach the API can create customers and read any customer by ID | API | High if exposed, Low on localhost | Accepted for this spec under C2. Mitigation: the API binds to localhost only and IDs are random GUIDs (not enumerable). Authentication is a separate spec before deployment. |
| S10 | Consent record edited, back-dated, or client-timestamped | API, database | Medium-High | Covered by R1.4, R9.3, R9.5. Recommendation, pending approval: no update or delete code path for consent, and a database trigger or permission that blocks updates when the database supports it. |
| S11 | Spoofed IP through forwarded headers | API | Medium | Covered by R9.4: IP from the connection only. |
| S12 | IP and user agent stored without a defined purpose and retention | Database | Medium | Partly covered by R2.4 (never returned). Retention is open (Q18) and needs legal review before real use. |
| S13 | Weak transport and CORS | API, UIs | Medium | Covered by R11.8. Design uses HTTPS with the ASP.NET Core development certificate and an explicit origin allowlist. |
| S14 | Sensitive data in browser storage, URLs, console, autofill, or HTTP caches | UIs, API | Medium | Covered by R11.7, R13.8. Recommendation, pending approval: `autocomplete="off"` on SSN and ID number, correct autocomplete tokens on other fields. |
| S15 | Over-posting and oversized input | API | Medium | Covered by R1.3, R1.4, R1.5. Design sets a 32 KB request body limit and explicit request models. |
| S16 | Front-end error tracking, analytics, or source maps leak data | UIs | Medium | Covered by R13.8. Recommendation, pending approval: no source maps in production builds. |
| S17 | Real data or valid-looking SSNs in tests, screenshots, or AI prompts | Repo, docs, AI tools | Medium | Covered by R14. Recommendation, pending approval: never paste real data into AI tools, review screenshots before sharing. |
| S18 | Dependency and supply chain (NuGet, two npm trees) | All | Medium | Covered by the steering rule that each dependency needs plan approval. Recommendation, pending approval: lockfiles committed, `dotnet list package --vulnerable` and `npm audit` as checks. |
| S19 | Future MCP server puts many records into an LLM context, and stored free text can carry prompt injection | MCP | High when built | Out of scope (Q23). Guardrails for the future spec: read-only tools, masked or minimal fields, no bulk list, per-call limits, customer fields treated as untrusted data. |
| S20 | Future credit mock receives more data than needed | API | Medium when built | Out of scope (Q22). The mock spec must define the minimum fields first. |
| S22 | PostgreSQL 14 is past end of life (Nov 12, 2026) and gets no security fixes. The installed server listens on all interfaces (`0.0.0.0` and `::`) | Database | Medium now, High with real data or any network exposure | Recommendation, pending approval: set `listen_addresses = 'localhost'` and restart the service. Upgrade to a supported major (15 to 19) before any real data or deployment. |
| S21 | Database credentials committed, or the API connecting as the PostgreSQL superuser | Database, repo | Medium | Adopted in design: connection strings only in user-secrets, setup script with passwords passed as `psql` variables, a separate least-privilege app role, and PostgreSQL listening on localhost only. |

## 4. Proposals not yet in the requirements

All are recommendations, pending approval. The ones adopted in the design are marked.

| ID | Proposal | Status |
|---|---|---|
| X1 | Request body limit of 32 KB | Adopted in design |
| X2 | Keys validated at startup: present, at least 32 bytes, encryption key different from HMAC key. The API does not start otherwise. | Adopted in design |
| X3 | `Cache-Control: no-store` on every API response, not only those with customer data | Adopted in design |
| X4 | API binds to localhost only | Adopted in design |
| X5 | Security headers: `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer` | Adopted in design |
| X6 | Rate limiting on POST | Not adopted (local only). Required before any deployment. |
| X7 | Secret scanning in the repository | Not adopted. Suggested as a small follow-up. |
| X8 | Database user with least privilege | Adopted in design: the app role has `SELECT` and `INSERT` only, and no `UPDATE` or `DELETE` on `consent_records`. |

## 5. Open questions for the owner

None blocking. One item to keep in mind: S09 accepts that anyone who can reach the API can use it. This is fine only while the API stays on localhost.
