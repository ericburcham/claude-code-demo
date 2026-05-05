namespace MidstreamHub.Accounting.Infrastructure.Persistence;

using Microsoft.Extensions.Logging;

public class AccountingDataSeeder
{
    private readonly ILogger<AccountingDataSeeder> _logger;

    public AccountingDataSeeder(AccountingDbContext dbContext, ILogger<AccountingDataSeeder> logger)
    {
        _logger = logger;
    }

    public Task SeedAsync()
    {
        _logger.LogInformation("Accounting seed data disabled — downstream data is driven through UI.");
        return Task.CompletedTask;
    }
}
