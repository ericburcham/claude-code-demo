namespace MidstreamHub.Contracts.Application.Commands.CreateContract;

using Mediator;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Contracts.Domain.Repositories;
using MidstreamHub.Domain.Common.ValueObjects;

public class CreateContractCommandHandler : IRequestHandler<CreateContractCommand, Guid>
{
    private readonly IContractRepository _contractRepository;
    private readonly ICounterpartyRepository _counterpartyRepository;
    private readonly IProductRepository _productRepository;

    public CreateContractCommandHandler(
        IContractRepository contractRepository,
        ICounterpartyRepository counterpartyRepository,
        IProductRepository productRepository)
    {
        _contractRepository = contractRepository;
        _counterpartyRepository = counterpartyRepository;
        _productRepository = productRepository;
    }

    public async ValueTask<Guid> Handle(CreateContractCommand request, CancellationToken cancellationToken)
    {
        var counterparty = await _counterpartyRepository.GetByIdAsync(request.CounterpartyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Counterparty with id '{request.CounterpartyId}' was not found.");

        var product = await _productRepository.GetByCodeAsync(request.ProductCode, cancellationToken)
            ?? throw new KeyNotFoundException($"Product with code '{request.ProductCode}' was not found.");

        var contractType = Enum.Parse<ContractType>(request.ContractType, ignoreCase: true);
        var unitOfMeasure = new UnitOfMeasure(request.UnitOfMeasure, request.UnitOfMeasure, 1.0m);
        var volume = new Volume(request.MaxVolume, unitOfMeasure);

        var contract = new Contract
        {
            Id = Guid.NewGuid(),
            ContractNumber = request.ContractNumber,
            CounterpartyId = counterparty.Id,
            ProductCode = product.Code,
            ContractType = contractType,
            EffectiveDate = request.EffectiveDate,
            ExpirationDate = request.ExpirationDate,
            MaxVolume = volume,
        };

        await _contractRepository.AddAsync(contract, cancellationToken);

        return contract.Id;
    }
}
