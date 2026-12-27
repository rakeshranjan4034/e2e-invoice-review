# Invoice Review architecture

The React application uses the typed client in `frontend/src/lib/api.ts`. Vite runs on port 5173 during development. In a packaged build ASP.NET Core serves both the interface and the API on one origin.

```mermaid
flowchart TD
  UI[Preview and confirm] --> HTTP[Invoices/Routes]
  HTTP --> S[Invoices/Service]
  S --> Mode{Configured provider}
  Mode -->|samples| F[Match bytes and read fictional labels]
  Mode -->|azure| A[Responses API classification and independent extraction]
  A --> B[Document Intelligence invoice or receipt]
  B --> M[Reconcile and preserve evidence]
  A --> M
  M --> GL[Suggest from fixed GL catalog]
  GL --> V[Deterministic policy]
  F --> V
  V --> DB[(SQLite review and original)]
  DB --> UI
```

## Trust boundaries

- `Config.cs` reads backend settings once. `frontend/src/lib/env.ts` knows only the public API origin. No keys enter the browser.
- `Providers/AzureProvider.cs` uses the original document once for classification and independent structured extraction. Unsupported documents stop here. `AzureDocumentIntelligence.cs` maps the selected prebuilt model's typed values, confidence and line items. Provider failure during extraction returns an error without a partial record.
- `DocumentReview/Reconciliation.cs` compares fields, keeps nonblank primary values and identifies fallback fields and conflicts. The routing classification has its own source. Human changes preserve original comparisons.
- The GL request includes normalized fields and line items with the ten-account catalog. A failed suggestion permits manual selection. `Accounting/Catalog.cs` validates selections. The final approval gate is server-side.
- `Invoices/Validation.cs` separates receipt and invoice requirements. Amounts use decimal arithmetic and ISO dates. Supplier VAT checks run offline. No registration claim is made. An earlier non-rejected invoice or an already approved one with the same normalized supplier name and invoice number blocks approval.
- `Repository.cs` uses parameterized SQLite statements. The document payload and original bytes share a row. One immediate transaction covers each change and duplicate recheck. Deletion removes that row. History reads re-evaluate open reviews. For this small teaching corpus metadata is scanned in memory.
- `Service.cs` coordinates changes. Final decisions lock edits. Unresolved supplier errors allow a draft before or after rejection. Duplicate-only errors stay internal. Email is never sent.

## HTTP contract

JSON uses snake_case. The API returns a detail message for review errors.

| Method and path | Input or result |
| --- | --- |
| GET /health | Process health only |
| GET /api/mode | samples or azure |
| GET /api/accounting/gl-accounts | Fixed catalog |
| POST /api/documents | One multipart field named file, returns 201 |
| GET /api/documents | Newest first |
| GET /api/documents/{id} | Review, provenance, issues and coding |
| GET /api/documents/{id}/file | Original bytes with range support |
| PUT /api/documents/{id} | Editable string or null fields, reruns validation |
| PUT /api/documents/{id}/accounting | `{"gl_account_code":"6120"}` |
| POST /api/documents/{id}/decision | `{"decision":"approved"}` or rejected |
| POST /api/documents/{id}/correction-email | On-demand recipient, subject and body |
| DELETE /api/documents/{id} | Remove review and original, returns 204 |

The UI displays estimated progress. Processing happens within the upload request. The project has no background processing, accounting connection, application authentication or email delivery.
