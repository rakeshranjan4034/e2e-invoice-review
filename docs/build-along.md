# Build and verify Invoice Review

This walkthrough follows [Datalumina’s project](https://learn.datalumina.com/docs/invoice-review) with .NET 10, Node 24 and pnpm 11.3.0. Start each command block at the repository root.

## 1. Establish the review target

Read the [client brief](client-brief.md), [document notes](../samples/README.md) and [architecture](architecture.md). Inspect the labeled outcomes before running extraction.

```sh
node -e 'for(const x of require("./samples/manifest.json")) console.log(x.filename,x.expected_issue_codes)'
```

Checkpoint — 12 invoices and one receipt. The third and tenth files share an invoice key. Preserve that order when checking duplicates.

## 2. Run the C# service

```sh
cd backend
dotnet restore --locked-mode
dotnet build --no-restore --warnaserror
dotnet run --no-build
```

In a second terminal, check the startup boundary and fixed catalog.

```sh
curl -fsS http://localhost:8000/health
curl -fsS http://localhost:8000/api/mode
curl -fsS http://localhost:8000/api/accounting/gl-accounts
```

Checkpoint — health returns `{"status":"ok"}`, mode defaults to samples and the catalog contains ten accounts. Development history is under `backend/data/samples/`. No Python virtual environment is involved.

## 3. Verify the pipeline against labeled data

With an empty sample history, run

```sh
node scripts/evaluate-corpus.mjs samples
```

For a separate empty instance, start the following in another terminal and use port 8051 as the evaluator's final argument.

```sh
cd backend
DATA_DIRECTORY="$(mktemp -d)" dotnet run --no-build --urls http://localhost:8051
```

Checkpoint — expect 13/13. The evaluator compares fields and issue codes, then deletes only reviews it created. This checks the local policy, serialization and persistence. Sample mode reads known values and cannot measure AI accuracy. Use the [Azure setup and live evaluation](azure-deploy.md) for that.

## 4. Run the frontend and close the review loop

```sh
cd frontend
pnpm install --frozen-lockfile
pnpm exec tsc -b --pretty false
pnpm lint
pnpm build
pnpm dev
```

Open http://localhost:5173 while the API runs on 8000. Use the files in `samples/generated`.

- Preview 01, process it and check EUR 121.00. Choose electrical services and approve. Reopen History and confirm the decision is locked.
- Process 05. Missing supplier VAT blocks approval. Reject it, inspect the draft, copy or close it, then delete it from History. Upload it again, enter the fictional value `NL123456782B90`, save and confirm the issue clears.
- Process 03 then 10 to see duplicate blocking. Delete 03 to release the duplicate.
- Check 08 for a totals error and 09 for a nonblocking missing PO warning. Confirm 13 needs no customer VAT, invoice number or PO.

Checkpoint — refresh the page and reopen History to verify persistence. Deletion removes the original alongside its review.

## 5. Package and operate

Stop the development servers with Ctrl+C. Run

```sh
./scripts/package.sh
(cd .local/app && dotnet InvoiceReview.dll)
```

Checkpoint — http://localhost:8000 now serves both the UI and API. The packaged database lives in `.local/app/data/<mode>/`. Follow the [container and Azure guide](azure-deploy.md) to configure live processing, package an image, check logs and plan cleanup.

## 6. Verify Docker on macOS

Start Docker Desktop. If the terminal cannot find Docker and you chose the user installation, run `export PATH="$HOME/.docker/bin:$PATH"` in that terminal. From the project root, run

```sh
docker version
docker build -t invoice-review:local .
docker run -d --name invoice-review -p 127.0.0.1:8080:8080 -v invoice-review-data:/app/data invoice-review:local
curl --retry 10 --retry-connrefused --retry-delay 1 -fsS http://127.0.0.1:8080/health
```

The image builds Linux dependencies separately from host builds. The named volume keeps the original file and review together across restarts. Open http://127.0.0.1:8080 and process a sample, then run `docker restart invoice-review`. Reopen History and select **View original**.

Checkpoint — the API returns `{"status":"ok"}` and the saved document still opens. Stop the container with `docker stop invoice-review` and resume it with `docker start invoice-review`. The app on port 8000 has a separate database.

## 7. Build and run unit tests

GitHub Actions runs independent backend and frontend build and test checks on pushes to `feature/**` and `main` and pull requests targeting `main`. The Docker build waits for all four checks. CI does not start a server, run integration tests or call Azure. The earlier corpus exercise remains a manual option.

Run these commands from the repository root to reproduce the checks.

```sh
dotnet restore backend --locked-mode
dotnet build backend -c Release --no-restore --warnaserror
dotnet restore tests/InvoiceReview.Tests --locked-mode
dotnet test tests/InvoiceReview.Tests -c Release --no-restore
(
  cd frontend
  pnpm install --frozen-lockfile
  pnpm lint
  VITE_API_BASE_URL=/ pnpm build
  pnpm test
)
docker build -t invoice-review:ci .
```

Checkpoint — xUnit checks the invoice and receipt policies, duplicate keys, GL approval and reconciliation with in-memory inputs. Vitest checks upload limits, review outcomes and draft copying with a simulated browser. Look for four green checks followed by a successful Docker build.

## Next milestone — live Azure verification

Follow the [live evaluator instructions](azure-deploy.md#explicit-live-evaluator) only after confirming credentials and expected usage. Record the deployment, sample field differences, validation results, GL suggestions and any provider failures. Verify one eligible correction draft manually. Keep credentials, document contents and raw responses out of Git. This milestone remains separate from offline CI.
