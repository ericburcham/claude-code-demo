namespace MidstreamHub.Contracts.Domain.Repositories;

using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Domain.Common;

public interface ICounterpartyRepository : IRepository<Counterparty>
{
    Task<List<Counterparty>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<Counterparty>> GetAllActiveAsync(CancellationToken cancellationToken = default);
}
