namespace MidstreamHub.Contracts.Domain.Repositories;

using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common;

public interface IContractRepository : IRepository<Contract>
{
    Task<Contract?> GetByContractNumberAsync(string contractNumber, CancellationToken cancellationToken = default);

    Task<List<Contract>> GetListAsync(ContractStatus? status = null, CancellationToken cancellationToken = default);
}
