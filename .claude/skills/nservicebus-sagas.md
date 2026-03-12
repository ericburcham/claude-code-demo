# NServiceBus Sagas Skill

## Saga Design Rules
- Saga data class must inherit `ContainSagaData`
- Saga data class lives alongside the saga in the Application layer: `src/{Service}/MidstreamHub.{Service}.Application/Sagas/`
- Map incoming messages to saga data using `ConfigureHowToFindSaga`
- Use a unique business identifier as the correlation property (e.g., NominationId)
- The first message type uses `IAmStartedByMessages<T>`, all others use `IHandleMessages<T>`
- Call `MarkAsComplete()` when the workflow is done

## Message Types
- **Commands**: sent to a specific endpoint via `context.Send()`, represent intent (e.g., `ScheduleMovement`)
- **Events**: published via `context.Publish()` or `_messageSession.Publish()`, represent something that happened (e.g., `MovementConfirmed`)
- Commands and events live in `MidstreamHub.Contracts.Messages.Commands` / `.Events` namespaces in the shared `MidstreamHub.Contracts.Messages` NuGet package
- After adding/changing messages, run `nuke pack` to update the local NuGet feed

## Routing
- Commands require explicit routing in the sending endpoint's `Program.cs`:
  `routing.RouteToEndpoint(typeof(CommandType), "MidstreamHub.{TargetService}");`
- Events use pub/sub — no routing needed, subscribers get them automatically

## SQL Persistence & Schema
- All saga tables live in the `nsb` schema — this is its own domain
- Each saga instance is effectively a DDD aggregate root
- **DO NOT rely on `EnableInstallers()`** for table creation — use Fluent Migrator
- Saga tables are created via migrations in `src/NServiceBus/MidstreamHub.NServiceBus.Migrations/`
- When adding a new saga, add a new migration (M0002, M0003, etc.) to this project

### Table Naming Convention
`[nsb].[{EndpointName_dots_to_underscores}_{SagaClassName}]`
Example: `MidstreamHub.Nominations` endpoint + `NominationFulfillmentSaga` → `[nsb].[MidstreamHub_Nominations_NominationFulfillmentSaga]`

### Required Table Columns
```sql
CREATE TABLE [nsb].[{TableName}] (
    Id uniqueidentifier NOT NULL PRIMARY KEY,
    Metadata nvarchar(max) NOT NULL,
    Data nvarchar(max) NOT NULL,
    PersistenceVersion varchar(23) NOT NULL,
    SagaTypeVersion varchar(23) NOT NULL,
    Concurrency int NOT NULL,
    Correlation_{PropertyName} {sql_type}  -- matches saga data correlation property
);
CREATE UNIQUE INDEX IX_{TableName}_Correlation_{PropertyName}
    ON [nsb].[{TableName}] (Correlation_{PropertyName})
    WHERE Correlation_{PropertyName} IS NOT NULL;
```

### Correlation Property Type Mapping
| C# Type | SQL Type |
|---------|----------|
| Guid | uniqueidentifier |
| string | nvarchar(200) |
| int | int |
| long | bigint |

## Compensating Transactions
- When a saga detects a failure or threshold breach, send a compensating command
- Compensating handlers should be idempotent
- Log compensation actions clearly for auditability

## ConversationId
- Automatically flows across all messages in a conversation
- Push into ILogger scope at the start of every handler:
  `using (logger.BeginScope(new Dictionary<string, object> { ["ConversationId"] = context.MessageHeaders[Headers.ConversationId] }))`

## Testing
- Use NServiceBus.Testing package for saga unit tests
- Assert that expected messages are sent/published at each saga step

## Reference Implementation
- Saga: `src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSaga.cs`
- Saga data: `src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSagaData.cs`
- Migration: `src/NServiceBus/MidstreamHub.NServiceBus.Migrations/Migrations/M0001_CreateNsbSchema.cs`
- NServiceBus SQL scripts docs: https://docs.particular.net/persistence/sql/sqlserver-scripts
