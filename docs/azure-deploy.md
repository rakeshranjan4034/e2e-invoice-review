# Azure setup, containers and operations

This runbook adapts the [Azure setup](https://learn.datalumina.com/docs/invoice-review/azure-account), [container lesson](https://learn.datalumina.com/docs/invoice-review/containerize), [deployment](https://learn.datalumina.com/docs/invoice-review/deploy-azure) and [operations](https://learn.datalumina.com/docs/invoice-review/operations) lessons. **Nothing in this guide runs automatically.** Provisioning resources and submitting documents may incur charges. Keep sample mode for an offline demonstration.

## 1. Prepare a development subscription

Use a dedicated resource group, verify the subscription and set a budget in Cost Management before provisioning. Review the [pricing notes](pricing.md) against your actual region and model. Install the [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) and sign in with the developer identity.

```sh
az login
az account list -o table
az account set --subscription '<subscription-id>'
az account show --query '{subscription:name,tenant:tenantId}' -o table
```

In [Foundry](https://ai.azure.com), create or select a resource and deploy a model that supports PDF and image input plus strict structured output through the [Azure Responses API](https://learn.microsoft.com/azure/ai-foundry/openai/how-to/responses). Copy the deployment name, not just the model name. Use the resource's OpenAI endpoint ending in `/openai/v1/`. Grant the developer [Cognitive Services OpenAI User](https://learn.microsoft.com/azure/ai-services/openai/how-to/role-based-access-control) on the OpenAI resource. Allow time for role propagation.

In the [Azure portal](https://portal.azure.com), create a Document Intelligence resource, choosing F0 when available for the small samples or S0 for paid processing. Copy its resource root URL and key. The adapter calls the 2024-11-30 API with prebuilt-invoice or prebuilt-receipt. Check [page and file limits](https://learn.microsoft.com/azure/ai-services/document-intelligence/service-limits) before using larger documents. Free-tier analysis may stop after two pages.

## 2. Configure local live processing

From the repository root, create a private file once.

```sh
(umask 077 && cp -n backend/.env.example backend/.env)
```

Edit `backend/.env`, set `REVIEW_MODE=azure` and replace all four placeholders. Keep it in simple shell assignment format. Never put secrets under frontend, in a Dockerfile or in Git. The .NET process reads environment variables. Only source your own trusted file. Azure.Identity uses the developer's CLI session locally and can use a managed identity on Azure. No Azure OpenAI key is needed.

```sh
(
  set -a
  . backend/.env
  set +a
  cd .local/app
  dotnet InvoiceReview.dll
)
```

Confirm `curl -fsS http://localhost:8000/api/mode` returns azure before uploading. Start with a fictional file. Expect the independent extraction, primary fields, conflicts and fallback labels, plus an account suggestion or a visible manual-selection notice. The original file goes to both providers. The GL request receives normalized fields and the catalog. The optional draft uses normalized data and supplier issues.

### Explicit live evaluator

Stop the above server first. Use an isolated empty database and the packaged app built by `./scripts/package.sh`.

```sh
(
  set -a
  . backend/.env
  set +a
  cd .local/app
  DATA_DIRECTORY="$(mktemp -d)" dotnet InvoiceReview.dll --urls http://localhost:8051
)
```

Only when authorized to spend Azure capacity, run in a second terminal

```sh
node scripts/evaluate-corpus.mjs azure 8051
```

A full successful run sends 13 analyze requests covering 14 pages and 26 Responses requests, with no email requests. Check deployment quota, regional prices and service limits first. The evaluator compares normalized fields and policy codes with the manifest, reports mismatches and deletes its own reviews in a finally block. If interrupted, delete remaining fictional reviews in History. Stop the process with Ctrl+C. Provider results can vary.

## 3. Build and run a local container

The image serves the compiled UI and API together on port 8080. Keep the named volume for history. These commands use sample mode without cloud credentials.

```sh
docker build -t invoice-review:local .
docker run --rm --name invoice-review -p 127.0.0.1:8080:8080 \
  -v invoice-review-data:/app/data invoice-review:local
```

Open http://localhost:8080 and verify `curl -fsS http://localhost:8080/health`. Restart with the same volume and reopen History. A host CLI session is not automatically available inside Docker. Do not copy the host credential cache into an image.

## 4. Optional private Container Apps demonstration

The application has no login. Use internal ingress inside a dedicated environment and only fictional data. Do not expose it publicly. ACR Basic, logging, managed storage and active replicas can incur costs. The following Bash example uses an existing subscription with permission to create groups and assign roles. Choose a globally unique registry name. Run from the project root with an up-to-date Container Apps CLI extension.

```bash
RG=rg-invoice-review-demo
LOCATION=westeurope
ACR=replacewithuniqueacrname
ENV=invoice-review-env
APP=invoice-review
TAG=demo-001
az group create -n "$RG" -l "$LOCATION"
az acr create -g "$RG" -n "$ACR" --sku Basic
az acr build -r "$ACR" -t "invoice-review:$TAG" .
az identity create -g "$RG" -n invoice-review-id
ID=$(az identity show -g "$RG" -n invoice-review-id --query id -o tsv)
PID_AZ=$(az identity show -g "$RG" -n invoice-review-id --query principalId -o tsv)
CLIENT=$(az identity show -g "$RG" -n invoice-review-id --query clientId -o tsv)
REGISTRY=$(az acr show -n "$ACR" --query loginServer -o tsv)
SCOPE=$(az acr show -n "$ACR" --query id -o tsv)
az role assignment create --assignee-object-id "$PID_AZ" --assignee-principal-type ServicePrincipal --role AcrPull --scope "$SCOPE"
az containerapp env create -g "$RG" -n "$ENV" -l "$LOCATION"
az containerapp create -g "$RG" -n "$APP" --environment "$ENV" \
  --image "$REGISTRY/invoice-review:$TAG" --user-assigned "$ID" \
  --registry-server "$REGISTRY" --registry-identity "$ID" \
  --ingress internal --target-port 8080 --min-replicas 0 --max-replicas 1 \
  --env-vars REVIEW_MODE=samples AZURE_CLIENT_ID="$CLIENT"
```

Use [managed identity image pulls](https://learn.microsoft.com/azure/container-apps/managed-identity-image-pull) with a registry supporting the AcrPull role. Check role propagation before retrying a failed pull. Test the internal URL only from another workload in the same environment.

**Storage is ephemeral until mounted.** Before keeping any demonstration reviews, create a separate StorageV2 account and an Azure Files share in the demo group. In Container Apps Environment → Azure Files, register the share as read/write. In the app's new revision, add an Azure Files volume for this storage and mount it at `/app/data`. Verify the runtime user can write and that a fictional review survives a restart. See [storage mounts](https://learn.microsoft.com/azure/container-apps/storage-mounts). Keep one active replica and avoid overlapping writers during revision changes. SQLite on network shares has locking limitations. For durable production use migrate to a managed database and private object storage first.

For live AI access, grant the managed identity Cognitive Services OpenAI User on the dedicated OpenAI resource. Use a Container Apps secret or Key Vault reference named `di-key` for the Document Intelligence key. Set `AZURE_DOCUMENT_INTELLIGENCE_KEY=secretref:di-key`, both endpoint settings and the deployment name in a new revision. Set `REVIEW_MODE=azure` only after these values and the attached identity are ready. Keep the identity client ID in `AZURE_CLIENT_ID`.

## 5. Operate, roll back and clean up

```bash
az containerapp show -g "$RG" -n "$APP" --query properties.configuration.ingress.fqdn -o tsv
az containerapp revision list -g "$RG" -n "$APP" -o table
az containerapp logs show -g "$RG" -n "$APP" --tail 50
```

Check health and mode from within the environment. Health checks the process only. Investigate 401/403 at the provider through identity roles or the DI key, 404 through deployment and endpoint, and 429 through quota and rate limits. Avoid logging source files, prompts, tokens or extracted values. For updates build a fresh tag, back up storage with writers stopped and run `az containerapp update -g "$RG" -n "$APP" --image "$REGISTRY/invoice-review:$TAG"`. Restore the previous image tag to roll back compatible changes.

Inspect `az resource list -g "$RG" -o table` before cleanup. After confirming the group is disposable and backups are retained, `az group delete -n "$RG"` removes that group and its data. Review separately provisioned provider resources, role grants and logging workspaces for ongoing costs.

## Production readiness

Follow the [enterprise lesson](https://learn.datalumina.com/docs/invoice-review/enterprise-ready) before using real financial data. Plan separate staging and production identities and storage, Entra sign-in with reviewer roles, audit history, retention and deletion controls, evaluation gates for model changes, monitoring, backup restoration drills and managed PostgreSQL plus private document storage. These are future work. This teaching app is single-user.
