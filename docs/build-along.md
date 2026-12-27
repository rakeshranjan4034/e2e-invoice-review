# Build-along guide

## C# starter checkpoint

Build an ASP.NET Core minimal API using the .NET 10 SDK. A health request checks that the service starts at the address in `frontend/.env.example` before you introduce Azure credentials, SQLite, or the review workflow. The shared framework provides everything this endpoint needs.

## Run and verify

From the repository root, run

```bash
cd backend
dotnet restore --locked-mode
dotnet build --no-restore --warnaserror
dotnet run --no-build
```

In another terminal, run

```bash
curl -i http://localhost:8000/health
```

Check for HTTP 200 and `{"status":"ok"}`. Stop the server with Ctrl+C.

## Checkpoint

- [ ] Restore succeeds against `backend/packages.lock.json`.
- [ ] The build finishes with zero warnings or errors.
- [ ] The route in `backend/Program.cs` responds on the URL configured in `backend/appsettings.json` without calling Azure.

The frontend contains configuration only. To prepare it, run `cd frontend && pnpm install --frozen-lockfile` from the repository root. Review the [client brief](client-brief.md), [target architecture](architecture.md), and fictional documents under `samples/` before implementing the workflow.
