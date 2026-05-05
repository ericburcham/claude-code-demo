namespace MidstreamHub.Nominations.Tests.Unit.Application;

using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Nominations.Application.Commands.RejectNomination;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Enums;
using MidstreamHub.Nominations.Domain.Repositories;
using NSubstitute;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class RejectNominationCommandHandlerTests
{
    private INominationRepository _repository = null!;
    private RejectNominationCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<INominationRepository>();
        _handler = new RejectNominationCommandHandler(_repository);
    }

    [Test]
    public async Task Handle_ValidCommand_RejectsNomination()
    {
        var nomination = CreateNomination(NominationStatus.Submitted);
        _repository.GetByIdAsync(nomination.Id, Arg.Any<CancellationToken>()).Returns(nomination);

        await _handler.Handle(
            new RejectNominationCommand { NominationId = nomination.Id, Reason = "Volume exceeds allocation" },
            CancellationToken.None);

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.Rejected));
        Assert.That(nomination.RejectionReason, Is.EqualTo("Volume exceeds allocation"));
        await _repository.Received(1).UpdateAsync(nomination, Arg.Any<CancellationToken>());
    }

    [Test]
    public void Handle_NominationNotFound_ThrowsKeyNotFoundException()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Nomination?)null);

        Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(
                new RejectNominationCommand { NominationId = Guid.NewGuid(), Reason = "Test" },
                CancellationToken.None).AsTask());
    }

    [Test]
    public void Handle_AlreadyCompleted_ThrowsInvalidOperationException()
    {
        var nomination = CreateNomination(NominationStatus.Completed);
        _repository.GetByIdAsync(nomination.Id, Arg.Any<CancellationToken>()).Returns(nomination);

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                new RejectNominationCommand { NominationId = nomination.Id, Reason = "Too late" },
                CancellationToken.None).AsTask());
    }

    private static Nomination CreateNomination(NominationStatus status)
    {
        var nomination = new Nomination
        {
            Id = Guid.NewGuid(),
            NominationNumber = "NOM-001",
            ContractReference = new ContractReference(Guid.NewGuid(), "CTR-001"),
            ProductCode = new ProductCode("C3", "Propane", "bbl"),
            NominatedVolume = new Volume(1000m, new UnitOfMeasure("bbl", "Barrels", 1.0m)),
            NominationDate = DateTime.Now,
            ScheduledDeliveryDate = DateTime.Now.AddDays(1),
        };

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
