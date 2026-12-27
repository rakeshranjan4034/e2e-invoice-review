FROM node:24-bookworm-slim AS ui
WORKDIR /ui
RUN npm install -g pnpm@11.3.0
COPY frontend/package.json frontend/pnpm-lock.yaml frontend/pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile
COPY frontend/tsconfig*.json frontend/index.html frontend/vite.config.ts ./
COPY frontend/src/ ./src/
COPY frontend/public/ ./public/
RUN VITE_API_BASE_URL=/ pnpm build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY backend/InvoiceReview.csproj backend/packages.lock.json ./
RUN dotnet restore --locked-mode
COPY backend/ ./
RUN dotnet publish -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /out/ ./
COPY --from=ui /ui/dist/ ./wwwroot/
COPY samples/ /samples/
RUN mkdir -p /app/data && chown app:app /app/data
ENV URLS=http://+:8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "InvoiceReview.dll"]
