# Contracts Service Implementation Plan

> **For agentic workers:** REQUIRED: Use superpowers:subagent-driven-development (if subagents available) or superpowers:executing-plans to implement this plan. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement the Contracts service as the reference CLEAN architecture implementation for all MidstreamHub services.

**Architecture:** CLEAN layered service (Domain → Application → Infrastructure → Api) with CQRS via MediatR, DDD aggregate root, Autofac DI, EF Core with schema isolation, FluentValidation, NServiceBus endpoint, and Fluent Migrator for schema management. One aggregate root (Contract) plus two independent reference entities (Counterparty, Product) using `EntityBase<Guid>`.

**Tech Stack:** .NET 10, Autofac, MediatR, FluentValidation, EF Core (SQL Server), NServiceBus (RabbitMQ + SQL persistence), Fluent Migrator, NUnit + TestContainers, Swashbuckle

**Spec:** `docs/superpowers/specs/2026-03-10-contracts-service-design.md`

---

## File Map

All paths relative to repo root. Stubs exist at `src/Contracts/MidstreamHub.Contracts.{Layer}/` with only `.gitkeep` files.

### Domain Layer — `src/Contracts/MidstreamHub.Contracts.Domain/`

| File | Responsibility |
|------|---------------|
| `MidstreamHub.Contracts.Domain.csproj` | Project file; references MidstreamHub.Domain.Common |
| `Enums/ContractStatus.cs` | Draft, Active, Suspended, Expired |
| `Enums/ContractType.cs` | Supply, Transport, Exchange |
| `Entities/Contract.cs` | Aggregate root with Activate(), Suspend(), IsEffective() |
| `Entities/Counterparty.cs` | Independent reference entity (EntityBase) |
| `Entities/Product.cs` | Independent reference entity (EntityBase) |
| `Repositories/IContractRepository.cs` | Interface extending IRepository\<Contract\> |
| `Repositories/ICounterpartyRepository.cs` | Interface extending IRepository\<Counterparty\> |
| `Repositories/IProductRepository.cs` | Interface extending IRepository\<Product\> |

### Application Layer — `src/Contracts/MidstreamHub.Contracts.Application/`

| File | Responsibility |
|------|---------------|
| `MidstreamHub.Contracts.Application.csproj` | References Domain, MediatR, FluentValidation, Autofac, Infrastructure.Common |
| `DTOs/ContractDto.cs` | Flat contract projection with CounterpartyName, ProductName |
| `DTOs/CounterpartyDto.cs` | Counterparty projection |
| `DTOs/ProductDto.cs` | Product projection |
| `Commands/CreateContract/CreateContractCommand.cs` | Command record |
| `Commands/CreateContract/CreateContractCommandHandler.cs` | Creates Contract aggregate |
| `Commands/CreateContract/CreateContractCommandValidator.cs` | FluentValidation rules |
| `Commands/ActivateContract/ActivateContractCommand.cs` | Command record |
| `Commands/ActivateContract/ActivateContractCommandHandler.cs` | Loads + calls Activate() |
| `Commands/ActivateContract/ActivateContractCommandValidator.cs` | Non-empty Id |
| `Commands/SuspendContract/SuspendContractCommand.cs` | Command record |
| `Commands/SuspendContract/SuspendContractCommandHandler.cs` | Loads + calls Suspend() |
| `Commands/SuspendContract/SuspendContractCommandValidator.cs` | Non-empty Id |
| `Queries/GetContractById/GetContractByIdQuery.cs` | Query record |
| `Queries/GetContractById/GetContractByIdQueryHandler.cs` | Returns ContractDto |
| `Queries/GetContractList/GetContractListQuery.cs` | Query with optional Status |
| `Queries/GetContractList/GetContractListQueryHandler.cs` | Returns List\<ContractDto\> |
| `Queries/GetProductList/GetProductListQuery.cs` | Query record |
| `Queries/GetProductList/GetProductListQueryHandler.cs` | Returns List\<ProductDto\> |
| `Queries/GetCounterpartyList/GetCounterpartyListQuery.cs` | Query record |
| `Queries/GetCounterpartyList/GetCounterpartyListQueryHandler.cs` | Returns List\<CounterpartyDto\> |
| `ContractsApplicationModule.cs` | Autofac module — MediatR + validators |

### Infrastructure Layer — `src/Contracts/MidstreamHub.Contracts.Infrastructure/`

| File | Responsibility |
|------|---------------|
| `MidstreamHub.Contracts.Infrastructure.csproj` | References Application, Domain, EF Core SqlServer |
| `Persistence/ContractsDbContext.cs` | EF Core context, schema "contracts" |
| `Persistence/Configurations/ContractConfiguration.cs` | EF entity config for Contract |
| `Persistence/Configurations/CounterpartyConfiguration.cs` | EF entity config for Counterparty |
| `Persistence/Configurations/ProductConfiguration.cs` | EF entity config for Product |
| `Repositories/ContractRepository.cs` | Implements IContractRepository |
| `Repositories/CounterpartyRepository.cs` | Implements ICounterpartyRepository |
| `Repositories/ProductRepository.cs` | Implements IProductRepository |
| `ContractsInfrastructureModule.cs` | Autofac module — DbContext + repos |

### Api Layer — `src/Contracts/MidstreamHub.Contracts.Api/`

| File | Responsibility |
|------|---------------|
| `MidstreamHub.Contracts.Api.csproj` | References all layers + Autofac, NServiceBus, Swashbuckle |
| `Program.cs` | Host setup: Autofac, NServiceBus, Swagger, middleware, endpoints |
| `Endpoints/ContractEndpoints.cs` | Minimal API endpoint mapping |
| `Modules/ContractsModule.cs` | Root Autofac module composing all layer modules |
| `Modules/ContractsDomainModule.cs` | Empty domain module (establishes pattern) |

### Migrations — `src/Contracts/MidstreamHub.Contracts.Migrations/`

| File | Responsibility |
|------|---------------|
| `MidstreamHub.Contracts.Migrations.csproj` | References FluentMigrator |
| `Migrations/M0001_CreateContractsSchema.cs` | Creates schema + all 3 tables |

### Migrations Runner — `src/Contracts/MidstreamHub.Contracts.Migrations.Runner/`

| File | Responsibility |
|------|---------------|
| `MidstreamHub.Contracts.Migrations.Runner.csproj` | Console app with FluentMigrator.Runner |
| `Program.cs` | Reads connection string, runs migrations |

### Tests — `src/Contracts/MidstreamHub.Contracts.Tests/`

| File | Responsibility |
|------|---------------|
| `MidstreamHub.Contracts.Tests.csproj` | References all layers + NUnit, TestContainers |
| `Unit/Domain/ContractTests.cs` | Aggregate root behavior tests |
| `Unit/Application/CreateContractCommandHandlerTests.cs` | Handler unit tests |
| `Unit/Application/CreateContractCommandValidatorTests.cs` | Validator unit tests |
| `Integration/ContractsDbContextTests.cs` | EF Core round-trip via TestContainers |
| `Integration/MigrationTests.cs` | Fluent Migrator apply test |

### K8S Manifests

| File | Responsibility |
|------|---------------|
| `k8s/services/contracts-api.yaml` | Deployment + Service |
| `k8s/migrations/contracts-migrations.yaml` | Migration Job |

---

## Chunk 0: Prerequisites — Shared Package Updates

### Task 0: Add missing NuGet packages and fix shared VO constructors

**Files:**
- Modify: `src/Directory.Packages.props`
- Modify: `src/Shared/MidstreamHub.Domain.Common/ValueObjects/Volume.cs`
- Modify: `src/Shared/MidstreamHub.Domain.Common/ValueObjects/UnitOfMeasure.cs`

- [ ] **Step 1: Add missing packages to Directory.Packages.props**

Add these entries to the `<ItemGroup>` in `src/Directory.Packages.props`:

```xml
    <!-- DI Container (Autofac + MediatR integration) -->
    <PackageVersion Include="MediatR.Extensions.Autofac.DependencyInjection" Version="12.1.0" />

    <!-- SQL Client (needed for NServiceBus SQL persistence) -->
    <PackageVersion Include="Microsoft.Data.SqlClient" Version="6.0.1" />
```

Note: Check NuGet for the latest compatible version of `MediatR.Extensions.Autofac.DependencyInjection`. The package must support MediatR 12.x. If this package doesn't exist or has a different name, use manual MediatR registration with Autofac (see the fallback in Task 13's note).

- [ ] **Step 2: Add private parameterless constructor to UnitOfMeasure**

Add to `src/Shared/MidstreamHub.Domain.Common/ValueObjects/UnitOfMeasure.cs`, inside the class body:

```csharp
    private UnitOfMeasure()
    {
    }
```

EF Core needs this to materialize owned types from the database.

- [ ] **Step 3: Add private parameterless constructor to Volume**

Add to `src/Shared/MidstreamHub.Domain.Common/ValueObjects/Volume.cs`, inside the class body:

```csharp
    private Volume()
    {
    }
```

- [ ] **Step 4: Verify shared packages still compile**

Run: `dotnet build src/Shared/MidstreamHub.Domain.Common/MidstreamHub.Domain.Common.csproj`
Expected: Build succeeded

- [ ] **Step 5: Commit prerequisite changes**

```bash
git add src/Directory.Packages.props src/Shared/MidstreamHub.Domain.Common/ValueObjects/Volume.cs src/Shared/MidstreamHub.Domain.Common/ValueObjects/UnitOfMeasure.cs
git commit -m "chore: add missing NuGet packages and EF Core parameterless constructors to shared VOs"
```

---

## Chunk 1: Domain Layer + Domain Tests

