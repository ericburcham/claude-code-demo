namespace MidstreamHub.Contracts.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common.ValueObjects;

public class ContractsDataSeeder
{
    // Well-known GUIDs for cross-service references
    public static readonly Guid Contract1Id = new("11111111-1111-1111-1111-000000000001");
    public static readonly Guid Contract2Id = new("11111111-1111-1111-1111-000000000002");
    public static readonly Guid Contract3Id = new("11111111-1111-1111-1111-000000000003");
    public static readonly Guid Contract4Id = new("11111111-1111-1111-1111-000000000004");
    public static readonly Guid Contract5Id = new("11111111-1111-1111-1111-000000000005");
    public static readonly Guid Contract6Id = new("11111111-1111-1111-1111-000000000006");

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
        await SeedContractsAsync(counterparties, now);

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

            var product = new Product
            {
                Id = Guid.NewGuid(),
                Code = code,
                Name = name,
                DefaultUnitOfMeasure = uom,
                ApiGravity = apiGravity,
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

            var counterparty = new Counterparty
            {
                Id = Guid.NewGuid(),
                Name = name,
                ShortCode = shortCode,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now,
            };

            _dbContext.Counterparties.Add(counterparty);
            _logger.LogInformation("Seeding counterparty {ShortCode} - {Name}", shortCode, name);
        }

        await _dbContext.SaveChangesAsync();

        return await _dbContext.Counterparties.ToDictionaryAsync(c => c.ShortCode);
    }

    private async Task SeedContractsAsync(Dictionary<string, Counterparty> counterparties, DateTime now)
    {
        var seedContracts = new (Guid Id, string Number, string CounterpartyCode, string ProductCode, ContractType Type, Action<Contract>? Transition)[]
        {
            (Contract1Id, "CNT-2026-001", "ACME", "C3", ContractType.Supply, c => c.Activate()),
            (Contract2Id, "CNT-2026-002", "BASIN", "C2", ContractType.Transport, c => c.Activate()),
            (Contract3Id, "CNT-2026-003", "SUMMIT", "NC4", ContractType.Supply, c => c.Activate()),
            (Contract4Id, "CNT-2026-004", "EAGLE", "IC4", ContractType.Exchange, null),
            (Contract5Id, "CNT-2026-005", "ACME", "C5+", ContractType.Supply, c =>
            {
                c.Activate();
                c.Suspend();
            }),
            (Contract6Id, "CNT-2026-006", "BASIN", "C3", ContractType.Transport, null),
        };

        foreach (var (id, number, counterpartyCode, productCode, type, transition) in seedContracts)
        {
            var exists = await _dbContext.Contracts.AnyAsync(c => c.ContractNumber == number);
            if (exists)
            {
                continue;
            }

            if (!counterparties.TryGetValue(counterpartyCode, out var counterparty))
            {
                _logger.LogWarning("Cannot seed contract {Number}: {Code} counterparty not found.", number, counterpartyCode);
                continue;
            }

            var contract = new Contract
            {
                Id = id,
                ContractNumber = number,
                CounterpartyId = counterparty.Id,
                ProductCode = productCode,
                ContractType = type,
                EffectiveDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local),
                ExpirationDate = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Local),
                MaxVolume = new Volume(50_000m, new UnitOfMeasure("bbl", "Barrels", 1.0m)),
                CreatedAt = now,
                UpdatedAt = now,
            };

            transition?.Invoke(contract);

            _dbContext.Contracts.Add(contract);
            _logger.LogInformation("Seeded contract {ContractNumber}", number);
        }

        await _dbContext.SaveChangesAsync();
    }
}
