namespace MidstreamHub.Nominations.Tests.Integration;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Enums;
using MidstreamHub.Nominations.Infrastructure.Persistence;
using NUnit.Framework;
using Testcontainers.MsSql;

[TestFixture]
[Category("Integration")]
public class NominationsDbContextTests
{
    private MsSqlContainer _sqlContainer = null!;
    private NominationsDbContext _dbContext = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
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
        var options = new DbContextOptionsBuilder<NominationsDbContext>()
            .UseSqlServer(_sqlContainer.GetConnectionString())
            .Options;

        _dbContext = new NominationsDbContext(options);
        _dbContext.Database.EnsureCreated();
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task CanSaveAndRetrieveNomination()
    {
        var contractRef = new ContractReference(Guid.NewGuid(), "CTR-2025-001");
        var productCode = new ProductCode("C3", "Propane", "bbl");
        var volume = new Volume(1000m, new UnitOfMeasure("bbl", "Barrels", 1.0m));

        var nomination = new Nomination
        {
            Id = Guid.NewGuid(),
            NominationNumber = "NOM-2025-000001",
            ContractReference = contractRef,
            ProductCode = productCode,
            NominatedVolume = volume,
            NominationDate = DateTime.Now,
            ScheduledDeliveryDate = DateTime.Now.AddDays(7),
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now,
        };

        _dbContext.Nominations.Add(nomination);
        await _dbContext.SaveChangesAsync();

        // Detach and re-query
        _dbContext.ChangeTracker.Clear();

        var retrieved = await _dbContext.Nominations.FindAsync(nomination.Id);

        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved!.NominationNumber, Is.EqualTo("NOM-2025-000001"));
        Assert.That(retrieved.ProductCode.Code, Is.EqualTo("C3"));
        Assert.That(retrieved.Status, Is.EqualTo(NominationStatus.Submitted));
        Assert.That(retrieved.NominatedVolume.Amount, Is.EqualTo(1000m));
        Assert.That(retrieved.ContractReference.ContractNumber, Is.EqualTo("CTR-2025-001"));
    }
}
