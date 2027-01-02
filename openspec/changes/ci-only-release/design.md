## Decisions
Use Infrastructure's v2 service profile with one native test worker and verified
Release output. Keep the shared CI-only guard after the service profile. Use the CI-only guard
only for the root CI file and the exact evidence paths. Preserve all release
jobs on mixed changes. Unknown verification results fail the check.

## Rollback
Revert the CI and Docker changes together to restore the previous includes
and local package helpers.

## Cross-repository impact
CI scheduling and Docker packaging change. No service contracts, package versions, events,
migrations or downstream consumers change. Existing release jobs and the
production configuration remain in effect for mixed changes.

## OpenSpec scheduling
Job 281203 waited 342 seconds without a tag in MR pipeline 67773.
Keep AgentRules@908a896176514fc70c1b7933bda47e52aca31e0d for evidence and
archive. Apply the shared fast-runner overlay only to this project on merge
requests and default-branch pushes. Preserve the scripts, images, admission
rules and failure policy. Reverting the overlay restores the Docker pool.

## A71 inputs
In job 281208 six tests required the original Application output path.
The v2 service profile keeps unit tests with the build, preserving the original
DLL paths. The integration worker still consumes verified Release output.

## Docker stages

Keep the ASP.NET base first for Visual Studio Fast Mode. Import the
Infrastructure helper stage by digest and keep secret mounts in the build
stage. Copy dependencies and then application files into the final image.
Existing hosts can reuse the dependency layer when its digest is unchanged.
