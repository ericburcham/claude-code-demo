namespace MidstreamHub.Contracts.Application.Queries.GetContractList;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Enums;

public class GetContractListQuery : IRequest<List<ContractDto>>
{
    public ContractStatus? Status { get; set; }
}
