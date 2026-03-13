namespace MidstreamHub.Movements.Application.Commands.BeginTransit;

using MediatR;
using MidstreamHub.Movements.Domain.Repositories;

public class BeginTransitCommandHandler : IRequestHandler<BeginTransitCommand>
{
    private readonly IMovementRepository _movementRepository;

    public BeginTransitCommandHandler(IMovementRepository movementRepository)
    {
        _movementRepository = movementRepository;
    }

    public async Task Handle(BeginTransitCommand request, CancellationToken cancellationToken)
    {
        var movement = await _movementRepository.GetByIdAsync(request.MovementId, cancellationToken)
            ?? throw new KeyNotFoundException($"Movement with id '{request.MovementId}' was not found.");

        movement.BeginTransit();

        await _movementRepository.UpdateAsync(movement, cancellationToken);
    }
}
