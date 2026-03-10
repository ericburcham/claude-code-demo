namespace MidstreamHub.Contracts.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Contracts.Domain.Repositories;
using MidstreamHub.Contracts.Infrastructure.Persistence;

public class ContractRepository : IContractRepository
{
    private readonly ContractsDbContext _dbContext;

    public ContractRepository(ContractsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Contract?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Contracts.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task AddAsync(Contract entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.Contracts.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Contract entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbContext.Contracts.Update(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Contract entity, CancellationToken cancellationToken = default)
    {
        _dbContext.Contracts.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Contract?> GetByContractNumberAsync(string contractNumber, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Contracts
            .FirstOrDefaultAsync(c => c.ContractNumber == contractNumber, cancellationToken);
    }

    public async Task<List<Contract>> GetListAsync(ContractStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Contracts.AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }
}
