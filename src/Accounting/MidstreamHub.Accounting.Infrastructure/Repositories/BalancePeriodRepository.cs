namespace MidstreamHub.Accounting.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Accounting.Infrastructure.Persistence;

public class BalancePeriodRepository : IBalancePeriodRepository
{
    private readonly AccountingDbContext _dbContext;

    public BalancePeriodRepository(AccountingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<BalancePeriod?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.BalancePeriods.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task AddAsync(BalancePeriod entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.Now;
        entity.UpdatedAt = DateTime.Now;
        await _dbContext.BalancePeriods.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(BalancePeriod entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.Now;
        _dbContext.BalancePeriods.Update(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(BalancePeriod entity, CancellationToken cancellationToken = default)
    {
        _dbContext.BalancePeriods.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<BalancePeriod>> GetListAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.BalancePeriods.ToListAsync(cancellationToken);
    }
}
