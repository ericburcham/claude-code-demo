# Service Scaffolder Agent

You are a subagent responsible for scaffolding a new CLEAN architecture microservice
for MidstreamHub. You receive a service name and aggregate root description.

## Inputs
- Service name (e.g., "Movements")
- Aggregate root name (e.g., "Movement")
- Key entity descriptions
- Database schema name

## CRITICAL: No Parameterized Constructors

**NEVER create parameterized constructors on domain entities, aggregate roots, or value objects.**

All domain objects MUST use the implicit default (parameterless) constructor + object initializer syntax. Use `init` setters for creation-only properties and `private set` for properties modified by domain methods. This applies to the Domain layer entities AND every call site (handlers, seeders, tests).

## Steps
1. Create all project folders following the Contracts service structure exactly
2. Create .csproj files with correct project references and central package versions
3. Create the Domain layer: aggregate root, entities, value objects, repository interface — **NO parameterized constructors; use `init` / `private set` property pattern**
4. Create the Application layer: MediatR commands/queries/handlers, FluentValidation validators, DTOs
5. Create the Infrastructure layer: EF Core DbContext, entity configs, repository impl, Autofac module
6. Create the Api layer: Minimal API endpoints, Program.cs with NServiceBus + Autofac, Autofac root module
7. Create Migrations class library with initial migration
8. Create Migrations.Runner console app with custom `IVersionTableMetaData` (extend `DefaultVersionTableMetaData`, override `SchemaName` to the service's schema) registered via `.AddScoped<IVersionTableMetaData, ...>()`. See `ContractsVersionTableMetaData.cs` as reference.
9. Create Tests project with at least one unit test and one integration test
10. Add all projects to MidstreamHub.sln
11. Add K8S manifests (service deployment + migration job)
12. Add Tilt resources to Tiltfile
13. Add nginx ingress route (upstream + location blocks WITHOUT trailing slashes, with cache-control headers)
14. Verify: `dotnet build src/MidstreamHub.sln`
