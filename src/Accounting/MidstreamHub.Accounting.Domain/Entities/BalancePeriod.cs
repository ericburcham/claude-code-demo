namespace MidstreamHub.Accounting.Domain.Entities;

using MidstreamHub.Accounting.Domain.Enums;
using MidstreamHub.Domain.Common;

public class BalancePeriod : AggregateRoot<Guid>
{
    public BalancePeriod(
        Guid id,
        DateTime periodStart,
        DateTime periodEnd,
        Guid nominationId,
        Guid movementId,
        decimal plannedVolumeAmount,
        decimal actualVolumeAmount,
        string unitOfMeasure)
    {
        Id = id;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        NominationId = nominationId;
        MovementId = movementId;
        PlannedVolumeAmount = plannedVolumeAmount;
        ActualVolumeAmount = actualVolumeAmount;
        UnitOfMeasure = unitOfMeasure;
        Variance = actualVolumeAmount - plannedVolumeAmount;
        VariancePercent = plannedVolumeAmount == 0 ? 0 : (actualVolumeAmount - plannedVolumeAmount) / plannedVolumeAmount * 100;
        Status = BalancePeriodStatus.Pending;
    }

    private BalancePeriod()
    {
    }

    public DateTime PeriodStart { get; private set; }

    public DateTime PeriodEnd { get; private set; }

    public Guid NominationId { get; private set; }

    public Guid MovementId { get; private set; }

    public decimal PlannedVolumeAmount { get; private set; }

    public decimal ActualVolumeAmount { get; private set; }

    public string UnitOfMeasure { get; private set; } = string.Empty;

    public decimal Variance { get; private set; }

    public decimal VariancePercent { get; private set; }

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
