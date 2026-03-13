namespace MidstreamHub.Contracts.Api;

using Autofac;
using Autofac.Extensions.DependencyInjection;
using FluentValidation;
using Mediator;
using MidstreamHub.Contracts.Api.Endpoints;
using MidstreamHub.Contracts.Api.Modules;
using MidstreamHub.Infrastructure.Common;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var connectionString = builder.Configuration.GetConnectionString("Contracts")
            ?? throw new InvalidOperationException("Connection string 'Contracts' not found.");

        // Autofac
        builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
        builder.Host.ConfigureContainer<ContainerBuilder>(container =>
        {
            container.RegisterModule(new ContractsModule(connectionString));
        });

        // Swagger
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        // NServiceBus
        builder.Host.UseNServiceBus(context =>
        {
            var endpointConfiguration = new NServiceBus.EndpointConfiguration("MidstreamHub.Contracts");

            endpointConfiguration.UseSerialization<NServiceBus.SystemJsonSerializer>();

            var transport = endpointConfiguration.UseTransport<NServiceBus.RabbitMQTransport>();
            transport.UseConventionalRoutingTopology(NServiceBus.QueueType.Quorum);
            transport.ConnectionString(
                $"host={builder.Configuration["RabbitMQ:Host"] ?? "localhost"};" +
                $"port={builder.Configuration["RabbitMQ:Port"] ?? "5672"}");

            var persistence = endpointConfiguration.UsePersistence<NServiceBus.SqlPersistence>();
            var dialect = persistence.SqlDialect<NServiceBus.SqlDialect.MsSqlServer>();
            dialect.Schema("nsb");
            persistence.ConnectionBuilder(() =>
                new Microsoft.Data.SqlClient.SqlConnection(connectionString));

            endpointConfiguration.EnableInstallers();

            return endpointConfiguration;
        });

        // Logging
        builder.Logging.AddJsonConsole();

        // Mediator
        builder.Services.AddMediator(options => options.Assemblies = [typeof(MidstreamHub.Contracts.Application.ContractsApplicationModule).Assembly]);

        var app = builder.Build();

        // Middleware
        app.UseConversationIdMiddleware();

        // Global exception handler
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exceptionFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
                var exception = exceptionFeature?.Error;

                var (statusCode, problem) = exception switch
                {
                    ValidationException validationEx => (
                        StatusCodes.Status400BadRequest,
                        (object)ProblemDetailsFactory.CreateValidationProblem(
                            validationEx.Errors
                                .GroupBy(e => e.PropertyName)
                                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()),
                            context.Request.Path)),
                    KeyNotFoundException => (
                        StatusCodes.Status404NotFound,
                        (object)ProblemDetailsFactory.CreateNotFound("Resource", context.Request.Path)),
                    InvalidOperationException invalidOpEx => (
                        StatusCodes.Status409Conflict,
                        (object)ProblemDetailsFactory.Create(
                            StatusCodes.Status409Conflict, "Conflict", invalidOpEx.Message, context.Request.Path)),
                    _ => (
                        StatusCodes.Status500InternalServerError,
                        (object)ProblemDetailsFactory.Create(
                            StatusCodes.Status500InternalServerError,
                            "Internal Server Error",
                            "An unexpected error occurred.",
                            context.Request.Path)),
                };

                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsJsonAsync(problem);
            });
        });

        // OpenAPI
        app.UseSwagger(c => c.RouteTemplate = "openapi/{documentName}/openapi.json");
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("v1/openapi.json", "MidstreamHub Contracts API");
            c.RoutePrefix = "openapi";
        });

        // Seed data
        using (var scope = app.Services.CreateScope())
        {
            var seeder = scope.ServiceProvider.GetRequiredService<MidstreamHub.Contracts.Infrastructure.Persistence.ContractsDataSeeder>();
            await seeder.SeedAsync();
        }

        // Endpoints
        app.MapContractEndpoints();

        await app.RunAsync();
    }
}
