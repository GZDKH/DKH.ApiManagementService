## Context
One native target belongs to the solution. The two checks use the same repository layout.

## Goals / Non-Goals
Check changed C# inputs and affected tests. Keep real native tests and TRX verification. No runtime, SDK package or deployment changes.

## Decisions
Use verified Release output from the build job. If verification fails, compile locally in the native job. Verify the existing class-level selector against `tests/DKH.ApiManagementService.IntegrationTests/Integration/OpenApi/ApiManagementOpenApiTests.cs`.

Use the existing test ownership rules. Keep the entire native suite when shared application changes affect every test project.

## Risks / Trade-offs
The native job waits for the build. Compare total runner usage and wall time separately. Uncertain inputs retain full coverage.

## Migration Plan
Check CI Lint, verify native reports and compare job durations. Revert the CI changes together to roll back.
