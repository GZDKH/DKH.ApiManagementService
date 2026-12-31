## Decisions
Use Infrastructure's parallel profile with one native test worker and verified
Release output. Keep the original non-MR service pin. Use the CI-only guard
only for the root CI file and the exact evidence paths. Preserve all release
jobs on mixed changes. Unknown verification results fail the check.

## Rollback
Restore the original unconditional service include and remove both new
includes in the same commit.

## Cross-repository impact
Only CI scheduling changes. No service contracts, package versions, events,
migrations or downstream consumers change. Existing release jobs and the
production configuration remain in effect for mixed changes.
