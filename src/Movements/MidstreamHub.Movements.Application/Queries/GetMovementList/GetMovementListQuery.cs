namespace MidstreamHub.Movements.Application.Queries.GetMovementList;

using MediatR;
using MidstreamHub.Movements.Application.DTOs;
using MidstreamHub.Movements.Domain.Enums;

public class GetMovementListQuery : IRequest<List<MovementDto>>
{
    public MovementStatus? Status { get; set; }

    public Guid? NominationId { get; set; }
}
