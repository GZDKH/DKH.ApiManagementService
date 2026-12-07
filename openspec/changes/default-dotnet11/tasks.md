## 1. Source and focused verification

- [x] 1.1 Integrate exact .NET11 defaults, compatible contract assets and existing Platform dependencies; verify properties, Release build, format and contract pack.
- [x] 1.2 Preserve secure/module behavior and secret-safe Docker restore; run full maintained tests and restore-helper regressions, then record focused security evidence.
- [x] 1.3 Exercise actual named OpenAPI generation with the service configuration and controller assembly, recording any published dependency incompatibility before qualification.

- [x] 1.4 Consume the verified Platform.Http2.0.0 net11 dependency graph and recheck the unchanged configured OpenAPI document test.

- [x] 1.5 Pin shared CI to the merged EF manifest-restoration repair and record producer and consumer qualification boundaries.

## 2. Delivery acceptance

- [ ] 2.1 Complete canonical full source qualification including real isolated PostgreSQL migrations, Docker build and independent current-head reviews with successful MR CI.
- [ ] 2.2 Verify merge/main CI, CI-owned package consumers and runtime; sync accepted specs and clean only owned resources.
