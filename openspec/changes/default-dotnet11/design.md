## Context

See proposal.md for discovery and original issue173 ownership. The installed Platform PostgreSQL1.6.0 net11 asset deliberately retains EF10.0.15/Npgsql10.0.4. Existing gRPC test factories still depend on ASP.NET TestHost10.

## Goals / Non-Goals

Switch the executable default and provide repeatable qualification; preserve application, authorization, schema and public contract semantics. No live key creation or changed production configuration.

## Decisions

- Pin SDK11.0.100 with rollForward disabled and allowPrerelease false; select net11/C#15/analyzers11. Contracts explicitly multi-target net10/net11, with C#14/analyzers10 for the compatibility inner build in Directory.Build.targets. Dropping net10 would break existing consumers.
- Consume CI-published Platform.Http2.0.0 directly to select its net11 ASP.NET OpenAPI11.0.0 dependency and pin Microsoft.OpenApi[3.11.1]. RestfulApi1.6.0 keeps Http>=1.9.0, so its transitive minimum alone does not select the new provider. Preserve the other Platform versions and EF10/Npgsql10 dependency family; pin dotnet-ef10.0.15. Active TestHost/Mvc.Testing dependencies remain11.
- Reuse merged Infrastructure CI64d8cbac7b12a77e4c184ee946b4c3b6ed388bc5 and AgentRules evidence f8712ed984432770aa45bc4dd52b4721eeea9f19. Restore and verify the exact local EF manifest through the shared model gate. Preserve native job admission. Producer main CI and current consumer qualification remain separate acceptance checks.
- Reuse Infrastructure c67b18bbbd56a9e1640d3e6d44bd822d1b052882 restore helpers verbatim, temporary secret-backed configuration for both restore stages, and global.json before restore; retain ReadyToRun and ARM protoc behavior.
- Remove only NU1510-reported framework-provided Microsoft.Extensions.Configuration.Abstractions and DependencyInjection.Abstractions references; preserve strict restore warnings.
- Express the existing module catalog ordinal set, authorization resource-type allowlist and reported-component name map as collection expressions with `with(StringComparer.Ordinal)`; no collection equality/ordering changes or performance claim. Microsoft documentation: https://learn.microsoft.com/dotnet/csharp/language-reference/operators/collection-expressions. Keep Platform auth/modularity/identity/database responsibilities with their existing owners.

## Risks / Trade-offs

- Framework incompatibility → complete tests, exact contract inner-build/pack checks, immutable Docker build and real isolated migration qualification.
- Secret-bearing restore state → shared helper cleanup regression tests and exact security diff receipt.

## Migration Plan

Publish one Draft MR under issue173, qualify all source gates and obtain independent review. Coordinator owns current-head CI, merge/main, package consumers/runtime and cleanup. Rollback uses the previously accepted source/image without database schema changes.
