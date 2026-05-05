namespace MidstreamHub.Nominations.Saga;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus;

public class NominationFulfillmentSaga :
    Saga<NominationFulfillmentSagaData>,
    IAmStartedByMessages<NominationSubmitted>,
    IHandleMessages<MovementScheduled>,
    IHandleMessages<MovementInTransit>,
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
        Data.ScheduledDate = message.NominationDate;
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

    public async Task Handle(MovementScheduled message, IMessageHandlerContext context)
    {
        Data.MovementId = message.MovementId;
        Data.Status = "MovementScheduled";

        _logger.LogInformation("Movement {MovementId} scheduled for Nomination {NominationId}", message.MovementId, Data.NominationId);

        await context.Publish(new NominationScheduled { NominationId = Data.NominationId });
    }

    public async Task Handle(MovementInTransit message, IMessageHandlerContext context)
    {
        Data.Status = "InTransit";

        _logger.LogInformation(
            "Movement {MovementId} in transit for Nomination {NominationId}",
            message.MovementId,
            Data.NominationId);

        await context.Publish(new NominationInProgress { NominationId = Data.NominationId });
    }

    public async Task Handle(MovementConfirmed message, IMessageHandlerContext context)
    {
        Data.ActualVolume = message.ActualVolume;
        Data.Status = "AwaitingReconciliation";

        _logger.LogInformation(
            "Movement {MovementId} confirmed for Nomination {NominationId}, sending for reconciliation",
            Data.MovementId,
            Data.NominationId);

        await context.Send(new ReconcileVolumes
        {
            MovementId = Data.MovementId,
            NominationId = Data.NominationId,
            PlannedVolume = Data.NominatedVolume,
            ActualVolume = message.ActualVolume,
            UnitOfMeasure = Data.UnitOfMeasure,
            PeriodStart = Data.ScheduledDate,
            PeriodEnd = message.MeasurementTimestamp,
        });
    }

    public async Task Handle(VolumesReconciled message, IMessageHandlerContext context)
    {
        Data.Status = "Completed";

        _logger.LogInformation(
            "Volumes reconciled for Nomination {NominationId}, variance {VariancePercent}%. Saga complete.",
            Data.NominationId,
            message.VariancePercent);

        await context.Publish(new NominationCompleted
        {
            NominationId = Data.NominationId,
            CompletedDate = DateTime.Now,
        });

        MarkAsComplete();
    }

    public async Task Handle(VarianceThresholdExceeded message, IMessageHandlerContext context)
    {
        Data.BalancePeriodId = message.BalancePeriodId;
        Data.Status = "AdjustmentRequired";

        _logger.LogInformation(
            "Variance {VariancePercent}% exceeds threshold for Nomination {NominationId}, initiating balance adjustment",
            message.VariancePercent,
            Data.NominationId);

        await context.Send(new InitiateBalanceAdjustment
        {
            BalancePeriodId = message.BalancePeriodId,
            VarianceVolume = message.Variance,
            UnitOfMeasure = Data.UnitOfMeasure,
            Reason = $"Automatic adjustment: variance of {message.VariancePercent:F2}% exceeds {message.ThresholdPercent:F2}% threshold",
        });
    }

    public async Task Handle(BalanceAdjustmentCompleted message, IMessageHandlerContext context)
    {
        Data.Status = "Completed";

        _logger.LogInformation(
            "Balance adjustment completed for Nomination {NominationId}. Saga complete.",
            Data.NominationId);

        await context.Publish(new NominationCompleted
        {
            NominationId = Data.NominationId,
            CompletedDate = DateTime.Now,
        });

        MarkAsComplete();
    }

    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<NominationFulfillmentSagaData> mapper)
    {
        mapper.MapSaga(saga => saga.NominationId)
            .ToMessage<NominationSubmitted>(msg => msg.NominationId)
            .ToMessage<MovementScheduled>(msg => msg.NominationId)
            .ToMessage<MovementInTransit>(msg => msg.NominationId)
            .ToMessage<MovementConfirmed>(msg => msg.NominationId)
            .ToMessage<VolumesReconciled>(msg => msg.NominationId)
            .ToMessage<VarianceThresholdExceeded>(msg => msg.NominationId)
            .ToMessage<BalanceAdjustmentCompleted>(msg => msg.NominationId);
    }
}