### Task 1: Create Domain project file

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Domain/MidstreamHub.Contracts.Domain.csproj`
- Delete: `src/Contracts/MidstreamHub.Contracts.Domain/.gitkeep`

- [ ] **Step 1: Create the .csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <ProjectReference Include="..\..\Shared\MidstreamHub.Domain.Common\MidstreamHub.Domain.Common.csproj" />
  </ItemGroup>

</Project>
```

Note: `TargetFramework`, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, `GenerateDocumentationFile`, `NoWarn`, `CodeAnalysisRuleSet`, StyleCop analyzer, and `stylecop.json` are ALL inherited from `src/Directory.Build.props`. Do NOT duplicate them.

- [ ] **Step 2: Delete .gitkeep**

```bash
rm src/Contracts/MidstreamHub.Contracts.Domain/.gitkeep
```

- [ ] **Step 3: Verify it compiles**

Run: `dotnet build src/Contracts/MidstreamHub.Contracts.Domain/MidstreamHub.Contracts.Domain.csproj`
Expected: Build succeeded

---

### Task 2: Create enums

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Domain/Enums/ContractStatus.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Domain/Enums/ContractType.cs`

- [ ] **Step 1: Create ContractStatus enum**

```csharp
namespace MidstreamHub.Contracts.Domain.Enums;

public enum ContractStatus
{
    Draft,
    Active,
    Suspended,
    Expired,
}
```

- [ ] **Step 2: Create ContractType enum**

```csharp
namespace MidstreamHub.Contracts.Domain.Enums;

public enum ContractType
{
    Supply,
    Transport,
    Exchange,
}
```

- [ ] **Step 3: Verify it compiles**

Run: `dotnet build src/Contracts/MidstreamHub.Contracts.Domain/MidstreamHub.Contracts.Domain.csproj`
Expected: Build succeeded

---

### Task 3: Create Counterparty reference entity

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Domain/Entities/Counterparty.cs`

- [ ] **Step 1: Create Counterparty**

```csharp
namespace MidstreamHub.Contracts.Domain.Entities;

using MidstreamHub.Domain.Common;

public class Counterparty : EntityBase<Guid>
{
    public Counterparty(Guid id, string name, string shortCode, bool isActive)
    {
        Id = id;
        Name = name;
        ShortCode = shortCode;
        IsActive = isActive;
    }

    private Counterparty()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public string ShortCode { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }
}
```

Note: Private parameterless constructor required for EF Core materialization.

- [ ] **Step 2: Verify it compiles**

Run: `dotnet build src/Contracts/MidstreamHub.Contracts.Domain/MidstreamHub.Contracts.Domain.csproj`
Expected: Build succeeded

---

### Task 4: Create Product reference entity

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Domain/Entities/Product.cs`

- [ ] **Step 1: Create Product**

```csharp
namespace MidstreamHub.Contracts.Domain.Entities;

using MidstreamHub.Domain.Common;

public class Product : EntityBase<Guid>
{
    public Product(Guid id, string code, string name, string defaultUnitOfMeasure, decimal apiGravity)
    {
        Id = id;
        Code = code;
        Name = name;
        DefaultUnitOfMeasure = defaultUnitOfMeasure;
        ApiGravity = apiGravity;
    }

    private Product()
    {
    }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string DefaultUnitOfMeasure { get; private set; } = string.Empty;

    public decimal ApiGravity { get; private set; }
}
```

- [ ] **Step 2: Verify it compiles**

Run: `dotnet build src/Contracts/MidstreamHub.Contracts.Domain/MidstreamHub.Contracts.Domain.csproj`
Expected: Build succeeded

---

### Task 5: Create Contract aggregate root

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Domain/Entities/Contract.cs`

- [ ] **Step 1: Create Contract aggregate root**

```csharp
namespace MidstreamHub.Contracts.Domain.Entities;

using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common;
using MidstreamHub.Domain.Common.ValueObjects;

public class Contract : AggregateRoot<Guid>
{
    public Contract(
        Guid id,
        string contractNumber,
        Guid counterpartyId,
        string productCode,
        ContractType contractType,
        DateTime effectiveDate,
        DateTime expirationDate,
        Volume maxVolume)
    {
        Id = id;
        ContractNumber = contractNumber;
        CounterpartyId = counterpartyId;
        ProductCode = productCode;
        ContractType = contractType;
        EffectiveDate = effectiveDate;
        ExpirationDate = expirationDate;
        MaxVolume = maxVolume;
        Status = ContractStatus.Draft;
    }

    private Contract()
    {
    }

    public string ContractNumber { get; private set; } = string.Empty;

    public Guid CounterpartyId { get; private set; }

    public string ProductCode { get; private set; } = string.Empty;

    public ContractType ContractType { get; private set; }

    public DateTime EffectiveDate { get; private set; }

    public DateTime ExpirationDate { get; private set; }

    public Volume MaxVolume { get; private set; } = null!;

    public ContractStatus Status { get; private set; }

    public void Activate()
    {
        if (Status != ContractStatus.Draft)
        {
            throw new InvalidOperationException(
                $"Cannot activate contract '{ContractNumber}' with status '{Status}'. Only Draft contracts can be activated.");
        }

        Status = ContractStatus.Active;
    }

    public void Suspend()
    {
        if (Status != ContractStatus.Active)
        {
            throw new InvalidOperationException(
                $"Cannot suspend contract '{ContractNumber}' with status '{Status}'. Only Active contracts can be suspended.");
        }

        Status = ContractStatus.Suspended;
    }

    public bool IsEffective(DateTime date)
    {
        return Status == ContractStatus.Active
            && date >= EffectiveDate
            && date <= ExpirationDate;
    }
}
```

- [ ] **Step 2: Verify it compiles**

Run: `dotnet build src/Contracts/MidstreamHub.Contracts.Domain/MidstreamHub.Contracts.Domain.csproj`
Expected: Build succeeded

---

### Task 6: Create repository interfaces

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Domain/Repositories/IContractRepository.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Domain/Repositories/ICounterpartyRepository.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Domain/Repositories/IProductRepository.cs`

- [ ] **Step 1: Create IContractRepository**

```csharp
namespace MidstreamHub.Contracts.Domain.Repositories;

using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common;

public interface IContractRepository : IRepository<Contract>
{
    Task<Contract?> GetByContractNumberAsync(string contractNumber, CancellationToken cancellationToken = default);

    Task<List<Contract>> GetListAsync(ContractStatus? status = null, CancellationToken cancellationToken = default);
}
```

- [ ] **Step 2: Create ICounterpartyRepository**

```csharp
namespace MidstreamHub.Contracts.Domain.Repositories;

using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Domain.Common;

public interface ICounterpartyRepository : IRepository<Counterparty>
{
    Task<List<Counterparty>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<Counterparty>> GetAllActiveAsync(CancellationToken cancellationToken = default);
}
```

- [ ] **Step 3: Create IProductRepository**

```csharp
namespace MidstreamHub.Contracts.Domain.Repositories;

using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Domain.Common;

public interface IProductRepository : IRepository<Product>
{
    Task<List<Product>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Product?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}
```

- [ ] **Step 4: Verify it compiles**

Run: `dotnet build src/Contracts/MidstreamHub.Contracts.Domain/MidstreamHub.Contracts.Domain.csproj`
Expected: Build succeeded

---

### Task 7: Create Tests project + Contract domain unit tests

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Tests/MidstreamHub.Contracts.Tests.csproj`
- Create: `src/Contracts/MidstreamHub.Contracts.Tests/Unit/Domain/ContractTests.cs`
- Delete: `src/Contracts/MidstreamHub.Contracts.Tests/.gitkeep`

- [ ] **Step 1: Create the test .csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="NUnit" />
    <PackageReference Include="NUnit3TestAdapter" />
    <PackageReference Include="Testcontainers.MsSql" />
    <PackageReference Include="FluentMigrator.Runner" />
    <PackageReference Include="FluentMigrator.Runner.SqlServer" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Contracts.Api\MidstreamHub.Contracts.Api.csproj" />
    <ProjectReference Include="..\MidstreamHub.Contracts.Migrations\MidstreamHub.Contracts.Migrations.csproj" />
  </ItemGroup>

</Project>
```

Note: Referencing the Api project transitively pulls in all layers. We also reference Migrations for integration tests. The Api and Migrations projects don't exist yet — this csproj will not compile until Tasks 14 and 18 are complete. That's expected; we write tests first and make them compilable as dependencies are built.

- [ ] **Step 2: Delete .gitkeep**

```bash
rm src/Contracts/MidstreamHub.Contracts.Tests/.gitkeep
```

- [ ] **Step 3: Write ContractTests**

```csharp
namespace MidstreamHub.Contracts.Tests.Unit.Domain;

