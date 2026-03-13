namespace MidstreamHub.Movements.Application.Commands.DeliverMovement;

using MediatR;

public class DeliverMovementCommand : IRequest
{
    public Guid MovementId { get; set; }
}
