namespace MidstreamHub.Nominations.Application.DTOs;

public class NominationDto
{
    public Guid Id { get; set; }

    public string NominationNumber { get; set; } = string.Empty;

    public Guid ContractId { get; set; }

    public string ContractNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal NominatedVolumeAmount { get; set; }

    public string NominatedVolumeUnitOfMeasure { get; set; } = string.Empty;

    public DateTime NominationDate { get; set; }

    public DateTime ScheduledDeliveryDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? RejectionReason { get; set; }
}
