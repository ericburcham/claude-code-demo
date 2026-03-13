namespace MidstreamHub.Movements.Application.Commands.BeginTransit;

using MediatR;

public class BeginTransitCommand : IRequest
{
    public Guid MovementId { get; set; }
}
