# Contracts Service — Reference Implementation Design

## Overview

The Contracts service is the System of Record (SOR) for supply/transport agreements,
counterparties, and NGL products in MidstreamHub. It is the **reference implementation**
that establishes patterns for all subsequent services.

## Domain Model

### Contract (Aggregate Root — `AggregateRoot<Guid>`)

| Property | Type | Notes |
|----------|------|-------|
| Id | Guid | Inherited from AggregateRoot |
| ContractNumber | string | Unique (e.g., "CTR-2025-001") |
| CounterpartyId | Guid | FK to Counterparty |
| ProductCode | string | Stored as string column; the owning SOR stores the raw code, not the Domain.Common `ProductCode` VO (that VO is for hydration by other SORs) |
| ContractType | ContractType enum | Supply, Transport, Exchange |
| EffectiveDate | DateTime | |
| ExpirationDate | DateTime | |
| MaxVolume | Volume (VO) | From Domain.Common (Amount + UnitOfMeasure) |
| Status | ContractStatus enum | Draft, Active, Suspended, Expired |

Note: `CreatedAt` and `UpdatedAt` are inherited from `EntityBase<Guid>` (via `AggregateRoot<Guid>`) and will be mapped by EF Core.

**Behavior:**
- `Activate()` — transitions Draft → Active; throws if not Draft
- `Suspend()` — transitions Active → Suspended; throws if not Active
- `IsEffective(DateTime date)` — returns true if Status is Active and date is within EffectiveDate..ExpirationDate

### Counterparty (Reference Entity — `EntityBase<Guid>`)

Independent reference data with its own identity, lifecycle, and repository. Uses `EntityBase` rather than `AggregateRoot` since it doesn't raise domain events or enforce complex invariants.

| Property | Type |
|----------|------|
| Id | Guid |
| Name | string |
| ShortCode | string (unique, e.g., "ACME") |
| IsActive | bool |

### Product (Reference Entity — `EntityBase<Guid>`)

Independent reference data with its own identity, lifecycle, and repository. Uses `EntityBase` rather than `AggregateRoot` since it doesn't raise domain events or enforce complex invariants.

| Property | Type |
|----------|------|
| Id | Guid |
| Code | string (unique, e.g., "C3") |
| Name | string |
| DefaultUnitOfMeasure | string (e.g., "bbl") |
| ApiGravity | decimal |

**Canonical NGL products:** C2/Ethane, C3/Propane, NC4/Normal Butane, IC4/Isobutane, C5+/Natural Gasoline

### Repository Interfaces (in Domain)

- `IContractRepository : IRepository<Contract>` — adds `GetByContractNumberAsync`, `GetListAsync(ContractStatus?)`
- `ICounterpartyRepository : IRepository<Counterparty>` — adds `GetAllActiveAsync`
- `IProductRepository : IRepository<Product>` — adds `GetAllAsync`, `GetByCodeAsync`

### Enums

- `ContractType`: Supply, Transport, Exchange
- `ContractStatus`: Draft, Active, Suspended, Expired

## Application Layer

### Commands

| Command | Input | Output | Validation |
|---------|-------|--------|------------|
| CreateContractCommand | ContractNumber, CounterpartyId, ProductCode, ContractType, EffectiveDate, ExpirationDate, MaxVolume, UnitOfMeasure | Guid | Non-empty fields, ExpirationDate > EffectiveDate, MaxVolume > 0. Existence checks (CounterpartyId, ProductCode) performed in the handler, not the validator, to keep validators free of repository dependencies. |
| ActivateContractCommand | ContractId | Unit | Contract exists (handler throws) |
| SuspendContractCommand | ContractId | Unit | Contract exists (handler throws) |

### Queries

| Query | Input | Output |
|-------|-------|--------|
| GetContractByIdQuery | Guid Id | ContractDto |
| GetContractListQuery | ContractStatus? Status | List\<ContractDto\> |
| GetProductListQuery | (none) | List\<ProductDto\> |
| GetCounterpartyListQuery | (none) | List\<CounterpartyDto\> |

### DTOs

- `ContractDto` — flat projection including denormalized CounterpartyName and ProductName
- `CounterpartyDto` — Id, Name, ShortCode, IsActive
- `ProductDto` — Id, Code, Name, DefaultUnitOfMeasure, ApiGravity

### Autofac Module

`ContractsApplicationModule` — assembly-scans for MediatR handlers and FluentValidation validators.

## Infrastructure Layer

### ContractsDbContext

- Default schema: `"contracts"`
- DbSets: Contract, Counterparty, Product

### Entity Configurations

- `ContractConfiguration` — ContractNumber unique index, ProductCode as string column (no value converter needed since the domain property is a plain string), MaxVolume mapped as two columns (`MaxVolumeAmount` decimal, `MaxVolumeUnitOfMeasure` string storing only `UnitOfMeasure.Code`), CounterpartyId as FK, Status and ContractType stored as strings
- `CounterpartyConfiguration` — unique index on ShortCode
- `ProductConfiguration` — unique index on Code

### Repositories

- `ContractRepository` — implements `IContractRepository`
- `CounterpartyRepository` — implements `ICounterpartyRepository`
- `ProductRepository` — implements `IProductRepository`

