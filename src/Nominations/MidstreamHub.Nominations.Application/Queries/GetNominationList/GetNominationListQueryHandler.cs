namespace MidstreamHub.Nominations.Application.Queries.GetNominationList;

using Mediator;
using MidstreamHub.Nominations.Application.DTOs;
using MidstreamHub.Nominations.Domain.Repositories;

public class GetNominationListQueryHandler : IRequestHandler<GetNominationListQuery, List<NominationDto>>
{
    private readonly INominationRepository _nominationRepository;

    public GetNominationListQueryHandler(INominationRepository nominationRepository)
    {
        _nominationRepository = nominationRepository;
    }

    public async ValueTask<List<NominationDto>> Handle(GetNominationListQuery request, CancellationToken cancellationToken)
    {
        var nominations = await _nominationRepository.GetListAsync(request.Status, request.ContractId, cancellationToken);

        return nominations.Select(nomination => new NominationDto
        {
            Id = nomination.Id,
            NominationNumber = nomination.NominationNumber,
            ContractId = nomination.ContractReference.Id,
            ContractNumber = nomination.ContractReference.ContractNumber,
            ProductCode = nomination.ProductCode.Code,
            ProductName = nomination.ProductCode.Name,
            NominatedVolumeAmount = nomination.NominatedVolume.Amount,
            NominatedVolumeUnitOfMeasure = nomination.NominatedVolume.UnitOfMeasure.Code,
            NominationDate = nomination.NominationDate,
            ScheduledDeliveryDate = nomination.ScheduledDeliveryDate,
            Status = nomination.Status.ToString(),
            RejectionReason = nomination.RejectionReason,
        }).ToList();
    }
}
