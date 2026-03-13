namespace MidstreamHub.Movements.Application.Commands.ConfirmMovement;

using Mediator;

public class ConfirmMovementCommand : IRequest
{
    public Guid MovementId { get; set; }

    public decimal ActualVolume { get; set; }

    public decimal MeasurementGravity { get; set; }

    public decimal MeasurementTemperature { get; set; }
}
