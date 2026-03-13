namespace MidstreamHub.Nominations.Api;

using Autofac;
using Autofac.Extensions.DependencyInjection;
using FluentValidation;
using Mediator;
using MidstreamHub.Infrastructure.Common;
using MidstreamHub.Nominations.Api.Endpoints;
using MidstreamHub.Nominations.Api.Modules;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var connectionString = builder.Configuration.GetConnectionString("Nominations")
            ?? throw new InvalidOperationException("Connection string 'Nominations' not found.");

        var contractsApiBaseUrl = builder.Configuration["ContractsApi:BaseUrl"]
            ?? "http://contracts-api:5001";

        // Autofac
        builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
        builder.Host.ConfigureContainer<ContainerBuilder>(container =>
        {
            container.RegisterModule(new NominationsModule(connectionString, contractsApiBaseUrl));
        });

        // Swagger
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        // NServiceBus
        builder.Host.UseNServiceBus(context =>
        {
            var endpointConfiguration = new NServiceBus.EndpointConfiguration("MidstreamHub.Nominations");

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

            var routing = transport.Routing();
            routing.RouteToEndpoint(typeof(MidstreamHub.Contracts.Messages.Commands.ScheduleMovement), "MidstreamHub.Movements");
            routing.RouteToEndpoint(typeof(MidstreamHub.Contracts.Messages.Commands.ReconcileVolumes), "MidstreamHub.Accounting");
            routing.RouteToEndpoint(typeof(MidstreamHub.Contracts.Messages.Commands.InitiateBalanceAdjustment), "MidstreamHub.Accounting");

            endpointConfiguration.EnableInstallers();

            return endpointConfiguration;
        });

        // Logging
        builder.Logging.AddJsonConsole();

        builder.Services.AddMediator(options => options.Assemblies = [typeof(MidstreamHub.Nominations.Application.NominationsApplicationModule).Assembly]);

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
            c.SwaggerEndpoint("v1/openapi.json", "MidstreamHub Nominations API");
            c.RoutePrefix = "openapi";
        });

        // Endpoints
        app.MapNominationEndpoints();

        await app.RunAsync();
    }
}
