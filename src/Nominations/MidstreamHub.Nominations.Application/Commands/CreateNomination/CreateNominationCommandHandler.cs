namespace MidstreamHub.Nominations.Application.Commands.CreateNomination;

using MediatR;
using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Nominations.Application.Services;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Repositories;
using MidstreamHub.Nominations.Messages.Events;
using NServiceBus;

public class CreateNominationCommandHandler : IRequestHandler<CreateNominationCommand, Guid>
{
    private readonly INominationRepository _nominationRepository;
    private readonly IContractsApiClient _contractsApiClient;
    private readonly IMessageSession _messageSession;

    public CreateNominationCommandHandler(
        INominationRepository nominationRepository,
        IContractsApiClient contractsApiClient,
        IMessageSession messageSession)
    {
        _nominationRepository = nominationRepository;
        _contractsApiClient = contractsApiClient;
        _messageSession = messageSession;
    }

    public async Task<Guid> Handle(CreateNominationCommand request, CancellationToken cancellationToken)
    {
        var contract = await _contractsApiClient.GetContractByIdAsync(request.ContractId, cancellationToken)
            ?? throw new KeyNotFoundException($"Contract with id '{request.ContractId}' was not found.");

        if (!string.Equals(contract.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Contract '{contract.ContractNumber}' is not active. Current status: {contract.Status}.");
        }

        if (request.NominatedVolume > contract.MaxVolumeAmount)
        {
            throw new InvalidOperationException(
                $"Nominated volume {request.NominatedVolume} exceeds contract max volume {contract.MaxVolumeAmount}.");
        }

        var unitOfMeasure = new UnitOfMeasure(request.UnitOfMeasure, request.UnitOfMeasure, 1.0m);
        var volume = new Volume(request.NominatedVolume, unitOfMeasure);
        var contractReference = new ContractReference(contract.Id, contract.ContractNumber);
        var productCode = new ProductCode(request.ProductCode, contract.ProductName, request.UnitOfMeasure);

        var nominationNumber = $"NOM-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var nomination = new Nomination(
            Guid.NewGuid(),
            nominationNumber,
            contractReference,
            productCode,
            volume,
            DateTime.UtcNow,
            request.ScheduledDeliveryDate);

        await _nominationRepository.AddAsync(nomination, cancellationToken);

        var nominationCreatedEvent = new NominationCreated
        {
            NominationId = nomination.Id,
            NominationNumber = nomination.NominationNumber,
            ContractId = contract.Id,
            ContractNumber = contract.ContractNumber,
            ProductCode = request.ProductCode,
            NominatedVolume = request.NominatedVolume,
            UnitOfMeasure = request.UnitOfMeasure,
            NominationDate = nomination.NominationDate,
            ScheduledDeliveryDate = request.ScheduledDeliveryDate,
        };

        await _messageSession.Publish(nominationCreatedEvent, cancellationToken);

        return nomination.Id;
    }
}
