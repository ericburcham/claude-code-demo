namespace MidstreamHub.Movements.Application.Commands.ConfirmMovement;

using Mediator;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Movements.Domain.Repositories;
using NServiceBus;

public class ConfirmMovementCommandHandler : IRequestHandler<ConfirmMovementCommand>
{
    private readonly IMovementRepository _movementRepository;
    private readonly IMessageSession _messageSession;

    public ConfirmMovementCommandHandler(
        IMovementRepository movementRepository,
        IMessageSession messageSession)
    {
        _movementRepository = movementRepository;
        _messageSession = messageSession;
    }

    public async ValueTask<Unit> Handle(ConfirmMovementCommand request, CancellationToken cancellationToken)
    {
        var movement = await _movementRepository.GetByIdAsync(request.MovementId, cancellationToken)
            ?? throw new KeyNotFoundException($"Movement with id '{request.MovementId}' was not found.");

        movement.Confirm(request.ActualVolume, request.MeasurementGravity, request.MeasurementTemperature);

        await _movementRepository.UpdateAsync(movement, cancellationToken);

        var movementConfirmed = new MovementConfirmed
        {
            MovementId = movement.Id,
            NominationId = movement.NominationId,
            ActualVolume = request.ActualVolume,
            UnitOfMeasure = movement.ScheduledVolume.UnitOfMeasure.Code,
            MeasurementTimestamp = movement.ConfirmedDate!.Value,
        };

        await _messageSession.Publish(movementConfirmed, cancellationToken);

        return Unit.Value;
    }
}
