namespace MidstreamHub.Nominations.Infrastructure.Persistence;

using Microsoft.Extensions.Logging;

public class NominationsDataSeeder
{
    private readonly ILogger<NominationsDataSeeder> _logger;

    public NominationsDataSeeder(NominationsDbContext dbContext, ILogger<NominationsDataSeeder> logger)
    {
        _logger = logger;
    }

    public Task SeedAsync()
    {
        _logger.LogInformation("Nominations seed data disabled — downstream data is driven through UI.");
        return Task.CompletedTask;
    }
}
