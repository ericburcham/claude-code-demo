namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class NominationSubmitted : IEvent
{
    public Guid NominationId { get; set; }

    public Guid ContractId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public decimal NominatedVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public DateTime NominationDate { get; set; }
}
