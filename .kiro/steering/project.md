# customer-registration-4bank

## Purpose
Individual customer registration (US format) for credit analysis.
This is also a learning project for AI-assisted development and multi-agent coordination.
Credit analysis calls are mocked or fictitious.

## Architecture
- ASP.NET Core API: the only place for business rules and data access.
- Angular front-end and React + TypeScript front-end: UI only, no business rules.
- Future: MCP server that consumes the API (never accesses data directly).
- Each component lives in its own root folder. None exist yet; do not create them without an approved plan.

## Language
- All files, code, comments, commit messages, and docs are written in English.

## Domain (US format)
- Addresses (state, ZIP), phone (+1), SSN, dates MM/DD/YYYY, amounts in USD.
- The owner delegated routine business decisions to the AI. Decide, then record the rule and its
  rationale in `docs/open-questions.md` with status `decided-ai`. Escalate to the owner only
  critical items or items with large impact. Check this file before proposing or implementing a rule.
- Status meanings: `decision` = approved by the owner, `decided-ai` = working rule the owner can
  change, `question` and `assumption` = not decided. Never present them as legal conclusions.
- Business rules are not decided silently: anything not recorded in that file is not a rule yet.

### Draft customer data (illustrative, not final)
Fictitious example, to be refined with the product owner:
- Full name: Michael Robert Davis
- Date of birth: 05/22/1988
- SSN: 000-00-0000 (invalid, fictitious)
- Email: michael.davis@example.com
- Phone: +1 (512) 555-0198
- Residential address: 412 W 4th St, Apt 12, Austin, TX 78701
- Time at address: 3 years, 6 months
- Housing: Rent, $1,850/month
- Employment: Employed (Full-Time), Dell Technologies, Senior Systems Analyst, 4 years
- Gross annual income: $115,000
- ID: Texas driver's license 00000000, expires 05/2029
- Credit inquiry consent: accepted, with timestamp and IP

## Working style
- The user is the sole developer and also acts as product, architecture, and QA, with AI support.
- Work in small tasks. Present a plan before relevant changes
  (new projects, dependencies, API contract changes, data schema).
- Keep solutions simple. Avoid abstractions and layers without a demonstrated need.
- Follow idiomatic conventions of each stack when the project defines none.

## Testing and verification
- Include tests proportional to the change (API business rules weigh more than trivial UI).
- Never claim tests passed unless they were run. If not run, say so.
- When finishing, report: changed files, checks executed, and pending items.

## Toolchain
- API: .NET 10 LTS (`net10.0`), SDK pinned with `global.json`.
- Database: PostgreSQL 14 on localhost, through EF Core and Npgsql. Use no feature newer than 14. Connection strings only in user-secrets or environment variables.
- Front-ends: Node.js 26. The machine's global Node is 20 and must stay unchanged for other projects.
  Before any npm or ng command, prepend the portable Node 26 to `PATH` in that terminal only:
  `$env:Path = "C:\Users\84961\tools\node-26;" + $env:Path`. Never change the system PATH or install Node globally.

## Git
- After each set of changes, commit them with an English commit message. Do not wait for review; fixes go in a follow-up commit.
- Stage files by name. Do not push, amend, or rewrite history unless the owner asks.

## Security, privacy, accessibility
- Never use real personal data or real credentials in code, tests, examples, or logs.
  Use clearly fictitious data (invalid SSN, `example.com`, 555 phone numbers).
- Sensitive data (SSN, ID number, income, date of birth, IP): never log, mask in responses
  when possible, validate all input in the API.
- Secrets go in environment variables or user-secrets, never committed.
- Front-ends: semantic HTML, labeled fields, keyboard navigation, adequate contrast,
  accessible error messages.

## Out of scope for now
- Do not create applications or install dependencies without an explicit request.
