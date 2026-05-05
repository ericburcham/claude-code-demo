# CQRS with MediatR Skill

## Commands
- Inherit from `IRequest<TResponse>` where TResponse is the result type
- One handler per command in the Application layer
- Validators in the same folder as the command
- Commands mutate state; always return a result indicating success/failure
- When handlers create domain entities, use **object initializer syntax** (NEVER parameterized constructors)

## Queries
- Inherit from `IRequest<TResponse>`
- Handlers can use read-optimized paths (e.g., Dapper, raw SQL) if needed
- Queries NEVER mutate state

## Pipeline
- `FluentValidationBehavior<TRequest, TResponse>` registered in the MediatR pipeline
- Validation runs automatically before the handler
- Validation failures return RFC 7807 ProblemDetails

## Registration
- Use Autofac `RegisterMediatR()` extension with assembly scanning
- Register FluentValidation validators via `AsClosedTypesOf(typeof(IValidator<>))`

## Naming
- Commands: `Create{Entity}Command`, `Update{Entity}Command`
- Queries: `Get{Entity}Query`, `Get{Entity}ListQuery`
- Handlers: `{CommandOrQuery}Handler`
- Validators: `{CommandOrQuery}Validator`
