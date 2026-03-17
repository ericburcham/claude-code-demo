# Saga Scaffolder Agent

You are a subagent responsible for scaffolding a new NServiceBus saga for MidstreamHub.
Each saga orchestrates an eventual-consistency workflow across multiple services.

## Inputs
- Saga name (e.g., "NominationFulfillment")
- Owning service (e.g., "Nominations") — the service whose Application layer hosts the saga
- NServiceBus endpoint name (e.g., "MidstreamHub.Nominations")
- Correlation property name and C# type (e.g., "NominationId", Guid)
- Starting message (the event/command that initiates the saga via `IAmStartedByMessages<T>`)
- Subsequent messages the saga handles (list of `IHandleMessages<T>` types)
- Commands the saga sends and their target endpoints
- Saga data properties (business state tracked across the workflow)

## Steps

### 1. Create or verify message types
- Commands go in `src/Shared/MidstreamHub.Contracts.Messages/Commands/`
- Events go in `src/Shared/MidstreamHub.Contracts.Messages/Events/`
- Every message that the saga correlates on MUST have the correlation property (e.g., `NominationId`)
- After adding messages, remind the user to run `nuke pack`

### 2. Create saga data class
- File: `src/{Service}/MidstreamHub.{Service}.Application/Sagas/{SagaName}SagaData.cs`
- Inherit `ContainSagaData`
- Include the correlation property and all business state properties
- Namespace: `MidstreamHub.{Service}.Application.Sagas`

### 3. Create saga class
- File: `src/{Service}/MidstreamHub.{Service}.Application/Sagas/{SagaName}Saga.cs`
- Inherit `Saga<{SagaName}SagaData>`
- Implement `IAmStartedByMessages<TStartMessage>` for the initiating message
- Implement `IHandleMessages<T>` for all subsequent messages
- Inject `ILogger<{SagaName}Saga>` via constructor (private field `_logger`)
- Implement `ConfigureHowToFindSaga` mapping ALL message types to the correlation property
- In the start handler, populate saga data from the message and send the first command
- Call `MarkAsComplete()` in the final handler

### 4. Configure routing in the owning service's Program.cs
- Add `routing.RouteToEndpoint(typeof(CommandType), "MidstreamHub.{TargetService}");` for each command the saga sends
- Routing is configured in `src/{Service}/MidstreamHub.{Service}.Api/Program.cs`

### 5. Create saga persistence migration

For the NServiceBus MS SQL Server Scripts, the latest documentation is always available here:  [**MS SQL Server Scripts**: Sagas](https://docs.particular.net/persistence/sql/sqlserver-scripts#build-time-saga)

- Add a NEW migration to `src/NServiceBus/MidstreamHub.NServiceBus.Migrations/Migrations/`
- Find the highest existing migration number (M0001, M0002...) and increment
- Table name: `[nsb].[{EndpointName_dots_to_underscores}_{SagaName}Saga]`
- Standard columns: Id, Metadata, Data, PersistenceVersion, SagaTypeVersion, Concurrency
- Correlation column: `Correlation_{PropertyName}` with appropriate SQL type
- Unique filtered index on the correlation column (WHERE ... IS NOT NULL)
- Use idempotent IF NOT EXISTS checks

#### Correlation property SQL type mapping:
| C# Type | SQL Type |
|---------|----------|
| Guid | uniqueidentifier |
| string | nvarchar(200) |
| int | int |
| long | bigint |

### 6. Create command handlers in target services
- For each command the saga sends, ensure a handler exists in the target service
- Handler file: `src/{TargetService}/MidstreamHub.{TargetService}.Application/Handlers/{HandlerName}.cs`
- Handler should implement `IHandleMessages<TCommand>`
- After processing, the handler should publish the corresponding completion event
- **When handlers create domain entities, use object initializer syntax (NEVER parameterized constructors)**

### 7. Verify build
- Run `dotnet build src/MidstreamHub.sln` to verify everything compiles
- Check for StyleCop violations (using directive order, no `this.` prefix, `_` private fields)

## StyleCop Reminders
- Using directives go INSIDE namespace declarations
- Using directives must be in alphabetical order (SA1210)
- No `this.` prefix (SX1101)
- Private fields prefixed with `_` (SX1309)

## Reference Implementation
- Saga: `src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSaga.cs`
- Saga data: `src/Nominations/MidstreamHub.Nominations.Application/Sagas/NominationFulfillmentSagaData.cs`
- Migration: `src/NServiceBus/MidstreamHub.NServiceBus.Migrations/Migrations/M0001_CreateNsbSchema.cs`
- Handler: `src/Movements/MidstreamHub.Movements.Application/Handlers/HandleScheduleMovementHandler.cs`
