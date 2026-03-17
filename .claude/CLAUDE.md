# MidstreamHub — Claude Code Instructions

## Project Overview

MidstreamHub is a midstream oil & gas NGL operations platform built as a distributed
microservice system using .NET 10, NServiceBus, and a React frontend.

## Architecture Principles

- **CLEAN Architecture**: Each service follows CLEAN layering (Api → Application → Domain → Infrastructure)
- **CQRS**: Commands and queries are separate, dispatched via MediatR
- **DDD**: Each System of Record owns its aggregate root, entities, and value objects
- **Schema Isolation**: Each SOR has its own database schema; NO cross-schema queries
- **Value Object Hydration**: Other SOR data is obtained via HTTP API calls, never direct DB access
- **12-Factor App**: Config via environment variables and user-secrets, stateless processes
- **Eventual Consistency**: NServiceBus sagas coordinate cross-SOR workflows

## Technology Stack

| Concern | Technology |
|---------|-----------|
| Runtime | .NET 10 |
| API Style | Minimal APIs |
| DI Container | Autofac (one Module per service layer) |
| Mediator | MediatR |
| Validation | FluentValidation (in MediatR pipeline) |
| ORM | EF Core (no EF migrations) |
| Schema Migrations | Fluent Migrator (isolated class libraries, K8S jobs) |
| Messaging | NServiceBus (RabbitMQ transport, SQL persistence) |
| Testing | NUnit + TestContainers |
| Build | Nuke |
| Logging | Microsoft.Extensions.Logging, JSON console, ConversationId in scope |
| Styling | StyleCop (ruleset in src/) |
| Frontend | Vite + React + TypeScript |
| Package Mgmt | Central package management (Directory.Packages.props) |

## Domain Entity & Aggregate Construction — MANDATORY

**NEVER use parameterized constructors on domain entities, aggregate roots, or value objects.** This is an absolute rule with zero exceptions.

- All domain entities, aggregates, and aggregate roots MUST use the **implicit default (parameterless) constructor + object initializer syntax**
- Properties set only at creation time use `init` setters
- Properties modified by domain methods use `private set`
- Status properties use `private set` — their default enum value (position 0) represents the initial state
- Variance/computed properties that are set once at creation use `init`
- EF Core materializes entities using the parameterless constructor and sets properties via backing fields

**Correct:**
```csharp
var entity = new MyEntity
{
    Id = Guid.NewGuid(),
    Name = "example",
    CreatedDate = DateTime.Now,
};
```

**WRONG — never do this:**
```csharp
var entity = new MyEntity(Guid.NewGuid(), "example", DateTime.Now);
```

This applies everywhere: handlers, seeders, tests, helpers — every call site that creates a domain object.

## Coding Standards

- All code MUST pass StyleCop analysis using the ruleset at `src/StyleCopAnalyzers.ruleset`
- Do NOT prefix local calls with `this.` (SX1101 enforced)
- Private fields MUST start with underscore `_` (SX1309 enforced)
- Using directives go INSIDE namespace declarations
- Use `Directory.Build.props` for shared project properties
- Use `Directory.Packages.props` for all package version management
- Autofac modules: one per CLEAN layer per service (e.g., `ContractsDomainModule`, `ContractsInfrastructureModule`)
- FluentValidation validators registered via Autofac assembly scanning
- MediatR handlers registered via Autofac assembly scanning
- All API endpoints return RFC 7807 ProblemDetails on error
- All configuration via environment variables; local dev uses user-secrets
- Connection strings use the key pattern: `ConnectionStrings__{ServiceName}`

## NServiceBus Conventions

- Commands: `MidstreamHub.Contracts.Messages.Commands` namespace pattern
- Events: `MidstreamHub.Contracts.Messages.Events` namespace pattern
- Saga data classes live alongside the saga in the Application layer
- ConversationId is automatically propagated; push it into ILogger scope in handlers
- Transport: RabbitMQ with conventional routing
- Persistence: SQL (uses the same SQL Server, separate `nsb` schema)

## File Organization

- Each SOR service follows the structure: `src/{SorName}/MidstreamHub.{SorName}.{Layer}/`
- Shared packages: `src/Shared/MidstreamHub.{PackageName}/`
- K8S manifests: `k8s/{infrastructure|migrations|services}/`
- React app: `src/Web/midstreamhub-ui/`
- Nuke build: `build/Build.cs`

## Docker & Tilt Conventions

- **Local NuGet feed**: `src/nuget.config` references `../local-nuget` (relative path). Inside Docker (`WORKDIR /src`), this resolves to `/local-nuget`. All Dockerfiles must `COPY local-nuget/ /local-nuget/` and Tilt `only` filters must include `"local-nuget"`.
- **Corporate proxy SSL cert (.NET/Debian)**: Containers cannot reach nuget.org without the proxy root cert at `docker/certs/RootCert.pem`. .NET Dockerfiles (Debian-based) must COPY it to `/usr/local/share/ca-certificates/RootCert.crt` and run `update-ca-certificates` BEFORE any `dotnet restore`.
- **Corporate proxy SSL cert (Node/Alpine)**: Alpine images do NOT ship `ca-certificates`, and `apk` cannot install it behind the proxy (chicken-and-egg). Instead, manually append the cert to Alpine's CA bundle and set `NODE_EXTRA_CA_CERTS`:
  ```dockerfile
  COPY docker/certs/RootCert.pem /usr/local/share/ca-certificates/RootCert.crt
  RUN cp /usr/local/share/ca-certificates/RootCert.crt /etc/ssl/certs/RootCert.pem && \
      cat /usr/local/share/ca-certificates/RootCert.crt >> /etc/ssl/certs/ca-certificates.crt
  ENV NODE_EXTRA_CA_CERTS=/usr/local/share/ca-certificates/RootCert.crt
  ```
