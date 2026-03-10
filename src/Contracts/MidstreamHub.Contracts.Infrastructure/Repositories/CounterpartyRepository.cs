namespace MidstreamHub.Contracts.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Repositories;
using MidstreamHub.Contracts.Infrastructure.Persistence;

public class CounterpartyRepository : ICounterpartyRepository
{
    private readonly ContractsDbContext _dbContext;

    public CounterpartyRepository(ContractsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Counterparty?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Counterparties.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task AddAsync(Counterparty entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.Counterparties.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Counterparty entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbContext.Counterparties.Update(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Counterparty entity, CancellationToken cancellationToken = default)
    {
        _dbContext.Counterparties.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Counterparty>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Counterparties.ToListAsync(cancellationToken);
    }

    public async Task<List<Counterparty>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Counterparties
            .Where(c => c.IsActive)
            .ToListAsync(cancellationToken);
    }
}
