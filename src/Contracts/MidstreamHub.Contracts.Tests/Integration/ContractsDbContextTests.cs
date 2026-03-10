namespace MidstreamHub.Contracts.Tests.Integration;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Contracts.Infrastructure.Persistence;
using MidstreamHub.Domain.Common.ValueObjects;
using NUnit.Framework;
using Testcontainers.MsSql;

[TestFixture]
[Category("Integration")]
public class ContractsDbContextTests
{
    private MsSqlContainer _sqlContainer = null!;
    private ContractsDbContext _dbContext = null!;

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

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ContractsDbContext>()
            .UseSqlServer(_sqlContainer.GetConnectionString())
            .Options;

        _dbContext = new ContractsDbContext(options);
        _dbContext.Database.EnsureCreated();
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task CanSaveAndRetrieveContract()
    {
        var counterparty = new Counterparty(Guid.NewGuid(), "ACME Corp", "ACME", true);
        counterparty.CreatedAt = DateTime.UtcNow;
        counterparty.UpdatedAt = DateTime.UtcNow;
        _dbContext.Counterparties.Add(counterparty);
        await _dbContext.SaveChangesAsync();

        var volume = new Volume(1000m, new UnitOfMeasure("bbl", "Barrels", 1.0m));
        var contract = new Contract(
            Guid.NewGuid(),
            "CTR-2025-001",
            counterparty.Id,
            "C3",
            ContractType.Supply,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            volume);
        contract.CreatedAt = DateTime.UtcNow;
        contract.UpdatedAt = DateTime.UtcNow;

        _dbContext.Contracts.Add(contract);
        await _dbContext.SaveChangesAsync();

        // Detach and re-query
        _dbContext.ChangeTracker.Clear();

        var retrieved = await _dbContext.Contracts.FindAsync(contract.Id);

        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved!.ContractNumber, Is.EqualTo("CTR-2025-001"));
        Assert.That(retrieved.ProductCode, Is.EqualTo("C3"));
        Assert.That(retrieved.Status, Is.EqualTo(ContractStatus.Draft));
        Assert.That(retrieved.MaxVolume.Amount, Is.EqualTo(1000m));
    }
}
