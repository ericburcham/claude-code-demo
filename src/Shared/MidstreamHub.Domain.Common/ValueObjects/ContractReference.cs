namespace MidstreamHub.Domain.Common.ValueObjects;

public class ContractReference : ValueObject
{
    public ContractReference(Guid id, string contractNumber)
    {
        Id = id;
        ContractNumber = contractNumber;
    }

    public Guid Id { get; }

    public string ContractNumber { get; }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Id;
    }
}
