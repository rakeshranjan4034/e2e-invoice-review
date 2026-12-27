# Invoice Review agent instructions

Read `docs/client-brief.md`, `docs/architecture.md`, and `docs/build-along.md` before changing the project.

## Stack

- Backend: C# on .NET 10, ASP.NET Core, SQLite.
- Extraction: Azure AI Document Intelligence `prebuilt-invoice` and `prebuilt-receipt`.
- Independent review and categorization: Azure OpenAI Responses API with Entra authentication and strict structured output.
- VAT checks: local EU structure/checksum validation; no live VIES claim.
- Frontend: Vite, React, TypeScript strict, Tailwind CSS, pnpm.
- Verification: backend build with warnings as errors; TypeScript, ESLint, production build, explicit live evaluators, and a manual browser walkthrough for the complete flow.

## Boundaries

- Azure SDK types stop in `backend/Providers/AzureDocumentIntelligence.cs`.
- OpenAI SDK types stop in the provider adapters under `backend/Providers/`, including document review, GL suggestion, and correction-email drafting.
- The document reviewer receives the original PDF/PNG/JPEG and returns classification plus provider-independent structured fields. Document Intelligence remains primary; deterministic merging only fills its missing fields and exposes provenance.
- The GL categorizer receives normalized invoice fields only.
- The GL catalog and selection validation live in `backend/Accounting/`; model output never becomes business policy.
- Business rules live in `backend/Invoices/Validation.cs` and must be pure.
- HTTP concerns live in `Routes.cs`; orchestration lives in `Service.cs`; SQLite access lives in `Repository.cs`.
- Once those modules are introduced, settings are read only through `backend/Config.cs` and `frontend/src/lib/env.ts`.
- Do not add auth, queues, workers, deployment, batch processing, email ingestion/sending, or accounting integrations.
- Receipt processing uses the same normalized financial-document data and a separate deterministic policy. Live VIES registration lookup remains outside the build.

## Dependencies

- Never add a dependency without asking the repository maintainer first.
- Every dependency must earn its place. If only a small function is needed, propose implementing that function locally instead.
- Never run `dotnet add package`, `dotnet package add`, or `pnpm add` without explicit approval.
- When proposing a package, give the exact pinned version and one sentence explaining why it is better than local code.
- Pin direct dependencies exactly and commit `backend/packages.lock.json` and `frontend/pnpm-lock.yaml`.
- Keep `savePrefix: ""`, `minimumReleaseAge: 10080`, and `minimumReleaseAgeStrict: true` in `frontend/pnpm-workspace.yaml`.
- Install with `dotnet restore --locked-mode` and `pnpm install --frozen-lockfile`.
- Use `dotnet build --no-restore --warnaserror` after restore and `dotnet run --no-build` after building.
- A cooldown exception requires explicit approval, a package/version-specific scope, and an adjacent explanation.

## Teaching guide

Update `docs/build-along.md` in the same commit as every working slice. Include the outcome, why, exact commands, observable result, and checkpoint.

## Verification policy

- Do not add automated test suites, `tests/` directories, or `*.test.*` files to this end-to-end teaching project.
- Keep verification proportional and demo-oriented: verify locked installs on the starter; as code is added, build the backend with warnings as errors, type-check/lint/build the frontend, exercise the fictional corpus evaluators when cloud usage is intended, and manually walk through the user story in the browser.
- Keep deterministic business rules and provider boundaries explicit and easy to inspect even though they are not backed by a committed unit-test suite.

## Secrets and data

Never commit `.env`, Azure keys, uploaded invoices, private documents, or SQLite databases. Generated samples must contain only fictional data.