using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common.ValueObjects;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class ContractTests
{
    private static Contract CreateDraftContract()
    {
        var volume = new Volume(1000m, new UnitOfMeasure("bbl", "Barrels", 1.0m));
        return new Contract(
            Guid.NewGuid(),
            "CTR-2025-001",
            Guid.NewGuid(),
            "C3",
            ContractType.Supply,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            volume);
    }

    [Test]
    public void Constructor_SetsStatusToDraft()
    {
        var contract = CreateDraftContract();

        Assert.That(contract.Status, Is.EqualTo(ContractStatus.Draft));
    }

    [Test]
    public void Activate_WhenDraft_SetsStatusToActive()
    {
        var contract = CreateDraftContract();

        contract.Activate();

        Assert.That(contract.Status, Is.EqualTo(ContractStatus.Active));
    }

    [Test]
    public void Activate_WhenNotDraft_ThrowsInvalidOperationException()
    {
        var contract = CreateDraftContract();
        contract.Activate();

        Assert.Throws<InvalidOperationException>(() => contract.Activate());
    }

    [Test]
    public void Suspend_WhenActive_SetsStatusToSuspended()
    {
        var contract = CreateDraftContract();
        contract.Activate();

        contract.Suspend();

        Assert.That(contract.Status, Is.EqualTo(ContractStatus.Suspended));
    }

    [Test]
    public void Suspend_WhenNotActive_ThrowsInvalidOperationException()
    {
        var contract = CreateDraftContract();

        Assert.Throws<InvalidOperationException>(() => contract.Suspend());
    }

    [Test]
    public void IsEffective_WhenActiveAndWithinDateRange_ReturnsTrue()
    {
        var contract = CreateDraftContract();
        contract.Activate();

        var result = contract.IsEffective(new DateTime(2025, 6, 15));

        Assert.That(result, Is.True);
    }

    [Test]
    public void IsEffective_WhenActiveButOutsideDateRange_ReturnsFalse()
    {
        var contract = CreateDraftContract();
        contract.Activate();

        var result = contract.IsEffective(new DateTime(2026, 6, 15));

        Assert.That(result, Is.False);
    }

    [Test]
    public void IsEffective_WhenNotActive_ReturnsFalse()
    {
        var contract = CreateDraftContract();

        var result = contract.IsEffective(new DateTime(2025, 6, 15));

        Assert.That(result, Is.False);
    }
}
```

- [ ] **Step 4: Commit domain layer**

```bash
git add src/Contracts/MidstreamHub.Contracts.Domain/ src/Contracts/MidstreamHub.Contracts.Tests/Unit/Domain/ContractTests.cs src/Contracts/MidstreamHub.Contracts.Tests/MidstreamHub.Contracts.Tests.csproj
git commit -m "feat(contracts): add domain layer — Contract, Counterparty, Product aggregates + domain tests"
```

---

## Chunk 2: Application Layer + Application Tests

### Task 8: Create Application project file

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Application/MidstreamHub.Contracts.Application.csproj`
- Delete: `src/Contracts/MidstreamHub.Contracts.Application/.gitkeep`

- [ ] **Step 1: Create the .csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <PackageReference Include="Autofac.Extensions.DependencyInjection" />
    <PackageReference Include="FluentValidation" />
    <PackageReference Include="MediatR" />
    <PackageReference Include="MediatR.Extensions.Autofac.DependencyInjection" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Contracts.Domain\MidstreamHub.Contracts.Domain.csproj" />
    <ProjectReference Include="..\..\Shared\MidstreamHub.Infrastructure.Common\MidstreamHub.Infrastructure.Common.csproj" />
  </ItemGroup>

</Project>
```

Note: Application references Infrastructure.Common for `FluentValidationBehavior` registration. This is a cross-cutting concern from the shared library, not a layer violation — Infrastructure.Common is a shared package, not this service's Infrastructure layer.

- [ ] **Step 2: Delete .gitkeep**

```bash
rm src/Contracts/MidstreamHub.Contracts.Application/.gitkeep
```

---

### Task 9: Create DTOs

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Application/DTOs/ContractDto.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/DTOs/CounterpartyDto.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/DTOs/ProductDto.cs`

- [ ] **Step 1: Create ContractDto**

```csharp
namespace MidstreamHub.Contracts.Application.DTOs;

public class ContractDto
{
    public Guid Id { get; set; }

    public string ContractNumber { get; set; } = string.Empty;

    public Guid CounterpartyId { get; set; }

    public string CounterpartyName { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string ContractType { get; set; } = string.Empty;

    public DateTime EffectiveDate { get; set; }

    public DateTime ExpirationDate { get; set; }

    public decimal MaxVolumeAmount { get; set; }

    public string MaxVolumeUnitOfMeasure { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
}
```

- [ ] **Step 2: Create CounterpartyDto**

```csharp
namespace MidstreamHub.Contracts.Application.DTOs;

public class CounterpartyDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string ShortCode { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
```

- [ ] **Step 3: Create ProductDto**

```csharp
namespace MidstreamHub.Contracts.Application.DTOs;

public class ProductDto
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string DefaultUnitOfMeasure { get; set; } = string.Empty;

    public decimal ApiGravity { get; set; }
}
```

---

### Task 10: Create CreateContract command, handler, and validator

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Commands/CreateContract/CreateContractCommand.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Commands/CreateContract/CreateContractCommandHandler.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Commands/CreateContract/CreateContractCommandValidator.cs`

- [ ] **Step 1: Create CreateContractCommand**

```csharp
namespace MidstreamHub.Contracts.Application.Commands.CreateContract;

using MediatR;

public class CreateContractCommand : IRequest<Guid>
{
    public string ContractNumber { get; set; } = string.Empty;

    public Guid CounterpartyId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public string ContractType { get; set; } = string.Empty;

    public DateTime EffectiveDate { get; set; }

    public DateTime ExpirationDate { get; set; }

    public decimal MaxVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;
}
```

- [ ] **Step 2: Create CreateContractCommandHandler**

```csharp
namespace MidstreamHub.Contracts.Application.Commands.CreateContract;

using MediatR;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Contracts.Domain.Repositories;
using MidstreamHub.Domain.Common.ValueObjects;

public class CreateContractCommandHandler : IRequestHandler<CreateContractCommand, Guid>
{
    private readonly IContractRepository _contractRepository;
    private readonly ICounterpartyRepository _counterpartyRepository;
    private readonly IProductRepository _productRepository;

    public CreateContractCommandHandler(
        IContractRepository contractRepository,
        ICounterpartyRepository counterpartyRepository,
        IProductRepository productRepository)
    {
        _contractRepository = contractRepository;
        _counterpartyRepository = counterpartyRepository;
        _productRepository = productRepository;
    }

    public async Task<Guid> Handle(CreateContractCommand request, CancellationToken cancellationToken)
    {
        var counterparty = await _counterpartyRepository.GetByIdAsync(request.CounterpartyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Counterparty with id '{request.CounterpartyId}' was not found.");

        var product = await _productRepository.GetByCodeAsync(request.ProductCode, cancellationToken)
            ?? throw new KeyNotFoundException($"Product with code '{request.ProductCode}' was not found.");

        var contractType = Enum.Parse<ContractType>(request.ContractType, ignoreCase: true);
        var unitOfMeasure = new UnitOfMeasure(request.UnitOfMeasure, request.UnitOfMeasure, 1.0m);
        var volume = new Volume(request.MaxVolume, unitOfMeasure);

        var contract = new Contract(
            Guid.NewGuid(),
            request.ContractNumber,
            counterparty.Id,
            product.Code,
            contractType,
            request.EffectiveDate,
            request.ExpirationDate,
            volume);

        await _contractRepository.AddAsync(contract, cancellationToken);

        return contract.Id;
    }
}
```

- [ ] **Step 3: Create CreateContractCommandValidator**

```csharp
namespace MidstreamHub.Contracts.Application.Commands.CreateContract;

using FluentValidation;

public class CreateContractCommandValidator : AbstractValidator<CreateContractCommand>
{
    public CreateContractCommandValidator()
    {
        RuleFor(x => x.ContractNumber)
            .NotEmpty();

        RuleFor(x => x.CounterpartyId)
            .NotEmpty();

        RuleFor(x => x.ProductCode)
            .NotEmpty();

        RuleFor(x => x.ContractType)
            .NotEmpty();

        RuleFor(x => x.EffectiveDate)
            .NotEmpty();

        RuleFor(x => x.ExpirationDate)
            .NotEmpty()
            .GreaterThan(x => x.EffectiveDate)
            .WithMessage("ExpirationDate must be after EffectiveDate.");

        RuleFor(x => x.MaxVolume)
            .GreaterThan(0);

        RuleFor(x => x.UnitOfMeasure)
            .NotEmpty();
    }
}
```

---

### Task 11: Create ActivateContract and SuspendContract commands

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Commands/ActivateContract/ActivateContractCommand.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Commands/ActivateContract/ActivateContractCommandHandler.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Commands/ActivateContract/ActivateContractCommandValidator.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Commands/SuspendContract/SuspendContractCommand.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Commands/SuspendContract/SuspendContractCommandHandler.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Commands/SuspendContract/SuspendContractCommandValidator.cs`

- [ ] **Step 1: Create ActivateContractCommand**

```csharp
namespace MidstreamHub.Contracts.Application.Commands.ActivateContract;

using MediatR;

public class ActivateContractCommand : IRequest
{
    public Guid ContractId { get; set; }
}
```

- [ ] **Step 2: Create ActivateContractCommandHandler**

```csharp
namespace MidstreamHub.Contracts.Application.Commands.ActivateContract;

using MediatR;
using MidstreamHub.Contracts.Domain.Repositories;

public class ActivateContractCommandHandler : IRequestHandler<ActivateContractCommand>
{
    private readonly IContractRepository _contractRepository;

    public ActivateContractCommandHandler(IContractRepository contractRepository)
    {
        _contractRepository = contractRepository;
    }

    public async Task Handle(ActivateContractCommand request, CancellationToken cancellationToken)
    {
        var contract = await _contractRepository.GetByIdAsync(request.ContractId, cancellationToken)
            ?? throw new KeyNotFoundException($"Contract with id '{request.ContractId}' was not found.");

        contract.Activate();

        await _contractRepository.UpdateAsync(contract, cancellationToken);
    }
}
```

- [ ] **Step 3: Create ActivateContractCommandValidator**

```csharp
namespace MidstreamHub.Contracts.Application.Commands.ActivateContract;

using FluentValidation;

public class ActivateContractCommandValidator : AbstractValidator<ActivateContractCommand>
{
    public ActivateContractCommandValidator()
    {
        RuleFor(x => x.ContractId)
            .NotEmpty();
    }
}
```

- [ ] **Step 4: Create SuspendContractCommand**

```csharp
namespace MidstreamHub.Contracts.Application.Commands.SuspendContract;

using MediatR;

public class SuspendContractCommand : IRequest
{
    public Guid ContractId { get; set; }
}
```

- [ ] **Step 5: Create SuspendContractCommandHandler**

```csharp
namespace MidstreamHub.Contracts.Application.Commands.SuspendContract;

using MediatR;
using MidstreamHub.Contracts.Domain.Repositories;

public class SuspendContractCommandHandler : IRequestHandler<SuspendContractCommand>
{
    private readonly IContractRepository _contractRepository;

    public SuspendContractCommandHandler(IContractRepository contractRepository)
    {
        _contractRepository = contractRepository;
    }

    public async Task Handle(SuspendContractCommand request, CancellationToken cancellationToken)
    {
        var contract = await _contractRepository.GetByIdAsync(request.ContractId, cancellationToken)
            ?? throw new KeyNotFoundException($"Contract with id '{request.ContractId}' was not found.");

        contract.Suspend();

        await _contractRepository.UpdateAsync(contract, cancellationToken);
    }
}
```

- [ ] **Step 6: Create SuspendContractCommandValidator**

```csharp
namespace MidstreamHub.Contracts.Application.Commands.SuspendContract;

using FluentValidation;

public class SuspendContractCommandValidator : AbstractValidator<SuspendContractCommand>
{
    public SuspendContractCommandValidator()
    {
        RuleFor(x => x.ContractId)
            .NotEmpty();
    }
}
```

---

### Task 12: Create query handlers

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Queries/GetContractById/GetContractByIdQuery.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Queries/GetContractById/GetContractByIdQueryHandler.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Queries/GetContractList/GetContractListQuery.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Queries/GetContractList/GetContractListQueryHandler.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Queries/GetProductList/GetProductListQuery.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Queries/GetProductList/GetProductListQueryHandler.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Queries/GetCounterpartyList/GetCounterpartyListQuery.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Application/Queries/GetCounterpartyList/GetCounterpartyListQueryHandler.cs`

- [ ] **Step 1: Create GetContractByIdQuery**

```csharp
namespace MidstreamHub.Contracts.Application.Queries.GetContractById;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;

public class GetContractByIdQuery : IRequest<ContractDto?>
{
    public Guid Id { get; set; }
}
```

- [ ] **Step 2: Create GetContractByIdQueryHandler**

```csharp
namespace MidstreamHub.Contracts.Application.Queries.GetContractById;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Repositories;

public class GetContractByIdQueryHandler : IRequestHandler<GetContractByIdQuery, ContractDto?>
{
    private readonly IContractRepository _contractRepository;
    private readonly ICounterpartyRepository _counterpartyRepository;
    private readonly IProductRepository _productRepository;

