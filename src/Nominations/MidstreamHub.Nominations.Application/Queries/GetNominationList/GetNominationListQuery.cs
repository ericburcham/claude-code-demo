namespace MidstreamHub.Nominations.Application.Queries.GetNominationList;

using Mediator;
using MidstreamHub.Nominations.Application.DTOs;
using MidstreamHub.Nominations.Domain.Enums;

public class GetNominationListQuery : IRequest<List<NominationDto>>
{
    public NominationStatus? Status { get; set; }

    public Guid? ContractId { get; set; }
}