- Tilt `only` filters must include `"docker/certs"` in ALL `docker_build` blocks (including web-ui).
- **Database creation**: SQL Server does not auto-create the `MidstreamHub` database. Every migration K8S Job must include an `initContainers` entry using `mcr.microsoft.com/mssql-tools:latest` that waits for SQL Server readiness and runs `IF DB_ID('MidstreamHub') IS NULL CREATE DATABASE [MidstreamHub]`. See `k8s/migrations/contracts-migrations.yaml` as the reference template.
- **Tiltfile ACTIVE_SERVICES**: Only add a service when ALL its required artifacts exist (k8s manifests, source projects, Dockerfiles). Missing files cause Tilt load errors.
- **No `--no-restore`**: Do not use `--no-restore` on `dotnet publish` in Dockerfiles to avoid stale NuGet cache issues.
- **Tilt port-forwards**: All .NET containers listen on port 8080 (`ASPNETCORE_URLS=http://+:8080`). Tilt `port_forwards` must map `hostPort:8080`, NOT `hostPort:hostPort`. Example: `port_forwards=["%d:8080" % port]`.

## Nginx Reverse Proxy Conventions

- **No trailing slashes** on `location` directives or `proxy_pass` URIs. Nginx auto-redirects requests missing a trailing slash with a 301 that exposes internal K8S hostnames via the `Location` header.
- **Cache-control headers**: All API `location` blocks must include `add_header Cache-Control "no-cache, no-store, must-revalidate" always;` and `add_header Pragma "no-cache" always;` to prevent browsers from caching stale redirects.
- When adding a new service route, add both an `upstream` block and a `location` block (without trailing slashes) with cache-control headers.

## Vite / React Frontend Conventions

- **Env var naming**: NEVER use `VITE_` prefix for server-side-only variables in `vite.config.ts`. Vite exposes `VITE_`-prefixed vars to client code via `import.meta.env`, which can leak internal hostnames to the browser. Use non-prefixed names (e.g., `API_PROXY_TARGET`) for server-only config.
- **Proxy autoRewrite**: The Vite dev server proxy must include `autoRewrite: true` to rewrite `Location` headers in backend redirect responses, preventing internal K8S hostnames from leaking to the browser.
- **Frontend-backend alignment**: Dropdown/select values in React components must exactly match backend enum values. Reference enums in `src/{Service}/MidstreamHub.{Service}.Domain/Enums/`.

## OpenAPI Conventions

- **Package versions**: Swashbuckle.AspNetCore **10.1.5+** and Microsoft.AspNetCore.OpenApi **10.0.4+** (required for .NET 10; older Swashbuckle versions silently fail)
- **Registration**: Use parameterless `AddSwaggerGen()` — the `OpenApiInfo` type from Microsoft.OpenApi v1.x was removed in v2.x
- **Route prefix**: OpenAPI docs are served at `/openapi` (not `/swagger`). Configure via:
  ```csharp
  app.UseSwagger(c => c.RouteTemplate = "openapi/{documentName}/openapi.json");
  app.UseSwaggerUI(c =>
  {
      c.SwaggerEndpoint("v1/openapi.json", "Service Name");
      c.RoutePrefix = "openapi";
  });
  ```
- **Relative endpoints**: `SwaggerEndpoint` must use **relative** paths — absolute paths cause 404
- **Always enabled**: No `IsDevelopment()` gate — public APIs should have public OpenAPI docs

## When Creating a New Service

1. Create all CLEAN layers (Api, Application, Domain, Infrastructure, Migrations, Migrations.Runner, Tests)
2. Follow the Contracts service as the reference implementation
3. In the Migrations.Runner project, create a custom `IVersionTableMetaData` (extend `DefaultVersionTableMetaData`, override `SchemaName` to match the service's data schema) and register it with `.AddScoped<IVersionTableMetaData, ...>()` in Program.cs. This prevents VersionInfo table collisions in the shared database. See `ContractsVersionTableMetaData.cs` as the reference.
4. Add K8S manifests to `k8s/services/` and `k8s/migrations/`
   - Migration Job must include the `initContainers` wait-for-db pattern (see `contracts-migrations.yaml`)
5. Add Tilt resources to the Tiltfile
   - Include `"docker/certs"` and `"local-nuget"` in all `docker_build` `only` filters
   - Only add to `ACTIVE_SERVICES` when all artifacts are in place
6. Add projects to `MidstreamHub.sln`
7. Register NServiceBus endpoint in the Api project
8. Add API route prefix: `/api/{sor-name}/`
9. Add nginx ingress route
10. Run `nuke pack` to publish shared packages to local feed if contracts changed

## Testing Conventions

- Unit tests: test domain logic and MediatR handlers in isolation
- Integration tests: use TestContainers for SQL Server and RabbitMQ
- Fluent Migrator migrations: tested by applying to a TestContainers SQL Server instance
- Test project per SOR: `MidstreamHub.{SorName}.Tests`
- **Running tests**: Always use `nuke` (or `nuke AllTests`) to run the full test suite (unit + integration). Do NOT use `nuke Test` alone — that only runs unit tests. The default Nuke target is `AllTests`.
