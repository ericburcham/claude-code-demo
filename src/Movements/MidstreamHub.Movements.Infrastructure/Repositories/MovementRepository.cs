namespace MidstreamHub.Movements.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using MidstreamHub.Movements.Domain.Entities;
using MidstreamHub.Movements.Domain.Enums;
using MidstreamHub.Movements.Domain.Repositories;
using MidstreamHub.Movements.Infrastructure.Persistence;

public class MovementRepository : IMovementRepository
{
    private readonly MovementsDbContext _dbContext;

    public MovementRepository(MovementsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Movement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Movements.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task AddAsync(Movement entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.Movements.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Movement entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbContext.Movements.Update(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Movement entity, CancellationToken cancellationToken = default)
    {
        _dbContext.Movements.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Movement?> GetByMovementNumberAsync(string movementNumber, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Movements
            .FirstOrDefaultAsync(m => m.MovementNumber == movementNumber, cancellationToken);
    }

    public async Task<List<Movement>> GetListAsync(MovementStatus? status = null, Guid? nominationId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Movements.AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        if (nominationId.HasValue)
        {
            query = query.Where(m => m.NominationId == nominationId.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }
}
