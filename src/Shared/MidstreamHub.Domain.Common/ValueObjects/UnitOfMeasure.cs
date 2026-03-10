namespace MidstreamHub.Domain.Common.ValueObjects;

public class UnitOfMeasure : ValueObject
{
    public UnitOfMeasure(string code, string name, decimal conversionFactorToBbl)
    {
        Code = code;
        Name = name;
        ConversionFactorToBbl = conversionFactorToBbl;
    }

    private UnitOfMeasure()
    {
        Code = null!;
        Name = null!;
    }

    public string Code { get; }

    public string Name { get; }

    public decimal ConversionFactorToBbl { get; }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Code;
    }
}
