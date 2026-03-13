# Accounting Service & Saga Completion Implementation Plan

> **For agentic workers:** REQUIRED: Use superpowers:subagent-driven-development (if subagents available) or superpowers:executing-plans to implement this plan. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the Accounting service, complete the NominationFulfillmentSaga (steps 3-6), and deliver the Accounting UI with Dashboard final update.

**Architecture:** Four-layer CLEAN service (Api → Application → Domain → Infrastructure) with NServiceBus message handlers, Fluent Migrator schema migrations, and a React page following the established Movements pattern. The saga orchestrates reconciliation via commands to the Accounting service, publishing events back to close the pipeline loop.

**Tech Stack:** .NET 10, NServiceBus 9, EF Core 10, Fluent Migrator 6, Autofac, MediatR, React 19, TypeScript, CSS Modules, Axios

**Spec:** `docs/superpowers/specs/2026-03-12-accounting-service-design.md`

---

## Chunk 1: Shared Messages & Domain Layer

### Task 1: Update Shared Message Contracts

**Files:**
- Modify: `src/Shared/MidstreamHub.Contracts.Messages/Events/VolumesReconciled.cs`
- Modify: `src/Shared/MidstreamHub.Contracts.Messages/Events/VarianceThresholdExceeded.cs`
- Create: `src/Shared/MidstreamHub.Contracts.Messages/Events/NominationCompleted.cs`

- [ ] **Step 1: Add VariancePercent to VolumesReconciled**

```csharp
// src/Shared/MidstreamHub.Contracts.Messages/Events/VolumesReconciled.cs
namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class VolumesReconciled : IEvent
{
    public Guid BalancePeriodId { get; set; }

    public Guid NominationId { get; set; }

    public decimal Variance { get; set; }

    public decimal VariancePercent { get; set; }
}
```

- [ ] **Step 2: Add VariancePercent to VarianceThresholdExceeded**

```csharp
// src/Shared/MidstreamHub.Contracts.Messages/Events/VarianceThresholdExceeded.cs
namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class VarianceThresholdExceeded : IEvent
{
    public Guid BalancePeriodId { get; set; }

    public Guid NominationId { get; set; }

    public decimal Variance { get; set; }

    public decimal ThresholdPercent { get; set; }

    public decimal VariancePercent { get; set; }
}
```

- [ ] **Step 3: Create NominationCompleted event**

```csharp
// src/Shared/MidstreamHub.Contracts.Messages/Events/NominationCompleted.cs
namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class NominationCompleted : IEvent
{
    public Guid NominationId { get; set; }

    public DateTime CompletedDate { get; set; }
}
```

- [ ] **Step 4: Verify shared messages compile**

Run: `dotnet build src/Shared/MidstreamHub.Contracts.Messages/MidstreamHub.Contracts.Messages.csproj`
Expected: Build succeeded

- [ ] **Step 5: Commit**

```bash
git add src/Shared/MidstreamHub.Contracts.Messages/Events/VolumesReconciled.cs src/Shared/MidstreamHub.Contracts.Messages/Events/VarianceThresholdExceeded.cs src/Shared/MidstreamHub.Contracts.Messages/Events/NominationCompleted.cs
git commit -m "feat: update shared messages — add VariancePercent, NominationCompleted event"
```

---

### Task 2: Create Accounting Domain Layer

**Files:**
- Create: `src/Accounting/MidstreamHub.Accounting.Domain/MidstreamHub.Accounting.Domain.csproj`
- Create: `src/Accounting/MidstreamHub.Accounting.Domain/Enums/BalancePeriodStatus.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Domain/Entities/BalancePeriod.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Domain/Repositories/IBalancePeriodRepository.cs`

- [ ] **Step 1: Create Domain .csproj**

```xml
<!-- src/Accounting/MidstreamHub.Accounting.Domain/MidstreamHub.Accounting.Domain.csproj -->
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <ProjectReference Include="..\..\Shared\MidstreamHub.Domain.Common\MidstreamHub.Domain.Common.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Create BalancePeriodStatus enum**

```csharp
// src/Accounting/MidstreamHub.Accounting.Domain/Enums/BalancePeriodStatus.cs
namespace MidstreamHub.Accounting.Domain.Enums;

public enum BalancePeriodStatus
{
    Pending,
    Reconciled,
    AdjustmentRequired,
    Adjusted,
}
```

- [ ] **Step 3: Create BalancePeriod aggregate**

```csharp
// src/Accounting/MidstreamHub.Accounting.Domain/Entities/BalancePeriod.cs
namespace MidstreamHub.Accounting.Domain.Entities;

using MidstreamHub.Accounting.Domain.Enums;
using MidstreamHub.Domain.Common;

public class BalancePeriod : AggregateRoot<Guid>
{
    public BalancePeriod(
        Guid id,
        DateTime periodStart,
        DateTime periodEnd,
        Guid nominationId,
        Guid movementId,
        decimal plannedVolumeAmount,
        decimal actualVolumeAmount,
        string unitOfMeasure)
    {
        Id = id;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        NominationId = nominationId;
        MovementId = movementId;
        PlannedVolumeAmount = plannedVolumeAmount;
        ActualVolumeAmount = actualVolumeAmount;
        UnitOfMeasure = unitOfMeasure;
        Variance = actualVolumeAmount - plannedVolumeAmount;
        VariancePercent = plannedVolumeAmount == 0 ? 0 : (actualVolumeAmount - plannedVolumeAmount) / plannedVolumeAmount * 100;
        Status = BalancePeriodStatus.Pending;
    }

    private BalancePeriod()
    {
    }

    public DateTime PeriodStart { get; private set; }

    public DateTime PeriodEnd { get; private set; }

    public Guid NominationId { get; private set; }

    public Guid MovementId { get; private set; }

    public decimal PlannedVolumeAmount { get; private set; }

    public decimal ActualVolumeAmount { get; private set; }

    public string UnitOfMeasure { get; private set; } = string.Empty;

    public decimal Variance { get; private set; }

    public decimal VariancePercent { get; private set; }

    public BalancePeriodStatus Status { get; private set; }

    public decimal? AdjustmentVolumeAmount { get; private set; }

    public string? AdjustmentReason { get; private set; }

    public void Reconcile(decimal thresholdPercent)
    {
        if (Status != BalancePeriodStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Cannot reconcile balance period with status '{Status}'. Only Pending balance periods can be reconciled.");
        }

        Status = Math.Abs(VariancePercent) <= thresholdPercent
            ? BalancePeriodStatus.Reconciled
            : BalancePeriodStatus.AdjustmentRequired;
    }

    public void ApplyAdjustment(decimal volume, string reason)
    {
        if (Status != BalancePeriodStatus.AdjustmentRequired)
        {
            throw new InvalidOperationException(
                $"Cannot apply adjustment with status '{Status}'. Only AdjustmentRequired balance periods can be adjusted.");
        }

        AdjustmentVolumeAmount = volume;
        AdjustmentReason = reason;
        Status = BalancePeriodStatus.Adjusted;
    }
}
```

- [ ] **Step 4: Create IBalancePeriodRepository**

```csharp
// src/Accounting/MidstreamHub.Accounting.Domain/Repositories/IBalancePeriodRepository.cs
namespace MidstreamHub.Accounting.Domain.Repositories;

using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Domain.Common;

public interface IBalancePeriodRepository : IRepository<BalancePeriod>
{
    Task<List<BalancePeriod>> GetListAsync(CancellationToken cancellationToken = default);
}
```

- [ ] **Step 5: Verify domain compiles**

Run: `dotnet build src/Accounting/MidstreamHub.Accounting.Domain/MidstreamHub.Accounting.Domain.csproj`
Expected: Build succeeded

- [ ] **Step 6: Commit**

```bash
git add src/Accounting/MidstreamHub.Accounting.Domain/
git commit -m "feat: add Accounting domain layer — BalancePeriod aggregate, status enum, repository interface"
```

---

### Task 3: BalancePeriod Domain Tests

**Files:**
- Modify: `src/Directory.Packages.props`
- Create: `src/Accounting/MidstreamHub.Accounting.Tests/MidstreamHub.Accounting.Tests.csproj`
- Create: `src/Accounting/MidstreamHub.Accounting.Tests/Unit/Domain/BalancePeriodTests.cs`

- [ ] **Step 1a: Add NSubstitute to central package management**

Add to `src/Directory.Packages.props` in the Testing section (after the Testcontainers entries):

```xml
    <PackageVersion Include="NSubstitute" Version="5.3.0" />
```

- [ ] **Step 1b: Create Tests .csproj**

```xml
<!-- src/Accounting/MidstreamHub.Accounting.Tests/MidstreamHub.Accounting.Tests.csproj -->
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
    <PackageReference Include="Microsoft.Data.SqlClient" />
    <PackageReference Include="NServiceBus.Testing" />
    <PackageReference Include="NSubstitute" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Accounting.Api\MidstreamHub.Accounting.Api.csproj" />
    <ProjectReference Include="..\MidstreamHub.Accounting.Migrations\MidstreamHub.Accounting.Migrations.csproj" />
  </ItemGroup>

</Project>
```

Note: This csproj references Api and Migrations which don't exist yet. Create the test file now but defer compilation until Task 8 (Api csproj) and Task 6 (Migrations csproj) are done. The tests themselves only need the Domain layer, which exists.

- [ ] **Step 2: Write BalancePeriod domain tests**

```csharp
// src/Accounting/MidstreamHub.Accounting.Tests/Unit/Domain/BalancePeriodTests.cs
namespace MidstreamHub.Accounting.Tests.Unit.Domain;

