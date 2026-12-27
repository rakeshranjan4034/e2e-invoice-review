# Invoice Review

A .NET 10 and React application for Northstar Facilities B.V. Review one PDF, PNG or JPEG up to 4 MiB, correct extracted values, check VAT and totals, choose a ledger account, then approve or reject. History and original files stay together in SQLite. Supplier correction drafts can be copied but never sent by the app.

## Start locally

From the repository root with the .NET 10 SDK, Node.js 24 and pnpm 11.3.0 installed, run

```sh
./scripts/package.sh
(cd .local/app && dotnet InvoiceReview.dll)
```

Open [Invoice Review](http://localhost:8000). Choose **Review a document**, select [the first invoice](samples/generated/01-en-happy-classic.pdf), process it, choose **6120** and approve. Open **History** to view or delete the review.

**Samples** is the default. Only the 13 original files in `samples/generated/` are recognized by content. This mode loads labeled fields, runs the actual policy, leaves GL choice to the reviewer and uses a local email template. No Azure credentials or network calls are needed at runtime.

**Azure** processes other documents using Entra-authenticated Azure OpenAI, Document Intelligence, a deterministic merge and a separate GL suggestion. Configure it with the [Azure guide](docs/azure-deploy.md). Never commit credentials or real documents. This single-user app has no login. Keep it on localhost or behind an access-controlled private endpoint.

## Project guide

- [Build and verify each stage](docs/build-along.md)
- [Finance requirements](docs/client-brief.md) and [architecture and API](docs/architecture.md)
- [Fictional corpus](samples/README.md) and [cost assumptions](docs/pricing.md)
- [Container, deployment and operations](docs/azure-deploy.md)

Adapted from [Datalumina Invoice Review](https://learn.datalumina.com/docs/invoice-review). The React interface and Northstar catalog were adapted from this repository’s upstream solution branch. This implementation uses C# for the backend. The tutorial’s Python commands and optional password gate do not apply here.
