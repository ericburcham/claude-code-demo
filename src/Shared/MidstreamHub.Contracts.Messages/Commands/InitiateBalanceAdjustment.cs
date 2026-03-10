namespace MidstreamHub.Contracts.Messages.Commands;

using NServiceBus;

public class InitiateBalanceAdjustment : ICommand
{
    public Guid BalancePeriodId { get; set; }

    public decimal VarianceVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;
}
