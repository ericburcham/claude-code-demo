# Accounting Service & Saga Completion Design

**Date**: 2026-03-12
**Status**: Approved
**Scope**: Accounting service backend, saga completion (steps 3-6), Accounting UI, Dashboard final update

## Overview

Build the Accounting service as the fourth and final SOR in the MidstreamHub pipeline. Wire it into the NominationFulfillmentSaga to complete the end-to-end flow: Nomination → Movement → Reconciliation → (optional Adjustment) → Completion. Replace the Accounting UI placeholder with a balance period table and detail drawer, and finalize the Dashboard with real Accounting data and summary stat cards.

## Decisions

| Decision | Choice | Rationale |
|----------|--------|-----------|
| Saga completion signal | Publish `NominationCompleted` event, handle in Nominations service | Event-driven, proper DDD/eventual-consistency |
| Accounting detail view | Right-side drawer | Consistency with Movements pattern |
| Nomination number in DTO | Server-side hydration via typed HTTP client | Established value-object-hydration pattern |
| `VariancePercent` on events | Add to both `VolumesReconciled` and `VarianceThresholdExceeded` | Events unpublished; field genuinely useful for logging and UI |
| Nomination entity state transitions | Add NServiceBus handlers for intermediate status updates | Entity state machine requires Submitted → Scheduled → InProgress → Completed; saga alone doesn't maintain entity state |
| Dockerfiles | Reuse shared `Dockerfile.api` and `Dockerfile.migrations` (parameterized via `SERVICE_NAME` arg) | All services use the same shared Dockerfiles |

---

## Workstream 1: Accounting Service Backend

### Domain Layer

**BalancePeriodStatus enum**: `Pending`, `Reconciled`, `AdjustmentRequired`, `Adjusted`

**BalancePeriod aggregate** (inherits `AggregateRoot<Guid>`):

| Property | Type | Notes |
|----------|------|-------|
| Id | Guid | PK |
| PeriodStart | DateTime | From ReconcileVolumes command |
| PeriodEnd | DateTime | From ReconcileVolumes command |
| NominationId | Guid | |
| MovementId | Guid | |
| PlannedVolumeAmount | decimal | |
| ActualVolumeAmount | decimal | |
| UnitOfMeasure | string | Single field — both volumes share the same UoM (from ReconcileVolumes command) |
| Variance | decimal | Calculated: Actual - Planned |
| VariancePercent | decimal | Calculated: if Planned == 0 then 0, else (Actual - Planned) / Planned * 100 |
| Status | BalancePeriodStatus | |
| AdjustmentVolumeAmount | decimal? | Nullable |
| AdjustmentReason | string? | Nullable |

**Methods:**
- Constructor: takes all required fields, calculates Variance and VariancePercent, sets Status = Pending
- `Reconcile(decimal thresholdPercent)`: if abs(VariancePercent) <= threshold → Reconciled; else → AdjustmentRequired
- `ApplyAdjustment(decimal volume, string reason)`: guard Status == AdjustmentRequired, sets AdjustmentVolumeAmount and AdjustmentReason, Status = Adjusted. Unit of measure is already on the entity (same as planned/actual).

**Schema**: `accounting` (isolated per convention)

### NServiceBus Handlers

**HandleReconcileVolumes** (`IHandleMessages<ReconcileVolumes>`):
1. Create BalancePeriod from command data
2. Call `Reconcile(2.0m)` (hardcoded 2% threshold)
3. Save to repository
4. If Reconciled → publish `VolumesReconciled { BalancePeriodId, NominationId, Variance, VariancePercent }`
5. If AdjustmentRequired → publish `VarianceThresholdExceeded { BalancePeriodId, NominationId, Variance, ThresholdPercent = 2.0m, VariancePercent }`
6. Log: "Reconciliation for Movement {MovementId}: variance {VariancePercent}%"

