namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class NominationScheduled : IEvent
{
    public Guid NominationId { get; set; }
}
