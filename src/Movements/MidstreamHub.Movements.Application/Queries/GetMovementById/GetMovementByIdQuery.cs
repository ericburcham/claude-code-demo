namespace MidstreamHub.Movements.Application.Queries.GetMovementById;

using Mediator;
using MidstreamHub.Movements.Application.DTOs;

public class GetMovementByIdQuery : IRequest<MovementDto?>
{
    public Guid Id { get; set; }
}
