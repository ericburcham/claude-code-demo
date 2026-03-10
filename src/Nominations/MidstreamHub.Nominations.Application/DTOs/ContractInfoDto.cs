namespace MidstreamHub.Nominations.Application.DTOs;

public class ContractInfoDto
{
    public Guid Id { get; set; }

    public string ContractNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public decimal MaxVolumeAmount { get; set; }

    public string MaxVolumeUnitOfMeasure { get; set; } = string.Empty;
}
