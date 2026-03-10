namespace MidstreamHub.Contracts.Application.DTOs;

public class ProductDto
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string DefaultUnitOfMeasure { get; set; } = string.Empty;

    public decimal ApiGravity { get; set; }
}
