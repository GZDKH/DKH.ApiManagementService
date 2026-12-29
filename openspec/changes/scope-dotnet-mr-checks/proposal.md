## Why
DKH.ApiManagementService can run formatting and tests outside the affected scope of a narrow merge request.

## What Changes
Integrate the existing shared .NET service template from Infrastructure !1063 at `abacf1f7a8d01c7c4408607cf565bfe9bb75784a`.
Keep existing pipeline admission, package sources, native reports and release gates.
Use verified Release output from the build job. If verification fails, compile locally in the native job.

## Discovery
The existing jobs in `.gitlab-ci.yml` use Infrastructure. The pinned template already supplies the selector and formatter. Integrate those jobs without adding a local implementation.
Owner: gzdkh/services/DKH.ApiManagementService#20. Base: `d82359cfa16486d8d970d5000eea28baff8da3b2`.
Branch: `perf/20-impact-01a2adf1`. Worktree: `.worktrees/perf-20-impact-01a2adf1`.

## Capabilities
### New Capabilities
- `service-ci` for scoped MR verification.

## Impact
Test selection and CI only. No runtime, package or data change.
