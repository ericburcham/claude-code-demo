namespace MidstreamHub.Contracts.Application.Commands.SuspendContract;

using Mediator;

public class SuspendContractCommand : IRequest
{
    public Guid ContractId { get; set; }
}