using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Enums;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class BalancePeriodTests
{
    [Test]
    public void Constructor_SetsStatusToPending()
    {
        var bp = CreateBalancePeriod(1000m, 1000m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Pending));
    }

    [Test]
    public void Constructor_CalculatesVariance()
    {
        var bp = CreateBalancePeriod(1000m, 980m);

        Assert.That(bp.Variance, Is.EqualTo(-20m));
    }

    [Test]
    public void Constructor_CalculatesVariancePercent()
    {
        var bp = CreateBalancePeriod(1000m, 980m);

        Assert.That(bp.VariancePercent, Is.EqualTo(-2.0m));
    }

    [Test]
    public void Constructor_ZeroPlannedVolume_VariancePercentIsZero()
    {
        var bp = CreateBalancePeriod(0m, 100m);

        Assert.That(bp.VariancePercent, Is.EqualTo(0m));
    }

    [Test]
    public void Reconcile_WithinThreshold_SetsStatusToReconciled()
    {
        var bp = CreateBalancePeriod(1000m, 990m);

        bp.Reconcile(2.0m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Reconciled));
    }

    [Test]
    public void Reconcile_ExceedsThreshold_SetsStatusToAdjustmentRequired()
    {
        var bp = CreateBalancePeriod(1000m, 950m);

        bp.Reconcile(2.0m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.AdjustmentRequired));
    }

    [Test]
    public void Reconcile_AtExactThreshold_SetsStatusToReconciled()
    {
        var bp = CreateBalancePeriod(1000m, 980m);

        bp.Reconcile(2.0m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Reconciled));
    }

    [Test]
    public void Reconcile_NegativeVarianceWithinThreshold_SetsReconciled()
    {
        var bp = CreateBalancePeriod(1000m, 1010m);

        bp.Reconcile(2.0m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Reconciled));
    }

    [Test]
    public void Reconcile_FromReconciled_ThrowsInvalidOperationException()
    {
        var bp = CreateBalancePeriod(1000m, 1000m);
        bp.Reconcile(2.0m);

        Assert.Throws<InvalidOperationException>(() => bp.Reconcile(2.0m));
    }

    [Test]
    public void ApplyAdjustment_FromAdjustmentRequired_SetsStatusToAdjusted()
    {
        var bp = CreateBalancePeriod(1000m, 900m);
        bp.Reconcile(2.0m);

        bp.ApplyAdjustment(100m, "Auto-correction");

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Adjusted));
        Assert.That(bp.AdjustmentVolumeAmount, Is.EqualTo(100m));
        Assert.That(bp.AdjustmentReason, Is.EqualTo("Auto-correction"));
    }

    [Test]
    public void ApplyAdjustment_FromPending_ThrowsInvalidOperationException()
    {
        var bp = CreateBalancePeriod(1000m, 900m);

        Assert.Throws<InvalidOperationException>(() => bp.ApplyAdjustment(100m, "reason"));
    }

    [Test]
    public void ApplyAdjustment_FromReconciled_ThrowsInvalidOperationException()
    {
        var bp = CreateBalancePeriod(1000m, 1000m);
        bp.Reconcile(2.0m);

        Assert.Throws<InvalidOperationException>(() => bp.ApplyAdjustment(0m, "reason"));
    }

    private static BalancePeriod CreateBalancePeriod(decimal planned, decimal actual)
    {
        return new BalancePeriod(
            Guid.NewGuid(),
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow,
            Guid.NewGuid(),
            Guid.NewGuid(),
            planned,
            actual,
            "bbl");
    }
}
```

- [ ] **Step 3: Commit tests** (will compile after Task 8)

```bash
git add src/Accounting/MidstreamHub.Accounting.Tests/
git commit -m "test: add BalancePeriod domain tests — constructor, reconciliation, adjustment"
```

---

### Task 4: Accounting Application Layer

**Files:**
- Create: `src/Accounting/MidstreamHub.Accounting.Application/MidstreamHub.Accounting.Application.csproj`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/AccountingApplicationModule.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/DTOs/BalancePeriodDto.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/DTOs/NominationInfoDto.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/Services/INominationsApiClient.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/Queries/GetBalancePeriods/GetBalancePeriodsQuery.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/Queries/GetBalancePeriods/GetBalancePeriodsQueryHandler.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/Queries/GetBalancePeriodById/GetBalancePeriodByIdQuery.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/Queries/GetBalancePeriodById/GetBalancePeriodByIdQueryHandler.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/Handlers/HandleReconcileVolumesHandler.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Application/Handlers/HandleInitiateBalanceAdjustmentHandler.cs`

- [ ] **Step 1: Create Application .csproj**

```xml
<!-- src/Accounting/MidstreamHub.Accounting.Application/MidstreamHub.Accounting.Application.csproj -->
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <PackageReference Include="Autofac.Extensions.DependencyInjection" />
    <PackageReference Include="FluentValidation" />
    <PackageReference Include="MediatR" />
    <PackageReference Include="MediatR.Extensions.Autofac.DependencyInjection" />
    <PackageReference Include="NServiceBus" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Accounting.Domain\MidstreamHub.Accounting.Domain.csproj" />
    <ProjectReference Include="..\..\Shared\MidstreamHub.Infrastructure.Common\MidstreamHub.Infrastructure.Common.csproj" />
    <ProjectReference Include="..\..\Shared\MidstreamHub.Contracts.Messages\MidstreamHub.Contracts.Messages.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Create AccountingApplicationModule**

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/AccountingApplicationModule.cs
namespace MidstreamHub.Accounting.Application;

using Autofac;
using FluentValidation;
using MediatR;
using MediatR.Extensions.Autofac.DependencyInjection;
using MediatR.Extensions.Autofac.DependencyInjection.Builder;
using MidstreamHub.Infrastructure.Common;

public class AccountingApplicationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        var assembly = typeof(AccountingApplicationModule).Assembly;
        var configuration = MediatRConfigurationBuilder
            .Create(assembly)
            .WithAllOpenGenericHandlerTypesRegistered()
            .Build();
        builder.RegisterMediatR(configuration);

        builder.RegisterAssemblyTypes(ThisAssembly)
            .AsClosedTypesOf(typeof(IValidator<>))
            .AsImplementedInterfaces();

        builder.RegisterGeneric(typeof(FluentValidationBehavior<,>))
            .As(typeof(IPipelineBehavior<,>));
    }
}
```

- [ ] **Step 3: Create DTOs**

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/DTOs/BalancePeriodDto.cs
namespace MidstreamHub.Accounting.Application.DTOs;

public class BalancePeriodDto
{
    public Guid Id { get; set; }

    public Guid NominationId { get; set; }

    public string NominationNumber { get; set; } = string.Empty;

    public Guid MovementId { get; set; }

    public DateTime PeriodStart { get; set; }

    public DateTime PeriodEnd { get; set; }

    public decimal PlannedVolumeAmount { get; set; }

    public decimal ActualVolumeAmount { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public decimal Variance { get; set; }

    public decimal VariancePercent { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal? AdjustmentVolumeAmount { get; set; }

    public string? AdjustmentReason { get; set; }
}
```

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/DTOs/NominationInfoDto.cs
namespace MidstreamHub.Accounting.Application.DTOs;

public class NominationInfoDto
{
    public Guid Id { get; set; }

    public string NominationNumber { get; set; } = string.Empty;
}
```

- [ ] **Step 4: Create INominationsApiClient**

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/Services/INominationsApiClient.cs
namespace MidstreamHub.Accounting.Application.Services;

using MidstreamHub.Accounting.Application.DTOs;

public interface INominationsApiClient
{
    Task<NominationInfoDto?> GetNominationByIdAsync(Guid nominationId, CancellationToken cancellationToken = default);
}
```

- [ ] **Step 5: Create query classes**

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/Queries/GetBalancePeriods/GetBalancePeriodsQuery.cs
namespace MidstreamHub.Accounting.Application.Queries.GetBalancePeriods;

using MediatR;
using MidstreamHub.Accounting.Application.DTOs;

public class GetBalancePeriodsQuery : IRequest<List<BalancePeriodDto>>
{
}
```

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/Queries/GetBalancePeriods/GetBalancePeriodsQueryHandler.cs
namespace MidstreamHub.Accounting.Application.Queries.GetBalancePeriods;

using MediatR;
using MidstreamHub.Accounting.Application.DTOs;
using MidstreamHub.Accounting.Application.Services;
using MidstreamHub.Accounting.Domain.Repositories;

public class GetBalancePeriodsQueryHandler : IRequestHandler<GetBalancePeriodsQuery, List<BalancePeriodDto>>
{
    private readonly IBalancePeriodRepository _repository;
    private readonly INominationsApiClient _nominationsApiClient;

    public GetBalancePeriodsQueryHandler(IBalancePeriodRepository repository, INominationsApiClient nominationsApiClient)
    {
        _repository = repository;
        _nominationsApiClient = nominationsApiClient;
    }

    public async Task<List<BalancePeriodDto>> Handle(GetBalancePeriodsQuery request, CancellationToken cancellationToken)
    {
        var balancePeriods = await _repository.GetListAsync(cancellationToken);
        var dtos = new List<BalancePeriodDto>();

        foreach (var bp in balancePeriods)
        {
            var nomination = await _nominationsApiClient.GetNominationByIdAsync(bp.NominationId, cancellationToken);

            dtos.Add(new BalancePeriodDto
            {
                Id = bp.Id,
                NominationId = bp.NominationId,
                NominationNumber = nomination?.NominationNumber ?? "Unknown",
                MovementId = bp.MovementId,
                PeriodStart = bp.PeriodStart,
                PeriodEnd = bp.PeriodEnd,
                PlannedVolumeAmount = bp.PlannedVolumeAmount,
                ActualVolumeAmount = bp.ActualVolumeAmount,
                UnitOfMeasure = bp.UnitOfMeasure,
                Variance = bp.Variance,
                VariancePercent = bp.VariancePercent,
                Status = bp.Status.ToString(),
                AdjustmentVolumeAmount = bp.AdjustmentVolumeAmount,
                AdjustmentReason = bp.AdjustmentReason,
            });
        }

        return dtos;
    }
}
```

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/Queries/GetBalancePeriodById/GetBalancePeriodByIdQuery.cs
namespace MidstreamHub.Accounting.Application.Queries.GetBalancePeriodById;

using MediatR;
using MidstreamHub.Accounting.Application.DTOs;

public class GetBalancePeriodByIdQuery : IRequest<BalancePeriodDto?>
{
    public Guid Id { get; set; }
}
```

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/Queries/GetBalancePeriodById/GetBalancePeriodByIdQueryHandler.cs
namespace MidstreamHub.Accounting.Application.Queries.GetBalancePeriodById;

using MediatR;
using MidstreamHub.Accounting.Application.DTOs;
using MidstreamHub.Accounting.Application.Services;
using MidstreamHub.Accounting.Domain.Repositories;

public class GetBalancePeriodByIdQueryHandler : IRequestHandler<GetBalancePeriodByIdQuery, BalancePeriodDto?>
{
    private readonly IBalancePeriodRepository _repository;
    private readonly INominationsApiClient _nominationsApiClient;

    public GetBalancePeriodByIdQueryHandler(IBalancePeriodRepository repository, INominationsApiClient nominationsApiClient)
    {
        _repository = repository;
        _nominationsApiClient = nominationsApiClient;
    }

    public async Task<BalancePeriodDto?> Handle(GetBalancePeriodByIdQuery request, CancellationToken cancellationToken)
    {
        var bp = await _repository.GetByIdAsync(request.Id, cancellationToken);

        if (bp is null)
        {
            return null;
        }

        var nomination = await _nominationsApiClient.GetNominationByIdAsync(bp.NominationId, cancellationToken);

        return new BalancePeriodDto
        {
            Id = bp.Id,
            NominationId = bp.NominationId,
            NominationNumber = nomination?.NominationNumber ?? "Unknown",
            MovementId = bp.MovementId,
            PeriodStart = bp.PeriodStart,
            PeriodEnd = bp.PeriodEnd,
            PlannedVolumeAmount = bp.PlannedVolumeAmount,
            ActualVolumeAmount = bp.ActualVolumeAmount,
            UnitOfMeasure = bp.UnitOfMeasure,
            Variance = bp.Variance,
            VariancePercent = bp.VariancePercent,
            Status = bp.Status.ToString(),
            AdjustmentVolumeAmount = bp.AdjustmentVolumeAmount,
            AdjustmentReason = bp.AdjustmentReason,
        };
    }
}
```

- [ ] **Step 6: Create NServiceBus handlers**

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/Handlers/HandleReconcileVolumesHandler.cs
namespace MidstreamHub.Accounting.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Enums;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus;

public class HandleReconcileVolumesHandler : IHandleMessages<ReconcileVolumes>
{
    private readonly IBalancePeriodRepository _repository;
    private readonly ILogger<HandleReconcileVolumesHandler> _logger;

    public HandleReconcileVolumesHandler(IBalancePeriodRepository repository, ILogger<HandleReconcileVolumesHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(ReconcileVolumes message, IMessageHandlerContext context)
    {
        var balancePeriod = new BalancePeriod(
            Guid.NewGuid(),
            message.PeriodStart,
            message.PeriodEnd,
            message.NominationId,
            message.MovementId,
            message.PlannedVolume,
            message.ActualVolume,
            message.UnitOfMeasure);

        balancePeriod.Reconcile(2.0m);

        await _repository.AddAsync(balancePeriod, context.CancellationToken);

        _logger.LogInformation(
            "Reconciliation for Movement {MovementId}: variance {VariancePercent}%",
            message.MovementId,
            balancePeriod.VariancePercent);

        if (balancePeriod.Status == BalancePeriodStatus.Reconciled)
        {
            await context.Publish(new VolumesReconciled
            {
                BalancePeriodId = balancePeriod.Id,
                NominationId = message.NominationId,
                Variance = balancePeriod.Variance,
                VariancePercent = balancePeriod.VariancePercent,
            });
        }
        else
        {
            await context.Publish(new VarianceThresholdExceeded
            {
                BalancePeriodId = balancePeriod.Id,
                NominationId = message.NominationId,
                Variance = balancePeriod.Variance,
                ThresholdPercent = 2.0m,
                VariancePercent = balancePeriod.VariancePercent,
            });
        }
    }
}
```

```csharp
// src/Accounting/MidstreamHub.Accounting.Application/Handlers/HandleInitiateBalanceAdjustmentHandler.cs
namespace MidstreamHub.Accounting.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus;

public class HandleInitiateBalanceAdjustmentHandler : IHandleMessages<InitiateBalanceAdjustment>
{
    private readonly IBalancePeriodRepository _repository;
    private readonly ILogger<HandleInitiateBalanceAdjustmentHandler> _logger;

    public HandleInitiateBalanceAdjustmentHandler(IBalancePeriodRepository repository, ILogger<HandleInitiateBalanceAdjustmentHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(InitiateBalanceAdjustment message, IMessageHandlerContext context)
    {
        var balancePeriod = await _repository.GetByIdAsync(message.BalancePeriodId, context.CancellationToken)
            ?? throw new KeyNotFoundException($"BalancePeriod with id '{message.BalancePeriodId}' was not found.");

        balancePeriod.ApplyAdjustment(message.VarianceVolume, message.Reason);

        await _repository.UpdateAsync(balancePeriod, context.CancellationToken);

        _logger.LogInformation(
            "Balance adjustment applied: {AdjustmentVolume} {UnitOfMeasure}, reason: {Reason}",
            message.VarianceVolume,
            message.UnitOfMeasure,
            message.Reason);

        await context.Publish(new BalanceAdjustmentCompleted
        {
            BalancePeriodId = balancePeriod.Id,
            NominationId = balancePeriod.NominationId,
            AdjustmentVolume = message.VarianceVolume,
        });
    }
}
```

- [ ] **Step 7: Verify application layer compiles**

Run: `dotnet build src/Accounting/MidstreamHub.Accounting.Application/MidstreamHub.Accounting.Application.csproj`
Expected: Build succeeded

- [ ] **Step 8: Commit**

```bash
git add src/Accounting/MidstreamHub.Accounting.Application/
git commit -m "feat: add Accounting application layer — queries, NServiceBus handlers, DTOs"
```

---

### Task 5: Accounting Infrastructure Layer

**Files:**
- Create: `src/Accounting/MidstreamHub.Accounting.Infrastructure/MidstreamHub.Accounting.Infrastructure.csproj`
- Create: `src/Accounting/MidstreamHub.Accounting.Infrastructure/AccountingInfrastructureModule.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Infrastructure/Persistence/AccountingDbContext.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Infrastructure/Persistence/Configurations/BalancePeriodConfiguration.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Infrastructure/Repositories/BalancePeriodRepository.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Infrastructure/HttpClients/NominationsApiClient.cs`

- [ ] **Step 1: Create Infrastructure .csproj**

```xml
<!-- src/Accounting/MidstreamHub.Accounting.Infrastructure/MidstreamHub.Accounting.Infrastructure.csproj -->
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <PackageReference Include="Autofac.Extensions.DependencyInjection" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Accounting.Application\MidstreamHub.Accounting.Application.csproj" />
    <ProjectReference Include="..\MidstreamHub.Accounting.Domain\MidstreamHub.Accounting.Domain.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Create AccountingDbContext**

```csharp
// src/Accounting/MidstreamHub.Accounting.Infrastructure/Persistence/AccountingDbContext.cs
namespace MidstreamHub.Accounting.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Accounting.Domain.Entities;

public class AccountingDbContext : DbContext
{
    public AccountingDbContext(DbContextOptions<AccountingDbContext> options)
        : base(options)
    {
    }

    public DbSet<BalancePeriod> BalancePeriods => Set<BalancePeriod>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("accounting");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccountingDbContext).Assembly);
    }
}
```

- [ ] **Step 3: Create BalancePeriodConfiguration**

```csharp
// src/Accounting/MidstreamHub.Accounting.Infrastructure/Persistence/Configurations/BalancePeriodConfiguration.cs
namespace MidstreamHub.Accounting.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Enums;

