namespace MidstreamHub.Contracts.Domain.Entities;

using MidstreamHub.Domain.Common;

public class Product : EntityBase<Guid>
{
    public Product(Guid id, string code, string name, string defaultUnitOfMeasure, decimal apiGravity)
    {
        Id = id;
        Code = code;
        Name = name;
        DefaultUnitOfMeasure = defaultUnitOfMeasure;
        ApiGravity = apiGravity;
    }

    private Product()
    {
    }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string DefaultUnitOfMeasure { get; private set; } = string.Empty;

    public decimal ApiGravity { get; private set; }
}
