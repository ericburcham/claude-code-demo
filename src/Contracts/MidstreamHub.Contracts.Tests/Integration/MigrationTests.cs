namespace MidstreamHub.Contracts.Tests.Integration;

using FluentMigrator.Runner;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using MidstreamHub.Contracts.Migrations.Migrations;
using NUnit.Framework;
using Testcontainers.MsSql;

[TestFixture]
[Category("Integration")]
public class MigrationTests
{
    private MsSqlContainer _sqlContainer = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _sqlContainer = new MsSqlBuilder()
            .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
            .Build();

        await _sqlContainer.StartAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _sqlContainer.DisposeAsync();
    }

    [Test]
    public void MigrationsApplyCleanly()
    {
        var connectionString = _sqlContainer.GetConnectionString();

        var serviceProvider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(M0001_CreateContractsSchema).Assembly).For.Migrations())
            .AddLogging(lb => lb.AddFluentMigratorConsole())
            .BuildServiceProvider(false);

        using var scope = serviceProvider.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

        Assert.DoesNotThrow(() => runner.MigrateUp());

        // Verify tables exist
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        AssertTableExists(connection, "contracts", "Contracts");
        AssertTableExists(connection, "contracts", "Counterparties");
        AssertTableExists(connection, "contracts", "Products");
    }

    private static void AssertTableExists(SqlConnection connection, string schema, string table)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{schema}' AND TABLE_NAME = '{table}'";
        var count = (int)cmd.ExecuteScalar()!;
        Assert.That(count, Is.EqualTo(1), $"Table {schema}.{table} should exist");
    }
}
