## Context

Seven .NET 11 repositories reference the generated client. No consumer imports the service schemas directly. The prior SDK contains the compiled client and XML documentation.

## Goals / Non-Goals

Make every maintained project build for .NET 11 only. Preserve existing RPCs, events, migrations and authorization. No changes to keys, token issuance, access checks or permissions.

## Decisions

Inherit the existing target, C# 15 and analysis level. Remove the obsolete late override and its Docker copy. Keep the local ProjectReference identity at 1.0.0 for the pinned compiler checks. The protected publisher passes both Version and PackageVersion from version.json for the 2.0.0 release. Check live target metadata separately. Align the two identities only after explicit support in the shared engine, as recorded in [the decision](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/issues/19#note_174652). Preserve the existing client archive layout and use DKH.Platform.Grpc.Common for shared imports. Use Infrastructure 25f556b71ce1b80bf16c4740e932e94afbdbc653 and EF CLI 11.0.0 with the existing EF Core and Npgsql provider pair.

### Compiler admission

The previous compiler required the dual target in this repository. Use the accepted Commerce 1.55.0 and Common 1.5.1 profile published by AgentRules at `637cef235da4ce78a90f574d7f7c8aa1558c04aa`. Pin its immutable v2 manifest and all three members in CanonicalEngine.targets. Keep the test-only import, member verification and negative controls. The profile accepts the inherited net11.0 target with C# 15 and the existing local Contracts version.

## Risks / Trade-offs

The new major excludes earlier build hosts. Compare public members and protobuf descriptors with the actual registry baseline, and verify all consumer builds before publication. Run authorization and isolated PostgreSQL checks. Keep 1.10.0 and the previous image available for rollback.

## Migration Plan

Release via protected main, verify archive provenance, consumer builds, deployed dependency version and health. Coordinate permanent client pins separately through Infrastructure #221.
