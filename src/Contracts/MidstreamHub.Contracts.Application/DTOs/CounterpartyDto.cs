namespace MidstreamHub.Contracts.Application.DTOs;

public class CounterpartyDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string ShortCode { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