    public GetContractByIdQueryHandler(
        IContractRepository contractRepository,
        ICounterpartyRepository counterpartyRepository,
        IProductRepository productRepository)
    {
        _contractRepository = contractRepository;
        _counterpartyRepository = counterpartyRepository;
        _productRepository = productRepository;
    }

    public async Task<ContractDto?> Handle(GetContractByIdQuery request, CancellationToken cancellationToken)
    {
        var contract = await _contractRepository.GetByIdAsync(request.Id, cancellationToken);
        if (contract is null)
        {
            return null;
        }

        var counterparty = await _counterpartyRepository.GetByIdAsync(contract.CounterpartyId, cancellationToken);
        var product = await _productRepository.GetByCodeAsync(contract.ProductCode, cancellationToken);

        return new ContractDto
        {
            Id = contract.Id,
            ContractNumber = contract.ContractNumber,
            CounterpartyId = contract.CounterpartyId,
            CounterpartyName = counterparty?.Name ?? string.Empty,
            ProductCode = contract.ProductCode,
            ProductName = product?.Name ?? string.Empty,
            ContractType = contract.ContractType.ToString(),
            EffectiveDate = contract.EffectiveDate,
            ExpirationDate = contract.ExpirationDate,
            MaxVolumeAmount = contract.MaxVolume.Amount,
            MaxVolumeUnitOfMeasure = contract.MaxVolume.UnitOfMeasure.Code,
            Status = contract.Status.ToString(),
        };
    }
}
```

- [ ] **Step 3: Create GetContractListQuery**

```csharp
namespace MidstreamHub.Contracts.Application.Queries.GetContractList;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Enums;

public class GetContractListQuery : IRequest<List<ContractDto>>
{
    public ContractStatus? Status { get; set; }
}
```

- [ ] **Step 4: Create GetContractListQueryHandler**

```csharp
namespace MidstreamHub.Contracts.Application.Queries.GetContractList;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Repositories;

public class GetContractListQueryHandler : IRequestHandler<GetContractListQuery, List<ContractDto>>
{
    private readonly IContractRepository _contractRepository;
    private readonly ICounterpartyRepository _counterpartyRepository;
    private readonly IProductRepository _productRepository;

    public GetContractListQueryHandler(
        IContractRepository contractRepository,
        ICounterpartyRepository counterpartyRepository,
        IProductRepository productRepository)
    {
        _contractRepository = contractRepository;
        _counterpartyRepository = counterpartyRepository;
        _productRepository = productRepository;
    }

    public async Task<List<ContractDto>> Handle(GetContractListQuery request, CancellationToken cancellationToken)
    {
        var contracts = await _contractRepository.GetListAsync(request.Status, cancellationToken);
        var counterparties = await _counterpartyRepository.GetAllAsync(cancellationToken);
        var products = await _productRepository.GetAllAsync(cancellationToken);

        var counterpartyLookup = counterparties.ToDictionary(c => c.Id, c => c.Name);
        var productLookup = products.ToDictionary(p => p.Code, p => p.Name);

        return contracts.Select(contract => new ContractDto
        {
            Id = contract.Id,
            ContractNumber = contract.ContractNumber,
            CounterpartyId = contract.CounterpartyId,
            CounterpartyName = counterpartyLookup.GetValueOrDefault(contract.CounterpartyId, string.Empty),
            ProductCode = contract.ProductCode,
            ProductName = productLookup.GetValueOrDefault(contract.ProductCode, string.Empty),
            ContractType = contract.ContractType.ToString(),
            EffectiveDate = contract.EffectiveDate,
            ExpirationDate = contract.ExpirationDate,
            MaxVolumeAmount = contract.MaxVolume.Amount,
            MaxVolumeUnitOfMeasure = contract.MaxVolume.UnitOfMeasure.Code,
            Status = contract.Status.ToString(),
        }).ToList();
    }
}
```

- [ ] **Step 5: Create GetProductListQuery**

```csharp
namespace MidstreamHub.Contracts.Application.Queries.GetProductList;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;

public class GetProductListQuery : IRequest<List<ProductDto>>
{
}
```

- [ ] **Step 6: Create GetProductListQueryHandler**

```csharp
namespace MidstreamHub.Contracts.Application.Queries.GetProductList;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Repositories;

public class GetProductListQueryHandler : IRequestHandler<GetProductListQuery, List<ProductDto>>
{
    private readonly IProductRepository _productRepository;

    public GetProductListQueryHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<List<ProductDto>> Handle(GetProductListQuery request, CancellationToken cancellationToken)
    {
        var products = await _productRepository.GetAllAsync(cancellationToken);

        return products.Select(p => new ProductDto
        {
            Id = p.Id,
            Code = p.Code,
            Name = p.Name,
            DefaultUnitOfMeasure = p.DefaultUnitOfMeasure,
            ApiGravity = p.ApiGravity,
        }).ToList();
    }
}
```

- [ ] **Step 7: Create GetCounterpartyListQuery**

```csharp
namespace MidstreamHub.Contracts.Application.Queries.GetCounterpartyList;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;

public class GetCounterpartyListQuery : IRequest<List<CounterpartyDto>>
{
}
```

- [ ] **Step 8: Create GetCounterpartyListQueryHandler**

```csharp
namespace MidstreamHub.Contracts.Application.Queries.GetCounterpartyList;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Repositories;

public class GetCounterpartyListQueryHandler : IRequestHandler<GetCounterpartyListQuery, List<CounterpartyDto>>
{
    private readonly ICounterpartyRepository _counterpartyRepository;

    public GetCounterpartyListQueryHandler(ICounterpartyRepository counterpartyRepository)
    {
        _counterpartyRepository = counterpartyRepository;
    }

