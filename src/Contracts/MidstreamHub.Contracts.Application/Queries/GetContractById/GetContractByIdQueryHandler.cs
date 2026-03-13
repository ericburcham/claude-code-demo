namespace MidstreamHub.Contracts.Application.Queries.GetContractById;

using Mediator;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Repositories;

public class GetContractByIdQueryHandler : IRequestHandler<GetContractByIdQuery, ContractDto?>
{
    private readonly IContractRepository _contractRepository;
    private readonly ICounterpartyRepository _counterpartyRepository;
    private readonly IProductRepository _productRepository;

    public GetContractByIdQueryHandler(
        IContractRepository contractRepository,
        ICounterpartyRepository counterpartyRepository,
        IProductRepository productRepository)
    {
        _contractRepository = contractRepository;
        _counterpartyRepository = counterpartyRepository;
        _productRepository = productRepository;
    }

    public async ValueTask<ContractDto?> Handle(GetContractByIdQuery request, CancellationToken cancellationToken)
    {
        var contract = await _contractRepository.GetByIdAsync(request.Id, cancellationToken);
        if (contract is null)
        {
            return null;
        }

        var counterparty = await _counterpartyRepository.GetByIdAsync(contract.CounterpartyId, cancellationToken);
        var product = await _productRepository.GetByCodeAsync(contract.ProductCode, cancellationToken);

        return new ContractDto
        {
            Id = contract.Id,
            ContractNumber = contract.ContractNumber,
            CounterpartyId = contract.CounterpartyId,
            CounterpartyName = counterparty?.Name ?? string.Empty,
            ProductCode = contract.ProductCode,
            ProductName = product?.Name ?? string.Empty,
            ContractType = contract.ContractType.ToString(),
            EffectiveDate = contract.EffectiveDate,
            ExpirationDate = contract.ExpirationDate,
            MaxVolumeAmount = contract.MaxVolume.Amount,
            MaxVolumeUnitOfMeasure = contract.MaxVolume.UnitOfMeasure.Code,
            Status = contract.Status.ToString(),
        };
    }
}
