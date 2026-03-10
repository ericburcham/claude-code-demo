namespace MidstreamHub.Contracts.Application.Commands.SuspendContract;

using MediatR;

public class SuspendContractCommand : IRequest
{
    public Guid ContractId { get; set; }
}
