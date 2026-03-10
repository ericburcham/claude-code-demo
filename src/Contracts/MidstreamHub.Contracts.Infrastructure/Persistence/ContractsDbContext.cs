namespace MidstreamHub.Contracts.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Entities;

public class ContractsDbContext : DbContext
{
    public ContractsDbContext(DbContextOptions<ContractsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Contract> Contracts => Set<Contract>();

    public DbSet<Counterparty> Counterparties => Set<Counterparty>();

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("contracts");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ContractsDbContext).Assembly);
    }
}