### Autofac Module

`ContractsInfrastructureModule` — registers DbContext (connection string `ConnectionStrings__Contracts`), all repositories.

## API Layer

### Autofac Root Module

`ContractsModule` (in the Api project) — composes all layer modules:
- Loads `ContractsDomainModule` (empty initially, establishes the pattern)
- Loads `ContractsApplicationModule`
- Loads `ContractsInfrastructureModule`

Program.cs registers only `ContractsModule`.

### Program.cs Wiring

1. Autofac as DI container (`builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory())`)
2. `builder.Host.ConfigureContainer<ContainerBuilder>(c => c.RegisterModule<ContractsModule>())`
3. MediatR registered via Autofac assembly scanning (in ContractsApplicationModule)
4. FluentValidation pipeline behavior registered (from Infrastructure.Common's `FluentValidationBehavior`)
5. NServiceBus endpoint "MidstreamHub.Contracts": RabbitMQ transport, SQL persistence, installers enabled
6. Swagger/OpenAPI via Swashbuckle (title: "MidstreamHub Contracts API", version: "v1")
7. ConversationId middleware (from Infrastructure.Common)
8. Global exception handler mapping exceptions to RFC 7807 ProblemDetails using `ProblemDetailsFactory` from Infrastructure.Common. `FluentValidation.ValidationException` maps to 400, `KeyNotFoundException` maps to 404, all others map to 500.

### Endpoints (all under `/api/contracts/`)

| Method | Path | Handler |
|--------|------|---------|
| GET | / | GetContractListQuery (?status= optional) |
| GET | /{id:guid} | GetContractByIdQuery |
| POST | / | CreateContractCommand |
| PUT | /{id:guid}/activate | ActivateContractCommand |
| PUT | /{id:guid}/suspend | SuspendContractCommand |
| GET | /products | GetProductListQuery |
| GET | /counterparties | GetCounterpartyListQuery |

Endpoints organized in a static `ContractEndpoints` class with `MapContractEndpoints(this IEndpointRouteBuilder)` extension method.

## Migrations

### MidstreamHub.Contracts.Migrations

- Creates `contracts` schema
- Creates tables: `contracts.Contracts`, `contracts.Counterparties`, `contracts.Products`
- **No seed data** — seeding handled separately

### MidstreamHub.Contracts.Migrations.Runner

- Console app reading connection string from environment variable
- Executes Fluent Migrator against SQL Server

## Testing

### Unit Tests (Category=Unit)

- `CreateContractCommandHandlerTests` — handler creates contract with correct properties, returns Guid
- `CreateContractCommandValidatorTests` — rejects empty ContractNumber, ExpirationDate <= EffectiveDate, zero MaxVolume, empty CounterpartyId/ProductCode
- `ContractTests` — Activate() Draft→Active, Suspend() Active→Suspended, Activate() throws on non-Draft, IsEffective() correctness

### Integration Tests (Category=Integration)

- `ContractsDbContextTests` — save and retrieve Contract via TestContainers SQL Server
- `MigrationTests` — apply all migrations to fresh TestContainers SQL Server, verify tables exist

## Kubernetes Manifests

File: `k8s/services/contracts-api.yaml`

- **Deployment**: 1 replica, image `midstreamhub-contracts-api`, containerPort 8080, env from ConfigMap + Secret
- **Service**: ClusterIP, port 5001 → targetPort 8080 (all containers listen on 8080; unique ports exist only at the K8S Service layer)
- **Migration Job**: image `midstreamhub-contracts-migrations`, env from ConfigMap + Secret

## Integration Checklist

Per CLAUDE.md "When Creating a New Service":

1. All CLEAN layer projects created (Api, Application, Domain, Infrastructure, Migrations, Migrations.Runner, Tests)
2. All projects added to `src/MidstreamHub.sln`
3. K8S manifests added to `k8s/services/contracts-api.yaml`
4. Tiltfile already references contracts service (confirmed in codebase exploration)
5. NServiceBus endpoint registered in Api project
6. API route prefix: `/api/contracts/`
7. nginx ingress route already configured for `/api/contracts/` → `contracts-api:5001`

## Key Design Decisions

1. Counterparty and Product are **independent reference entities** (`EntityBase<Guid>`), not owned by the Contract aggregate. They have their own repositories and lifecycle but use `EntityBase` rather than `AggregateRoot` since they don't raise domain events.
2. Contract stores `ProductCode` as a **plain string** column. The `ProductCode` value object from Domain.Common is designed for hydration by other SORs — the owning SOR stores the raw code and looks up the Product entity directly.
3. Volume mapped as two columns: `MaxVolumeAmount` (decimal) and `MaxVolumeUnitOfMeasure` (string, stores `UnitOfMeasure.Code` only).
4. No seed data in Fluent Migrator migrations.
5. Existence checks (CounterpartyId, ProductCode) done in command handlers, not FluentValidation validators, to keep validators free of repository dependencies.
6. Root `ContractsModule` in the Api layer composes all layer modules — Program.cs registers only this single module.
7. All patterns established here (CLEAN layering, Autofac modules, endpoint organization, test structure) are the template for all future SOR services.
