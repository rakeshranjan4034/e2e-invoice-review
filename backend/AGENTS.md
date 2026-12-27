# Backend agent instructions

Read [../AGENTS.md](../AGENTS.md) first. The root file contains the project-wide product boundaries, dependency policy, teaching rules, and verification policy. This file adds backend-specific conventions.

## Stack and layout

Use C# on .NET 10 with ASP.NET Core. The stack is locked unless the repository maintainer explicitly approves a change. The starter defines its health route in `Program.cs`. Follow the root boundaries as the workflow grows. Do not create empty layers.

## Boundaries and code style

- Routes own HTTP parsing, response models, and status-code translation.
- Services orchestrate the user workflow and depend on explicit interfaces.
- Repositories own SQLite access.
- Provider adapters are the only modules allowed to expose third-party SDK types.
- Deterministic validation and reconciliation remain separate from AI extraction or generation.
- Keep public functions typed and modules focused. Prefer records, enums, `System.IO`, and other standard-library capabilities over helper packages.
- Validate files, HTTP input, provider output, and database writes at their boundaries. Do not repeatedly validate trusted internal calls.
- Use asynchronous APIs for provider I/O and pass cancellation tokens through the service boundary.
- Do not add auth, queues, workers, caching, analytics, deployment code, or accounting integrations unless the user story changes.

## Configuration

- `Config.cs` is the only backend configuration boundary.
- Provider endpoints, deployments, and credentials are read through its typed options.
- Fixed tutorial policy belongs in its immutable application configuration, not environment variables.
- Keep direct environment reads out of application modules and scripts.
- Fail clearly when required provider configuration is absent. Do not hide configuration failures behind silent fallbacks.
- Never commit `.env`, Azure keys, uploaded documents, SQLite databases, or generated runtime data.

## Dependencies

- Never add a dependency without explicit approval from the repository maintainer.
- Pin direct versions exactly and commit `packages.lock.json`. Prefer standard library functions for small tasks.

## Verification

From `backend/`, run the following and check `GET /health` as described in the build-along guide.

```bash
dotnet restore --locked-mode
dotnet build --no-restore --warnaserror
dotnet run --no-build
```

Provider checks and corpus evaluations may consume paid or limited Azure capacity. Document the tier, expected calls, limits, and cleanup command before running them. Complete verification also includes startup readiness and the manual end-to-end workflow.

Keep xUnit tests in `tests/InvoiceReview.Tests` at the repository root. Run `dotnet restore tests/InvoiceReview.Tests --locked-mode` and `dotnet test tests/InvoiceReview.Tests -c Release --no-restore` from the root. Use in-memory values without HTTP, SQLite or Azure.
