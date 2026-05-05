namespace MidstreamHub.Accounting.Domain.Entities;

using MidstreamHub.Accounting.Domain.Enums;
using MidstreamHub.Domain.Common;

public class BalancePeriod : AggregateRoot<Guid>
{
    public DateTime PeriodStart { get; init; }

    public DateTime PeriodEnd { get; init; }

    public Guid NominationId { get; init; }

    public Guid MovementId { get; init; }

    public decimal PlannedVolumeAmount { get; init; }

    public decimal ActualVolumeAmount { get; init; }

    public string UnitOfMeasure { get; init; } = string.Empty;

    public decimal Variance { get; init; }

    public decimal VariancePercent { get; init; }

    public BalancePeriodStatus Status { get; private set; }

    public decimal? AdjustmentVolumeAmount { get; private set; }

    public string? AdjustmentReason { get; private set; }

    public void Reconcile(decimal thresholdPercent)
    {
        if (Status != BalancePeriodStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Cannot reconcile balance period with status '{Status}'. Only Pending balance periods can be reconciled.");
        }

        Status = Math.Abs(VariancePercent) <= thresholdPercent
            ? BalancePeriodStatus.Reconciled
            : BalancePeriodStatus.AdjustmentRequired;
    }

    public void ApplyAdjustment(decimal volume, string reason)
    {
        if (Status != BalancePeriodStatus.AdjustmentRequired)
        {
            throw new InvalidOperationException(
                $"Cannot apply adjustment with status '{Status}'. Only AdjustmentRequired balance periods can be adjusted.");
        }

        AdjustmentVolumeAmount = volume;
        AdjustmentReason = reason;
        Status = BalancePeriodStatus.Adjusted;
    }
}
