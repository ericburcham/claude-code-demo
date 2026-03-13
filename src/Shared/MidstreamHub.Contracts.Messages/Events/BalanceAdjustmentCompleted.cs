namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class BalanceAdjustmentCompleted : IEvent
{
    public Guid BalancePeriodId { get; set; }

    public Guid NominationId { get; set; }

    public decimal AdjustmentVolume { get; set; }
}
