namespace MidstreamHub.Contracts.Domain.Entities;

using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common;
using MidstreamHub.Domain.Common.ValueObjects;

public class Contract : AggregateRoot<Guid>
{
    public string ContractNumber { get; init; } = string.Empty;

    public Guid CounterpartyId { get; init; }

    public string ProductCode { get; init; } = string.Empty;

    public ContractType ContractType { get; init; }

    public DateTime EffectiveDate { get; init; }

    public DateTime ExpirationDate { get; init; }

    public Volume MaxVolume { get; init; } = null!;

    public ContractStatus Status { get; private set; }

    public void Activate()
    {
        if (Status != ContractStatus.Draft)
        {
            throw new InvalidOperationException(
                $"Cannot activate contract '{ContractNumber}' with status '{Status}'. Only Draft contracts can be activated.");
        }

        Status = ContractStatus.Active;
    }

    public void Suspend()
    {
        if (Status != ContractStatus.Active)
        {
            throw new InvalidOperationException(
                $"Cannot suspend contract '{ContractNumber}' with status '{Status}'. Only Active contracts can be suspended.");
        }

        Status = ContractStatus.Suspended;
    }

    public bool IsEffective(DateTime date)
    {
        return Status == ContractStatus.Active
            && date >= EffectiveDate
            && date <= ExpirationDate;
    }
}
