namespace MidstreamHub.Nominations.Tests.Unit.Application;

using Microsoft.Extensions.Logging.Abstractions;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Nominations.Application.Sagas;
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
        var nominationDate = DateTime.UtcNow;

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
            NominationDate = DateTime.UtcNow,
        });

        Assert.That(result.SagaDataSnapshot.NominationId, Is.EqualTo(nominationId));
        Assert.That(result.SagaDataSnapshot.ContractId, Is.EqualTo(contractId));
        Assert.That(result.SagaDataSnapshot.ProductCode, Is.EqualTo("C3"));
        Assert.That(result.SagaDataSnapshot.NominatedVolume, Is.EqualTo(1000m));
        Assert.That(result.SagaDataSnapshot.UnitOfMeasure, Is.EqualTo("bbl"));
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("AwaitingMovement"));
    }

    [Test]
    public async Task Handle_MovementScheduled_UpdatesMovementIdAndStatus()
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
            NominationDate = DateTime.UtcNow,
        });

        var result = await saga.Handle(new MovementScheduled
        {
            MovementId = movementId,
            NominationId = nominationId,
        });

        Assert.That(result.SagaDataSnapshot.MovementId, Is.EqualTo(movementId));
        Assert.That(result.SagaDataSnapshot.Status, Is.EqualTo("MovementScheduled"));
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
            NominationDate = DateTime.UtcNow,
        });

        Assert.That(result.SagaDataSnapshot.NominationId, Is.EqualTo(nominationId));
        Assert.That(result.Completed, Is.False);
    }
}
