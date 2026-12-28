## ADDED Requirements

### Requirement: Support the .NET 11 API management client

ApiManagementService SHALL publish its existing gRPC client for .NET 11 only and preserve the public protocol and authorization behavior.

#### Scenario: Upgrade an existing client

- **WHEN** a .NET 11 consumer restores Contracts 2.0.0
- **THEN** it builds against the unchanged API and protobuf descriptors with a single net11.0 asset group
- **AND** older build targets cannot restore 2.0.0 while previously published packages remain available

#### Scenario: Verify the service

- **WHEN** the service is built and deployed from the reviewed release
- **THEN** the service uses a .NET 11 Contracts assembly with the existing 1.0.0 project identity and passes readiness
- **AND** key permissions, storefront boundaries and temporary scope restrictions still apply after the existing migrations
