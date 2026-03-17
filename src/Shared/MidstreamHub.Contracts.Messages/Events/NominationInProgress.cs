namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class NominationInProgress : IEvent
{
    public Guid NominationId { get; set; }
}
