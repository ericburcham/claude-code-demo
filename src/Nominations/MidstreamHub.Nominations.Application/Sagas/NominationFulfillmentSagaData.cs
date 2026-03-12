namespace MidstreamHub.Nominations.Application.Sagas;

using NServiceBus;

public class NominationFulfillmentSagaData : ContainSagaData
{
    public Guid NominationId { get; set; }

    public Guid ContractId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public decimal NominatedVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public Guid MovementId { get; set; }

    public decimal ActualVolume { get; set; }

    public DateTime ScheduledDate { get; set; }

    public Guid BalancePeriodId { get; set; }

    public string Status { get; set; } = string.Empty;
}
