namespace MidstreamHub.Contracts.Application.Queries.GetContractById;

using Mediator;
using MidstreamHub.Contracts.Application.DTOs;

public class GetContractByIdQuery : IRequest<ContractDto?>
{
    public Guid Id { get; set; }
}
