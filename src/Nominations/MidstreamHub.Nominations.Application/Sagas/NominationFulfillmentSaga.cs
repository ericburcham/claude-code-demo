namespace MidstreamHub.Nominations.Application.Sagas;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus;

public class NominationFulfillmentSaga :
    Saga<NominationFulfillmentSagaData>,
    IAmStartedByMessages<NominationSubmitted>,
    IHandleMessages<MovementScheduled>,
    IHandleMessages<MovementConfirmed>,
    IHandleMessages<VolumesReconciled>,
    IHandleMessages<VarianceThresholdExceeded>,
    IHandleMessages<BalanceAdjustmentCompleted>
{
    private readonly ILogger<NominationFulfillmentSaga> _logger;

    public NominationFulfillmentSaga(ILogger<NominationFulfillmentSaga> logger)
    {
        _logger = logger;
    }

    public async Task Handle(NominationSubmitted message, IMessageHandlerContext context)
    {
        Data.NominationId = message.NominationId;
        Data.ContractId = message.ContractId;
        Data.ProductCode = message.ProductCode;
        Data.NominatedVolume = message.NominatedVolume;
        Data.UnitOfMeasure = message.UnitOfMeasure;
        Data.Status = "AwaitingMovement";

        _logger.LogInformation("Saga started for Nomination {NominationId}, scheduling movement", message.NominationId);

        await context.Send(new ScheduleMovement
        {
            NominationId = message.NominationId,
            ContractId = message.ContractId,
            ProductCode = message.ProductCode,
            ScheduledVolume = message.NominatedVolume,
            UnitOfMeasure = message.UnitOfMeasure,
            ScheduledDate = message.NominationDate,
        });
    }

    public Task Handle(MovementScheduled message, IMessageHandlerContext context)
    {
        Data.MovementId = message.MovementId;
        Data.Status = "MovementScheduled";

        _logger.LogInformation("Movement {MovementId} scheduled for Nomination {NominationId}", message.MovementId, Data.NominationId);

        return Task.CompletedTask;
    }

    public Task Handle(MovementConfirmed message, IMessageHandlerContext context)
    {
        _logger.LogInformation("MovementConfirmed handler not yet implemented");
        return Task.CompletedTask;
    }

    public Task Handle(VolumesReconciled message, IMessageHandlerContext context)
    {
        _logger.LogInformation("VolumesReconciled handler not yet implemented");
        return Task.CompletedTask;
    }

    public Task Handle(VarianceThresholdExceeded message, IMessageHandlerContext context)
    {
        _logger.LogInformation("VarianceThresholdExceeded handler not yet implemented");
        return Task.CompletedTask;
    }

    public Task Handle(BalanceAdjustmentCompleted message, IMessageHandlerContext context)
    {
        _logger.LogInformation("BalanceAdjustmentCompleted handler not yet implemented");
        return Task.CompletedTask;
    }

    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<NominationFulfillmentSagaData> mapper)
    {
        mapper.MapSaga(saga => saga.NominationId)
            .ToMessage<NominationSubmitted>(msg => msg.NominationId)
            .ToMessage<MovementScheduled>(msg => msg.NominationId)
            .ToMessage<MovementConfirmed>(msg => msg.NominationId)
            .ToMessage<VolumesReconciled>(msg => msg.NominationId)
            .ToMessage<VarianceThresholdExceeded>(msg => msg.NominationId)
            .ToMessage<BalanceAdjustmentCompleted>(msg => msg.NominationId);
    }
}
