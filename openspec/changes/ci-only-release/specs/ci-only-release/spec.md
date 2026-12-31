## ADDED Requirements

### Requirement: Release eligibility
DKH.ApiManagementService SHALL use shared MR checks and skip release jobs only for verified
CI-only main pushes.

#### Scenario: CI-only main
- **WHEN** a known main push changes the root CI file with only approved evidence
- **THEN** validate the diff and omit package publication, image publication, deploy and smoke checks

#### Scenario: Mixed inputs
- **WHEN** the CI file changes alongside code or other release inputs
- **THEN** retain the original release graph

#### Scenario: Structural MR
- **WHEN** an MR changes shared build inputs
- **THEN** retain full unit tests, integration tests, formatting and the eligible runner checks
