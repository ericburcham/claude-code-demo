namespace MidstreamHub.Contracts.Application.Commands.ActivateContract;

using Mediator;

public class ActivateContractCommand : IRequest
{
    public Guid ContractId { get; set; }
}
