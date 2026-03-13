namespace MidstreamHub.Accounting.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus;

public class HandleInitiateBalanceAdjustmentHandler : IHandleMessages<InitiateBalanceAdjustment>
{
    private readonly IBalancePeriodRepository _repository;
    private readonly ILogger<HandleInitiateBalanceAdjustmentHandler> _logger;

    public HandleInitiateBalanceAdjustmentHandler(IBalancePeriodRepository repository, ILogger<HandleInitiateBalanceAdjustmentHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(InitiateBalanceAdjustment message, IMessageHandlerContext context)
    {
        var balancePeriod = await _repository.GetByIdAsync(message.BalancePeriodId, context.CancellationToken)
            ?? throw new KeyNotFoundException($"BalancePeriod with id '{message.BalancePeriodId}' was not found.");

        balancePeriod.ApplyAdjustment(message.VarianceVolume, message.Reason);

        await _repository.UpdateAsync(balancePeriod, context.CancellationToken);

        _logger.LogInformation(
            "Balance adjustment applied: {AdjustmentVolume} {UnitOfMeasure}, reason: {Reason}",
            message.VarianceVolume,
            message.UnitOfMeasure,
            message.Reason);

        await context.Publish(new BalanceAdjustmentCompleted
        {
            BalancePeriodId = balancePeriod.Id,
            NominationId = balancePeriod.NominationId,
            AdjustmentVolume = message.VarianceVolume,
        });
    }
}
