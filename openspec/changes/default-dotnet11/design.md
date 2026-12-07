## Context

See proposal.md for discovery and original issue173 ownership. The installed Platform PostgreSQL1.6.0 net11 asset deliberately retains EF10.0.15/Npgsql10.0.4. Existing gRPC test factories still depend on ASP.NET TestHost10.

## Goals / Non-Goals

Switch the executable default and provide repeatable qualification; preserve application, authorization, schema and public contract semantics. No live key creation or changed production configuration.

## Decisions

- Pin SDK11.0.100 with rollForward disabled and allowPrerelease false; select net11/C#15/analyzers11. Contracts explicitly multi-target net10/net11, with C#14/analyzers10 for the compatibility inner build in Directory.Build.targets. Dropping net10 would break existing consumers.
- Retain the CI-owned Platform versions and EF10/Npgsql10 dependency family; pin dotnet-ef10.0.15. Upgrade only active TestHost/Mvc.Testing dependencies to11.
- Reuse delivered Infrastructure CI1ed18ee80bb8cadf0c270e92b31b14c4d563379e and AgentRules evidence f8712ed984432770aa45bc4dd52b4721eeea9f19. Preserve native job admission.
- Reuse Infrastructure c67b18bbbd56a9e1640d3e6d44bd822d1b052882 restore helpers verbatim, temporary secret-backed configuration for both restore stages, and global.json before restore; retain ReadyToRun and ARM protoc behavior.
- Remove only NU1510-reported framework-provided Microsoft.Extensions.Configuration.Abstractions and DependencyInjection.Abstractions references; preserve strict restore warnings.
- Express the existing module catalog ordinal set, authorization resource-type allowlist and reported-component name map as collection expressions with `with(StringComparer.Ordinal)`; no collection equality/ordering changes or performance claim. Microsoft documentation: https://learn.microsoft.com/dotnet/csharp/language-reference/operators/collection-expressions. Keep Platform auth/modularity/identity/database responsibilities with their existing owners.

## Risks / Trade-offs

- Framework incompatibility → complete tests, exact contract inner-build/pack checks, immutable Docker build and real isolated migration qualification.
- Secret-bearing restore state → shared helper cleanup regression tests and exact security diff receipt.

## Migration Plan

Publish one Draft MR under issue173, qualify all source gates and obtain independent review. Coordinator owns current-head CI, merge/main, package consumers/runtime and cleanup. Rollback uses the previously accepted source/image without database schema changes.
