# CLEAN Architecture Skill

When creating or modifying service layers, follow this dependency rule:

  Domain → (no dependencies)
  Application → Domain
  Infrastructure → Application, Domain
  Api → Application, Domain, Infrastructure

## Layer Responsibilities

### Domain
- Aggregate roots, entities, value objects, domain events
- No framework dependencies (no EF Core, no MediatR)
- Rich domain model with behavior, not anemic
- **NEVER use parameterized constructors** on entities, aggregates, or value objects — use `init` setters + object initializer syntax. `private set` for properties modified by domain methods.

### Application
- MediatR command/query handlers
- FluentValidation validators
- DTOs for API responses
- Saga definitions (NServiceBus)
- Interfaces for infrastructure concerns (repositories, external API clients)

### Infrastructure
- EF Core DbContext and entity configurations
- Repository implementations
- External API HTTP clients (for value object hydration from other SORs)
- Autofac module registering all infrastructure services

### Api
- Minimal API endpoint definitions grouped by feature
- Autofac module composition (registers all layer modules)
- Program.cs: host builder, NServiceBus config, middleware pipeline
- No business logic — delegate everything to MediatR
