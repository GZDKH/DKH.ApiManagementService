## Why
Changes to the DKH.ApiManagementService CI entrypoint previously scheduled a new production
release even when the application and package inputs were unchanged.

## What Changes
Use the shared v2 profile on merge requests and validate narrow CI-only
main pushes without repeating publication and deployment.

## Capabilities
### New Capabilities
- `ci-only-release` governs main push eligibility and MR scheduling.

## Impact
CI, Docker layer layout and supporting documentation change. Application code,
package contents, credentials and deployment settings remain unchanged.

## Initial discovery
Decision: integrate. At 6c48315872ebe8975d8dbcb2cf6c9087cf10b97b the existing
`.gitlab-ci.yml:7` uses the shared dotnet-service-reuse template.
Reuse `ci-cd/gitlab/dotnet/compact-native.yml` and `ci-only.yml`
from DKH.Infrastructure@e5fe09d7f1211500a9903a5dd9f3fb2b78c02dd4
under the `ci-only-release` contract in `specs/ci-only-release/spec.md`.
Only gzdkh/services/DKH.ApiManagementService#23 changes here. The shared work is
gzdkh/infra/DKH.Infrastructure#250. Branch `perf/23-impact-01a2adf1`,
repository-relative worktree `.worktrees/perf-23-impact-01a2adf1`.
Non-goals include application, API, packaging and rollout changes.

## Follow-up integration

At fb9e4f6c the API Dockerfile copies the entire publish output at once.
For gzdkh/services/DKH.ApiManagementService#25, integrate the service v2
profile and split helper from DKH.Infrastructure@ffca73b6. Keep the original
runtime contents and the CI-only exclusion. Fast OpenSpec routing changes
only the tags for eligible checks.
