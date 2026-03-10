namespace MidstreamHub.Contracts.Messages.Commands;

using NServiceBus;

public class ScheduleMovement : ICommand
{
    public Guid NominationId { get; set; }

    public Guid ContractId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public decimal ScheduledVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public DateTime ScheduledDate { get; set; }
}
