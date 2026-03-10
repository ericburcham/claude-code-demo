namespace MidstreamHub.Nominations.Application.Queries.GetNominationById;

using MediatR;
using MidstreamHub.Nominations.Application.DTOs;

public class GetNominationByIdQuery : IRequest<NominationDto?>
{
    public Guid Id { get; set; }
}
