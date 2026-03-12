namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class NominationCompleted : IEvent
{
    public Guid NominationId { get; set; }

    public DateTime CompletedDate { get; set; }
}
