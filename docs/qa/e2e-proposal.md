
# E2E tool proposal (task 15.1)

> **Status: proposal. The owner must approve the tool and its dependencies before task 15.2 starts.** Nothing is installed and `tests/e2e/` does not exist yet.

## 1. Recommendation

**Playwright Test with TypeScript** (`@playwright/test`), plus `@axe-core/playwright` for accessibility and color-contrast checks in a real browser.

Why:

- One runner drives both front-ends and the API (`request` fixture) in the same test file, which is what the cross-component tests need.
- Route interception (`page.route`) lets tests run with a mocked API now, with no database.
- Real Chromium, Firefox, and WebKit, with `colorScheme: 'light' | 'dark'` emulation. This covers the visual and contrast checks that jsdom cannot do.
- The `webServer` option can start the API and both dev servers and wait for them.
- Same language as both front-ends (TypeScript) and the same `axe-core` engine already used in their unit tests.

### Alternatives

| Tool | Pros | Cons | Verdict |
|---|---|---|---|
| **Playwright** | Multi-browser, built-in route mocking, dark/light emulation, `webServer`, API testing, trace viewer | Downloads browser binaries (~hundreds of MB) | Recommended |
| Cypress | Good interactive runner | Weaker multi-origin and multi-tab support. WebKit is experimental. Two UIs on two origins are awkward. Heavier install. | Not chosen |
| Selenium WebDriver | Mature, any language | More setup, no built-in network mocking or auto-wait, slower | Not chosen |
| WebdriverIO | Flexible, WebDriver/BiDi | More configuration, smaller built-in toolset for this need | Not chosen |
| Vitest browser mode | Reuses the existing Vitest setup | Component-level, not full-stack. No API orchestration. | Not chosen (could complement, not replace) |

## 2. Dependencies and versions to approve

Versions below come from the npm registry (`npm view <package> version`, run 2026 with the portable Node 26). I had no web search in this task, so release notes and docs were not read. Verify again just before 15.2.

| Package | Version found | Purpose | Type |
|---|---|---|---|
| `@playwright/test` | 1.66.1 | Test runner, browser control, route mocking. Engine requirement: Node >=20 (Node 26 is fine). | devDependency |
| `@axe-core/playwright` | 4.14.1 | Runs axe in the real browser, including `color-contrast` | devDependency |
| `axe-core` | 4.14.1 | Same version as both front-ends already use (`^4.14.1`) | devDependency (pulled by the package above) |
| `typescript` | see decision D4 | Type-checks the tests | devDependency |
| `@types/node` | 26.6.12 | Node types. Same as `web-react`. | devDependency |
| Browser binaries | installed by `npx playwright install chromium` | Chromium only to start | downloaded to the Playwright cache, outside the repo |

Sources: https://www.npmjs.com/package/@playwright/test, https://www.npmjs.com/package/@axe-core/playwright, https://playwright.dev/docs/intro.

Notes:

- `tests/e2e/` would get its own `package.json` and lockfile. It does not share `node_modules` with the front-ends.
- The latest `typescript` on npm is 7.1.2, while `web-react` uses `^5.9.3` and `web-angular` uses `~6.0.2`. See D4.
- Start with Chromium only. Add Firefox and WebKit only if the owner wants cross-browser coverage (D3).
- No other dependency (no test-data generators, no reporters beyond the built-in HTML and list reporters).

## 3. Node 26 portable PATH

The global Node is 20 and must stay unchanged. Every `npm`, `npx`, and `playwright` command runs in a terminal where the portable Node is prepended for that terminal only:

```powershell
$env:Path = "C:\Users\84961\tools\node-26;" + $env:Path
node -v   # must print v26.x
```

Rules for the e2e project:

- `engines.node` is `^26.0.0`, like `web-react`.
- No script changes the system PATH or installs anything globally.
- `webServer` commands in the Playwright config inherit the PATH of the terminal that started the run, so the dev servers also use Node 26. The config must not hardcode the Node path.
- The .NET API does not need Node.

## 4. How the run starts the API and both front-ends

| Component | Command (from its folder) | URL |
|---|---|---|
| API | `dotnet run --launch-profile https` (or the default profile) in `api/src/CustomerRegistration.Api` | `https://localhost:7001` |
| Angular | `npm start` in `web-angular` | `http://localhost:4200` |
| React | `npm run dev` in `web-react` (`strictPort: true`) | `http://localhost:5173` |

`playwright.config.ts` would declare three `webServer` entries with `reuseExistingServer: true`, each waiting on its URL. In the mocked-API mode (section 6) the API entry is omitted.

