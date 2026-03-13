namespace MidstreamHub.Contracts.Application.Queries.GetCounterpartyList;

using Mediator;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Repositories;

public class GetCounterpartyListQueryHandler : IRequestHandler<GetCounterpartyListQuery, List<CounterpartyDto>>
{
    private readonly ICounterpartyRepository _counterpartyRepository;

    public GetCounterpartyListQueryHandler(ICounterpartyRepository counterpartyRepository)
    {
        _counterpartyRepository = counterpartyRepository;
    }

    public async ValueTask<List<CounterpartyDto>> Handle(
        GetCounterpartyListQuery request,
        CancellationToken cancellationToken)
    {
        var counterparties = await _counterpartyRepository.GetAllActiveAsync(cancellationToken);

        return counterparties.Select(c => new CounterpartyDto
        {
            Id = c.Id,
            Name = c.Name,
            ShortCode = c.ShortCode,
            IsActive = c.IsActive,
        }).ToList();
    }
}
