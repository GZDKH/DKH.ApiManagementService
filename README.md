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

## Docker packaging

The CI v2 service profile uses the digest-pinned Infrastructure package helpers.
Local builds need registry read access to that image. Visual Studio Fast Mode
still starts from the first stage, `base`. The final stage copies published
dependencies before application files to reuse unchanged library layers.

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

## Merge request checks

The shared [.NET profile](https://gitlab.xnata.com/gzdkh/infra/DKH.Infrastructure/-/blob/e5fe09d7f1211500a9903a5dd9f3fb2b78c02dd4/docs/en/infrastructure/dotnet-test-impact.md) checks changed C# files on narrow MRs.
Configuration runs alongside the build. Formatting and unit tests stay in the build workspace because A71 reads the original application assemblies.
OpenSpec evidence and archive checks use the fast runner on merge requests and default-branch pushes.
On main, a verified change to the CI entrypoint with only approved evidence
skips package and image publication, deployment and smoke checks. Mixed
changes retain the regular release pipeline.
The native job verifies the same pipeline's Release output before testing.
An unusable handoff falls back to compilation. Shared build inputs retain
full coverage. Confirm actual execution in the integration report.
