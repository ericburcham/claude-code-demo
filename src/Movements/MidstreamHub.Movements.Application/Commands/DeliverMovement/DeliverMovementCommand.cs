namespace MidstreamHub.Movements.Application.Commands.DeliverMovement;

using Mediator;

public class DeliverMovementCommand : IRequest
{
    public Guid MovementId { get; set; }
}
