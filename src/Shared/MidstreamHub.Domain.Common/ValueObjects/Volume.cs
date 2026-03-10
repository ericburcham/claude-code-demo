namespace MidstreamHub.Domain.Common.ValueObjects;

public class Volume : ValueObject
{
    public Volume(decimal amount, UnitOfMeasure unitOfMeasure)
    {
        Amount = amount;
        UnitOfMeasure = unitOfMeasure;
    }

    private Volume()
    {
        UnitOfMeasure = null!;
    }

    public decimal Amount { get; }

    public UnitOfMeasure UnitOfMeasure { get; }

    public static Volume operator +(Volume left, Volume right)
    {
        EnsureSameUnit(left, right);
        return new Volume(left.Amount + right.Amount, left.UnitOfMeasure);
    }

    public static Volume operator -(Volume left, Volume right)
    {
        EnsureSameUnit(left, right);
        return new Volume(left.Amount - right.Amount, left.UnitOfMeasure);
    }

    public static Volume operator *(Volume volume, decimal factor)
    {
        return new Volume(volume.Amount * factor, volume.UnitOfMeasure);
    }

    public static Volume operator /(Volume volume, decimal divisor)
    {
        return new Volume(volume.Amount / divisor, volume.UnitOfMeasure);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return UnitOfMeasure;
    }

    private static void EnsureSameUnit(Volume left, Volume right)
    {
        if (left.UnitOfMeasure != right.UnitOfMeasure)
        {
            throw new InvalidOperationException(
                $"Cannot perform arithmetic on volumes with different units: {left.UnitOfMeasure.Code} and {right.UnitOfMeasure.Code}");
        }
    }
}
