namespace MidstreamHub.Movements.Application.Queries.GetMovementById;

using Mediator;
using MidstreamHub.Movements.Application.DTOs;
using MidstreamHub.Movements.Domain.Repositories;

public class GetMovementByIdQueryHandler : IRequestHandler<GetMovementByIdQuery, MovementDto?>
{
    private readonly IMovementRepository _movementRepository;

    public GetMovementByIdQueryHandler(IMovementRepository movementRepository)
    {
        _movementRepository = movementRepository;
    }

    public async ValueTask<MovementDto?> Handle(GetMovementByIdQuery request, CancellationToken cancellationToken)
    {
        var movement = await _movementRepository.GetByIdAsync(request.Id, cancellationToken);

        if (movement is null)
        {
            return null;
        }

        return new MovementDto
        {
            Id = movement.Id,
            MovementNumber = movement.MovementNumber,
            NominationId = movement.NominationId,
            ContractId = movement.ContractReference.Id,
            ContractNumber = movement.ContractReference.ContractNumber,
            ProductCode = movement.ProductCode.Code,
            ProductName = movement.ProductCode.Name,
            ScheduledVolumeAmount = movement.ScheduledVolume.Amount,
            ScheduledVolumeUnitOfMeasure = movement.ScheduledVolume.UnitOfMeasure.Code,
            ActualVolumeAmount = movement.ActualVolume?.Amount,
            ActualVolumeUnitOfMeasure = movement.ActualVolume?.UnitOfMeasure.Code,
            ScheduledDate = movement.ScheduledDate,
            ConfirmedDate = movement.ConfirmedDate,
            MeasurementGravity = movement.MeasurementGravity,
            MeasurementTemperature = movement.MeasurementTemperature,
            ReceiptPoint = movement.ReceiptPoint,
            DeliveryPoint = movement.DeliveryPoint,
            Status = movement.Status.ToString(),
            RejectionReason = movement.RejectionReason,
        };
    }
}
