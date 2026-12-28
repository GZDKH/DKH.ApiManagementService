# DKH.ApiManagementService

API Management service for the DKH ecosystem. Manages API keys, permissions, usage tracking, and rate limiting via gRPC.

## Documentation

- [Architecture Docs (EN)](https://gitlab.xnata.com/gzdkh/libraries/DKH.Architecture/-/blob/main/en/services/backend/api-management-service-index.md)
- [Architecture Docs (RU)](https://gitlab.xnata.com/gzdkh/libraries/DKH.Architecture/-/blob/main/ru/services/backend/api-management-service-index.md)
- [Local Docs](./docs/README.md)

## Toolchain

All projects, including Contracts 2.0.0, use SDK **11.0.101**, .NET 11 and C# 15.
Upgrade clients to .NET 11 before installing this major. The protobuf API is unchanged.
The publisher reads 2.0.0 from version.json. The local project reference remains
at 1.0.0 for the A7.1 compiler checks. Inspect the deployed assembly target separately.
Use `dotnet tool restore` for EF CLI 11.0.0. The provider stack remains EF Core
10.0.16 and Npgsql 10.0.4. CI and Docker use pinned .NET 11 images.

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
