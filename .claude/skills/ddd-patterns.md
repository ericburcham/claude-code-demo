# DDD Patterns Skill

## CRITICAL: No Parameterized Constructors — EVER

**NEVER create parameterized constructors on domain entities, aggregate roots, or value objects.**

All domain objects MUST be constructed using the **implicit default (parameterless) constructor + object initializer syntax**. No exceptions. No "just this once." No "for convenience." NEVER.

### Property setter strategy:
- `init` — Properties set at creation time, never modified after. Allows object initializer syntax but prevents later mutation.
- `private set` — Properties modified by domain methods (Status, RejectionReason, etc.). EF Core can set these via backing fields during materialization.

### Why:
EF Core's constructor binding logic selects parameterized constructors over private parameterless ones during entity materialization. When a parameterized constructor hardcodes an initial value (e.g., `Status = Draft`), EF Core does NOT overwrite it with the actual DB value. This causes APIs to silently return wrong data. Object initializer syntax with `init`/`private set` avoids this entirely.

### Correct:
```csharp
public class Contract : AggregateRoot<Guid>
{
    public string ContractNumber { get; init; } = string.Empty;
    public Guid CounterpartyId { get; init; }
    public ContractStatus Status { get; private set; }  // default(ContractStatus) = Draft
}

// Creation:
var contract = new Contract
{
    Id = Guid.NewGuid(),
    ContractNumber = "CTR-2025-001",
    CounterpartyId = counterpartyId,
};
```

### WRONG — never do this:
```csharp
public class Contract : AggregateRoot<Guid>
{
    public Contract(Guid id, string contractNumber, Guid counterpartyId)
    {
        Id = id;
        ContractNumber = contractNumber;
        CounterpartyId = counterpartyId;
        Status = ContractStatus.Draft;  // BUG: EF Core won't overwrite this
    }
}
```

## Aggregate Root
- Single entry point for all modifications to the aggregate
- Enforce invariants in the aggregate root's methods
- Raise domain events from the aggregate root

## Value Objects
- Immutable, compared by value
- Use records in C# for value objects
- Value objects from OTHER SORs are hydrated via API calls, never DB joins
- Cache hydrated value objects appropriately
- Value objects used in EF Core entity configs need `init` setters, NOT parameterized constructors

## Entities
- Have identity (Id property)
- Belong to an aggregate; only accessible through the aggregate root
- Mutable, but changes go through aggregate root methods
- NEVER use parameterized constructors — use object initializer syntax

## Repository Pattern
- One repository per aggregate root
- Repository interface in Domain layer
- Repository implementation in Infrastructure layer
- No generic repository — explicit methods per use case
