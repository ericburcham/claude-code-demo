namespace MidstreamHub.Contracts.Messages.Commands;

using NServiceBus;

public class ReconcileVolumes : ICommand
{
    public Guid MovementId { get; set; }

    public Guid NominationId { get; set; }

    public decimal PlannedVolume { get; set; }

    public decimal ActualVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public DateTime PeriodStart { get; set; }

    public DateTime PeriodEnd { get; set; }
}
