namespace MidstreamHub.Nominations.Tests.Unit.Application;

using Microsoft.Extensions.Logging.Abstractions;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Nominations.Saga;
using NServiceBus.Testing;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class NominationFulfillmentSagaTests
{
    [Test]
    public async Task Handle_NominationSubmitted_SendsScheduleMovementCommand()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();
        var contractId = Guid.NewGuid();
        var nominationDate = DateTime.Now;

        var result = await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = contractId,
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = nominationDate,
        });

        var sentCommand = result.FindSentMessage<ScheduleMovement>();
        Assert.That(sentCommand, Is.Not.Null);
        Assert.That(sentCommand!.NominationId, Is.EqualTo(nominationId));
        Assert.That(sentCommand.ContractId, Is.EqualTo(contractId));
        Assert.That(sentCommand.ProductCode, Is.EqualTo("C3"));
        Assert.That(sentCommand.ScheduledVolume, Is.EqualTo(1000m));
        Assert.That(sentCommand.UnitOfMeasure, Is.EqualTo("bbl"));
        Assert.That(sentCommand.ScheduledDate, Is.EqualTo(nominationDate));
    }

    [Test]
    public async Task Handle_NominationSubmitted_SetsSagaDataAndStatus()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();
        var contractId = Guid.NewGuid();

        var result = await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = contractId,
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.Now,
        });

        Assert.That(result.SagaDataSnapshot.NominationId, Is.EqualTo(nominationId));
        Assert.That(result.SagaDataSnapshot.ContractId, Is.EqualTo(contractId));
        Assert.That(result.SagaDataSnapshot.ProductCode, Is.EqualTo("C3"));
        Assert.That(result.SagaDataSnapshot.NominatedVolume, Is.EqualTo(1000m));
        Assert.That(result.SagaDataSnapshot.UnitOfMeasure, Is.EqualTo("bbl"));
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("AwaitingMovement"));
    }

    [Test]
    public async Task Handle_MovementScheduled_UpdatesMovementIdAndStatusAndPublishesNominationScheduled()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();
        var movementId = Guid.NewGuid();

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.Now,
        });

        var result = await saga.Handle(new MovementScheduled
        {
            MovementId = movementId,
            NominationId = nominationId,
        });

        Assert.That(result.SagaDataSnapshot.MovementId, Is.EqualTo(movementId));
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("MovementScheduled"));

        var evt = result.FindPublishedMessage<NominationScheduled>();
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(nominationId));
    }

    [Test]
    public async Task Handle_NominationSubmitted_CorrelatesByNominationId()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();

        var result = await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.Now,
        });

        Assert.That(result.SagaDataSnapshot.NominationId, Is.EqualTo(nominationId));
        Assert.That(result.Completed, Is.False);
    }

    [Test]
    public async Task Handle_NominationSubmitted_StoresScheduledDate()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationDate = new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Local);

        var result = await saga.Handle(new NominationSubmitted
        {
            NominationId = Guid.NewGuid(),
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = nominationDate,
        });

        Assert.That(result.SagaDataSnapshot.ScheduledDate, Is.EqualTo(nominationDate));
    }

    [Test]
    public async Task Handle_MovementInTransit_PublishesNominationInProgress()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();
        var movementId = Guid.NewGuid();

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.Now,
        });

        await saga.Handle(new MovementScheduled { MovementId = movementId, NominationId = nominationId });

        var result = await saga.Handle(new MovementInTransit
        {
            MovementId = movementId,
            NominationId = nominationId,
        });

        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("InTransit"));

        var evt = result.FindPublishedMessage<NominationInProgress>();
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(nominationId));
    }

    [Test]
    public async Task Handle_MovementConfirmed_SendsReconcileVolumes()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();
        var movementId = Guid.NewGuid();
        var nominationDate = new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Local);
        var measurementTimestamp = new DateTime(2026, 3, 16, 12, 0, 0, DateTimeKind.Local);

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = nominationDate,
        });

        await saga.Handle(new MovementScheduled { MovementId = movementId, NominationId = nominationId });

        var result = await saga.Handle(new MovementConfirmed
        {
            MovementId = movementId,
            NominationId = nominationId,
            ActualVolume = 985m,
            UnitOfMeasure = "bbl",
            MeasurementTimestamp = measurementTimestamp,
        });

        var cmd = result.FindSentMessage<ReconcileVolumes>();
        Assert.That(cmd, Is.Not.Null);
        Assert.That(cmd!.MovementId, Is.EqualTo(movementId));
        Assert.That(cmd.NominationId, Is.EqualTo(nominationId));
        Assert.That(cmd.PlannedVolume, Is.EqualTo(1000m));
        Assert.That(cmd.ActualVolume, Is.EqualTo(985m));
        Assert.That(cmd.UnitOfMeasure, Is.EqualTo("bbl"));
        Assert.That(cmd.PeriodStart, Is.EqualTo(nominationDate));
        Assert.That(cmd.PeriodEnd, Is.EqualTo(measurementTimestamp));
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("AwaitingReconciliation"));

        var evt = result.FindPublishedMessage<NominationInProgress>();
        Assert.That(evt, Is.Null, "NominationInProgress should NOT be published on MovementConfirmed — it is published on MovementInTransit");
    }

    [Test]
    public async Task Handle_VolumesReconciled_PublishesNominationCompletedAndMarksSagaComplete()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.Now,
        });

        var movementId = Guid.NewGuid();
        await saga.Handle(new MovementScheduled { MovementId = movementId, NominationId = nominationId });

        await saga.Handle(new MovementInTransit { MovementId = movementId, NominationId = nominationId });

        await saga.Handle(new MovementConfirmed
        {
            MovementId = movementId,
            NominationId = nominationId,
            ActualVolume = 995m,
            UnitOfMeasure = "bbl",
            MeasurementTimestamp = DateTime.Now,
        });

        var result = await saga.Handle(new VolumesReconciled
        {
            BalancePeriodId = Guid.NewGuid(),
            NominationId = nominationId,
            Variance = -5m,
            VariancePercent = -0.5m,
        });

        var evt = result.FindPublishedMessage<NominationCompleted>();
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(nominationId));
        Assert.That(result.Completed, Is.True);
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("Completed"));
    }

    [Test]
    public async Task Handle_VarianceThresholdExceeded_SendsInitiateBalanceAdjustment()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();
        var balancePeriodId = Guid.NewGuid();

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.Now,
        });

        var movementId = Guid.NewGuid();
        await saga.Handle(new MovementScheduled { MovementId = movementId, NominationId = nominationId });

        await saga.Handle(new MovementInTransit { MovementId = movementId, NominationId = nominationId });

        await saga.Handle(new MovementConfirmed
        {
            MovementId = movementId,
            NominationId = nominationId,
            ActualVolume = 900m,
            UnitOfMeasure = "bbl",
            MeasurementTimestamp = DateTime.Now,
        });

        var result = await saga.Handle(new VarianceThresholdExceeded
        {
            BalancePeriodId = balancePeriodId,
            NominationId = nominationId,
            Variance = -100m,
            ThresholdPercent = 2.0m,
            VariancePercent = -10.0m,
        });

        var cmd = result.FindSentMessage<InitiateBalanceAdjustment>();
        Assert.That(cmd, Is.Not.Null);
        Assert.That(cmd!.BalancePeriodId, Is.EqualTo(balancePeriodId));
        Assert.That(cmd.VarianceVolume, Is.EqualTo(-100m));
        Assert.That(cmd.Reason, Does.Contain("-10.00%"));
        Assert.That(cmd.Reason, Does.Contain("2.00%"));
        Assert.That(result.SagaDataSnapshot.BalancePeriodId, Is.EqualTo(balancePeriodId));
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("AdjustmentRequired"));
    }

    [Test]
    public async Task Handle_BalanceAdjustmentCompleted_PublishesNominationCompletedAndMarksSagaComplete()
    {
        var saga = new TestableSaga<NominationFulfillmentSaga, NominationFulfillmentSagaData>(
            () => new NominationFulfillmentSaga(NullLogger<NominationFulfillmentSaga>.Instance));

        var nominationId = Guid.NewGuid();

        await saga.Handle(new NominationSubmitted
        {
            NominationId = nominationId,
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            NominationDate = DateTime.Now,
        });

        var movementId = Guid.NewGuid();
        await saga.Handle(new MovementScheduled { MovementId = movementId, NominationId = nominationId });

        await saga.Handle(new MovementInTransit { MovementId = movementId, NominationId = nominationId });

        await saga.Handle(new MovementConfirmed
        {
            MovementId = movementId,
            NominationId = nominationId,
            ActualVolume = 900m,
            UnitOfMeasure = "bbl",
            MeasurementTimestamp = DateTime.Now,
        });

        await saga.Handle(new VarianceThresholdExceeded
        {
            BalancePeriodId = Guid.NewGuid(),
            NominationId = nominationId,
            Variance = -100m,
            ThresholdPercent = 2.0m,
            VariancePercent = -10.0m,
        });

        var result = await saga.Handle(new BalanceAdjustmentCompleted
        {
            BalancePeriodId = Guid.NewGuid(),
            NominationId = nominationId,
            AdjustmentVolume = -100m,
        });

        var evt = result.FindPublishedMessage<NominationCompleted>();
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(nominationId));
        Assert.That(result.Completed, Is.True);
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("Completed"));
    }
}
