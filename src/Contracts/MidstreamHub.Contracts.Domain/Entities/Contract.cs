namespace MidstreamHub.Contracts.Domain.Entities;

using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common;
using MidstreamHub.Domain.Common.ValueObjects;

public class Contract : AggregateRoot<Guid>
{
    public Contract(
        Guid id,
        string contractNumber,
        Guid counterpartyId,
        string productCode,
        ContractType contractType,
        DateTime effectiveDate,
        DateTime expirationDate,
        Volume maxVolume)
    {
        Id = id;
        ContractNumber = contractNumber;
        CounterpartyId = counterpartyId;
        ProductCode = productCode;
        ContractType = contractType;
        EffectiveDate = effectiveDate;
        ExpirationDate = expirationDate;
        MaxVolume = maxVolume;
        Status = ContractStatus.Draft;
    }

    private Contract()
    {
    }

    public string ContractNumber { get; private set; } = string.Empty;

    public Guid CounterpartyId { get; private set; }

    public string ProductCode { get; private set; } = string.Empty;

    public ContractType ContractType { get; private set; }

    public DateTime EffectiveDate { get; private set; }

    public DateTime ExpirationDate { get; private set; }

    public Volume MaxVolume { get; private set; } = null!;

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
