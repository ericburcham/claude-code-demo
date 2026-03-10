# Dependency Injection with Autofac Skill

## Module-per-Layer Pattern

Each CLEAN layer in a service has its own Autofac module:

- `{Service}DomainModule` — Domain layer registrations (if any)
- `{Service}ApplicationModule` — MediatR handlers, FluentValidation validators
- `{Service}InfrastructureModule` — DbContext, repositories, HTTP clients

The Api layer's root module composes all layer modules:

```csharp
public class {Service}Module : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterModule<{Service}DomainModule>();
        builder.RegisterModule<{Service}ApplicationModule>();
        builder.RegisterModule<{Service}InfrastructureModule>();
    }
}
```

## MediatR Registration

Register MediatR handlers via assembly scanning in the Application module:

```csharp
builder.RegisterMediatR(typeof({Service}ApplicationModule).Assembly);
```

## FluentValidation Registration

Register validators via `AsClosedTypesOf` in the Application module:

```csharp
builder.RegisterAssemblyTypes(ThisAssembly)
    .AsClosedTypesOf(typeof(IValidator<>))
    .AsImplementedInterfaces();
```

## Repository Registration

Register repositories in the Infrastructure module:

```csharp
builder.RegisterType<{Entity}Repository>()
    .As<I{Entity}Repository>()
    .InstancePerLifetimeScope();
```

## DbContext Registration

Register EF Core DbContext in the Infrastructure module:

```csharp
builder.Register(c =>
{
    var optionsBuilder = new DbContextOptionsBuilder<{Service}DbContext>();
    optionsBuilder.UseSqlServer(connectionString);
    return new {Service}DbContext(optionsBuilder.Options);
}).AsSelf().InstancePerLifetimeScope();
```

## Program.cs Host Integration

Configure Autofac as the DI container in the Api layer:

```csharp
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(container =>
{
    container.RegisterModule<{Service}Module>();
});
```
