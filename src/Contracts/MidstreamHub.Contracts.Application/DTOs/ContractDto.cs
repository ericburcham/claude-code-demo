namespace MidstreamHub.Contracts.Application.DTOs;

public class ContractDto
{
    public Guid Id { get; set; }

    public string ContractNumber { get; set; } = string.Empty;

    public Guid CounterpartyId { get; set; }

    public string CounterpartyName { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string ContractType { get; set; } = string.Empty;

    public DateTime EffectiveDate { get; set; }

    public DateTime ExpirationDate { get; set; }

    public decimal MaxVolumeAmount { get; set; }

    public string MaxVolumeUnitOfMeasure { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
}
