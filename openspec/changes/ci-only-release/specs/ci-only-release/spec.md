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

#### Scenario: Shared OpenSpec jobs
- **WHEN** the evidence or archive job is eligible in an MR or default-branch push
- **THEN** request the fast runner with the original command, image and failure policy

#### Scenario: Original production assembly paths
- **WHEN** the A71 architecture checks run
- **THEN** they can inspect the original application assemblies in the build workspace

### Requirement: Layered packaging
The service SHALL preserve its published files while packaging stable dependencies and application content separately.

#### Scenario: Runtime output
- **WHEN** a release builds the Docker image
- **THEN** the dependency layer precedes the application layer and the combined files have the original paths, bytes and modes

#### Scenario: Local debugging
- **WHEN** Visual Studio selects the first stage for Fast Mode
- **THEN** the ASP.NET runtime base remains the first stage