    public async Task<List<CounterpartyDto>> Handle(
        GetCounterpartyListQuery request,
        CancellationToken cancellationToken)
    {
        var counterparties = await _counterpartyRepository.GetAllActiveAsync(cancellationToken);

        return counterparties.Select(c => new CounterpartyDto
        {
            Id = c.Id,
            Name = c.Name,
            ShortCode = c.ShortCode,
            IsActive = c.IsActive,
        }).ToList();
    }
}
```

---

### Task 13: Create ContractsApplicationModule + application unit tests

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Application/ContractsApplicationModule.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Tests/Unit/Application/CreateContractCommandHandlerTests.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Tests/Unit/Application/CreateContractCommandValidatorTests.cs`

- [ ] **Step 1: Create ContractsApplicationModule**

```csharp
namespace MidstreamHub.Contracts.Application;

using Autofac;
using FluentValidation;
using MediatR;
using MediatR.Extensions.Autofac.DependencyInjection;
using MidstreamHub.Infrastructure.Common;

public class ContractsApplicationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterMediatR(typeof(ContractsApplicationModule).Assembly);

        builder.RegisterAssemblyTypes(ThisAssembly)
            .AsClosedTypesOf(typeof(IValidator<>))
            .AsImplementedInterfaces();

        builder.RegisterGeneric(typeof(FluentValidationBehavior<,>))
            .As(typeof(IPipelineBehavior<,>));
    }
}
```

Note: If `MediatR.Extensions.Autofac.DependencyInjection` has a different `RegisterMediatR` signature in the version installed, adjust accordingly. Common alternatives:
- `builder.RegisterMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));`
- `builder.RegisterMediatR(MediatRServiceConfiguration.Default, assembly);`

- [ ] **Step 2: Create CreateContractCommandHandlerTests**

```csharp
namespace MidstreamHub.Contracts.Tests.Unit.Application;

using MidstreamHub.Contracts.Application.Commands.CreateContract;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Repositories;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class CreateContractCommandHandlerTests
{
    [Test]
    public async Task Handle_ValidCommand_ReturnsNewContractId()
    {
        var counterpartyId = Guid.NewGuid();
        var contractRepo = new FakeContractRepository();
        var counterpartyRepo = new FakeCounterpartyRepository(counterpartyId);
        var productRepo = new FakeProductRepository();

        var handler = new CreateContractCommandHandler(contractRepo, counterpartyRepo, productRepo);

        var command = new CreateContractCommand
        {
            ContractNumber = "CTR-2025-001",
            CounterpartyId = counterpartyId,
            ProductCode = "C3",
            ContractType = "Supply",
            EffectiveDate = new DateTime(2025, 1, 1),
            ExpirationDate = new DateTime(2025, 12, 31),
            MaxVolume = 1000m,
            UnitOfMeasure = "bbl",
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.That(result, Is.Not.EqualTo(Guid.Empty));
        Assert.That(contractRepo.Added, Is.Not.Null);
        Assert.That(contractRepo.Added!.ContractNumber, Is.EqualTo("CTR-2025-001"));
        Assert.That(contractRepo.Added.ProductCode, Is.EqualTo("C3"));
    }

    [Test]
    public void Handle_CounterpartyNotFound_ThrowsKeyNotFoundException()
    {
        var contractRepo = new FakeContractRepository();
        var counterpartyRepo = new FakeCounterpartyRepository(null);
        var productRepo = new FakeProductRepository();

        var handler = new CreateContractCommandHandler(contractRepo, counterpartyRepo, productRepo);

        var command = new CreateContractCommand
        {
            ContractNumber = "CTR-2025-001",
            CounterpartyId = Guid.NewGuid(),
            ProductCode = "C3",
            ContractType = "Supply",
            EffectiveDate = new DateTime(2025, 1, 1),
            ExpirationDate = new DateTime(2025, 12, 31),
            MaxVolume = 1000m,
            UnitOfMeasure = "bbl",
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Test]
    public void Handle_ProductNotFound_ThrowsKeyNotFoundException()
    {
        var counterpartyId = Guid.NewGuid();
        var contractRepo = new FakeContractRepository();
        var counterpartyRepo = new FakeCounterpartyRepository(counterpartyId);
        var productRepo = new FakeProductRepository();

        var handler = new CreateContractCommandHandler(contractRepo, counterpartyRepo, productRepo);

        var command = new CreateContractCommand
        {
            ContractNumber = "CTR-2025-002",
            CounterpartyId = counterpartyId,
            ProductCode = "INVALID",
            ContractType = "Supply",
            EffectiveDate = new DateTime(2025, 1, 1),
            ExpirationDate = new DateTime(2025, 12, 31),
            MaxVolume = 1000m,
            UnitOfMeasure = "bbl",
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    private class FakeContractRepository : IContractRepository
    {
        public Contract? Added { get; private set; }

        public Task<Contract?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Contract?>(null);

        public Task AddAsync(Contract entity, CancellationToken cancellationToken = default)
        {
            Added = entity;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Contract entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAsync(Contract entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<Contract?> GetByContractNumberAsync(string contractNumber, CancellationToken cancellationToken = default) =>
            Task.FromResult<Contract?>(null);

        public Task<List<Contract>> GetListAsync(Domain.Enums.ContractStatus? status = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Contract>());
    }

    private class FakeCounterpartyRepository : ICounterpartyRepository
    {
        private readonly Guid? _existingId;

        public FakeCounterpartyRepository(Guid? existingId)
        {
            _existingId = existingId;
        }

        public Task<Counterparty?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (_existingId.HasValue && id == _existingId.Value)
            {
                return Task.FromResult<Counterparty?>(
                    new Counterparty(_existingId.Value, "ACME Corp", "ACME", true));
            }

            return Task.FromResult<Counterparty?>(null);
        }

        public Task AddAsync(Counterparty entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateAsync(Counterparty entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAsync(Counterparty entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<List<Counterparty>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Counterparty>());

        public Task<List<Counterparty>> GetAllActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Counterparty>());
    }

    private class FakeProductRepository : IProductRepository
    {
        public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Product?>(null);

        public Task AddAsync(Product entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateAsync(Product entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAsync(Product entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<List<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Product>());

        public Task<Product?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
        {
            if (code == "C3")
            {
                return Task.FromResult<Product?>(
                    new Product(Guid.NewGuid(), "C3", "Propane", "bbl", 0.5077m));
            }

            return Task.FromResult<Product?>(null);
        }
    }
}
```

- [ ] **Step 3: Create CreateContractCommandValidatorTests**

```csharp
namespace MidstreamHub.Contracts.Tests.Unit.Application;

using MidstreamHub.Contracts.Application.Commands.CreateContract;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class CreateContractCommandValidatorTests
{
    private CreateContractCommandValidator _validator = null!;

    [SetUp]
    public void SetUp()
    {
        _validator = new CreateContractCommandValidator();
    }

    [Test]
    public void Validate_ValidCommand_IsValid()
    {
        var command = CreateValidCommand();

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void Validate_EmptyContractNumber_IsInvalid()
    {
        var command = CreateValidCommand();
        command.ContractNumber = string.Empty;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_EmptyCounterpartyId_IsInvalid()
    {
        var command = CreateValidCommand();
        command.CounterpartyId = Guid.Empty;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_EmptyProductCode_IsInvalid()
    {
        var command = CreateValidCommand();
        command.ProductCode = string.Empty;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_ExpirationBeforeEffective_IsInvalid()
    {
        var command = CreateValidCommand();
        command.ExpirationDate = command.EffectiveDate.AddDays(-1);

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_ZeroMaxVolume_IsInvalid()
    {
        var command = CreateValidCommand();
        command.MaxVolume = 0;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    private static CreateContractCommand CreateValidCommand()
    {
        return new CreateContractCommand
        {
            ContractNumber = "CTR-2025-001",
            CounterpartyId = Guid.NewGuid(),
            ProductCode = "C3",
            ContractType = "Supply",
            EffectiveDate = new DateTime(2025, 1, 1),
            ExpirationDate = new DateTime(2025, 12, 31),
            MaxVolume = 1000m,
            UnitOfMeasure = "bbl",
        };
    }
}
```

- [ ] **Step 4: Commit application layer**

```bash
git add src/Contracts/MidstreamHub.Contracts.Application/ src/Contracts/MidstreamHub.Contracts.Tests/Unit/Application/
git commit -m "feat(contracts): add application layer — commands, queries, DTOs, validators + unit tests"
```

---

## Chunk 3: Infrastructure Layer

### Task 14: Create Infrastructure project file

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Infrastructure/MidstreamHub.Contracts.Infrastructure.csproj`
- Delete: `src/Contracts/MidstreamHub.Contracts.Infrastructure/.gitkeep`

- [ ] **Step 1: Create the .csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <PackageReference Include="Autofac.Extensions.DependencyInjection" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Contracts.Application\MidstreamHub.Contracts.Application.csproj" />
    <ProjectReference Include="..\MidstreamHub.Contracts.Domain\MidstreamHub.Contracts.Domain.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Delete .gitkeep**

```bash
rm src/Contracts/MidstreamHub.Contracts.Infrastructure/.gitkeep
```

---

### Task 15: Create ContractsDbContext + entity configurations

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Infrastructure/Persistence/ContractsDbContext.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Infrastructure/Persistence/Configurations/ContractConfiguration.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Infrastructure/Persistence/Configurations/CounterpartyConfiguration.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Infrastructure/Persistence/Configurations/ProductConfiguration.cs`

- [ ] **Step 1: Create ContractsDbContext**

```csharp
namespace MidstreamHub.Contracts.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Entities;

public class ContractsDbContext : DbContext
{
    public ContractsDbContext(DbContextOptions<ContractsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Contract> Contracts => Set<Contract>();

    public DbSet<Counterparty> Counterparties => Set<Counterparty>();

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("contracts");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ContractsDbContext).Assembly);
    }
}
```

- [ ] **Step 2: Create ContractConfiguration**

```csharp
namespace MidstreamHub.Contracts.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common.ValueObjects;

public class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.ToTable("Contracts");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.ContractNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(c => c.ContractNumber)
            .IsUnique();

        builder.Property(c => c.CounterpartyId)
            .IsRequired();

        builder.Property(c => c.ProductCode)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(c => c.ContractType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(c => c.EffectiveDate)
            .IsRequired();

        builder.Property(c => c.ExpirationDate)
            .IsRequired();

        builder.Property(c => c.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.OwnsOne(c => c.MaxVolume, volumeBuilder =>
        {
            volumeBuilder.Property(v => v.Amount)
                .HasColumnName("MaxVolumeAmount")
                .HasPrecision(18, 4)
                .IsRequired();

            volumeBuilder.OwnsOne(v => v.UnitOfMeasure, uomBuilder =>
            {
                uomBuilder.Property(u => u.Code)
                    .HasColumnName("MaxVolumeUnitOfMeasure")
                    .HasMaxLength(20)
                    .IsRequired();

                uomBuilder.Ignore(u => u.Name);
                uomBuilder.Ignore(u => u.ConversionFactorToBbl);
            });
        });

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.UpdatedAt).IsRequired();
    }
}
```

- [ ] **Step 3: Create CounterpartyConfiguration**

```csharp
namespace MidstreamHub.Contracts.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MidstreamHub.Contracts.Domain.Entities;

public class CounterpartyConfiguration : IEntityTypeConfiguration<Counterparty>
{
    public void Configure(EntityTypeBuilder<Counterparty> builder)
    {
        builder.ToTable("Counterparties");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.ShortCode)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(c => c.ShortCode)
            .IsUnique();

        builder.Property(c => c.IsActive)
            .IsRequired();

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.UpdatedAt).IsRequired();
    }
}
```

- [ ] **Step 4: Create ProductConfiguration**

```csharp
namespace MidstreamHub.Contracts.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MidstreamHub.Contracts.Domain.Entities;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(p => p.Code)
            .IsUnique();

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.DefaultUnitOfMeasure)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(p => p.ApiGravity)
            .HasPrecision(18, 4);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();
    }
}
```

---

### Task 16: Create repository implementations

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Infrastructure/Repositories/ContractRepository.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Infrastructure/Repositories/CounterpartyRepository.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Infrastructure/Repositories/ProductRepository.cs`

- [ ] **Step 1: Create ContractRepository**

```csharp
namespace MidstreamHub.Contracts.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Contracts.Domain.Repositories;
using MidstreamHub.Contracts.Infrastructure.Persistence;

public class ContractRepository : IContractRepository
{
    private readonly ContractsDbContext _dbContext;

