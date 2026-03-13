namespace MidstreamHub.Contracts.Application.Commands.CreateContract;

using Mediator;

public class CreateContractCommand : IRequest<Guid>
{
    public string ContractNumber { get; set; } = string.Empty;

    public Guid CounterpartyId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public string ContractType { get; set; } = string.Empty;

    public DateTime EffectiveDate { get; set; }

    public DateTime ExpirationDate { get; set; }

    public decimal MaxVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;
}
