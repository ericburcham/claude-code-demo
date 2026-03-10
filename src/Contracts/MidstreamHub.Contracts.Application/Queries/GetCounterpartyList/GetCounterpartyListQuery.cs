namespace MidstreamHub.Contracts.Application.Queries.GetCounterpartyList;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;

public class GetCounterpartyListQuery : IRequest<List<CounterpartyDto>>
{
}
