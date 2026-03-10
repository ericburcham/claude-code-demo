# NServiceBus Sagas Skill

## Saga Design Rules
- Saga data class must inherit `ContainSagaData`
- Map incoming messages to saga data using `ConfigureHowToFindSaga`
- Use a unique business identifier as the correlation property (e.g., NominationId)
- Call `MarkAsComplete()` when the workflow is done

## Message Types
- **Commands**: sent to a specific endpoint, represent intent (e.g., `ScheduleMovement`)
- **Events**: published, represent something that happened (e.g., `MovementConfirmed`)
- Commands and events live in `MidstreamHub.Contracts` shared NuGet package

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
