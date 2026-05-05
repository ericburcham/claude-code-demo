namespace MidstreamHub.Accounting.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Enums;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus;

public class HandleReconcileVolumesHandler : IHandleMessages<ReconcileVolumes>
{
    private readonly IBalancePeriodRepository _repository;
    private readonly ILogger<HandleReconcileVolumesHandler> _logger;

    public HandleReconcileVolumesHandler(IBalancePeriodRepository repository, ILogger<HandleReconcileVolumesHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(ReconcileVolumes message, IMessageHandlerContext context)
    {
        var variance = message.ActualVolume - message.PlannedVolume;
        var variancePercent = message.PlannedVolume != 0
            ? (variance / message.PlannedVolume) * 100
            : 0m;

        var balancePeriod = new BalancePeriod
        {
            Id = Guid.NewGuid(),
            PeriodStart = message.PeriodStart,
            PeriodEnd = message.PeriodEnd,
            NominationId = message.NominationId,
            MovementId = message.MovementId,
            PlannedVolumeAmount = message.PlannedVolume,
            ActualVolumeAmount = message.ActualVolume,
            UnitOfMeasure = message.UnitOfMeasure,
            Variance = variance,
            VariancePercent = variancePercent,
        };

        balancePeriod.Reconcile(2.0m);

        await _repository.AddAsync(balancePeriod, context.CancellationToken);

        _logger.LogInformation(
            "Reconciliation for Movement {MovementId}: variance {VariancePercent}%",
            message.MovementId,
            balancePeriod.VariancePercent);

        if (balancePeriod.Status == BalancePeriodStatus.Reconciled)
        {
            await context.Publish(new VolumesReconciled
            {
                BalancePeriodId = balancePeriod.Id,
                NominationId = message.NominationId,
                Variance = balancePeriod.Variance,
                VariancePercent = balancePeriod.VariancePercent,
            });
        }
        else
        {
            await context.Publish(new VarianceThresholdExceeded
            {
                BalancePeriodId = balancePeriod.Id,
                NominationId = message.NominationId,
                Variance = balancePeriod.Variance,
                ThresholdPercent = 2.0m,
                VariancePercent = balancePeriod.VariancePercent,
            });
        }
    }
}
