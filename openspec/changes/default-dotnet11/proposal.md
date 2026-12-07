## Why

Infrastructure#173 requires all maintained applications to use stable .NET 11/C# 15 by default. ApiManagementService still defaults to SDK 10 and floating .NET 10 containers.

## What Changes

- Integrate the delivered SDK11 shared CI profile, immutable runtime images and exact EF10-compatible tooling.
- Build the application/tests on net11/C#15 while retaining net10/C#14 public contract assets.
- Use C#15 collection arguments for the existing ordinal module-ID set; retain security and business behavior.
- Reuse Infrastructure temporary authenticated NuGet restore without persisting credential-bearing configs in image layers.

## Capabilities

### New Capabilities

- `dotnet-runtime-support`: supported default application toolchain and compatible contracts.

### Modified Capabilities

None.

## Impact

Owner/integration owner: itprodavets; executor chat 01a245f8-393f-7443-a496-f172c72c3a4e, delegated apimanagement_net11_impl. Refs gzdkh/infra/DKH.Infrastructure#173. Source MR not yet published. Branch build/173-dotnet11-default; leased worktree /home/nuc/.codex/worktrees/net11-173/DKH.ApiManagementService.

Discovery decision: integrate. Fresh origin/main 6c186ac0abf1db6102681754a53d41aafbb0d68e. Deterministic discovery queried TargetFramework, net11.0, HashSet<string> and ApiKeyHash in this repository and DKH.Platform; full output /tmp/net11-p0-01a245f8/apimanagement-discovery.json. project.props/global.json/Directory.Build.props establish the existing net10/C#14 toolchain. Contracts/proto, ApiKeyValidator, scope-token handlers and complete Tests/IntegrationTests suites establish existing behavior. Existing dependency MRs !199/!200 and dirty primary AGENTS.md remain owned separately; no overlapping runtime-upgrade branch was found.

Platform reuse: keep existing host, ApiKeyAuth1.3.0, authorization, identity, modularity and PostgreSQL1.6.0 APIs. Its published net11 asset still requires EF10.0.15/Npgsql10.0.4; keep that graph. Grpc.IntegrationTesting1.0.2 requires TestHost/Mvc.Testing10.0.11, so explicitly select version11 in the net11 integration project. Existing module catalog domain decisions remain service-local. Admin/Storefront/MCP gateways and Payment/Subscription/Engagement/Assistant consume Contracts1.10.0; retain net10 package assets without changing protobuf definitions or CI-owned package versions.

Non-goals: new permissions, key generation/hash behavior, temporary-token rules, database model/schema, live key mutations, production configuration or package version publication outside CI. Coordinator retains independent review, merge/main/runtime and cleanup acceptance.
