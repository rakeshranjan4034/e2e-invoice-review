#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
(
  cd frontend
  pnpm install --frozen-lockfile
  pnpm exec tsc -b --pretty false
  pnpm lint
  VITE_API_BASE_URL=/ pnpm build
)
(
  cd backend
  dotnet restore --locked-mode
  dotnet build -c Release --no-restore --warnaserror
  dotnet publish -c Release --no-build -o ../.local/app
)
mkdir -p .local/app/wwwroot .local/samples/generated
cp -R frontend/dist/. .local/app/wwwroot/
cp samples/manifest.json .local/samples/
cp samples/generated/*.pdf samples/generated/*.png .local/samples/generated/
echo 'Run from the project root with (cd .local/app && dotnet InvoiceReview.dll)'
