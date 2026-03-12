namespace MidstreamHub.Contracts.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common.ValueObjects;

public class ContractsDataSeeder
{
    private readonly ContractsDbContext _dbContext;
    private readonly ILogger<ContractsDataSeeder> _logger;

    public ContractsDataSeeder(ContractsDbContext dbContext, ILogger<ContractsDataSeeder> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        _logger.LogInformation("Starting Contracts seed data check...");

        var now = DateTime.Now;

        var products = await SeedProductsAsync(now);
        var counterparties = await SeedCounterpartiesAsync(now);
        await SeedSampleContractAsync(counterparties, now);

        _logger.LogInformation("Contracts seed data check complete.");
    }

    private async Task<Dictionary<string, Product>> SeedProductsAsync(DateTime now)
    {
        var existing = await _dbContext.Products.ToDictionaryAsync(p => p.Code);

        var seedProducts = new (string Code, string Name, string Uom, decimal ApiGravity)[]
        {
            ("C2", "Ethane", "bbl", 55.0m),
            ("C3", "Propane", "bbl", 30.0m),
            ("NC4", "Normal Butane", "bbl", 25.0m),
            ("IC4", "Isobutane", "bbl", 28.0m),
            ("C5+", "Natural Gasoline", "bbl", 18.0m),
        };

        foreach (var (code, name, uom, apiGravity) in seedProducts)
        {
            if (existing.ContainsKey(code))
            {
                continue;
            }

            var product = new Product(Guid.NewGuid(), code, name, uom, apiGravity)
            {
                CreatedAt = now,
                UpdatedAt = now,
            };

            _dbContext.Products.Add(product);
            _logger.LogInformation("Seeding product {Code} - {Name}", code, name);
        }

        await _dbContext.SaveChangesAsync();

        return await _dbContext.Products.ToDictionaryAsync(p => p.Code);
    }

    private async Task<Dictionary<string, Counterparty>> SeedCounterpartiesAsync(DateTime now)
    {
        var existing = await _dbContext.Counterparties.ToDictionaryAsync(c => c.ShortCode);

        var seedCounterparties = new (string ShortCode, string Name)[]
        {
            ("ACME", "Acme Energy Partners"),
            ("BASIN", "Basin Midstream LLC"),
            ("SUMMIT", "Summit Pipeline Co."),
            ("EAGLE", "Eagle NGL Processing"),
        };

        foreach (var (shortCode, name) in seedCounterparties)
        {
            if (existing.ContainsKey(shortCode))
            {
                continue;
            }

            var counterparty = new Counterparty(Guid.NewGuid(), name, shortCode, true)
            {
                CreatedAt = now,
                UpdatedAt = now,
            };

            _dbContext.Counterparties.Add(counterparty);
            _logger.LogInformation("Seeding counterparty {ShortCode} - {Name}", shortCode, name);
        }

        await _dbContext.SaveChangesAsync();

        return await _dbContext.Counterparties.ToDictionaryAsync(c => c.ShortCode);
    }

    private async Task SeedSampleContractAsync(Dictionary<string, Counterparty> counterparties, DateTime now)
    {
        const string contractNumber = "CNT-2026-001";

        var exists = await _dbContext.Contracts.AnyAsync(c => c.ContractNumber == contractNumber);
        if (exists)
        {
            return;
        }

        if (!counterparties.TryGetValue("ACME", out var acme))
        {
            _logger.LogWarning("Cannot seed sample contract: ACME counterparty not found.");
            return;
        }

        var maxVolume = new Volume(50_000m, new UnitOfMeasure("bbl", "Barrels", 1.0m));

        var contract = new Contract(
            Guid.NewGuid(),
            contractNumber,
            acme.Id,
            "C3",
            ContractType.Supply,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local),
            new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Local),
            maxVolume)
        {
            CreatedAt = now,
            UpdatedAt = now,
        };

        contract.Activate();

        _dbContext.Contracts.Add(contract);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Seeded sample contract {ContractNumber}", contractNumber);
    }
}