The API uses the ASP.NET Core development HTTPS certificate. Chromium must trust it, or the test project sets `ignoreHTTPSErrors: true` for the API only. Before the first run the owner may need `dotnet dev-certs https --trust` (one-time, machine change, owner decision D5).

### CORS mismatch to resolve

`api/src/CustomerRegistration.Api/appsettings.json` allows these origins:

- `https://localhost:4200`
- `https://localhost:5173`

But the dev servers listen on plain HTTP: Angular `npm start` serves `http://localhost:4200` (see `web-angular/README.md`) and React serves `http://localhost:5173` (`web-react/vite.config.ts` has no `https` setting). A browser sends `Origin: http://localhost:4200`, which is not in the list, so a real request from either UI to the API would be blocked by CORS. The mocked-API tests do not hit this problem. Tests against the real API will.

Options (decision D1):

1. **Add the HTTP origins** `http://localhost:4200` and `http://localhost:5173` to `Cors:AllowedOrigins` (in `appsettings.Development.json` only, so production config stays strict). Simple. Changes API config, so it needs the API developer and probably an owner nod.
2. **Serve both dev servers over HTTPS** and keep the current list. Needs a trusted local certificate and changes to both front-end configs. More work.
3. **Override at test time** with the environment variable `Cors__AllowedOrigins__0=http://localhost:4200` and `Cors__AllowedOrigins__1=http://localhost:5173` when the e2e run starts the API. No repo change, but the setting lives only in the e2e config.

Recommendation: option 3 for 15.2, then option 1 in `appsettings.Development.json` if the owner wants the UIs usable by hand against the API (task 13 asks for the same). Either way, an e2e test must prove that a preflight from each UI origin succeeds, so the mismatch cannot return unnoticed.

## 5. Test plan

Sources: requirements 13.1, 13.5, 13.6 (task 15.2), decision C5 in `docs/open-questions.md`, and `docs/qa/ui-validation-vectors.json`. Cases without a requirement source are marked **question**.

Test data is fictitious only (SSN `000-00-0000`-style invalid values, `example.com`, 555 phone numbers).

### Group A: needs a running API and PostgreSQL (blocked until the database exists)

The owner currently cannot provide PostgreSQL. These tests are written in 15.2 but **marked `test.fixme` / skipped with the reason "blocked until the database exists"** and reported as *not run*.

| ID | Case | Source |
|---|---|---|
| E2E-A1 | Happy path in Angular: fill all steps with valid data, submit, see the success confirmation with masked SSN and ID | 13.1 |
| E2E-A2 | Happy path in React: same data, same result | 13.1 |
| E2E-A3 | API validation error shown in each UI after submit (for example a duplicate SSN or a rule only the API knows). The API error overrides the UI state (C5) | 13.5, C5 |
| E2E-A4 | Both UIs registering the same customer data produce equal stored results (compare the API response, ignoring id and timestamps) | 13.6 |
| E2E-A5 | CORS preflight and POST from each UI origin succeed against the real API | section 4 (question: no requirement id) |

### Group B: runs now, with the API mocked by route interception

`page.route('**/api/customers', ...)` (exact path taken from `docs/api/openapi.yaml` at 15.2) fulfills the response. No API process and no database are needed. Only the two dev servers run.

| ID | Case | Source |
|---|---|---|
| E2E-B1 | Angular: fill the form, submit, capture the request body and assert it is valid against the contract | 13.1 |
| E2E-B2 | React: same | 13.1 |
| E2E-B3 | **Payload equality**: run the same fictitious data through both UIs and assert the two captured JSON bodies are deeply equal (same fields, same formats such as ISO dates, numbers for money, E.164-style phone as the contract says) | 13.6 |
| E2E-B4 | Mocked `400` problem+json with field errors: each UI shows the error text below the right field, sets `aria-invalid`, links the message to the field, and moves focus to the first error as the UI spec says | 13.5, C5 |
| E2E-B5 | Mocked `201`: each UI shows the success state and does not display the full SSN or ID number | 13.1 (question: exact masking text, confirm in 15.2) |
| E2E-B6 | Mocked network failure and `500`: each UI shows a non-technical error and keeps the typed data | question: no explicit requirement id found |
| E2E-B7 | Keyboard-only run through one step of each UI (Tab order, Enter on Next) | accessibility rule in project steering |

Limit: Group B proves what the UIs send and how they show errors. It does not prove the real API accepts that payload. E2E-A4 closes that gap once the database exists. Invalid input should be rejected before any database call, so E2E-C1 may run against the real API without PostgreSQL. This is an assumption to confirm in 15.2 by reading the API code.