public class BalancePeriodConfiguration : IEntityTypeConfiguration<BalancePeriod>
{
    public void Configure(EntityTypeBuilder<BalancePeriod> builder)
    {
        builder.ToTable("BalancePeriods");

        builder.HasKey(bp => bp.Id);

        builder.Property(bp => bp.PeriodStart).IsRequired();
        builder.Property(bp => bp.PeriodEnd).IsRequired();
        builder.Property(bp => bp.NominationId).IsRequired();
        builder.Property(bp => bp.MovementId).IsRequired();
        builder.Property(bp => bp.PlannedVolumeAmount).HasPrecision(18, 4).IsRequired();
        builder.Property(bp => bp.ActualVolumeAmount).HasPrecision(18, 4).IsRequired();
        builder.Property(bp => bp.UnitOfMeasure).HasMaxLength(20).IsRequired();
        builder.Property(bp => bp.Variance).HasPrecision(18, 4).IsRequired();
        builder.Property(bp => bp.VariancePercent).HasPrecision(18, 4).IsRequired();
        builder.Property(bp => bp.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(bp => bp.AdjustmentVolumeAmount).HasPrecision(18, 4);
        builder.Property(bp => bp.AdjustmentReason).HasMaxLength(500);

        builder.HasIndex(bp => bp.NominationId);
        builder.HasIndex(bp => bp.MovementId);
    }
}
```

- [ ] **Step 4: Create BalancePeriodRepository**

```csharp
// src/Accounting/MidstreamHub.Accounting.Infrastructure/Repositories/BalancePeriodRepository.cs
namespace MidstreamHub.Accounting.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Accounting.Infrastructure.Persistence;

public class BalancePeriodRepository : IBalancePeriodRepository
{
    private readonly AccountingDbContext _dbContext;

