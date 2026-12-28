## Why

[ApiManagementService #19](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/issues/19#note_174624) implements [Infrastructure #221](https://gitlab.xnata.com/gzdkh/infra/DKH.Infrastructure/-/issues/221). Discovery decision **extend** on branch `build/19-api-contracts-net11-01a2ba78` in `.worktrees/api11-19-01a2ba78`. No open merge request owned this work.

At af284544, project.props and Directory.Build.targets retain the dual target for DKH.ApiManagementService.Contracts. The registry serves only a net10.0 DLL for 1.10.0. The local project defaults to 1.0.0. This change supersedes the client exception in default-dotnet11.

## What Changes

- **BREAKING** Release 2.0.0 for .NET 11 only. Keep version.json as the publication input and retain the local project identity required by A7.1.
- Align SDK and EF CLI checks with the reviewed Infrastructure template. Preserve the existing EF provider stack.

## Capabilities

### New Capabilities

- `api-management-sdk` governs target, public client compatibility and release identity.

## Impact

The Admin, Mcp and Storefront gateways and Assistant, Engagement, Payment and Subscription services use 1.10.0. Their owners adopt the published package under #221. Preserve the 17 owner schemas, generated RPCs, key validation, permissions, scope restrictions, database, historical releases and release controls. Consume the immutable A7.1 compiler published by [AgentRules #344](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/issues/344#note_175426) in the test project. Keep the shared implementation and production controls unchanged.
