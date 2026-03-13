namespace MidstreamHub.Accounting.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Accounting.Domain.Entities;

public class AccountingDbContext : DbContext
{
    public AccountingDbContext(DbContextOptions<AccountingDbContext> options)
        : base(options)
    {
    }

    public DbSet<BalancePeriod> BalancePeriods => Set<BalancePeriod>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("accounting");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccountingDbContext).Assembly);
    }
}