    public BalancePeriodRepository(AccountingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<BalancePeriod?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.BalancePeriods.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task AddAsync(BalancePeriod entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.BalancePeriods.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(BalancePeriod entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbContext.BalancePeriods.Update(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(BalancePeriod entity, CancellationToken cancellationToken = default)
    {
        _dbContext.BalancePeriods.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<BalancePeriod>> GetListAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.BalancePeriods.ToListAsync(cancellationToken);
    }
}
```

- [ ] **Step 5: Create NominationsApiClient**

```csharp
// src/Accounting/MidstreamHub.Accounting.Infrastructure/HttpClients/NominationsApiClient.cs
namespace MidstreamHub.Accounting.Infrastructure.HttpClients;

using System.Net.Http.Json;
using MidstreamHub.Accounting.Application.DTOs;
using MidstreamHub.Accounting.Application.Services;

public class NominationsApiClient : INominationsApiClient
{
    private readonly HttpClient _httpClient;

    public NominationsApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<NominationInfoDto?> GetNominationByIdAsync(Guid nominationId, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync($"/api/nominations/{nominationId}", cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<NominationInfoDto>(cancellationToken);
    }
}
```

- [ ] **Step 6: Create AccountingInfrastructureModule**

```csharp
// src/Accounting/MidstreamHub.Accounting.Infrastructure/AccountingInfrastructureModule.cs
namespace MidstreamHub.Accounting.Infrastructure;

using Autofac;
using Microsoft.EntityFrameworkCore;
using MidstreamHub.Accounting.Application.Services;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Accounting.Infrastructure.HttpClients;
using MidstreamHub.Accounting.Infrastructure.Persistence;
using MidstreamHub.Accounting.Infrastructure.Repositories;

public class AccountingInfrastructureModule : Module
{
    private readonly string _connectionString;
    private readonly string _nominationsApiBaseUrl;

    public AccountingInfrastructureModule(string connectionString, string nominationsApiBaseUrl)
    {
        _connectionString = connectionString;
        _nominationsApiBaseUrl = nominationsApiBaseUrl;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.Register(c =>
        {
            var optionsBuilder = new DbContextOptionsBuilder<AccountingDbContext>();
            optionsBuilder.UseSqlServer(_connectionString);
            return new AccountingDbContext(optionsBuilder.Options);
        }).AsSelf().InstancePerLifetimeScope();

        builder.RegisterType<BalancePeriodRepository>()
            .As<IBalancePeriodRepository>()
            .InstancePerLifetimeScope();

        builder.Register(c =>
        {
            var httpClient = new HttpClient
            {
                BaseAddress = new Uri(_nominationsApiBaseUrl),
            };
            return new NominationsApiClient(httpClient);
        }).As<INominationsApiClient>().InstancePerLifetimeScope();
    }
}
```

- [ ] **Step 7: Verify infrastructure compiles**

Run: `dotnet build src/Accounting/MidstreamHub.Accounting.Infrastructure/MidstreamHub.Accounting.Infrastructure.csproj`
Expected: Build succeeded

- [ ] **Step 8: Commit**

```bash
git add src/Accounting/MidstreamHub.Accounting.Infrastructure/
git commit -m "feat: add Accounting infrastructure layer — DbContext, repository, NominationsApiClient"
```

---

### Task 6: Accounting Migrations

**Files:**
- Create: `src/Accounting/MidstreamHub.Accounting.Migrations/MidstreamHub.Accounting.Migrations.csproj`
- Create: `src/Accounting/MidstreamHub.Accounting.Migrations/Migrations/M0001_CreateAccountingSchema.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Migrations/Migrations/M0002_CreateBalancePeriodsTable.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Migrations.Runner/MidstreamHub.Accounting.Migrations.Runner.csproj`
- Create: `src/Accounting/MidstreamHub.Accounting.Migrations.Runner/Program.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Migrations.Runner/AccountingVersionTableMetaData.cs`

- [ ] **Step 1: Create Migrations .csproj**

```xml
<!-- src/Accounting/MidstreamHub.Accounting.Migrations/MidstreamHub.Accounting.Migrations.csproj -->
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <PackageReference Include="FluentMigrator" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Create M0001 — schema creation only**

```csharp
// src/Accounting/MidstreamHub.Accounting.Migrations/Migrations/M0001_CreateAccountingSchema.cs
namespace MidstreamHub.Accounting.Migrations.Migrations;

using FluentMigrator;

[Migration(1)]
public class M0001_CreateAccountingSchema : Migration
{
    public override void Up()
    {
        IfDatabase("SqlServer").Execute.Sql("IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'accounting') EXEC('CREATE SCHEMA accounting')");
    }

    public override void Down()
    {
        IfDatabase("SqlServer").Execute.Sql("DROP SCHEMA IF EXISTS accounting");
    }
}
```

- [ ] **Step 3: Create M0002 — BalancePeriods table**

```csharp
// src/Accounting/MidstreamHub.Accounting.Migrations/Migrations/M0002_CreateBalancePeriodsTable.cs
namespace MidstreamHub.Accounting.Migrations.Migrations;

using FluentMigrator;

[Migration(2)]
public class M0002_CreateBalancePeriodsTable : Migration
{
    public override void Up()
    {
        Create.Table("BalancePeriods").InSchema("accounting")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("PeriodStart").AsDateTime2().NotNullable()
            .WithColumn("PeriodEnd").AsDateTime2().NotNullable()
            .WithColumn("NominationId").AsGuid().NotNullable()
            .WithColumn("MovementId").AsGuid().NotNullable()
            .WithColumn("PlannedVolumeAmount").AsDecimal(18, 4).NotNullable()
            .WithColumn("ActualVolumeAmount").AsDecimal(18, 4).NotNullable()
            .WithColumn("UnitOfMeasure").AsString(20).NotNullable()
            .WithColumn("Variance").AsDecimal(18, 4).NotNullable()
            .WithColumn("VariancePercent").AsDecimal(18, 4).NotNullable()
            .WithColumn("Status").AsString(30).NotNullable()
            .WithColumn("AdjustmentVolumeAmount").AsDecimal(18, 4).Nullable()
            .WithColumn("AdjustmentReason").AsString(500).Nullable()
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_BalancePeriods_NominationId")
            .OnTable("BalancePeriods").InSchema("accounting")
            .OnColumn("NominationId");

        Create.Index("IX_BalancePeriods_MovementId")
            .OnTable("BalancePeriods").InSchema("accounting")
            .OnColumn("MovementId");
    }

    public override void Down()
    {
        Delete.Table("BalancePeriods").InSchema("accounting");
    }
}
```

- [ ] **Step 4: Create Migrations Runner .csproj**

```xml
<!-- src/Accounting/MidstreamHub.Accounting.Migrations.Runner/MidstreamHub.Accounting.Migrations.Runner.csproj -->
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="FluentMigrator.Runner" />
    <PackageReference Include="FluentMigrator.Runner.SqlServer" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Accounting.Migrations\MidstreamHub.Accounting.Migrations.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 5: Create AccountingVersionTableMetaData**

```csharp
// src/Accounting/MidstreamHub.Accounting.Migrations.Runner/AccountingVersionTableMetaData.cs
namespace MidstreamHub.Accounting.Migrations.Runner;

using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.Options;

public class AccountingVersionTableMetaData : DefaultVersionTableMetaData
{
    public AccountingVersionTableMetaData(IConventionSet conventionSet, IOptions<RunnerOptions> runnerOptions)
        : base(conventionSet, runnerOptions)
    {
    }

    public override string SchemaName => "accounting";
}
```

- [ ] **Step 6: Create Migrations Runner Program.cs**

```csharp
// src/Accounting/MidstreamHub.Accounting.Migrations.Runner/Program.cs
namespace MidstreamHub.Accounting.Migrations.Runner;

using FluentMigrator.Runner;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public class Program
{
    public static int Main(string[] args)
    {
        try
        {
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Accounting")
                ?? throw new InvalidOperationException("ConnectionStrings__Accounting environment variable not set.");

            Console.WriteLine("Starting Accounting schema migrations...");

            var serviceProvider = new ServiceCollection()
                .AddFluentMigratorCore()
                .ConfigureRunner(rb => rb
                    .AddSqlServer()
                    .WithGlobalConnectionString(connectionString)
                    .ScanIn(typeof(Migrations.M0001_CreateAccountingSchema).Assembly).For.Migrations())
                .AddLogging(lb => lb.AddFluentMigratorConsole())
                .AddScoped<IVersionTableMetaData, AccountingVersionTableMetaData>()
                .BuildServiceProvider(false);

            using var scope = serviceProvider.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            runner.MigrateUp();

            Console.WriteLine("Accounting schema migrations completed successfully.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Migration failed: {ex.Message}");
            return 1;
        }
    }
}
```

- [ ] **Step 7: Verify migrations compile**

Run: `dotnet build src/Accounting/MidstreamHub.Accounting.Migrations.Runner/MidstreamHub.Accounting.Migrations.Runner.csproj`
Expected: Build succeeded

- [ ] **Step 8: Commit**

```bash
git add src/Accounting/MidstreamHub.Accounting.Migrations/ src/Accounting/MidstreamHub.Accounting.Migrations.Runner/
git commit -m "feat: add Accounting migrations — schema creation, BalancePeriods table, version metadata"
```

---

### Task 7: Accounting API Layer

**Files:**
- Create: `src/Accounting/MidstreamHub.Accounting.Api/MidstreamHub.Accounting.Api.csproj`
- Create: `src/Accounting/MidstreamHub.Accounting.Api/Program.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Api/Endpoints/AccountingEndpoints.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Api/Modules/AccountingModule.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Api/Modules/AccountingDomainModule.cs`

- [ ] **Step 1: Create Api .csproj**

```xml
<!-- src/Accounting/MidstreamHub.Accounting.Api/MidstreamHub.Accounting.Api.csproj -->
<Project Sdk="Microsoft.NET.Sdk.Web">

  <ItemGroup>
    <PackageReference Include="Autofac.Extensions.DependencyInjection" />
    <PackageReference Include="Microsoft.Data.SqlClient" />
    <PackageReference Include="NServiceBus" />
    <PackageReference Include="NServiceBus.Extensions.Hosting" />
    <PackageReference Include="NServiceBus.RabbitMQ" />
    <PackageReference Include="NServiceBus.Persistence.Sql" />
    <PackageReference Include="Swashbuckle.AspNetCore" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MidstreamHub.Accounting.Application\MidstreamHub.Accounting.Application.csproj" />
    <ProjectReference Include="..\MidstreamHub.Accounting.Domain\MidstreamHub.Accounting.Domain.csproj" />
    <ProjectReference Include="..\MidstreamHub.Accounting.Infrastructure\MidstreamHub.Accounting.Infrastructure.csproj" />
    <ProjectReference Include="..\..\Shared\MidstreamHub.Infrastructure.Common\MidstreamHub.Infrastructure.Common.csproj" />
    <ProjectReference Include="..\..\Shared\MidstreamHub.Contracts.Messages\MidstreamHub.Contracts.Messages.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Create AccountingDomainModule**

```csharp
// src/Accounting/MidstreamHub.Accounting.Api/Modules/AccountingDomainModule.cs
namespace MidstreamHub.Accounting.Api.Modules;

using Autofac;

public class AccountingDomainModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
    }
}
```

- [ ] **Step 3: Create AccountingModule**

```csharp
// src/Accounting/MidstreamHub.Accounting.Api/Modules/AccountingModule.cs
namespace MidstreamHub.Accounting.Api.Modules;

using Autofac;
using MidstreamHub.Accounting.Application;
using MidstreamHub.Accounting.Infrastructure;

public class AccountingModule : Module
{
    private readonly string _connectionString;
    private readonly string _nominationsApiBaseUrl;

    public AccountingModule(string connectionString, string nominationsApiBaseUrl)
    {
        _connectionString = connectionString;
        _nominationsApiBaseUrl = nominationsApiBaseUrl;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterModule<AccountingDomainModule>();
        builder.RegisterModule<AccountingApplicationModule>();
        builder.RegisterModule(new AccountingInfrastructureModule(_connectionString, _nominationsApiBaseUrl));
    }
}
```

- [ ] **Step 4: Create AccountingEndpoints**

```csharp
// src/Accounting/MidstreamHub.Accounting.Api/Endpoints/AccountingEndpoints.cs
namespace MidstreamHub.Accounting.Api.Endpoints;

using MediatR;
using MidstreamHub.Accounting.Application.Queries.GetBalancePeriodById;
using MidstreamHub.Accounting.Application.Queries.GetBalancePeriods;
using MidstreamHub.Infrastructure.Common;

public static class AccountingEndpoints
{
    public static IEndpointRouteBuilder MapAccountingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/accounting").WithTags("Accounting");

        group.MapGet("/balance-periods", async (IMediator mediator) =>
        {
            var result = await mediator.Send(new GetBalancePeriodsQuery());
            return Results.Ok(result);
        });

        group.MapGet("/balance-periods/{id:guid}", async (Guid id, IMediator mediator) =>
        {
            var result = await mediator.Send(new GetBalancePeriodByIdQuery { Id = id });
            return result is not null
                ? Results.Ok(result)
                : Results.NotFound(ProblemDetailsFactory.CreateNotFound("BalancePeriod", id));
        });

        return app;
    }
}
```

- [ ] **Step 5: Create Program.cs**

```csharp
// src/Accounting/MidstreamHub.Accounting.Api/Program.cs
namespace MidstreamHub.Accounting.Api;

using Autofac;
using Autofac.Extensions.DependencyInjection;
using FluentValidation;
using MidstreamHub.Accounting.Api.Endpoints;
using MidstreamHub.Accounting.Api.Modules;
using MidstreamHub.Infrastructure.Common;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var connectionString = builder.Configuration.GetConnectionString("Accounting")
            ?? throw new InvalidOperationException("Connection string 'Accounting' not found.");

        var nominationsApiBaseUrl = builder.Configuration["NominationsApi:BaseUrl"]
            ?? "http://nominations-api:5002";

        // Autofac
        builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
        builder.Host.ConfigureContainer<ContainerBuilder>(container =>
        {
            container.RegisterModule(new AccountingModule(connectionString, nominationsApiBaseUrl));
        });

        // Swagger
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        // NServiceBus
        builder.Host.UseNServiceBus(context =>
        {
            var endpointConfiguration = new NServiceBus.EndpointConfiguration("MidstreamHub.Accounting");

            endpointConfiguration.UseSerialization<NServiceBus.SystemJsonSerializer>();

            var transport = endpointConfiguration.UseTransport<NServiceBus.RabbitMQTransport>();
            transport.UseConventionalRoutingTopology(NServiceBus.QueueType.Quorum);
            transport.ConnectionString(
                $"host={builder.Configuration["RabbitMQ:Host"] ?? "localhost"};" +
                $"port={builder.Configuration["RabbitMQ:Port"] ?? "5672"}");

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

        // OpenAPI
        app.UseSwagger(c => c.RouteTemplate = "openapi/{documentName}/openapi.json");
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("v1/openapi.json", "MidstreamHub Accounting API");
            c.RoutePrefix = "openapi";
        });

        // Endpoints
        app.MapAccountingEndpoints();

        await app.RunAsync();
    }
}
```

- [ ] **Step 6: Add all 7 projects to solution**

Run from `src/` directory:
```bash
cd src && dotnet sln MidstreamHub.sln add \
  Accounting/MidstreamHub.Accounting.Domain/MidstreamHub.Accounting.Domain.csproj \
  Accounting/MidstreamHub.Accounting.Application/MidstreamHub.Accounting.Application.csproj \
  Accounting/MidstreamHub.Accounting.Infrastructure/MidstreamHub.Accounting.Infrastructure.csproj \
  Accounting/MidstreamHub.Accounting.Api/MidstreamHub.Accounting.Api.csproj \
  Accounting/MidstreamHub.Accounting.Migrations/MidstreamHub.Accounting.Migrations.csproj \
  Accounting/MidstreamHub.Accounting.Migrations.Runner/MidstreamHub.Accounting.Migrations.Runner.csproj \
  Accounting/MidstreamHub.Accounting.Tests/MidstreamHub.Accounting.Tests.csproj \
  --solution-folder Accounting
```

- [ ] **Step 7: Build entire solution**

Run: `dotnet build src/MidstreamHub.sln`
Expected: Build succeeded (all projects including tests)

- [ ] **Step 8: Run BalancePeriod domain tests**

Run: `dotnet test src/Accounting/MidstreamHub.Accounting.Tests/MidstreamHub.Accounting.Tests.csproj --filter "Category=Unit" -v normal`
Expected: All tests pass

- [ ] **Step 9: Commit**

```bash
git add src/Accounting/MidstreamHub.Accounting.Api/ src/MidstreamHub.sln
git commit -m "feat: add Accounting API layer — Program.cs, endpoints, Autofac modules, solution registration"
```

---

## Chunk 2: K8S, Tilt, Nginx & Saga Completion

### Task 8: K8S Manifests

**Files:**
- Create: `k8s/services/accounting-api.yaml`
- Create: `k8s/migrations/accounting-migrations.yaml`

- [ ] **Step 1: Create accounting-api.yaml**

```yaml
# k8s/services/accounting-api.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: accounting-api
  namespace: midstreamhub
spec:
  replicas: 1
  selector:
    matchLabels:
      app: accounting-api
  template:
    metadata:
      labels:
        app: accounting-api
    spec:
      containers:
        - name: accounting-api
          image: midstreamhub/accounting-api
          command: ["dotnet", "MidstreamHub.Accounting.Api.dll"]
          ports:
            - containerPort: 8080
          env:
            - name: ConnectionStrings__Accounting
              value: "Server=$(SqlServer__Host),$(SqlServer__Port);Database=MidstreamHub;User Id=sa;Password=MidstreamHub_Dev123!;TrustServerCertificate=true"
            - name: NominationsApi__BaseUrl
              value: "http://nominations-api:5002"
          envFrom:
            - configMapRef:
                name: midstreamhub-config
---
apiVersion: v1
kind: Service
metadata:
  name: accounting-api
  namespace: midstreamhub
spec:
  selector:
    app: accounting-api
  ports:
    - port: 5004
      targetPort: 8080
```

- [ ] **Step 2: Create accounting-migrations.yaml**

```yaml
# k8s/migrations/accounting-migrations.yaml
apiVersion: batch/v1
kind: Job
metadata:
  name: accounting-migrations
  namespace: midstreamhub
spec:
  backoffLimit: 3
  template:
    spec:
      restartPolicy: Never
      initContainers:
        - name: wait-for-db
          image: mcr.microsoft.com/mssql-tools:latest
          command: ["/bin/bash", "-c"]
          args:
            - |
              echo "Waiting for SQL Server..."
              for i in $(seq 1 30); do
                /opt/mssql-tools/bin/sqlcmd -S $(SqlServer__Host),$(SqlServer__Port) -U sa -P "$(SA_PASSWORD)" -Q "SELECT 1" > /dev/null 2>&1
                if [ $? -eq 0 ]; then
                  echo "SQL Server is ready."
                  break
                fi
                echo "Not ready yet (attempt $i/30)..."
                sleep 2
              done
              echo "Creating MidstreamHub database if not exists..."
              /opt/mssql-tools/bin/sqlcmd -S $(SqlServer__Host),$(SqlServer__Port) -U sa -P "$(SA_PASSWORD)" \
                -Q "IF DB_ID('MidstreamHub') IS NULL CREATE DATABASE [MidstreamHub]"
          env:
            - name: SA_PASSWORD
              valueFrom:
                secretKeyRef:
                  name: sqlserver-secret
                  key: SA_PASSWORD
          envFrom:
            - configMapRef:
                name: midstreamhub-config
      containers:
        - name: migration
          image: midstreamhub/accounting-migrations
          command: ["dotnet", "MidstreamHub.Accounting.Migrations.Runner.dll"]
          env:
            - name: ConnectionStrings__Accounting
              value: "Server=$(SqlServer__Host),$(SqlServer__Port);Database=MidstreamHub;User Id=sa;Password=MidstreamHub_Dev123!;TrustServerCertificate=true"
          envFrom:
            - configMapRef:
                name: midstreamhub-config
```

- [ ] **Step 3: Commit**

```bash
git add k8s/services/accounting-api.yaml k8s/migrations/accounting-migrations.yaml
git commit -m "feat: add K8S manifests for Accounting service and migrations"
```

---

### Task 9: Nuke Pack (Shared Messages Rebuild)

> **Must run before Tilt/Docker builds** — shared messages were modified in Task 1, so the local NuGet feed must be updated before any Docker image build.

- [ ] **Step 1: Run nuke pack to rebuild local NuGet feed**

Run: `cd build && dotnet run -- compile`
Expected: Build succeeded, local-nuget packages updated

- [ ] **Step 2: No commit needed** (local-nuget is not version controlled)

---

### Task 10: Tiltfile & Nginx Updates

**Files:**
- Modify: `Tiltfile`
- Modify: `k8s/infrastructure/nginx-ingress.yaml`

- [ ] **Step 1: Add "accounting" to ACTIVE_SERVICES in Tiltfile**

Change line 9:
```python
ACTIVE_SERVICES = ["contracts", "nominations", "movements", "accounting"]
```

- [ ] **Step 2: Add "accounting-api" to nginx resource_deps in Tiltfile**

Change line 56:
```python
    resource_deps=["contracts-api", "nominations-api", "movements-api", "accounting-api"],
```

- [ ] **Step 3: Add accounting upstream and location to nginx-ingress.yaml**

Add after the `movements_api` upstream block (line 20):
```
      upstream accounting_api {
        server accounting-api:5004;
      }
```

Add after the `/api/movements` location block (before the `location /` catch-all):
```
        location /api/accounting {
          proxy_pass http://accounting_api/api/accounting;
          proxy_set_header Host $host;
          proxy_set_header X-Real-IP $remote_addr;
          proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
          add_header Cache-Control "no-cache, no-store, must-revalidate" always;
          add_header Pragma "no-cache" always;
        }
```

- [ ] **Step 4: Commit**

```bash
git add Tiltfile k8s/infrastructure/nginx-ingress.yaml
git commit -m "feat: wire Accounting into Tiltfile and nginx ingress"
```

---

### Task 11: Update Shared Messages + Saga Data

**Files:**
- Modify: `src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSagaData.cs`

- [ ] **Step 1: Add ScheduledDate and BalancePeriodId to saga data**

Add two new properties after `ActualVolume`:

```csharp
public DateTime ScheduledDate { get; set; }

public Guid BalancePeriodId { get; set; }
```

Full file:
```csharp
// src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSagaData.cs
namespace MidstreamHub.Nominations.Application.Sagas;

using NServiceBus;

public class NominationFulfillmentSagaData : ContainSagaData
{
    public Guid NominationId { get; set; }

    public Guid ContractId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public decimal NominatedVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public Guid MovementId { get; set; }

    public decimal ActualVolume { get; set; }

    public DateTime ScheduledDate { get; set; }

    public Guid BalancePeriodId { get; set; }

    public string Status { get; set; } = string.Empty;
}
```

- [ ] **Step 2: Commit**

```bash
git add src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSagaData.cs
git commit -m "feat: add ScheduledDate and BalancePeriodId to saga data"
```

---

### Task 12: Implement Saga Steps 3-6

**Files:**
- Modify: `src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSaga.cs`

- [ ] **Step 1: Replace the full saga file with completed implementation**

```csharp
// src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSaga.cs
namespace MidstreamHub.Nominations.Application.Sagas;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus;

public class NominationFulfillmentSaga :
    Saga<NominationFulfillmentSagaData>,
    IAmStartedByMessages<NominationSubmitted>,
    IHandleMessages<MovementScheduled>,
    IHandleMessages<MovementConfirmed>,
    IHandleMessages<VolumesReconciled>,
    IHandleMessages<VarianceThresholdExceeded>,
    IHandleMessages<BalanceAdjustmentCompleted>
{
    private readonly ILogger<NominationFulfillmentSaga> _logger;

    public NominationFulfillmentSaga(ILogger<NominationFulfillmentSaga> logger)
    {
        _logger = logger;
    }

    public async Task Handle(NominationSubmitted message, IMessageHandlerContext context)
    {
        Data.NominationId = message.NominationId;
        Data.ContractId = message.ContractId;
        Data.ProductCode = message.ProductCode;
        Data.NominatedVolume = message.NominatedVolume;
        Data.UnitOfMeasure = message.UnitOfMeasure;
        Data.ScheduledDate = message.NominationDate;
        Data.Status = "AwaitingMovement";

        _logger.LogInformation("Saga started for Nomination {NominationId}, scheduling movement", message.NominationId);

        await context.Send(new ScheduleMovement
        {
            NominationId = message.NominationId,
            ContractId = message.ContractId,
            ProductCode = message.ProductCode,
            ScheduledVolume = message.NominatedVolume,
            UnitOfMeasure = message.UnitOfMeasure,
            ScheduledDate = message.NominationDate,
        });
    }

    public Task Handle(MovementScheduled message, IMessageHandlerContext context)
    {
        Data.MovementId = message.MovementId;
        Data.Status = "MovementScheduled";

        _logger.LogInformation("Movement {MovementId} scheduled for Nomination {NominationId}", message.MovementId, Data.NominationId);

        return Task.CompletedTask;
    }

    public async Task Handle(MovementConfirmed message, IMessageHandlerContext context)
    {
        Data.ActualVolume = message.ActualVolume;
        Data.Status = "AwaitingReconciliation";

        _logger.LogInformation(
            "Movement {MovementId} confirmed for Nomination {NominationId}, sending for reconciliation",
            Data.MovementId,
            Data.NominationId);

        await context.Send(new ReconcileVolumes
        {
            MovementId = Data.MovementId,
            NominationId = Data.NominationId,
            PlannedVolume = Data.NominatedVolume,
            ActualVolume = message.ActualVolume,
            UnitOfMeasure = Data.UnitOfMeasure,
            PeriodStart = Data.ScheduledDate,
            PeriodEnd = message.MeasurementTimestamp,
        });
    }

    public async Task Handle(VolumesReconciled message, IMessageHandlerContext context)
    {
        Data.Status = "Completed";

        _logger.LogInformation(
            "Volumes reconciled for Nomination {NominationId}, variance {VariancePercent}%. Saga complete.",
            Data.NominationId,
            message.VariancePercent);

        await context.Publish(new NominationCompleted
        {
            NominationId = Data.NominationId,
            CompletedDate = DateTime.UtcNow,
        });

        MarkAsComplete();
    }

    public async Task Handle(VarianceThresholdExceeded message, IMessageHandlerContext context)
    {
        Data.BalancePeriodId = message.BalancePeriodId;
        Data.Status = "AdjustmentRequired";

        _logger.LogInformation(
            "Variance {VariancePercent}% exceeds threshold for Nomination {NominationId}, initiating balance adjustment",
            message.VariancePercent,
            Data.NominationId);

        await context.Send(new InitiateBalanceAdjustment
        {
            BalancePeriodId = message.BalancePeriodId,
            VarianceVolume = message.Variance,
            UnitOfMeasure = Data.UnitOfMeasure,
            Reason = $"Automatic adjustment: variance of {message.VariancePercent:F2}% exceeds {message.ThresholdPercent:F2}% threshold",
        });
    }

    public async Task Handle(BalanceAdjustmentCompleted message, IMessageHandlerContext context)
    {
        Data.Status = "Completed";

        _logger.LogInformation(
            "Balance adjustment completed for Nomination {NominationId}. Saga complete.",
            Data.NominationId);

        await context.Publish(new NominationCompleted
        {
            NominationId = Data.NominationId,
            CompletedDate = DateTime.UtcNow,
        });

        MarkAsComplete();
    }

    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<NominationFulfillmentSagaData> mapper)
    {
        mapper.MapSaga(saga => saga.NominationId)
            .ToMessage<NominationSubmitted>(msg => msg.NominationId)
            .ToMessage<MovementScheduled>(msg => msg.NominationId)
            .ToMessage<MovementConfirmed>(msg => msg.NominationId)
            .ToMessage<VolumesReconciled>(msg => msg.NominationId)
            .ToMessage<VarianceThresholdExceeded>(msg => msg.NominationId)
            .ToMessage<BalanceAdjustmentCompleted>(msg => msg.NominationId);
    }
}
```

- [ ] **Step 2: Verify Nominations project compiles**

Run: `dotnet build src/Nominations/MidstreamHub.Nominations.Api/MidstreamHub.Nominations.Api.csproj`
Expected: Build succeeded

- [ ] **Step 3: Commit**

```bash
git add src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSaga.cs
git commit -m "feat: implement saga steps 3-6 — MovementConfirmed, reconciliation, adjustment, completion"
```

---

### Task 13: Nomination Entity State Handlers

**Files:**
- Create: `src/Nominations/MidstreamHub.Nominations.Application/Handlers/HandleMovementScheduledForNomination.cs`
- Create: `src/Nominations/MidstreamHub.Nominations.Application/Handlers/HandleMovementConfirmedForNomination.cs`
- Create: `src/Nominations/MidstreamHub.Nominations.Application/Handlers/HandleNominationCompleted.cs`

- [ ] **Step 1: Create HandleMovementScheduledForNomination**

```csharp
// src/Nominations/MidstreamHub.Nominations.Application/Handlers/HandleMovementScheduledForNomination.cs
namespace MidstreamHub.Nominations.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Nominations.Domain.Repositories;
using NServiceBus;

public class HandleMovementScheduledForNomination : IHandleMessages<MovementScheduled>
{
    private readonly INominationRepository _repository;
    private readonly ILogger<HandleMovementScheduledForNomination> _logger;

    public HandleMovementScheduledForNomination(INominationRepository repository, ILogger<HandleMovementScheduledForNomination> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(MovementScheduled message, IMessageHandlerContext context)
    {
        var nomination = await _repository.GetByIdAsync(message.NominationId, context.CancellationToken)
            ?? throw new KeyNotFoundException($"Nomination with id '{message.NominationId}' was not found.");

        nomination.MarkScheduled();
        await _repository.UpdateAsync(nomination, context.CancellationToken);

        _logger.LogInformation("Nomination {NominationId} marked as Scheduled", message.NominationId);
    }
}
```

- [ ] **Step 2: Create HandleMovementConfirmedForNomination**

```csharp
// src/Nominations/MidstreamHub.Nominations.Application/Handlers/HandleMovementConfirmedForNomination.cs
namespace MidstreamHub.Nominations.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Nominations.Domain.Repositories;
using NServiceBus;

public class HandleMovementConfirmedForNomination : IHandleMessages<MovementConfirmed>
{
    private readonly INominationRepository _repository;
    private readonly ILogger<HandleMovementConfirmedForNomination> _logger;

    public HandleMovementConfirmedForNomination(INominationRepository repository, ILogger<HandleMovementConfirmedForNomination> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(MovementConfirmed message, IMessageHandlerContext context)
    {
        var nomination = await _repository.GetByIdAsync(message.NominationId, context.CancellationToken)
            ?? throw new KeyNotFoundException($"Nomination with id '{message.NominationId}' was not found.");

        nomination.MarkInProgress();
        await _repository.UpdateAsync(nomination, context.CancellationToken);

        _logger.LogInformation("Nomination {NominationId} marked as InProgress", message.NominationId);
    }
}
```

- [ ] **Step 3: Create HandleNominationCompleted**

```csharp
// src/Nominations/MidstreamHub.Nominations.Application/Handlers/HandleNominationCompleted.cs
namespace MidstreamHub.Nominations.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Nominations.Domain.Repositories;
using NServiceBus;

public class HandleNominationCompleted : IHandleMessages<NominationCompleted>
{
    private readonly INominationRepository _repository;
    private readonly ILogger<HandleNominationCompleted> _logger;

    public HandleNominationCompleted(INominationRepository repository, ILogger<HandleNominationCompleted> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(NominationCompleted message, IMessageHandlerContext context)
    {
        var nomination = await _repository.GetByIdAsync(message.NominationId, context.CancellationToken)
            ?? throw new KeyNotFoundException($"Nomination with id '{message.NominationId}' was not found.");

        nomination.Complete();
        await _repository.UpdateAsync(nomination, context.CancellationToken);

        _logger.LogInformation("Nomination {NominationId} marked as Completed", message.NominationId);
    }
}
```

- [ ] **Step 4: Verify Nominations compiles**

Run: `dotnet build src/Nominations/MidstreamHub.Nominations.Api/MidstreamHub.Nominations.Api.csproj`
Expected: Build succeeded

- [ ] **Step 5: Commit**

```bash
git add src/Nominations/MidstreamHub.Nominations.Application/Handlers/
git commit -m "feat: add Nomination entity state handlers — MarkScheduled, MarkInProgress, Complete"
```

---

### Task 14: Saga & Handler Tests

**Files:**
- Modify: `src/Nominations/MidstreamHub.Nominations.Tests/Unit/Application/NominationFulfillmentSagaTests.cs`

- [ ] **Step 1: Add saga tests for steps 3-6**

Append to the existing test file (after the last existing test):

```csharp
    [Test]
    public async Task Handle_NominationSubmitted_StoresScheduledDate()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationDate = new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        var result = await saga.Handle(new NominationSubmitted
        {
            NominationId = Guid.NewGuid(),
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = nominationDate,
        });

        Assert.That(result.SagaDataSnapshot.ScheduledDate, Is.EqualTo(nominationDate));
    }

    [Test]
    public async Task Handle_MovementConfirmed_SendsReconcileVolumesCommand()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();
        var movementId = Guid.NewGuid();
        var nominationDate = new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        var measurementTimestamp = new DateTime(2026, 3, 16, 12, 0, 0, DateTimeKind.Utc);

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = nominationDate,
        });

        await saga.Handle(new MovementScheduled { MovementId = movementId, NominationId = nominationId });

        var result = await saga.Handle(new MovementConfirmed
        {
            MovementId = movementId,
            NominationId = nominationId,
            ActualVolume = 985m,
            UnitOfMeasure = "bbl",
            MeasurementTimestamp = measurementTimestamp,
        });

        var cmd = result.FindSentMessage<ReconcileVolumes>();
        Assert.That(cmd, Is.Not.Null);
        Assert.That(cmd!.MovementId, Is.EqualTo(movementId));
        Assert.That(cmd.NominationId, Is.EqualTo(nominationId));
        Assert.That(cmd.PlannedVolume, Is.EqualTo(1000m));
        Assert.That(cmd.ActualVolume, Is.EqualTo(985m));
        Assert.That(cmd.UnitOfMeasure, Is.EqualTo("bbl"));
        Assert.That(cmd.PeriodStart, Is.EqualTo(nominationDate));
        Assert.That(cmd.PeriodEnd, Is.EqualTo(measurementTimestamp));
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("AwaitingReconciliation"));
    }

    [Test]
    public async Task Handle_VolumesReconciled_PublishesNominationCompletedAndMarksSagaComplete()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.UtcNow,
        });

        await saga.Handle(new MovementScheduled { MovementId = Guid.NewGuid(), NominationId = nominationId });

        await saga.Handle(new MovementConfirmed
        {
            MovementId = Guid.NewGuid(),
            NominationId = nominationId,
            ActualVolume = 995m,
            UnitOfMeasure = "bbl",
            MeasurementTimestamp = DateTime.UtcNow,
        });

        var result = await saga.Handle(new VolumesReconciled
        {
            BalancePeriodId = Guid.NewGuid(),
            NominationId = nominationId,
            Variance = -5m,
            VariancePercent = -0.5m,
        });

        var evt = result.FindPublishedMessage<NominationCompleted>();
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(nominationId));
        Assert.That(result.Completed, Is.True);
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("Completed"));
    }

    [Test]
    public async Task Handle_VarianceThresholdExceeded_SendsInitiateBalanceAdjustment()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();
        var balancePeriodId = Guid.NewGuid();

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.UtcNow,
        });

        await saga.Handle(new MovementScheduled { MovementId = Guid.NewGuid(), NominationId = nominationId });

        await saga.Handle(new MovementConfirmed
        {
            MovementId = Guid.NewGuid(),
            NominationId = nominationId,
            ActualVolume = 900m,
            UnitOfMeasure = "bbl",
            MeasurementTimestamp = DateTime.UtcNow,
        });

        var result = await saga.Handle(new VarianceThresholdExceeded
        {
            BalancePeriodId = balancePeriodId,
            NominationId = nominationId,
            Variance = -100m,
            ThresholdPercent = 2.0m,
            VariancePercent = -10.0m,
        });

        var cmd = result.FindSentMessage<InitiateBalanceAdjustment>();
        Assert.That(cmd, Is.Not.Null);
        Assert.That(cmd!.BalancePeriodId, Is.EqualTo(balancePeriodId));
        Assert.That(cmd.VarianceVolume, Is.EqualTo(-100m));
        Assert.That(cmd.Reason, Does.Contain("-10.00%"));
        Assert.That(cmd.Reason, Does.Contain("2.00%"));
        Assert.That(result.SagaDataSnapshot.BalancePeriodId, Is.EqualTo(balancePeriodId));
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("AdjustmentRequired"));
    }

    [Test]
    public async Task Handle_BalanceAdjustmentCompleted_PublishesNominationCompletedAndMarksSagaComplete()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.UtcNow,
        });

        await saga.Handle(new MovementScheduled { MovementId = Guid.NewGuid(), NominationId = nominationId });

        await saga.Handle(new MovementConfirmed
        {
            MovementId = Guid.NewGuid(),
            NominationId = nominationId,
            ActualVolume = 900m,
            UnitOfMeasure = "bbl",
            MeasurementTimestamp = DateTime.UtcNow,
        });

        await saga.Handle(new VarianceThresholdExceeded
        {
            BalancePeriodId = Guid.NewGuid(),
            NominationId = nominationId,
            Variance = -100m,
            ThresholdPercent = 2.0m,
            VariancePercent = -10.0m,
        });

        var result = await saga.Handle(new BalanceAdjustmentCompleted
        {
            BalancePeriodId = Guid.NewGuid(),
            NominationId = nominationId,
            AdjustmentVolume = -100m,
        });

        var evt = result.FindPublishedMessage<NominationCompleted>();
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(nominationId));
        Assert.That(result.Completed, Is.True);
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("Completed"));
    }
```

- [ ] **Step 2: Run all saga tests**

Run: `dotnet test src/Nominations/MidstreamHub.Nominations.Tests/MidstreamHub.Nominations.Tests.csproj --filter "Category=Unit" -v normal`
Expected: All tests pass (existing + new)

- [ ] **Step 3: Commit**

```bash
git add src/Nominations/MidstreamHub.Nominations.Tests/Unit/Application/NominationFulfillmentSagaTests.cs
git commit -m "test: add saga tests for steps 3-6 — reconciliation, adjustment, completion paths"
```

---

### Task 14a: Accounting NServiceBus Handler Tests

**Files:**
- Create: `src/Accounting/MidstreamHub.Accounting.Tests/Unit/Application/HandleReconcileVolumesHandlerTests.cs`
- Create: `src/Accounting/MidstreamHub.Accounting.Tests/Unit/Application/HandleInitiateBalanceAdjustmentHandlerTests.cs`

- [ ] **Step 1: Write HandleReconcileVolumesHandler tests**

```csharp
// src/Accounting/MidstreamHub.Accounting.Tests/Unit/Application/HandleReconcileVolumesHandlerTests.cs
namespace MidstreamHub.Accounting.Tests.Unit.Application;

using Microsoft.Extensions.Logging.Abstractions;
using MidstreamHub.Accounting.Application.Handlers;
using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Enums;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus.Testing;
using NSubstitute;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class HandleReconcileVolumesHandlerTests
{
    private IBalancePeriodRepository _repository = null!;
    private HandleReconcileVolumesHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<IBalancePeriodRepository>();
        _handler = new HandleReconcileVolumesHandler(
            _repository,
            NullLogger<HandleReconcileVolumesHandler>.Instance);
    }

    [Test]
    public async Task Handle_WithinThreshold_PublishesVolumesReconciled()
    {
        var context = new TestableMessageHandlerContext();
        var message = new ReconcileVolumes
        {
            MovementId = Guid.NewGuid(),
            NominationId = Guid.NewGuid(),
            PlannedVolume = 1000m,
            ActualVolume = 995m,
            UnitOfMeasure = "bbl",
            PeriodStart = DateTime.UtcNow.AddDays(-1),
            PeriodEnd = DateTime.UtcNow,
        };

        await _handler.Handle(message, context);

        Assert.That(context.PublishedMessages.Length, Is.EqualTo(1));
        var evt = context.PublishedMessages[0].Message as VolumesReconciled;
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(message.NominationId));
        Assert.That(evt.VariancePercent, Is.EqualTo(-0.5m));
        await _repository.Received(1).AddAsync(Arg.Is<BalancePeriod>(bp => bp.Status == BalancePeriodStatus.Reconciled), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_ExceedsThreshold_PublishesVarianceThresholdExceeded()
    {
        var context = new TestableMessageHandlerContext();
        var message = new ReconcileVolumes
        {
            MovementId = Guid.NewGuid(),
            NominationId = Guid.NewGuid(),
            PlannedVolume = 1000m,
            ActualVolume = 900m,
            UnitOfMeasure = "bbl",
            PeriodStart = DateTime.UtcNow.AddDays(-1),
            PeriodEnd = DateTime.UtcNow,
        };

        await _handler.Handle(message, context);

        Assert.That(context.PublishedMessages.Length, Is.EqualTo(1));
        var evt = context.PublishedMessages[0].Message as VarianceThresholdExceeded;
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(message.NominationId));
        Assert.That(evt.ThresholdPercent, Is.EqualTo(2.0m));
        Assert.That(evt.VariancePercent, Is.EqualTo(-10.0m));
        await _repository.Received(1).AddAsync(Arg.Is<BalancePeriod>(bp => bp.Status == BalancePeriodStatus.AdjustmentRequired), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_ZeroPlannedVolume_PublishesVolumesReconciled()
    {
        var context = new TestableMessageHandlerContext();
        var message = new ReconcileVolumes
        {
            MovementId = Guid.NewGuid(),
            NominationId = Guid.NewGuid(),
            PlannedVolume = 0m,
            ActualVolume = 100m,
            UnitOfMeasure = "bbl",
            PeriodStart = DateTime.UtcNow.AddDays(-1),
            PeriodEnd = DateTime.UtcNow,
        };

        await _handler.Handle(message, context);

        Assert.That(context.PublishedMessages.Length, Is.EqualTo(1));
        var evt = context.PublishedMessages[0].Message as VolumesReconciled;
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.VariancePercent, Is.EqualTo(0m));
    }
}
```

- [ ] **Step 2: Write HandleInitiateBalanceAdjustmentHandler tests**

```csharp
// src/Accounting/MidstreamHub.Accounting.Tests/Unit/Application/HandleInitiateBalanceAdjustmentHandlerTests.cs
namespace MidstreamHub.Accounting.Tests.Unit.Application;

using Microsoft.Extensions.Logging.Abstractions;
using MidstreamHub.Accounting.Application.Handlers;
using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Enums;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus.Testing;
using NSubstitute;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class HandleInitiateBalanceAdjustmentHandlerTests
{
    private IBalancePeriodRepository _repository = null!;
    private HandleInitiateBalanceAdjustmentHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<IBalancePeriodRepository>();
        _handler = new HandleInitiateBalanceAdjustmentHandler(
            _repository,
            NullLogger<HandleInitiateBalanceAdjustmentHandler>.Instance);
    }

    [Test]
    public async Task Handle_ValidAdjustment_AppliesAndPublishesEvent()
    {
        var balancePeriod = new BalancePeriod(
            Guid.NewGuid(),
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow,
            Guid.NewGuid(),
            Guid.NewGuid(),
            1000m,
            900m,
            "bbl");
        balancePeriod.Reconcile(2.0m);

        _repository.GetByIdAsync(balancePeriod.Id, Arg.Any<CancellationToken>())
            .Returns(balancePeriod);

        var context = new TestableMessageHandlerContext();
        var message = new InitiateBalanceAdjustment
        {
            BalancePeriodId = balancePeriod.Id,
            VarianceVolume = -100m,
            UnitOfMeasure = "bbl",
            Reason = "Auto-correction",
        };

        await _handler.Handle(message, context);

        Assert.That(balancePeriod.Status, Is.EqualTo(BalancePeriodStatus.Adjusted));
        Assert.That(balancePeriod.AdjustmentVolumeAmount, Is.EqualTo(-100m));
        Assert.That(context.PublishedMessages.Length, Is.EqualTo(1));
        var evt = context.PublishedMessages[0].Message as BalanceAdjustmentCompleted;
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(balancePeriod.NominationId));
        await _repository.Received(1).UpdateAsync(balancePeriod, Arg.Any<CancellationToken>());
    }

    [Test]
    public void Handle_NotFound_ThrowsKeyNotFoundException()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((BalancePeriod?)null);

        var context = new TestableMessageHandlerContext();
        var message = new InitiateBalanceAdjustment
        {
            BalancePeriodId = Guid.NewGuid(),
            VarianceVolume = -100m,
            UnitOfMeasure = "bbl",
            Reason = "Auto-correction",
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => _handler.Handle(message, context));
    }
}
```

- [ ] **Step 3: Run handler tests**

Run: `dotnet test src/Accounting/MidstreamHub.Accounting.Tests/MidstreamHub.Accounting.Tests.csproj --filter "Category=Unit" -v normal`
Expected: All tests pass (domain + handler tests)

- [ ] **Step 4: Commit**

```bash
git add src/Accounting/MidstreamHub.Accounting.Tests/Unit/Application/
git commit -m "test: add Accounting NServiceBus handler tests — ReconcileVolumes, InitiateBalanceAdjustment"
```

---

### Task 14b: Nomination Entity State Handler Tests

**Files:**
- Modify: `src/Nominations/MidstreamHub.Nominations.Tests/MidstreamHub.Nominations.Tests.csproj`
- Create: `src/Nominations/MidstreamHub.Nominations.Tests/Unit/Application/NominationEntityHandlerTests.cs`

- [ ] **Step 0: Add NSubstitute to Nominations Tests .csproj**

Add to the `<ItemGroup>` with PackageReferences in `src/Nominations/MidstreamHub.Nominations.Tests/MidstreamHub.Nominations.Tests.csproj`:

```xml
    <PackageReference Include="NSubstitute" />
```

- [ ] **Step 1: Write entity state handler tests**

```csharp
// src/Nominations/MidstreamHub.Nominations.Tests/Unit/Application/NominationEntityHandlerTests.cs
namespace MidstreamHub.Nominations.Tests.Unit.Application;

using Microsoft.Extensions.Logging.Abstractions;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Nominations.Application.Handlers;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Enums;
using MidstreamHub.Nominations.Domain.Repositories;
using NServiceBus.Testing;
using NSubstitute;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class NominationEntityHandlerTests
{
    private INominationRepository _repository = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<INominationRepository>();
    }

    [Test]
    public async Task HandleMovementScheduled_MarksNominationScheduled()
    {
        var nomination = CreateNomination(NominationStatus.Submitted);
        _repository.GetByIdAsync(nomination.Id, Arg.Any<CancellationToken>()).Returns(nomination);

        var handler = new HandleMovementScheduledForNomination(
            _repository,
            NullLogger<HandleMovementScheduledForNomination>.Instance);

        var context = new TestableMessageHandlerContext();
        await handler.Handle(
            new MovementScheduled { MovementId = Guid.NewGuid(), NominationId = nomination.Id },
            context);

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.Scheduled));
        await _repository.Received(1).UpdateAsync(nomination, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleMovementConfirmed_MarksNominationInProgress()
    {
        var nomination = CreateNomination(NominationStatus.Scheduled);
        _repository.GetByIdAsync(nomination.Id, Arg.Any<CancellationToken>()).Returns(nomination);

        var handler = new HandleMovementConfirmedForNomination(
            _repository,
            NullLogger<HandleMovementConfirmedForNomination>.Instance);

        var context = new TestableMessageHandlerContext();
        await handler.Handle(
            new MovementConfirmed
            {
                MovementId = Guid.NewGuid(),
                NominationId = nomination.Id,
                ActualVolume = 1000m,
                UnitOfMeasure = "bbl",
                MeasurementTimestamp = DateTime.UtcNow,
            },
            context);

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.InProgress));
        await _repository.Received(1).UpdateAsync(nomination, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleNominationCompleted_MarksNominationCompleted()
    {
        var nomination = CreateNomination(NominationStatus.InProgress);
        _repository.GetByIdAsync(nomination.Id, Arg.Any<CancellationToken>()).Returns(nomination);

        var handler = new HandleNominationCompleted(
            _repository,
            NullLogger<HandleNominationCompleted>.Instance);

        var context = new TestableMessageHandlerContext();
        await handler.Handle(
            new NominationCompleted
            {
                NominationId = nomination.Id,
                CompletedDate = DateTime.UtcNow,
            },
            context);

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.Completed));
        await _repository.Received(1).UpdateAsync(nomination, Arg.Any<CancellationToken>());
    }

    [Test]
    public void HandleMovementScheduled_NotFound_ThrowsKeyNotFoundException()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Nomination?)null);

        var handler = new HandleMovementScheduledForNomination(
            _repository,
            NullLogger<HandleMovementScheduledForNomination>.Instance);

        var context = new TestableMessageHandlerContext();
        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(
            new MovementScheduled { MovementId = Guid.NewGuid(), NominationId = Guid.NewGuid() },
            context));
    }

    private static Nomination CreateNomination(NominationStatus status)
    {
        var nomination = new Nomination(
            Guid.NewGuid(),
            "NOM-001",
            new ContractReference(Guid.NewGuid(), "CTR-001"),
            new ProductCode("C3", "Propane", "bbl"),
            new Volume(1000m, new UnitOfMeasure("bbl", "Barrels", 1.0m)),
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(1));

        // Advance the state machine to the desired status
        if (status >= NominationStatus.Scheduled)
        {
            nomination.MarkScheduled();
        }

        if (status >= NominationStatus.InProgress)
        {
            nomination.MarkInProgress();
        }

        if (status >= NominationStatus.Completed)
        {
            nomination.Complete();
        }

        return nomination;
    }
}
```

Note: The `CreateNomination` helper advances the entity through state transitions to reach the desired starting status. This tests the handler integration with the entity's state machine guards.

- [ ] **Step 2: Run Nomination tests**

Run: `dotnet test src/Nominations/MidstreamHub.Nominations.Tests/MidstreamHub.Nominations.Tests.csproj --filter "Category=Unit" -v normal`
Expected: All tests pass

- [ ] **Step 3: Commit**

```bash
git add src/Nominations/MidstreamHub.Nominations.Tests/Unit/Application/NominationEntityHandlerTests.cs
git commit -m "test: add Nomination entity state handler tests — Scheduled, InProgress, Completed transitions"
```

---

## Chunk 3: Frontend — Accounting UI & Dashboard

### Task 15: TypeScript Types & API Client

**Files:**
- Modify: `src/Web/midstreamhub-ui/src/types/index.ts`
- Modify: `src/Web/midstreamhub-ui/src/api/accountingApi.ts`

- [ ] **Step 1: Add BalancePeriodDto and BalancePeriodStatus to types**

Append to `src/Web/midstreamhub-ui/src/types/index.ts`:

```typescript
// Accounting
export interface BalancePeriodDto {
  id: string;
  nominationId: string;
  nominationNumber: string;
  movementId: string;
  periodStart: string;
  periodEnd: string;
  plannedVolumeAmount: number;
  actualVolumeAmount: number;
  unitOfMeasure: string;
  variance: number;
  variancePercent: number;
  status: BalancePeriodStatus;
  adjustmentVolumeAmount: number | null;
  adjustmentReason: string | null;
}

export type BalancePeriodStatus = 'Pending' | 'Reconciled' | 'AdjustmentRequired' | 'Adjusted';
```

- [ ] **Step 2: Replace accountingApi.ts placeholder**

```typescript
// src/Web/midstreamhub-ui/src/api/accountingApi.ts
import axios from 'axios';
import type { BalancePeriodDto } from '../types';

const api = axios.create({ baseURL: '/api/accounting' });

export const accountingApi = {
  getBalancePeriods: async (): Promise<BalancePeriodDto[]> => {
    const { data } = await api.get<BalancePeriodDto[]>('/balance-periods');
    return data;
  },

  getBalancePeriod: async (id: string): Promise<BalancePeriodDto> => {
    const { data } = await api.get<BalancePeriodDto>(`/balance-periods/${id}`);
    return data;
  },
};
```

- [ ] **Step 3: Commit**

```bash
git add src/Web/midstreamhub-ui/src/types/index.ts src/Web/midstreamhub-ui/src/api/accountingApi.ts
git commit -m "feat: add Accounting TypeScript types and API client"
```

---

### Task 16: Accounting Page & CSS Module

**Files:**
- Create: `src/Web/midstreamhub-ui/src/pages/Accounting.module.css`
- Modify: `src/Web/midstreamhub-ui/src/pages/Accounting.tsx`

- [ ] **Step 1: Create Accounting.module.css**

Use @frontend-design skill for professional styling. Base structure follows Movements.module.css pattern with variance-specific color utilities.

The CSS module should include: page container, header, table, table rows (hover, clickable), status cells, variance color classes (green/yellow/red), drawer backdrop, drawer panel (520px, right-side slide-in with slideIn animation), drawer header with gradient, drawer body, detail grid (2-column), detail labels/values, adjustment section, empty state, loading state.

- [ ] **Step 2: Replace Accounting.tsx placeholder**

The page component should follow the Movements.tsx pattern exactly:
- `useState` for balancePeriods array, selectedPeriod, loading, error
- `useCallback` for loadData (calls `accountingApi.getBalancePeriods()`)
- `useEffect` for initial load + 5-second polling interval
- ACCOUNTING_COLORS constant: `{ Pending: 'blue', Reconciled: 'green', AdjustmentRequired: 'orange', Adjusted: 'purple' }`
- Variance color helper: `getVarianceColor(percent)` → green (<1%), yellow (1-2%), red (>2%)
- Table with columns: Period, Nomination #, Planned Vol, Actual Vol, Variance, Variance %, Status
- Row click opens drawer, resets any prior selection state
- Drawer with: header (status badge), detail grid (period dates, movement ID, nomination number, volumes, variance), conditional adjustment section
- No action form (reconciliation is automatic)
- StatusBadge with colorOverrides={ACCOUNTING_COLORS}

- [ ] **Step 3: Verify TypeScript compiles**

Run: `cd src/Web/midstreamhub-ui && npx tsc --noEmit`
Expected: No errors

- [ ] **Step 4: Commit**

```bash
git add src/Web/midstreamhub-ui/src/pages/Accounting.tsx src/Web/midstreamhub-ui/src/pages/Accounting.module.css
git commit -m "feat: add Accounting page with balance period table, detail drawer, variance coloring"
```

---

### Task 17: Dashboard Final Update

**Files:**
- Modify: `src/Web/midstreamhub-ui/src/pages/Dashboard.tsx`

- [ ] **Step 1: Update Dashboard with accounting data**

Changes to Dashboard.tsx:
1. Import `accountingApi` and `BalancePeriodDto`
2. Add `balancePeriods` state: `useState<BalancePeriodDto[]>([])`
3. Add `accountingApi.getBalancePeriods().catch(() => [] as BalancePeriodDto[])` to Promise.all in loadData
4. Destructure in `.then(([c, n, m, a])` and call `setBalancePeriods(a)`
5. Replace `count: 0` in Accounting pipeline stage with `balancePeriods.length`
6. Add ACCOUNTING_COLORS constant: `{ Pending: 'blue', Reconciled: 'green', AdjustmentRequired: 'orange', Adjusted: 'purple' }`
7. Add balance period items to recentActivity:
```typescript
...balancePeriods.map(bp => ({
  type: 'Accounting' as const,
  label: `${bp.nominationNumber} — ${bp.variancePercent.toFixed(1)}% variance`,
  status: bp.status,
  date: bp.periodEnd,
})),
```
8. Pass colorOverrides for Accounting type in activity feed: `colorOverrides={item.type === 'Movement' ? MOVEMENT_COLORS : item.type === 'Accounting' ? ACCOUNTING_COLORS : undefined}`
9. Add two new stat cards after existing four:
```tsx
<div className={styles.statCard}>
  <div className={styles.statLabel}>Total Volume Moved</div>
  <div className={styles.statValue}>
    {loading ? '—' : movements
      .filter(m => m.status === 'Confirmed')
      .reduce((sum, m) => sum + (m.actualVolumeAmount ?? 0), 0)
      .toLocaleString()}
  </div>
</div>
<div className={styles.statCard}>
  <div className={styles.statLabel}>Avg Variance %</div>
  <div className={styles.statValue}>
    {loading ? '—' : balancePeriods.length > 0
      ? (balancePeriods.reduce((sum, bp) => sum + Math.abs(bp.variancePercent), 0) / balancePeriods.length).toFixed(1) + '%'
      : '—'}
  </div>
</div>
```

- [ ] **Step 2: Verify TypeScript compiles**

Run: `cd src/Web/midstreamhub-ui && npx tsc --noEmit`
Expected: No errors

- [ ] **Step 3: Verify Vite build**

Run: `cd src/Web/midstreamhub-ui && npx vite build`
Expected: Build succeeded

- [ ] **Step 4: Commit**

```bash
git add src/Web/midstreamhub-ui/src/pages/Dashboard.tsx
git commit -m "feat: finalize Dashboard — accounting data, pipeline counts, stat cards, activity feed"
```

---

### Task 18: Full Solution Build & Test Verification

- [ ] **Step 1: Build entire .NET solution**

Run: `dotnet build src/MidstreamHub.sln`
Expected: Build succeeded (all projects)

- [ ] **Step 2: Run all unit tests**

Run: `dotnet test src/MidstreamHub.sln --filter "Category=Unit" -v normal`
Expected: All tests pass

- [ ] **Step 3: Verify frontend**

Run: `cd src/Web/midstreamhub-ui && npx tsc --noEmit && npx vite build`
Expected: Both succeed

- [ ] **Step 4: Final commit (if any fixups needed)**

```bash
git add -A
git commit -m "chore: fix any build/test issues from integration"
```

---

## Dependency Graph

```
Task 1 (shared messages) ──┬──→ Task 4 (app layer) ──→ Task 5 (infra) ──→ Task 7 (API) ──→ Task 8 (K8S) ──→ Task 9 (nuke pack) ──→ Task 10 (Tilt/nginx)
                           │                                                    │
Task 2 (domain) ───────────┤                                                    └──→ Task 14a (handler tests)
                           │
Task 3 (domain tests) ─────┤
                           │
                           ├──→ Task 11 (saga data) ──→ Task 12 (saga steps) ──→ Task 13 (nom handlers)
                           │                                                          │
                           │                                                          ├──→ Task 14 (saga tests)
                           │                                                          │
                           │                                                          └──→ Task 14b (nom handler tests)
                           │
                           └──→ Task 15 (TS types) ──→ Task 16 (Accounting UI) ──→ Task 17 (Dashboard)
                                                                                        │
                                                                                        └──→ Task 18 (verification)
```

**Parallelizable groups:**
- Tasks 2-3 can run in parallel with Task 1 (domain has no message dependency)
- Tasks 11-14b (saga + handler tests) can run in parallel with Tasks 4-10 (accounting backend) after Task 1
- Tasks 15-17 (frontend) can run in parallel with Tasks 4-14b (all backend) after Task 1
- Task 6 (migrations) runs in parallel with Task 5 (infrastructure)
- Task 9 (nuke pack) MUST complete before Task 10 (Tilt/nginx) — Docker builds need updated local NuGet feed
- Task 14a (accounting handler tests) requires Task 7 (API, which creates test project dependencies)
- Task 14b (nomination handler tests) requires Task 13 (creates the handlers being tested)
