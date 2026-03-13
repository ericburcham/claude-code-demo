namespace MidstreamHub.Contracts.Messages.Events;

using NServiceBus;

public class VarianceThresholdExceeded : IEvent
{
    public Guid BalancePeriodId { get; set; }

    public Guid NominationId { get; set; }

    public decimal Variance { get; set; }

    public decimal ThresholdPercent { get; set; }

    public decimal VariancePercent { get; set; }
}
