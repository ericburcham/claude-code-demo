namespace MidstreamHub.Contracts.Domain.Entities;

using MidstreamHub.Domain.Common;

public class Counterparty : EntityBase<Guid>
{
    public Counterparty(Guid id, string name, string shortCode, bool isActive)
    {
        Id = id;
        Name = name;
        ShortCode = shortCode;
        IsActive = isActive;
    }

    private Counterparty()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public string ShortCode { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }
}
