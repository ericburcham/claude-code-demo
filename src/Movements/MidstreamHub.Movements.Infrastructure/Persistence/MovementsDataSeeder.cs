namespace MidstreamHub.Movements.Infrastructure.Persistence;

using Microsoft.Extensions.Logging;

public class MovementsDataSeeder
{
    private readonly ILogger<MovementsDataSeeder> _logger;

    public MovementsDataSeeder(MovementsDbContext dbContext, ILogger<MovementsDataSeeder> logger)
    {
        _logger = logger;
    }

    public Task SeedAsync()
    {
        _logger.LogInformation("Movements seed data disabled — downstream data is driven through UI.");
        return Task.CompletedTask;
    }
}
