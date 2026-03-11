namespace MidstreamHub.Movements.Application.DTOs;

public class ContractInfoDto
{
    public Guid Id { get; set; }

    public string ContractNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
}
