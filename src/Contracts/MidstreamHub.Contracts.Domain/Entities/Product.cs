namespace MidstreamHub.Contracts.Domain.Entities;

using MidstreamHub.Domain.Common;

public class Product : EntityBase<Guid>
{
    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string DefaultUnitOfMeasure { get; init; } = string.Empty;

    public decimal ApiGravity { get; init; }
}
