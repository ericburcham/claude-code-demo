namespace MidstreamHub.Nominations.Application.Services;

using MidstreamHub.Nominations.Application.DTOs;

public interface IContractsApiClient
{
    Task<ContractInfoDto?> GetContractByIdAsync(Guid contractId, CancellationToken cancellationToken = default);
}
