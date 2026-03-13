namespace MidstreamHub.Contracts.Application.Queries.GetContractList;

using Mediator;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Repositories;

public class GetContractListQueryHandler : IRequestHandler<GetContractListQuery, List<ContractDto>>
{
    private readonly IContractRepository _contractRepository;
    private readonly ICounterpartyRepository _counterpartyRepository;
    private readonly IProductRepository _productRepository;

    public GetContractListQueryHandler(
        IContractRepository contractRepository,
        ICounterpartyRepository counterpartyRepository,
        IProductRepository productRepository)
    {
        _contractRepository = contractRepository;
        _counterpartyRepository = counterpartyRepository;
        _productRepository = productRepository;
    }

    public async ValueTask<List<ContractDto>> Handle(GetContractListQuery request, CancellationToken cancellationToken)
    {
        var contracts = await _contractRepository.GetListAsync(request.Status, cancellationToken);
        var counterparties = await _counterpartyRepository.GetAllAsync(cancellationToken);
        var products = await _productRepository.GetAllAsync(cancellationToken);

        var counterpartyLookup = counterparties.ToDictionary(c => c.Id, c => c.Name);
        var productLookup = products.ToDictionary(p => p.Code, p => p.Name);

        return contracts.Select(contract => new ContractDto
        {
            Id = contract.Id,
            ContractNumber = contract.ContractNumber,
            CounterpartyId = contract.CounterpartyId,
            CounterpartyName = counterpartyLookup.GetValueOrDefault(contract.CounterpartyId, string.Empty),
            ProductCode = contract.ProductCode,
            ProductName = productLookup.GetValueOrDefault(contract.ProductCode, string.Empty),
            ContractType = contract.ContractType.ToString(),
            EffectiveDate = contract.EffectiveDate,
            ExpirationDate = contract.ExpirationDate,
            MaxVolumeAmount = contract.MaxVolume.Amount,
            MaxVolumeUnitOfMeasure = contract.MaxVolume.UnitOfMeasure.Code,
            Status = contract.Status.ToString(),
        }).ToList();
    }
}
