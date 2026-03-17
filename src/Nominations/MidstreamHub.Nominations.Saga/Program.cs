namespace MidstreamHub.Nominations.Saga;

using Microsoft.Data.SqlClient;
using MidstreamHub.Contracts.Messages.Commands;
using NServiceBus;

public class Program
{
    public static async Task Main(string[] args)
    {
        var host = Host.CreateDefaultBuilder(args)
            .UseNServiceBus(context =>
            {
                var config = context.Configuration;
                var connectionString = config.GetConnectionString("Nominations")
                    ?? throw new InvalidOperationException("Connection string 'Nominations' not found.");

                var endpoint = new EndpointConfiguration("MidstreamHub.Nominations.Saga");
                endpoint.UseSerialization<SystemJsonSerializer>();

                var transport = endpoint.UseTransport<RabbitMQTransport>();
                transport.UseConventionalRoutingTopology(QueueType.Quorum);
                transport.ConnectionString(
                    $"host={config["RabbitMQ:Host"] ?? "localhost"};" +
                    $"port={config["RabbitMQ:Port"] ?? "5672"}");

                var persistence = endpoint.UsePersistence<SqlPersistence>();
                var dialect = persistence.SqlDialect<SqlDialect.MsSqlServer>();
                dialect.Schema("nsb");
                persistence.ConnectionBuilder(() => new SqlConnection(connectionString));

                var routing = transport.Routing();
                routing.RouteToEndpoint(typeof(ScheduleMovement), "MidstreamHub.Movements");
                routing.RouteToEndpoint(typeof(ReconcileVolumes), "MidstreamHub.Accounting");
                routing.RouteToEndpoint(typeof(InitiateBalanceAdjustment), "MidstreamHub.Accounting");

                endpoint.EnableInstallers();

                return endpoint;
            })
            .ConfigureLogging(logging => logging.AddJsonConsole())
            .Build();

        await host.RunAsync();
    }
}
