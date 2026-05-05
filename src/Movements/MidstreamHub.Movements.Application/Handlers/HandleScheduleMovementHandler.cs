namespace MidstreamHub.Movements.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Movements.Application.Services;
using MidstreamHub.Movements.Domain.Entities;
using MidstreamHub.Movements.Domain.Repositories;
using NServiceBus;

public class HandleScheduleMovementHandler : IHandleMessages<ScheduleMovement>
{
    private readonly IMovementRepository _movementRepository;
    private readonly IContractsApiClient _contractsApiClient;
    private readonly ILogger<HandleScheduleMovementHandler> _logger;

    public HandleScheduleMovementHandler(
        IMovementRepository movementRepository,
        IContractsApiClient contractsApiClient,
        ILogger<HandleScheduleMovementHandler> logger)
    {
        _movementRepository = movementRepository;
        _contractsApiClient = contractsApiClient;
        _logger = logger;
    }

    public async Task Handle(ScheduleMovement message, IMessageHandlerContext context)
    {
        var contract = await _contractsApiClient.GetContractByIdAsync(message.ContractId, context.CancellationToken)
            ?? throw new KeyNotFoundException($"Contract with id '{message.ContractId}' was not found.");

        var contractReference = new ContractReference(contract.Id, contract.ContractNumber);
        var productCode = new ProductCode(message.ProductCode, contract.ProductName, message.UnitOfMeasure);
        var unitOfMeasure = new UnitOfMeasure(message.UnitOfMeasure, message.UnitOfMeasure, 1.0m);
        var scheduledVolume = new Volume(message.ScheduledVolume, unitOfMeasure);

        var movementNumber = $"MVT-{DateTime.Now:yyyy}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var movement = new Movement
        {
            Id = Guid.NewGuid(),
            MovementNumber = movementNumber,
            NominationId = message.NominationId,
            ContractReference = contractReference,
            ProductCode = productCode,
            ScheduledVolume = scheduledVolume,
            ScheduledDate = message.ScheduledDate,
            ReceiptPoint = string.Empty,
            DeliveryPoint = string.Empty,
        };

        await _movementRepository.AddAsync(movement, context.CancellationToken);

        await context.Publish(new MovementScheduled
        {
            MovementId = movement.Id,
            NominationId = message.NominationId,
        });

        _logger.LogInformation("Movement {MovementNumber} scheduled for Nomination {NominationId}", movementNumber, message.NominationId);
    }
}
