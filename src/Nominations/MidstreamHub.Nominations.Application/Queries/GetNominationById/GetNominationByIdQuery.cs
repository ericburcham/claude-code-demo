namespace MidstreamHub.Nominations.Application.Queries.GetNominationById;

using Mediator;
using MidstreamHub.Nominations.Application.DTOs;

public class GetNominationByIdQuery : IRequest<NominationDto?>
{
    public Guid Id { get; set; }
}
