# DKH.ApiManagementService

API Management service for the DKH ecosystem. Manages API keys, permissions, usage tracking, and rate limiting via gRPC.

## Documentation

- [Architecture Docs (EN)](https://gitlab.xnata.com/gzdkh/libraries/DKH.Architecture/-/blob/main/en/services/backend/api-management-service-index.md)
- [Architecture Docs (RU)](https://gitlab.xnata.com/gzdkh/libraries/DKH.Architecture/-/blob/main/ru/services/backend/api-management-service-index.md)
- [Local Docs](./docs/README.md)

## Toolchain

Use exact stable SDK **11.0.100**; application and tests target **net11.0 / C# 15**.
SDK roll-forward and prereleases are disabled. Public contracts retain net10.0/C#14
assets alongside net11.0/C#15 for existing consumers. Platform owns the compatible
EF Core10.0.15/Npgsql10.0.4 provider graph; restore the exact EF tool with
`dotnet tool restore`. Normal CI and Docker use pinned .NET11 images.

## Quick Start

```bash
# Restore and build
dotnet restore
dotnet build -c Release

# Run
dotnet run --project DKH.ApiManagementService.Api

# Run tests
dotnet test
```

## Port

- gRPC: `5012`
- Developer portal: `/scalar`, `/swagger`, `/openapi/api-management.json`
- Database: `dkh_api_management` (PostgreSQL)
