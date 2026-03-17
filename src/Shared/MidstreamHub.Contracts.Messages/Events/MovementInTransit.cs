namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class MovementInTransit : IEvent
{
    public Guid MovementId { get; set; }

    public Guid NominationId { get; set; }
}