**HandleInitiateBalanceAdjustment** (`IHandleMessages<InitiateBalanceAdjustment>`):
1. Load BalancePeriod by BalancePeriodId (PK lookup)
2. Call `ApplyAdjustment(VarianceVolume, Reason)`
3. Save
4. Publish `BalanceAdjustmentCompleted { BalancePeriodId, NominationId = entity.NominationId, AdjustmentVolume }`
5. Log: "Balance adjustment applied: {AdjustmentVolume} bbl, reason: {Reason}"

### API Endpoints (`/api/accounting/`)

| Method | Route | Handler | Returns |
|--------|-------|---------|---------|
| GET | /balance-periods | GetBalancePeriodsQuery | List\<BalancePeriodDto\> |
| GET | /balance-periods/{id} | GetBalancePeriodByIdQuery | BalancePeriodDto or 404 |

**BalancePeriodDto**: All entity fields + `nominationNumber` (hydrated via `INominationsApiClient`).

### Infrastructure

- `AccountingDbContext` with `BalancePeriods` DbSet, schema = "accounting"
- `BalancePeriodConfiguration`: entity config with column mappings, indexes on NominationId and MovementId
- `BalancePeriodRepository` implements `IBalancePeriodRepository`
- `NominationsApiClient` implements `INominationsApiClient` (interface defined in Application layer at `Application/Services/INominationsApiClient.cs`, matching the Movements service `IContractsApiClient` pattern) — typed HTTP client for nomination number hydration

### Migrations

- `M0001_CreateAccountingSchema` — `CREATE SCHEMA [accounting]`
- `M0002_CreateBalancePeriodsTable` — table with all columns, indexes
- `AccountingVersionTableMetaData` — overrides SchemaName to "accounting"

### NServiceBus Endpoint

Endpoint name: `"MidstreamHub.Accounting"` — matches the routing already configured in Nominations service (`Program.cs` lines 54-55). This is critical for `ReconcileVolumes` and `InitiateBalanceAdjustment` commands to route correctly.

### Dockerfiles

No new Dockerfiles needed. The shared `Dockerfile.api` and `Dockerfile.migrations` at the repo root are parameterized via `SERVICE_NAME` build arg. Tiltfile passes `build_args={"SERVICE_NAME": "Accounting"}`.

### K8S & Tilt

- `k8s/services/accounting-api.yaml` — Deployment + Service, port 5004 → 8080
- `k8s/migrations/accounting-migrations.yaml` — Job with initContainers wait-for-db pattern
- Tiltfile: add "accounting" to ACTIVE_SERVICES, SERVICE_PORTS[accounting] = 5004
- Tiltfile: add `"accounting-api"` to nginx-ingress `resource_deps`
- Nginx: `upstream accounting_api` block + `location /api/accounting` block (no trailing slashes, cache-control headers)
- `k8s/services/accounting-api.yaml`: set env var `NominationsApi__BaseUrl: "http://nominations-api:5002"` (Accounting service calls Nominations API for nomination number hydration). Follows per-service env var pattern — NOT in configmap, which only holds shared infrastructure values.

### Build Prerequisite

Since shared messages are modified (`VolumesReconciled`, `VarianceThresholdExceeded`) and added (`NominationCompleted`), run `nuke pack` to rebuild the local NuGet feed before the Accounting service can restore. This must happen before Docker builds.

---

## Workstream 2: Complete the Saga

### New Shared Message

```
NominationCompleted : IEvent
  NominationId: Guid
  CompletedDate: DateTime
```

### Event Modifications (unpublished, safe to change)

**VolumesReconciled** — add `VariancePercent: decimal`
**VarianceThresholdExceeded** — add `VariancePercent: decimal`

### Saga Data Additions

| Property | Type | Set In |
|----------|------|--------|
| ScheduledDate | DateTime | Step 1 (from NominationDate) |
| BalancePeriodId | Guid | Step 5 (from VarianceThresholdExceeded) |

### Saga Step Implementations

