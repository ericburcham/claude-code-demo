namespace MidstreamHub.Movements.Application.DTOs;

public class MovementDto
{
    public Guid Id { get; set; }

    public string MovementNumber { get; set; } = string.Empty;

    public Guid NominationId { get; set; }

    public Guid ContractId { get; set; }

    public string ContractNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal ScheduledVolumeAmount { get; set; }

    public string ScheduledVolumeUnitOfMeasure { get; set; } = string.Empty;

    public decimal? ActualVolumeAmount { get; set; }

    public string? ActualVolumeUnitOfMeasure { get; set; }

    public DateTime ScheduledDate { get; set; }

    public DateTime? ConfirmedDate { get; set; }

    public decimal? MeasurementGravity { get; set; }

    public decimal? MeasurementTemperature { get; set; }

    public string ReceiptPoint { get; set; } = string.Empty;

    public string DeliveryPoint { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? RejectionReason { get; set; }
}
