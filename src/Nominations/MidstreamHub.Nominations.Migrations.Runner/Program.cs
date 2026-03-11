namespace MidstreamHub.Nominations.Migrations.Runner;

using FluentMigrator.Runner;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public class Program
{
    public static int Main(string[] args)
    {
        try
        {
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Nominations")
                ?? throw new InvalidOperationException("ConnectionStrings__Nominations environment variable not set.");

            Console.WriteLine("Starting Nominations schema migrations...");

            var serviceProvider = new ServiceCollection()
                .AddFluentMigratorCore()
                .ConfigureRunner(rb => rb
                    .AddSqlServer()
                    .WithGlobalConnectionString(connectionString)
                    .ScanIn(typeof(Migrations.M0001_CreateNominationsSchema).Assembly).For.Migrations())
                .AddLogging(lb => lb.AddFluentMigratorConsole())
                .AddScoped<IVersionTableMetaData, NominationsVersionTableMetaData>()
                .BuildServiceProvider(false);

            using var scope = serviceProvider.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            runner.MigrateUp();

            Console.WriteLine("Nominations schema migrations completed successfully.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Migration failed: {ex.Message}");
            return 1;
        }
    }
}
