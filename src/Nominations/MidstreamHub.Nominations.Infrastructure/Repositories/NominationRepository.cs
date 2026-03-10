namespace MidstreamHub.Nominations.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Enums;
using MidstreamHub.Nominations.Domain.Repositories;
using MidstreamHub.Nominations.Infrastructure.Persistence;

public class NominationRepository : INominationRepository
{
    private readonly NominationsDbContext _dbContext;

    public NominationRepository(NominationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Nomination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Nominations.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task AddAsync(Nomination entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.Nominations.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Nomination entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbContext.Nominations.Update(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Nomination entity, CancellationToken cancellationToken = default)
    {
        _dbContext.Nominations.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Nomination?> GetByNominationNumberAsync(string nominationNumber, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Nominations
            .FirstOrDefaultAsync(n => n.NominationNumber == nominationNumber, cancellationToken);
    }

    public async Task<List<Nomination>> GetListAsync(NominationStatus? status = null, Guid? contractId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Nominations.AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(n => n.Status == status.Value);
        }

        if (contractId.HasValue)
        {
            query = query.Where(n => n.ContractReference.Id == contractId.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }
}
