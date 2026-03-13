namespace MidstreamHub.Movements.Application.Commands.DeliverMovement;

using Mediator;
using MidstreamHub.Movements.Domain.Repositories;

public class DeliverMovementCommandHandler : IRequestHandler<DeliverMovementCommand>
{
    private readonly IMovementRepository _movementRepository;

    public DeliverMovementCommandHandler(IMovementRepository movementRepository)
    {
        _movementRepository = movementRepository;
    }

    public async ValueTask<Unit> Handle(DeliverMovementCommand request, CancellationToken cancellationToken)
    {
        var movement = await _movementRepository.GetByIdAsync(request.MovementId, cancellationToken)
            ?? throw new KeyNotFoundException($"Movement with id '{request.MovementId}' was not found.");

        movement.Deliver();

        await _movementRepository.UpdateAsync(movement, cancellationToken);

        return Unit.Value;
    }
}
