## Decisions
Use Infrastructure's compact profile with one native test worker and verified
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

## OpenSpec scheduling
Job 281203 waited 342 seconds without a tag in MR pipeline 67773.
Use AgentRules@908a896176514fc70c1b7933bda47e52aca31e0d for the shared
evidence and archive checks on the Docker pool. Only the two tags change.
The scripts, images, admission rules and failure policy remain identical.
For rollback restore the AgentRules pin to 1a3a817cee7d89089319a36ed7c9fde636863d50.

## A71 inputs
In job 281208 six tests required the original Application output path.
The compact profile keeps unit tests with the build, preserving the original
DLL paths. The integration worker still consumes verified Release output.
