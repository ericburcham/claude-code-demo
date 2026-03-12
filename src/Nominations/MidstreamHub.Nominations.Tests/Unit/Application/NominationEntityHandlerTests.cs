namespace MidstreamHub.Nominations.Tests.Unit.Application;

using Microsoft.Extensions.Logging.Abstractions;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Nominations.Application.Handlers;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Enums;
using MidstreamHub.Nominations.Domain.Repositories;
using NServiceBus.Testing;
using NSubstitute;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class NominationEntityHandlerTests
{
    private INominationRepository _repository = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<INominationRepository>();
    }

    [Test]
    public async Task HandleMovementScheduled_MarksNominationScheduled()
    {
        var nomination = CreateNomination(NominationStatus.Submitted);
        _repository.GetByIdAsync(nomination.Id, Arg.Any<CancellationToken>()).Returns(nomination);

        var handler = new HandleMovementScheduledForNomination(
            _repository,
            NullLogger<HandleMovementScheduledForNomination>.Instance);

        var context = new TestableMessageHandlerContext();
        await handler.Handle(
            new MovementScheduled { MovementId = Guid.NewGuid(), NominationId = nomination.Id },
            context);

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.Scheduled));
        await _repository.Received(1).UpdateAsync(nomination, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleMovementConfirmed_MarksNominationInProgress()
    {
        var nomination = CreateNomination(NominationStatus.Scheduled);
        _repository.GetByIdAsync(nomination.Id, Arg.Any<CancellationToken>()).Returns(nomination);

        var handler = new HandleMovementConfirmedForNomination(
            _repository,
            NullLogger<HandleMovementConfirmedForNomination>.Instance);

        var context = new TestableMessageHandlerContext();
        await handler.Handle(
            new MovementConfirmed
            {
                MovementId = Guid.NewGuid(),
                NominationId = nomination.Id,
                ActualVolume = 1000m,
                UnitOfMeasure = "bbl",
                MeasurementTimestamp = DateTime.UtcNow,
            },
            context);

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.InProgress));
        await _repository.Received(1).UpdateAsync(nomination, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleNominationCompleted_MarksNominationCompleted()
    {
        var nomination = CreateNomination(NominationStatus.InProgress);
        _repository.GetByIdAsync(nomination.Id, Arg.Any<CancellationToken>()).Returns(nomination);

        var handler = new HandleNominationCompleted(
            _repository,
            NullLogger<HandleNominationCompleted>.Instance);

        var context = new TestableMessageHandlerContext();
        await handler.Handle(
            new NominationCompleted
            {
                NominationId = nomination.Id,
                CompletedDate = DateTime.UtcNow,
            },
            context);

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.Completed));
        await _repository.Received(1).UpdateAsync(nomination, Arg.Any<CancellationToken>());
    }

    [Test]
    public void HandleMovementScheduled_NotFound_ThrowsKeyNotFoundException()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Nomination?)null);

        var handler = new HandleMovementScheduledForNomination(
            _repository,
            NullLogger<HandleMovementScheduledForNomination>.Instance);

        var context = new TestableMessageHandlerContext();
        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(
            new MovementScheduled { MovementId = Guid.NewGuid(), NominationId = Guid.NewGuid() },
            context));
    }

    private static Nomination CreateNomination(NominationStatus status)
    {
        var nomination = new Nomination(
            Guid.NewGuid(),
            "NOM-001",
            new ContractReference(Guid.NewGuid(), "CTR-001"),
            new ProductCode("C3", "Propane", "bbl"),
            new Volume(1000m, new UnitOfMeasure("bbl", "Barrels", 1.0m)),
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(1));

        // Advance the state machine to the desired status
        if (status >= NominationStatus.Scheduled)
        {
            nomination.MarkScheduled();
        }

        if (status >= NominationStatus.InProgress)
        {
            nomination.MarkInProgress();
        }

        if (status >= NominationStatus.Completed)
        {
            nomination.Complete();
        }

        return nomination;
    }
}
