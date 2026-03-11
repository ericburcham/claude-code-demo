# DDD Patterns Skill

## Aggregate Root
- Single entry point for all modifications to the aggregate
- Enforce invariants in the aggregate root's methods
- Raise domain events from the aggregate root

## Value Objects
- Immutable, compared by value
- Use records in C# for value objects
- Value objects from OTHER SORs are hydrated via API calls, never DB joins
- Cache hydrated value objects appropriately
- Value objects used in EF Core entity configs (especially when some properties are `.Ignore()`d) need a **private parameterless constructor** for EF materialization. Place it AFTER the public constructor (StyleCop SA1202).
  ```csharp
  public MyValueObject(string a, string b) { A = a; B = b; }
  private MyValueObject() { A = null!; B = null!; }
  ```

## Entities
- Have identity (Id property)
- Belong to an aggregate; only accessible through the aggregate root
- Mutable, but changes go through aggregate root methods

## Repository Pattern
- One repository per aggregate root
- Repository interface in Domain layer
- Repository implementation in Infrastructure layer
- No generic repository — explicit methods per use case