    public ContractRepository(ContractsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Contract?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Contracts.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task AddAsync(Contract entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.Contracts.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Contract entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbContext.Contracts.Update(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Contract entity, CancellationToken cancellationToken = default)
    {
        _dbContext.Contracts.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Contract?> GetByContractNumberAsync(string contractNumber, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Contracts
            .FirstOrDefaultAsync(c => c.ContractNumber == contractNumber, cancellationToken);
    }

    public async Task<List<Contract>> GetListAsync(ContractStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Contracts.AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }
}
```

- [ ] **Step 2: Create CounterpartyRepository**

```csharp
namespace MidstreamHub.Contracts.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Repositories;
using MidstreamHub.Contracts.Infrastructure.Persistence;

public class CounterpartyRepository : ICounterpartyRepository
{
    private readonly ContractsDbContext _dbContext;

    public CounterpartyRepository(ContractsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Counterparty?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Counterparties.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task AddAsync(Counterparty entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.Counterparties.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Counterparty entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbContext.Counterparties.Update(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Counterparty entity, CancellationToken cancellationToken = default)
    {
        _dbContext.Counterparties.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Counterparty>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Counterparties.ToListAsync(cancellationToken);
    }

    public async Task<List<Counterparty>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Counterparties
            .Where(c => c.IsActive)
            .ToListAsync(cancellationToken);
    }
}
```

- [ ] **Step 3: Create ProductRepository**

```csharp
namespace MidstreamHub.Contracts.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Repositories;
using MidstreamHub.Contracts.Infrastructure.Persistence;

public class ProductRepository : IProductRepository
{
    private readonly ContractsDbContext _dbContext;

    public ProductRepository(ContractsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task AddAsync(Product entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.Products.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Product entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbContext.Products.Update(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Product entity, CancellationToken cancellationToken = default)
    {
        _dbContext.Products.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products.ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Code == code, cancellationToken);
    }
}
```

---

### Task 17: Create ContractsInfrastructureModule

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Infrastructure/ContractsInfrastructureModule.cs`

- [ ] **Step 1: Create the module**

```csharp
namespace MidstreamHub.Contracts.Infrastructure;

using Autofac;
using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Repositories;
using MidstreamHub.Contracts.Infrastructure.Persistence;
using MidstreamHub.Contracts.Infrastructure.Repositories;

public class ContractsInfrastructureModule : Module
{
    private readonly string _connectionString;

    public ContractsInfrastructureModule(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.Register(c =>
        {
            var optionsBuilder = new DbContextOptionsBuilder<ContractsDbContext>();
            optionsBuilder.UseSqlServer(_connectionString);
            return new ContractsDbContext(optionsBuilder.Options);
        }).AsSelf().InstancePerLifetimeScope();

        builder.RegisterType<ContractRepository>()
            .As<IContractRepository>()
            .InstancePerLifetimeScope();

        builder.RegisterType<CounterpartyRepository>()
            .As<ICounterpartyRepository>()
            .InstancePerLifetimeScope();

        builder.RegisterType<ProductRepository>()
            .As<IProductRepository>()
            .InstancePerLifetimeScope();
    }
}
```

- [ ] **Step 2: Verify infrastructure compiles**

Run: `dotnet build src/Contracts/MidstreamHub.Contracts.Infrastructure/MidstreamHub.Contracts.Infrastructure.csproj`
Expected: Build succeeded

- [ ] **Step 3: Commit infrastructure layer**

```bash
git add src/Contracts/MidstreamHub.Contracts.Infrastructure/
git commit -m "feat(contracts): add infrastructure layer — EF Core context, configurations, repositories, Autofac module"
```

---

## Chunk 4: API Layer

### Task 18: Create Api project file

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Api/MidstreamHub.Contracts.Api.csproj`
- Delete: `src/Contracts/MidstreamHub.Contracts.Api/.gitkeep`

- [ ] **Step 1: Create the .csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <ItemGroup>
    <PackageReference Include="Autofac.Extensions.DependencyInjection" />
    <PackageReference Include="Microsoft.Data.SqlClient" />
    <PackageReference Include="NServiceBus" />
    <PackageReference Include="NServiceBus.Transport.RabbitMQ" />
    <PackageReference Include="NServiceBus.Persistence.Sql" />
    <PackageReference Include="Swashbuckle.AspNetCore" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Contracts.Application\MidstreamHub.Contracts.Application.csproj" />
    <ProjectReference Include="..\MidstreamHub.Contracts.Domain\MidstreamHub.Contracts.Domain.csproj" />
    <ProjectReference Include="..\MidstreamHub.Contracts.Infrastructure\MidstreamHub.Contracts.Infrastructure.csproj" />
    <ProjectReference Include="..\..\Shared\MidstreamHub.Infrastructure.Common\MidstreamHub.Infrastructure.Common.csproj" />
    <ProjectReference Include="..\..\Shared\MidstreamHub.Contracts.Messages\MidstreamHub.Contracts.Messages.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Delete .gitkeep**

```bash
rm src/Contracts/MidstreamHub.Contracts.Api/.gitkeep
```

---

### Task 19: Create Autofac root module + domain module

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Api/Modules/ContractsModule.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Api/Modules/ContractsDomainModule.cs`

- [ ] **Step 1: Create ContractsDomainModule**

```csharp
namespace MidstreamHub.Contracts.Api.Modules;

using Autofac;

public class ContractsDomainModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        // Domain layer has no registrations currently.
        // This module exists to establish the module-per-layer pattern.
    }
}
```

- [ ] **Step 2: Create ContractsModule**

```csharp
namespace MidstreamHub.Contracts.Api.Modules;

using Autofac;
using MidstreamHub.Contracts.Application;
using MidstreamHub.Contracts.Infrastructure;

public class ContractsModule : Module
{
    private readonly string _connectionString;

    public ContractsModule(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterModule<ContractsDomainModule>();
        builder.RegisterModule<ContractsApplicationModule>();
        builder.RegisterModule(new ContractsInfrastructureModule(_connectionString));
    }
}
```

---

### Task 20: Create ContractEndpoints

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Api/Endpoints/ContractEndpoints.cs`

- [ ] **Step 1: Create the endpoints class**

```csharp
namespace MidstreamHub.Contracts.Api.Endpoints;

using MediatR;
using Microsoft.AspNetCore.Mvc;
using MidstreamHub.Contracts.Application.Commands.ActivateContract;
using MidstreamHub.Contracts.Application.Commands.CreateContract;
using MidstreamHub.Contracts.Application.Commands.SuspendContract;
using MidstreamHub.Contracts.Application.Queries.GetContractById;
using MidstreamHub.Contracts.Application.Queries.GetContractList;
using MidstreamHub.Contracts.Application.Queries.GetCounterpartyList;
using MidstreamHub.Contracts.Application.Queries.GetProductList;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Infrastructure.Common;

public static class ContractEndpoints
{
    public static IEndpointRouteBuilder MapContractEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/contracts").WithTags("Contracts");

        group.MapGet("/", async ([FromQuery] string? status, IMediator mediator) =>
        {
            ContractStatus? statusFilter = null;
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<ContractStatus>(status, true, out var parsed))
            {
                statusFilter = parsed;
            }

            var result = await mediator.Send(new GetContractListQuery { Status = statusFilter });
            return Results.Ok(result);
        });

        group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
        {
            var result = await mediator.Send(new GetContractByIdQuery { Id = id });
            return result is not null
                ? Results.Ok(result)
                : Results.NotFound(ProblemDetailsFactory.CreateNotFound("Contract", id));
        });

        group.MapPost("/", async (CreateContractCommand command, IMediator mediator) =>
        {
            var id = await mediator.Send(command);
            return Results.Created($"/api/contracts/{id}", new { id });
        });

        group.MapPut("/{id:guid}/activate", async (Guid id, IMediator mediator) =>
        {
            await mediator.Send(new ActivateContractCommand { ContractId = id });
            return Results.NoContent();
        });

        group.MapPut("/{id:guid}/suspend", async (Guid id, IMediator mediator) =>
        {
            await mediator.Send(new SuspendContractCommand { ContractId = id });
            return Results.NoContent();
        });

        group.MapGet("/products", async (IMediator mediator) =>
        {
            var result = await mediator.Send(new GetProductListQuery());
            return Results.Ok(result);
        });

        group.MapGet("/counterparties", async (IMediator mediator) =>
        {
            var result = await mediator.Send(new GetCounterpartyListQuery());
            return Results.Ok(result);
        });

        return app;
    }
}
```

---

### Task 21: Create Program.cs

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Api/Program.cs`

- [ ] **Step 1: Create Program.cs**

```csharp
namespace MidstreamHub.Contracts.Api;

using Autofac;
using Autofac.Extensions.DependencyInjection;
using FluentValidation;
using MidstreamHub.Contracts.Api.Endpoints;
using MidstreamHub.Contracts.Api.Modules;
using MidstreamHub.Infrastructure.Common;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var connectionString = builder.Configuration.GetConnectionString("Contracts")
            ?? throw new InvalidOperationException("Connection string 'Contracts' not found.");

        // Autofac
        builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
        builder.Host.ConfigureContainer<ContainerBuilder>(container =>
        {
            container.RegisterModule(new ContractsModule(connectionString));
        });

        // Swagger
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
            {
                Title = "MidstreamHub Contracts API",
                Version = "v1",
            });
        });

        // NServiceBus
        builder.Host.UseNServiceBus(context =>
        {
            var endpointConfiguration = new NServiceBus.EndpointConfiguration("MidstreamHub.Contracts");

            var transport = endpointConfiguration.UseTransport<NServiceBus.RabbitMQTransport>();
            transport.UseConventionalRoutingTopology(NServiceBus.QueueType.Quorum);
            transport.ConnectionString(
                $"host={builder.Configuration["RabbitMQ__Host"] ?? "localhost"};" +
                $"port={builder.Configuration["RabbitMQ__Port"] ?? "5672"}");

            var persistence = endpointConfiguration.UsePersistence<NServiceBus.SqlPersistence>();
            var dialect = persistence.SqlDialect<NServiceBus.SqlDialect.MsSqlServer>();
            dialect.Schema("nsb");
            persistence.ConnectionBuilder(() =>
                new Microsoft.Data.SqlClient.SqlConnection(connectionString));

            endpointConfiguration.EnableInstallers();

            return endpointConfiguration;
        });

        // Logging
        builder.Logging.AddJsonConsole();

        var app = builder.Build();

        // Middleware
        app.UseConversationIdMiddleware();

        // Global exception handler
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exceptionFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
                var exception = exceptionFeature?.Error;

                var (statusCode, problem) = exception switch
                {
                    ValidationException validationEx => (
                        StatusCodes.Status400BadRequest,
                        (object)ProblemDetailsFactory.CreateValidationProblem(
                            validationEx.Errors
                                .GroupBy(e => e.PropertyName)
                                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()),
                            context.Request.Path)),
                    KeyNotFoundException => (
                        StatusCodes.Status404NotFound,
                        (object)ProblemDetailsFactory.CreateNotFound("Resource", context.Request.Path)),
                    InvalidOperationException invalidOpEx => (
                        StatusCodes.Status409Conflict,
                        (object)ProblemDetailsFactory.Create(
                            StatusCodes.Status409Conflict, "Conflict", invalidOpEx.Message, context.Request.Path)),
                    _ => (
                        StatusCodes.Status500InternalServerError,
                        (object)ProblemDetailsFactory.Create(
                            StatusCodes.Status500InternalServerError,
                            "Internal Server Error",
                            "An unexpected error occurred.",
                            context.Request.Path)),
                };

                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsJsonAsync(problem);
            });
        });

        // Swagger (dev only)
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        // Endpoints
        app.MapContractEndpoints();

        app.Run();
    }
}
```

Note: `InvalidOperationException` from domain throws (Activate/Suspend on wrong state) maps to 409 Conflict, which is more semantically correct than 500 for business rule violations.

- [ ] **Step 2: Verify API project compiles**

Run: `dotnet build src/Contracts/MidstreamHub.Contracts.Api/MidstreamHub.Contracts.Api.csproj`
Expected: Build succeeded

- [ ] **Step 3: Commit API layer**

```bash
git add src/Contracts/MidstreamHub.Contracts.Api/
git commit -m "feat(contracts): add API layer — Program.cs, endpoints, Autofac root module, NServiceBus"
```

---

## Chunk 5: Migrations + K8S + Integration Tests + Solution

### Task 22: Create Migrations project

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Migrations/MidstreamHub.Contracts.Migrations.csproj`
- Create: `src/Contracts/MidstreamHub.Contracts.Migrations/Migrations/M0001_CreateContractsSchema.cs`
- Delete: `src/Contracts/MidstreamHub.Contracts.Migrations/.gitkeep`

- [ ] **Step 1: Create the .csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <PackageReference Include="FluentMigrator" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Create migration**

```csharp
namespace MidstreamHub.Contracts.Migrations.Migrations;

using FluentMigrator;

[Migration(1)]
public class M0001_CreateContractsSchema : Migration
{
    public override void Up()
    {
        IfDatabase("SqlServer").Execute.Sql("IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'contracts') EXEC('CREATE SCHEMA contracts')");

        Create.Table("Counterparties").InSchema("contracts")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("Name").AsString(200).NotNullable()
            .WithColumn("ShortCode").AsString(20).NotNullable()
            .WithColumn("IsActive").AsBoolean().NotNullable().WithDefaultValue(true)
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_Counterparties_ShortCode")
            .OnTable("Counterparties").InSchema("contracts")
            .OnColumn("ShortCode").Unique();

        Create.Table("Products").InSchema("contracts")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("Code").AsString(20).NotNullable()
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("DefaultUnitOfMeasure").AsString(20).NotNullable()
            .WithColumn("ApiGravity").AsDecimal(18, 4).NotNullable()
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_Products_Code")
            .OnTable("Products").InSchema("contracts")
            .OnColumn("Code").Unique();

        Create.Table("Contracts").InSchema("contracts")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("ContractNumber").AsString(50).NotNullable()
            .WithColumn("CounterpartyId").AsGuid().NotNullable()
            .WithColumn("ProductCode").AsString(20).NotNullable()
            .WithColumn("ContractType").AsString(20).NotNullable()
            .WithColumn("EffectiveDate").AsDateTime2().NotNullable()
            .WithColumn("ExpirationDate").AsDateTime2().NotNullable()
            .WithColumn("MaxVolumeAmount").AsDecimal(18, 4).NotNullable()
            .WithColumn("MaxVolumeUnitOfMeasure").AsString(20).NotNullable()
            .WithColumn("Status").AsString(20).NotNullable()
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_Contracts_ContractNumber")
            .OnTable("Contracts").InSchema("contracts")
            .OnColumn("ContractNumber").Unique();

        Create.ForeignKey("FK_Contracts_Counterparties")
            .FromTable("Contracts").InSchema("contracts").ForeignColumn("CounterpartyId")
            .ToTable("Counterparties").InSchema("contracts").PrimaryColumn("Id");
    }

    public override void Down()
    {
        Delete.Table("Contracts").InSchema("contracts");
        Delete.Table("Products").InSchema("contracts");
        Delete.Table("Counterparties").InSchema("contracts");
        IfDatabase("SqlServer").Execute.Sql("DROP SCHEMA IF EXISTS contracts");
    }
}
```

- [ ] **Step 3: Delete .gitkeep**

```bash
rm src/Contracts/MidstreamHub.Contracts.Migrations/.gitkeep
```

---

### Task 23: Create Migrations Runner

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Migrations.Runner/MidstreamHub.Contracts.Migrations.Runner.csproj`
- Create: `src/Contracts/MidstreamHub.Contracts.Migrations.Runner/Program.cs`
- Delete: `src/Contracts/MidstreamHub.Contracts.Migrations.Runner/.gitkeep`

- [ ] **Step 1: Create the .csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="FluentMigrator.Runner" />
    <PackageReference Include="FluentMigrator.Runner.SqlServer" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Contracts.Migrations\MidstreamHub.Contracts.Migrations.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Create Program.cs**

```csharp
namespace MidstreamHub.Contracts.Migrations.Runner;

using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;

public class Program
{
    public static void Main(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Contracts")
            ?? throw new InvalidOperationException("ConnectionStrings__Contracts environment variable not set.");

        var serviceProvider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(MidstreamHub.Contracts.Migrations.Migrations.M0001_CreateContractsSchema).Assembly).For.Migrations())
            .AddLogging(lb => lb.AddFluentMigratorConsole())
            .BuildServiceProvider(false);

        using (var scope = serviceProvider.CreateScope())
        {
            var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            runner.MigrateUp();
        }
    }
}
```

- [ ] **Step 3: Delete .gitkeep**

```bash
rm src/Contracts/MidstreamHub.Contracts.Migrations.Runner/.gitkeep
```

- [ ] **Step 4: Verify migrations compile**

Run: `dotnet build src/Contracts/MidstreamHub.Contracts.Migrations.Runner/MidstreamHub.Contracts.Migrations.Runner.csproj`
Expected: Build succeeded

---

### Task 24: Create integration tests

**Files:**
- Create: `src/Contracts/MidstreamHub.Contracts.Tests/Integration/ContractsDbContextTests.cs`
- Create: `src/Contracts/MidstreamHub.Contracts.Tests/Integration/MigrationTests.cs`

- [ ] **Step 1: Create ContractsDbContextTests**

```csharp
namespace MidstreamHub.Contracts.Tests.Integration;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Contracts.Infrastructure.Persistence;
using MidstreamHub.Domain.Common.ValueObjects;
using NUnit.Framework;
using Testcontainers.MsSql;

[TestFixture]
[Category("Integration")]
public class ContractsDbContextTests
{
    private MsSqlContainer _sqlContainer = null!;
    private ContractsDbContext _dbContext = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _sqlContainer = new MsSqlBuilder()
            .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
            .Build();

        await _sqlContainer.StartAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _sqlContainer.DisposeAsync();
    }

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ContractsDbContext>()
            .UseSqlServer(_sqlContainer.GetConnectionString())
            .Options;

        _dbContext = new ContractsDbContext(options);
        _dbContext.Database.EnsureCreated();
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task CanSaveAndRetrieveContract()
    {
        var counterparty = new Counterparty(Guid.NewGuid(), "ACME Corp", "ACME", true);
        counterparty.CreatedAt = DateTime.UtcNow;
        counterparty.UpdatedAt = DateTime.UtcNow;
        _dbContext.Counterparties.Add(counterparty);
        await _dbContext.SaveChangesAsync();

        var volume = new Volume(1000m, new UnitOfMeasure("bbl", "Barrels", 1.0m));
        var contract = new Contract(
            Guid.NewGuid(),
            "CTR-2025-001",
            counterparty.Id,
            "C3",
            ContractType.Supply,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            volume);
        contract.CreatedAt = DateTime.UtcNow;
        contract.UpdatedAt = DateTime.UtcNow;

        _dbContext.Contracts.Add(contract);
        await _dbContext.SaveChangesAsync();

        // Detach and re-query
        _dbContext.ChangeTracker.Clear();

        var retrieved = await _dbContext.Contracts.FindAsync(contract.Id);

        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved!.ContractNumber, Is.EqualTo("CTR-2025-001"));
        Assert.That(retrieved.ProductCode, Is.EqualTo("C3"));
        Assert.That(retrieved.Status, Is.EqualTo(ContractStatus.Draft));
        Assert.That(retrieved.MaxVolume.Amount, Is.EqualTo(1000m));
    }
}
```

- [ ] **Step 2: Create MigrationTests**

```csharp
namespace MidstreamHub.Contracts.Tests.Integration;

using FluentMigrator.Runner;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using MidstreamHub.Contracts.Migrations.Migrations;
using NUnit.Framework;
using Testcontainers.MsSql;

[TestFixture]
[Category("Integration")]
public class MigrationTests
{
    private MsSqlContainer _sqlContainer = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _sqlContainer = new MsSqlBuilder()
            .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
            .Build();

        await _sqlContainer.StartAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _sqlContainer.DisposeAsync();
    }

    [Test]
    public void MigrationsApplyCleanly()
    {
        var connectionString = _sqlContainer.GetConnectionString();

        var serviceProvider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(M0001_CreateContractsSchema).Assembly).For.Migrations())
            .AddLogging(lb => lb.AddFluentMigratorConsole())
            .BuildServiceProvider(false);

        using var scope = serviceProvider.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

        Assert.DoesNotThrow(() => runner.MigrateUp());

        // Verify tables exist
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        AssertTableExists(connection, "contracts", "Contracts");
        AssertTableExists(connection, "contracts", "Counterparties");
        AssertTableExists(connection, "contracts", "Products");
    }

    private static void AssertTableExists(SqlConnection connection, string schema, string table)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{schema}' AND TABLE_NAME = '{table}'";
        var count = (int)cmd.ExecuteScalar()!;
        Assert.That(count, Is.EqualTo(1), $"Table {schema}.{table} should exist");
    }
}
```

---

### Task 25: Add all projects to the solution

- [ ] **Step 1: Add all Contracts projects to the solution**

```bash
cd src
dotnet sln MidstreamHub.sln add \
    Contracts/MidstreamHub.Contracts.Domain/MidstreamHub.Contracts.Domain.csproj \
    Contracts/MidstreamHub.Contracts.Application/MidstreamHub.Contracts.Application.csproj \
    Contracts/MidstreamHub.Contracts.Infrastructure/MidstreamHub.Contracts.Infrastructure.csproj \
    Contracts/MidstreamHub.Contracts.Api/MidstreamHub.Contracts.Api.csproj \
    Contracts/MidstreamHub.Contracts.Migrations/MidstreamHub.Contracts.Migrations.csproj \
    Contracts/MidstreamHub.Contracts.Migrations.Runner/MidstreamHub.Contracts.Migrations.Runner.csproj \
    Contracts/MidstreamHub.Contracts.Tests/MidstreamHub.Contracts.Tests.csproj
```

Note: On Windows use `\` line continuation or put them all on one line. Solution folders can be organized later.

- [ ] **Step 2: Verify full solution builds**

Run: `dotnet build src/MidstreamHub.sln`
Expected: Build succeeded with 0 errors

---

### Task 26: Create K8S manifests

**Files:**
- Create: `k8s/services/contracts-api.yaml`
- Create: `k8s/migrations/contracts-migrations.yaml`

- [ ] **Step 1: Create contracts-api.yaml**

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: contracts-api
  namespace: midstreamhub
spec:
  replicas: 1
  selector:
    matchLabels:
      app: contracts-api
  template:
    metadata:
      labels:
        app: contracts-api
    spec:
      containers:
        - name: contracts-api
          image: midstreamhub/contracts-api
          command: ["dotnet", "MidstreamHub.Contracts.Api.dll"]
          ports:
            - containerPort: 8080
          env:
            - name: ConnectionStrings__Contracts
              value: "Server=$(SqlServer__Host),$(SqlServer__Port);Database=MidstreamHub;User Id=sa;Password=MidstreamHub_Dev123!;TrustServerCertificate=true"
          envFrom:
            - configMapRef:
                name: midstreamhub-config
---
apiVersion: v1
kind: Service
metadata:
  name: contracts-api
  namespace: midstreamhub
spec:
  selector:
    app: contracts-api
  ports:
    - port: 5001
      targetPort: 8080
```

Note: The container listens on 8080 (Dockerfile default `ASPNETCORE_URLS=http://+:8080`). The K8S Service maps external port 5001 → container targetPort 8080. Tilt port-forwards `5001:5001` to the Service. This standard pattern means every API container listens on the same port; unique ports exist only at the Service/ingress layer.

- [ ] **Step 2: Create contracts-migrations.yaml**

```yaml
apiVersion: batch/v1
kind: Job
metadata:
  name: contracts-migrations
  namespace: midstreamhub
spec:
  backoffLimit: 3
  template:
    spec:
      restartPolicy: Never
      containers:
        - name: migration
          image: midstreamhub/contracts-migrations
          command: ["dotnet", "MidstreamHub.Contracts.Migrations.Runner.dll"]
          env:
            - name: ConnectionStrings__Contracts
              value: "Server=$(SqlServer__Host),$(SqlServer__Port);Database=MidstreamHub;User Id=sa;Password=MidstreamHub_Dev123!;TrustServerCertificate=true"
          envFrom:
            - configMapRef:
                name: midstreamhub-config
```

- [ ] **Step 3: Remove .gitkeep placeholders**

```bash
rm k8s/services/.gitkeep k8s/migrations/.gitkeep
```

---

### Task 27: Run unit tests

- [ ] **Step 1: Run unit tests**

Run: `dotnet test src/Contracts/MidstreamHub.Contracts.Tests/MidstreamHub.Contracts.Tests.csproj --filter "Category=Unit" -v normal`
Expected: All tests pass

---

### Task 28: Final verification + commit

- [ ] **Step 1: Verify full solution builds clean**

Run: `dotnet build src/MidstreamHub.sln`
Expected: Build succeeded with 0 errors, 0 warnings (TreatWarningsAsErrors is on)

- [ ] **Step 2: Run all unit tests**

Run: `dotnet test src/MidstreamHub.sln --filter "Category=Unit" -v normal`
Expected: All unit tests pass

- [ ] **Step 3: Commit everything**

```bash
git add src/Contracts/ k8s/services/contracts-api.yaml k8s/migrations/contracts-migrations.yaml src/MidstreamHub.sln
git commit -m "feat: implement Contracts service (reference implementation)"
```

---

## Implementation Notes

### Port configuration
Every API container listens on 8080 (from `Dockerfile.api`'s `ASPNETCORE_URLS=http://+:8080`). Port differentiation happens at the K8S Service layer:
- K8S Service: port 5001 → targetPort 8080
- Tilt port_forwards: `5001:5001` (host → Service)
- nginx ingress: → contracts-api:5001 (Service port)
This avoids hardcoding unique ports into each service's application config.

### RegisterMediatR
The MediatR + Autofac integration has changed across versions. If `builder.RegisterMediatR(MediatRServiceConfiguration.Default, assembly)` doesn't compile, use:
```csharp
builder.RegisterMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
```

### EF Core Volume mapping
Volume is mapped as an owned type with nested owned UnitOfMeasure. Only `UnitOfMeasure.Code` is persisted; `Name` and `ConversionFactorToBbl` are ignored. When reading back from DB, the UnitOfMeasure will be reconstituted with only the Code populated — the Name and ConversionFactor will be empty/default. This is acceptable since the owning SOR stores these as simple persistence columns; full UnitOfMeasure data lives in reference data.

### StyleCop compliance
All code in this plan follows the project's StyleCop rules:
- No `this.` prefix (SX1101)
- Private fields prefixed with `_` (SX1309)
- Using directives inside namespace declarations
- Trailing comma in last element of initializers/enums
