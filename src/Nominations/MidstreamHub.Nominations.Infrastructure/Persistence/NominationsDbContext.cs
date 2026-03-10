namespace MidstreamHub.Nominations.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Nominations.Domain.Entities;

public class NominationsDbContext : DbContext
{
    public NominationsDbContext(DbContextOptions<NominationsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Nomination> Nominations => Set<Nomination>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("nominations");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NominationsDbContext).Assembly);
    }
}
