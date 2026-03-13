namespace MidstreamHub.Movements.Application.Queries.GetMovementList;

using Mediator;
using MidstreamHub.Movements.Application.DTOs;
using MidstreamHub.Movements.Domain.Repositories;

public class GetMovementListQueryHandler : IRequestHandler<GetMovementListQuery, List<MovementDto>>
{
    private readonly IMovementRepository _movementRepository;

    public GetMovementListQueryHandler(IMovementRepository movementRepository)
    {
        _movementRepository = movementRepository;
    }

    public async ValueTask<List<MovementDto>> Handle(GetMovementListQuery request, CancellationToken cancellationToken)
    {
        var movements = await _movementRepository.GetListAsync(request.Status, request.NominationId, cancellationToken);

        return movements.Select(movement => new MovementDto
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
        }).ToList();
    }
}