**Step 1 (update)** — Store `Data.ScheduledDate = message.NominationDate` into saga data for later use by Step 3's `ReconcileVolumes.PeriodStart`. The value is already passed to `ScheduleMovement` but not persisted in saga data.

**Step 3 — Handle MovementConfirmed:**
- Store `Data.ActualVolume = message.ActualVolume`
- Set `Data.Status = "AwaitingReconciliation"`
- Send `ReconcileVolumes { MovementId, NominationId, PlannedVolume = Data.NominatedVolume, ActualVolume = message.ActualVolume, UnitOfMeasure = Data.UnitOfMeasure, PeriodStart = Data.ScheduledDate, PeriodEnd = message.MeasurementTimestamp }`
- Log: "Movement {MovementId} confirmed, sending for reconciliation"

**Step 4 — Handle VolumesReconciled:**
- Set `Data.Status = "Completed"`
- Publish `NominationCompleted { NominationId, CompletedDate = DateTime.UtcNow }`
- Log: "Volumes reconciled for Nomination {NominationId}, variance {VariancePercent}%. Saga complete."
- Call `MarkAsComplete()`

**Step 5 — Handle VarianceThresholdExceeded:**
- Store `Data.BalancePeriodId = message.BalancePeriodId`
- Set `Data.Status = "AdjustmentRequired"`
- Send `InitiateBalanceAdjustment { BalancePeriodId, VarianceVolume = message.Variance, UnitOfMeasure = Data.UnitOfMeasure, Reason = "Automatic adjustment: variance of {VariancePercent}% exceeds {ThresholdPercent}% threshold" }`
- Log: "Variance {VariancePercent}% exceeds threshold, initiating balance adjustment"

**Step 6 — Handle BalanceAdjustmentCompleted:**
- Set `Data.Status = "Completed"`
- Publish `NominationCompleted { NominationId, CompletedDate = DateTime.UtcNow }`
- Log: "Balance adjustment completed for Nomination {NominationId}. Saga complete."
- Call `MarkAsComplete()`

### Saga Correlation

No changes needed — NominationCompleted is published by the saga, not handled by it.

### Nominations Service Changes

**Nomination entity state machine**: The entity enforces Submitted → Scheduled → InProgress → Completed transitions. The saga orchestrates the workflow but doesn't maintain entity state. Separate NServiceBus handlers in the Nominations Application layer handle intermediate events to keep the entity in sync. Events support multiple subscribers — the saga handles orchestration, these handlers handle entity state.

**New handler**: `HandleMovementScheduledForNomination` (`IHandleMessages<MovementScheduled>`)
1. Load Nomination by NominationId
2. Call `nomination.MarkScheduled()`
3. Save
4. Log: "Nomination {NominationId} marked as Scheduled"

**New handler**: `HandleMovementConfirmedForNomination` (`IHandleMessages<MovementConfirmed>`)
1. Load Nomination by NominationId
2. Call `nomination.MarkInProgress()`
3. Save
4. Log: "Nomination {NominationId} marked as InProgress"

**New handler**: `HandleNominationCompleted` (`IHandleMessages<NominationCompleted>`)
1. Load Nomination by NominationId
2. Call `nomination.Complete()`
3. Save
4. Log: "Nomination {NominationId} marked as Completed"

**No entity changes needed**: The `Complete()`, `MarkScheduled()`, and `MarkInProgress()` methods already exist on the Nomination entity with proper guards.

### Saga Tests

| Test Case | Asserts |
|-----------|---------|
| Happy path (variance <= 2%) | NominationSubmitted → MovementScheduled → MovementConfirmed → VolumesReconciled → publishes NominationCompleted + MarkAsComplete |
| Adjustment path (variance > 2%) | ...→ MovementConfirmed → VarianceThresholdExceeded → sends InitiateBalanceAdjustment → BalanceAdjustmentCompleted → publishes NominationCompleted + MarkAsComplete |
| Step 1 data | ScheduledDate stored from NominationDate |
| Step 3 data | ActualVolume stored, ReconcileVolumes command fields populated from saga data |
| Step 5 data | BalancePeriodId stored, Reason string contains VariancePercent and ThresholdPercent |

