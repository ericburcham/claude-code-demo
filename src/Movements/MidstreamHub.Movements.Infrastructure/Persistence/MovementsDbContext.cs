namespace MidstreamHub.Movements.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Movements.Domain.Entities;

public class MovementsDbContext : DbContext
{
    public MovementsDbContext(DbContextOptions<MovementsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Movement> Movements => Set<Movement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("movements");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MovementsDbContext).Assembly);
    }
}
