namespace MidstreamHub.Nominations.Domain.Repositories;

using MidstreamHub.Domain.Common;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Enums;

public interface INominationRepository : IRepository<Nomination>
{
    Task<Nomination?> GetByNominationNumberAsync(string nominationNumber, CancellationToken cancellationToken = default);

    Task<List<Nomination>> GetListAsync(NominationStatus? status = null, Guid? contractId = null, CancellationToken cancellationToken = default);
}
