namespace MidstreamHub.Domain.Common.ValueObjects;

public class ProductCode : ValueObject
{
    public ProductCode(string code, string name, string defaultUnitOfMeasure)
    {
        Code = code;
        Name = name;
        DefaultUnitOfMeasure = defaultUnitOfMeasure;
    }

    private ProductCode()
    {
        Code = null!;
        Name = null!;
        DefaultUnitOfMeasure = null!;
    }

    public string Code { get; }

    public string Name { get; }

    public string DefaultUnitOfMeasure { get; }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Code;
    }
}
