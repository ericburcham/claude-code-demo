namespace MidstreamHub.Contracts.Messages.Commands;

using NServiceBus;

public class ConfirmMovement : ICommand
{
    public Guid MovementId { get; set; }

    public decimal ActualVolume { get; set; }

    public DateTime MeasurementTimestamp { get; set; }
}
