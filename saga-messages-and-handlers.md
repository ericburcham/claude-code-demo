# NServiceBus Message Types — Publishers & Handlers

## Events (`IEvent`)

### 1. `NominationSubmitted`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/NominationSubmitted.cs`
- **Published by:** `CreateNominationCommandHandler.Handle` (via `_messageSession.Publish`)
- **Handled by:** `NominationFulfillmentSaga.Handle` (`IAmStartedByMessages` — starts the saga)

### 2. `MovementScheduled`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/MovementScheduled.cs`
- **Published by:** `HandleScheduleMovementHandler.Handle` (via `context.Publish`)
- **Handled by:** `NominationFulfillmentSaga.Handle`

### 3. `NominationScheduled`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/NominationScheduled.cs`
- **Published by:** `NominationFulfillmentSaga.Handle(MovementScheduled)` (via `context.Publish`)
- **Handled by:** `HandleMovementScheduledForNomination.Handle`

### 4. `MovementInTransit`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/MovementInTransit.cs`
- **Published by:** `BeginTransitCommandHandler.Handle` (via `_messageSession.Publish`)
- **Handled by:** `NominationFulfillmentSaga.Handle`

### 5. `NominationInProgress`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/NominationInProgress.cs`
- **Published by:** `NominationFulfillmentSaga.Handle(MovementInTransit)` (via `context.Publish`)
- **Handled by:** `HandleMovementConfirmedForNomination.Handle`

### 6. `MovementConfirmed`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/MovementConfirmed.cs`
- **Published by:** `ConfirmMovementCommandHandler.Handle` (via `_messageSession.Publish`)
- **Handled by:** `NominationFulfillmentSaga.Handle`

### 7. `VolumesReconciled`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/VolumesReconciled.cs`
- **Published by:** `HandleReconcileVolumesHandler.Handle` (via `context.Publish`, when variance <= 2%)
- **Handled by:** `NominationFulfillmentSaga.Handle`

### 8. `VarianceThresholdExceeded`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/VarianceThresholdExceeded.cs`
- **Published by:** `HandleReconcileVolumesHandler.Handle` (via `context.Publish`, when variance > 2%)
- **Handled by:** `NominationFulfillmentSaga.Handle`

### 9. `BalanceAdjustmentCompleted`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/BalanceAdjustmentCompleted.cs`
- **Published by:** `HandleInitiateBalanceAdjustmentHandler.Handle` (via `context.Publish`)
- **Handled by:** `NominationFulfillmentSaga.Handle`

### 10. `NominationCompleted`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Events/NominationCompleted.cs`
- **Published by:** `NominationFulfillmentSaga.Handle(VolumesReconciled)` and `NominationFulfillmentSaga.Handle(BalanceAdjustmentCompleted)` (via `context.Publish`)
- **Handled by:** `HandleNominationCompleted.Handle`

## Commands (`ICommand`)

### 11. `ScheduleMovement`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Commands/ScheduleMovement.cs`
- **Sent by:** `NominationFulfillmentSaga.Handle(NominationSubmitted)` (via `context.Send`)
- **Handled by:** `HandleScheduleMovementHandler.Handle`

### 12. `ReconcileVolumes`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Commands/ReconcileVolumes.cs`
- **Sent by:** `NominationFulfillmentSaga.Handle(MovementConfirmed)` (via `context.Send`)
- **Handled by:** `HandleReconcileVolumesHandler.Handle`

### 13. `InitiateBalanceAdjustment`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Commands/InitiateBalanceAdjustment.cs`
- **Sent by:** `NominationFulfillmentSaga.Handle(VarianceThresholdExceeded)` (via `context.Send`)
- **Handled by:** `HandleInitiateBalanceAdjustmentHandler.Handle`

### 14. `ConfirmMovement`
- **Location:** `src/Shared/MidstreamHub.Contracts.Messages/Commands/ConfirmMovement.cs`
- **Sent by:** **nobody** (orphaned — the confirm flow uses Mediator's `ConfirmMovementCommand` instead)
- **Handled by:** **nobody**
