# web-angular

Angular 22 front-end for customer-registration-4bank. UI only: all business rules live in the API.

## Prerequisites

Node.js 26 (see `.nvmrc`). On the development machine, add the portable copy to `PATH` in the current terminal only:

```powershell
$env:Path = "C:\Users\84961\tools\node-26;" + $env:Path
```

## Commands

| Command | What it does |
|---|---|
| `npm install` | Install dependencies |
| `npm run generate:api` | Regenerate `src/api/schema.ts` from `../docs/api/openapi.yaml`. Commit the result. |
| `npm start` | Dev server on `http://localhost:4200` |
| `npm run build` | Production build into `dist/` |
| `npm test` | Unit tests (Vitest), single run |

## Configuration

The API base URL is in `src/environments/environment.ts` (production build) and `environment.development.ts` (dev server). Default: `https://localhost:7001`.

## Notes

- `openapi-typescript` 7.13 declares a peer dependency on TypeScript 5. Angular 22 requires TypeScript 6, so `package.json` has an `overrides` entry that makes it use the project's TypeScript. Generation was checked with TypeScript 6.0.3.
- No analytics or error tracking. CLI analytics are disabled in `angular.json`.
