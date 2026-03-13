namespace MidstreamHub.Accounting.Application.Services;

using MidstreamHub.Accounting.Application.DTOs;

public interface INominationsApiClient
{
    Task<NominationInfoDto?> GetNominationByIdAsync(Guid nominationId, CancellationToken cancellationToken = default);
}
