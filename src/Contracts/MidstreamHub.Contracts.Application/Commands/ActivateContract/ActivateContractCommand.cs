namespace MidstreamHub.Contracts.Application.Commands.ActivateContract;

using MediatR;

public class ActivateContractCommand : IRequest
{
    public Guid ContractId { get; set; }
}
