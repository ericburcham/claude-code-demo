namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class MovementConfirmed : IEvent
{
    public Guid MovementId { get; set; }

    public Guid NominationId { get; set; }

    public decimal ActualVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public DateTime MeasurementTimestamp { get; set; }
}
