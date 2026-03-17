namespace MidstreamHub.Movements.Application.Commands.BeginTransit;

using Mediator;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Movements.Domain.Repositories;
using NServiceBus;

public class BeginTransitCommandHandler : IRequestHandler<BeginTransitCommand>
{
    private readonly IMovementRepository _movementRepository;
    private readonly IMessageSession _messageSession;

    public BeginTransitCommandHandler(
        IMovementRepository movementRepository,
        IMessageSession messageSession)
    {
        _movementRepository = movementRepository;
        _messageSession = messageSession;
    }

    public async ValueTask<Unit> Handle(BeginTransitCommand request, CancellationToken cancellationToken)
    {
        var movement = await _movementRepository.GetByIdAsync(request.MovementId, cancellationToken)
            ?? throw new KeyNotFoundException($"Movement with id '{request.MovementId}' was not found.");

        movement.BeginTransit();

        await _movementRepository.UpdateAsync(movement, cancellationToken);

        var movementInTransit = new MovementInTransit
        {
            MovementId = movement.Id,
            NominationId = movement.NominationId,
        };

        await _messageSession.Publish(movementInTransit, cancellationToken);

        return Unit.Value;
    }
}
