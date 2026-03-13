namespace MidstreamHub.Movements.Application.Commands.BeginTransit;

using Mediator;

public class BeginTransitCommand : IRequest
{
    public Guid MovementId { get; set; }
}
