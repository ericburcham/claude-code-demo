namespace MidstreamHub.Nominations.Messages.Events;

using NServiceBus;

public class NominationCreated : IEvent
{
    public Guid NominationId { get; set; }

    public string NominationNumber { get; set; } = string.Empty;

    public Guid ContractId { get; set; }

    public string ContractNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public decimal NominatedVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public DateTime NominationDate { get; set; }

    public DateTime ScheduledDeliveryDate { get; set; }
}
