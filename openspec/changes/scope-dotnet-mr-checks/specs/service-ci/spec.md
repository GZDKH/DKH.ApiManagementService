## ADDED Requirements
### Requirement: Scoped DKH.ApiManagementService checks
The MR pipeline SHALL use the pinned shared format and test selector, keeping blocking native reports and existing release gates.

#### Scenario: Changed C# file
- **WHEN** a detached MR has a verified diff with only an isolated C# edit
- **THEN** formatting is limited to changed C# files

#### Scenario: Native build
- **WHEN** the native job accepts verified Release output for the same pipeline
- **THEN** it runs selected tests without recompiling

#### Scenario: Unknown inputs
- **WHEN** build dependencies change
- **THEN** all tests remain required

#### Scenario: Current isolated class
- **WHEN** the existing isolated test file `ApiManagementOpenApiTests.cs` changes without shared inputs
- **THEN** the selector identifies the affected integration class