### Nomination Entity Handler Tests

| Test Case | Asserts |
|-----------|---------|
| HandleMovementScheduledForNomination | Loads Nomination, calls MarkScheduled(), status = Scheduled |
| HandleMovementConfirmedForNomination | Loads Nomination (Scheduled), calls MarkInProgress(), status = InProgress |
| HandleNominationCompleted | Loads Nomination (InProgress), calls Complete(), status = Completed |

---

## Workstream 3: Accounting UI + Dashboard

### TypeScript Types

```typescript
BalancePeriodDto {
  id, nominationId, nominationNumber, movementId,
  periodStart, periodEnd,
  plannedVolumeAmount, actualVolumeAmount, unitOfMeasure,
  variance, variancePercent,
  status: BalancePeriodStatus,
  adjustmentVolumeAmount: number | null,
  adjustmentReason: string | null
}

BalancePeriodStatus = 'Pending' | 'Reconciled' | 'AdjustmentRequired' | 'Adjusted'
```

### API Client (`accountingApi.ts`)

- `getBalancePeriods()` → GET /api/accounting/balance-periods
- `getBalancePeriod(id)` → GET /api/accounting/balance-periods/{id}

### Accounting Page

**Table columns**: Period (date range), Nomination #, Planned Vol, Actual Vol, Variance, Variance %, Status

**Variance % color-coding** (inline style on cell):
- Green (`--green-500`): abs < 1%
- Yellow (`--yellow-500`): abs 1-2%
- Red (`--red-500`): abs > 2%

**StatusBadge colorOverrides**:
- Pending → blue
- Reconciled → green
- AdjustmentRequired → orange
- Adjusted → purple

**Drawer** (right-side slide-in, same as Movements):
- Header with status badge
- Detail grid: period dates, movement ID, nomination number, volumes, variance
- Conditional adjustment section: if Adjusted, show adjustment volume and reason
- No action form (reconciliation is automatic)

**Polling**: 5-second interval via useCallback + setInterval.

**CSS Module** (`Accounting.module.css`): Base classes from Movements pattern + variance color utilities.

### Dashboard Updates

**Data fetching**: Add `accountingApi.getBalancePeriods()` to Promise.all in loadData.

**Pipeline stage**: Accounting count = `balancePeriods.length` (replace hardcoded 0).

**Activity feed**: Add balance period items with type `'Accounting'`, ACCOUNTING_COLORS override map.

**New stat cards** (two additions):
- "Total Volume Moved" — sum of actualVolumeAmount across Confirmed movements
- "Average Variance %" — mean of abs(variancePercent) across all balance periods

**NominationCompleted**: Handled naturally — Nomination entity status updates to Completed, next poll picks it up with green "Completed" badge in feed.

---

## File Inventory

### New Files (Accounting Service — 7 .csproj files + source files)

**Api layer** (`src/Accounting/MidstreamHub.Accounting.Api/`):
- `MidstreamHub.Accounting.Api.csproj`
- `Program.cs`
- `Endpoints/AccountingEndpoints.cs`
- `Modules/AccountingModule.cs` (top-level Autofac module)

**Application layer** (`src/Accounting/MidstreamHub.Accounting.Application/`):
- `MidstreamHub.Accounting.Application.csproj`
- `AccountingApplicationModule.cs`
- `DTOs/BalancePeriodDto.cs`
- `Queries/GetBalancePeriods/GetBalancePeriodsQuery.cs`
- `Queries/GetBalancePeriods/GetBalancePeriodsQueryHandler.cs`
- `Queries/GetBalancePeriodById/GetBalancePeriodByIdQuery.cs`
- `Queries/GetBalancePeriodById/GetBalancePeriodByIdQueryHandler.cs`
- `Handlers/HandleReconcileVolumesHandler.cs`
- `Handlers/HandleInitiateBalanceAdjustmentHandler.cs`
- `Services/INominationsApiClient.cs` (interface, matches Movements `IContractsApiClient` placement)