### Validation comparison (decision C5), IDs B8 and C1

Uses `docs/qa/ui-validation-vectors.json` as the single source.

| ID | Case | Needs |
|---|---|---|
| E2E-B8 | For each vector with a non-null `expectedCode` that the UI can produce: type the value in the field in each UI, blur, and assert the UI shows the message from `messages[expectedCode]`. For `expectedCode: null`, assert no error. Skip `apiOnly` cases. | Dev servers only |
| E2E-C1 | For the same vectors, send the value to the real API and assert it returns the same code. This compares the UI against the real API, not only against the JSON. | Real API. Needs no database only if invalid input is rejected before data access (to confirm). Valid-value vectors (`null`) need a database or are skipped. |

Cases in the JSON `notes` section (UI-only judgments such as impossible MM/DD/YYYY dates) are listed as **questions** until the owner or QA decides the expected result.

### Group D: real-browser look and contrast (what jsdom cannot do)

Chromium with `colorScheme: 'light'` and `'dark'` emulation, plus the in-app theme switch (`data-theme` set on `<html>`, or removed for "system").

| ID | Case | Source |
|---|---|---|
| E2E-D1 | For each UI, each of the four themes states (light, dark, system with light OS, system with dark OS): run axe with the `color-contrast` rule on every form step and on the error state. Zero violations. | accessibility rule in steering, task 13 |
| E2E-D2 | Theme choice persists after reload, and "system" follows the emulated OS scheme | task 13 |
| E2E-D3 | Focus indicator is visible in both themes (screenshot assertion on the focused field, compared with a stored baseline) | question: baseline images need owner approval |
| E2E-D4 | Screenshots of each step in light and dark are attached to the report for the owner's visual review (task 13 asks the owner to judge the look). Not pixel assertions. | task 13 |

Note: axe `color-contrast` needs a real layout engine. In jsdom the rule returns "incomplete", so it is not reliable there.

### Dependency summary

| Group | API process | PostgreSQL | Runs now |
|---|---|---|---|
| A | yes | yes | **No. Blocked until the database exists.** |
| B (B1 to B7) | no (mocked) | no | Yes, after approval and install |
| B8 | no | no | Yes |
| C1 | yes | only for valid-value vectors | Partly, to confirm |
| D | no (mocked) | no | Yes |

## 6. Run modes and reporting

- `npm run test:mocked`: groups B, B8, D. No API, no database.
- `npm run test:full`: adds groups A and C1. Fails fast if the API health check or the database is missing, with a clear message instead of a timeout.
- 15.2 writes `docs/qa/e2e-report.md` listing which tests ran, which were skipped (blocked until the database exists), and any defects (steps, expected, actual). Defects are sent to the owner, not fixed by QA.
- Traces and screenshots go to a git-ignored folder (`tests/e2e/test-results/`, `playwright-report/`). Request payload captures contain only fictitious data.
- The mocked mode alone does **not** satisfy the 15.2 "done when" line ("against the running API"). Acceptance of 15.2 stays partial until group A runs.

## 7. Decisions for the owner

| # | Decision | Recommendation |
|---|---|---|
| D0 | Approve Playwright Test + `@axe-core/playwright` and the dependency list in section 2, so 15.2 can install them in `tests/e2e/` | Approve |
| D1 | How to resolve the CORS mismatch (section 4): option 1, 2, or 3 | Option 3 now, option 1 later |
| D2 | Accept that 15.2 runs groups B, B8, and D now, and keeps group A as "blocked until the database exists" | Accept |
| D3 | Browsers: Chromium only, or also Firefox and WebKit | Chromium only |
| D4 | TypeScript version for `tests/e2e` (latest on npm is 7.1.2, the UIs use 5.9 and 6.0) | Match `web-react` (`^5.9.3`) for consistency |
| D5 | Allow the one-time `dotnet dev-certs https --trust` on this machine, or use `ignoreHTTPSErrors` for the API in tests | `ignoreHTTPSErrors` for tests only, no machine change |
| D6 | Allow the Playwright browser download (outside the repo, in the user cache) | Allow |
| D7 | Screenshot baselines for E2E-D3: assert against baselines, or only attach screenshots for manual review | Attach only |

Approval is recorded when the owner replies to these items. QA then adds the decisions to `docs/open-questions.md` as `decision` (through the orchestrator, because QA may write only in `docs/qa/` and `tests/e2e/`).
