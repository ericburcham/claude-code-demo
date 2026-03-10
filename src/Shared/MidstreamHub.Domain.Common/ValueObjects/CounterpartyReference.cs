namespace MidstreamHub.Domain.Common.ValueObjects;

public class CounterpartyReference : ValueObject
{
    public CounterpartyReference(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; }

    public string Name { get; }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Id;
    }
}
