namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class MovementScheduled : IEvent
{
    public Guid MovementId { get; set; }

    public Guid NominationId { get; set; }
}
