## Purpose

Define the supported default runtime and preserved client compatibility for API management deployment and development.

## ADDED Requirements

### Requirement: Stable default toolchain
The service and its maintained tests SHALL build and run with exact stable SDK11.0.100, net11.0 and C#15 without prereleases or SDK roll-forward. Normal CI and container builds SHALL use the immutable .NET11 SDK profile. The application runtime image SHALL use immutable ASP.NET 11.0.1.

#### Scenario: Default build
- **WHEN** a developer or CI runs the normal build and test commands
- **THEN** the application and tests target net11.0/C#15 with SDK11.0.100

### Requirement: Compatible public contracts
The public contracts package SHALL retain net10.0/C#14 assets alongside net11.0/C#15 assets while existing consumers require them, without changing protobuf messages or RPC behavior.

#### Scenario: Existing consumer
- **WHEN** a net10.0 consumer restores the contracts package
- **THEN** it receives a compatible net10.0 asset with unchanged public contracts

### Requirement: Preserved secure behavior
The runtime migration SHALL preserve API-key hash-only storage, validation and scope boundaries, temporary-token restrictions, identity propagation, module catalog precedence and database migration behavior. Container restore SHALL not retain credentials in committed sources or image layers.

#### Scenario: Regression qualification
- **WHEN** the complete maintained tests and isolated PostgreSQL migration run on .NET11
- **THEN** all existing security, module, persistence and contract assertions continue to pass

#### Scenario: Authenticated image build
- **WHEN** the container restores private packages using BuildKit secrets
- **THEN** temporary authenticated configuration is removed in the same restore layer

#### Scenario: Developer-facing API document
- **WHEN** the named `/openapi/api-management.json` document is requested through Platform REST registration using the service configuration and controller assembly
- **THEN** generation succeeds with the configured OpenAPI version, title and API version, preserving the developer portal and webhook operation paths and documented responses
