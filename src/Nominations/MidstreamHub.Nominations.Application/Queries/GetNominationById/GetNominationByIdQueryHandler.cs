namespace MidstreamHub.Nominations.Application.Queries.GetNominationById;

using Mediator;
using MidstreamHub.Nominations.Application.DTOs;
using MidstreamHub.Nominations.Domain.Repositories;

public class GetNominationByIdQueryHandler : IRequestHandler<GetNominationByIdQuery, NominationDto?>
{
    private readonly INominationRepository _nominationRepository;

    public GetNominationByIdQueryHandler(INominationRepository nominationRepository)
    {
        _nominationRepository = nominationRepository;
    }

    public async ValueTask<NominationDto?> Handle(GetNominationByIdQuery request, CancellationToken cancellationToken)
    {
        var nomination = await _nominationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (nomination is null)
        {
            return null;
        }

        return new NominationDto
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
        };
    }
}
