namespace MidstreamHub.Movements.Application.Services;

using MidstreamHub.Movements.Application.DTOs;

public interface IContractsApiClient
{
    Task<ContractInfoDto?> GetContractByIdAsync(Guid contractId, CancellationToken cancellationToken = default);
}
