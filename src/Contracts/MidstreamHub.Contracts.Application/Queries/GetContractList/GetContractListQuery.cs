namespace MidstreamHub.Contracts.Application.Queries.GetContractList;

using Mediator;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Enums;

public class GetContractListQuery : IRequest<List<ContractDto>>
{
    public ContractStatus? Status { get; set; }
}