**Domain layer** (`src/Accounting/MidstreamHub.Accounting.Domain/`):
- `MidstreamHub.Accounting.Domain.csproj`
- `Entities/BalancePeriod.cs`
- `Enums/BalancePeriodStatus.cs`
- `Repositories/IBalancePeriodRepository.cs`

**Infrastructure layer** (`src/Accounting/MidstreamHub.Accounting.Infrastructure/`):
- `MidstreamHub.Accounting.Infrastructure.csproj`
- `AccountingInfrastructureModule.cs`
- `Persistence/AccountingDbContext.cs`
- `Persistence/Configurations/BalancePeriodConfiguration.cs`
- `Repositories/BalancePeriodRepository.cs`
- `HttpClients/NominationsApiClient.cs` (implements interface from Application layer)

**Migrations** (`src/Accounting/MidstreamHub.Accounting.Migrations/`):
- `MidstreamHub.Accounting.Migrations.csproj`
- `Migrations/M0001_CreateAccountingSchema.cs`
- `Migrations/M0002_CreateBalancePeriodsTable.cs`

**Migrations Runner** (`src/Accounting/MidstreamHub.Accounting.Migrations.Runner/`):
- `MidstreamHub.Accounting.Migrations.Runner.csproj`
- `Program.cs`
- `AccountingVersionTableMetaData.cs`

**Tests** (`src/Accounting/MidstreamHub.Accounting.Tests/`):
- `MidstreamHub.Accounting.Tests.csproj`
- `Unit/Domain/BalancePeriodTests.cs`
- `Unit/Application/HandleReconcileVolumesHandlerTests.cs`
- `Unit/Application/HandleInitiateBalanceAdjustmentHandlerTests.cs`

**K8S manifests**:
- `k8s/services/accounting-api.yaml`
- `k8s/migrations/accounting-migrations.yaml`

### New Files (Nominations Service)
- `src/Nominations/MidstreamHub.Nominations.Application/Handlers/HandleMovementScheduledForNomination.cs`
- `src/Nominations/MidstreamHub.Nominations.Application/Handlers/HandleMovementConfirmedForNomination.cs`
- `src/Nominations/MidstreamHub.Nominations.Application/Handlers/HandleNominationCompleted.cs`

### New Files (Shared)
- `src/Shared/MidstreamHub.Contracts.Messages/Events/NominationCompleted.cs`

### New Files (UI)
- `src/Web/midstreamhub-ui/src/pages/Accounting.module.css`

### Modified Files
- `src/Shared/MidstreamHub.Contracts.Messages/Events/VolumesReconciled.cs` — add VariancePercent
- `src/Shared/MidstreamHub.Contracts.Messages/Events/VarianceThresholdExceeded.cs` — add VariancePercent
- `src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSaga.cs` — implement steps 3-6
- `src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSagaData.cs` — add ScheduledDate, BalancePeriodId
- `src/Web/midstreamhub-ui/src/types/index.ts` — add BalancePeriodDto, BalancePeriodStatus
- `src/Web/midstreamhub-ui/src/api/accountingApi.ts` — replace placeholder
- `src/Web/midstreamhub-ui/src/pages/Accounting.tsx` — replace placeholder
- `src/Web/midstreamhub-ui/src/pages/Dashboard.tsx` — add accounting data, stat cards, feed items
- `Tiltfile` — add accounting to ACTIVE_SERVICES, add accounting-api to nginx resource_deps
- `k8s/infrastructure/nginx-ingress.yaml` — add accounting upstream + location
- `src/MidstreamHub.sln` — add Accounting projects
