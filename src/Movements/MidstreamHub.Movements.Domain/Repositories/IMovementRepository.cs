namespace MidstreamHub.Movements.Domain.Repositories;

using MidstreamHub.Domain.Common;
using MidstreamHub.Movements.Domain.Entities;
using MidstreamHub.Movements.Domain.Enums;

public interface IMovementRepository : IRepository<Movement>
{
    Task<Movement?> GetByMovementNumberAsync(string movementNumber, CancellationToken cancellationToken = default);

    Task<List<Movement>> GetListAsync(MovementStatus? status = null, Guid? nominationId = null, CancellationToken cancellationToken = default);
}
