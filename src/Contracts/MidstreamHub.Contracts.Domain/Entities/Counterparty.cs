namespace MidstreamHub.Contracts.Domain.Entities;

using MidstreamHub.Domain.Common;

public class Counterparty : EntityBase<Guid>
{
    public string Name { get; init; } = string.Empty;

    public string ShortCode { get; init; } = string.Empty;

    public bool IsActive { get; init; }
}
