namespace MidstreamHub.Accounting.Application.DTOs;

public class BalancePeriodDto
{
    public Guid Id { get; set; }

    public Guid NominationId { get; set; }

    public string NominationNumber { get; set; } = string.Empty;

    public Guid MovementId { get; set; }

    public DateTime PeriodStart { get; set; }

    public DateTime PeriodEnd { get; set; }

    public decimal PlannedVolumeAmount { get; set; }

    public decimal ActualVolumeAmount { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public decimal Variance { get; set; }

    public decimal VariancePercent { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal? AdjustmentVolumeAmount { get; set; }

    public string? AdjustmentReason { get; set; }
}
