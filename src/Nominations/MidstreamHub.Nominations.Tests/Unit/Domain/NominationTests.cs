namespace MidstreamHub.Nominations.Tests.Unit.Domain;

using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Enums;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class NominationTests
{
    [Test]
    public void NewNomination_DefaultsToSubmitted()
    {
        var nomination = CreateTestNomination();

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.Submitted));
    }

    [Test]
    public void MarkScheduled_FromSubmitted_Succeeds()
    {
        var nomination = CreateTestNomination();

        nomination.MarkScheduled();

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.Scheduled));
    }

    [Test]
    public void MarkInProgress_FromScheduled_Succeeds()
    {
        var nomination = CreateTestNomination();
        nomination.MarkScheduled();

        nomination.MarkInProgress();

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.InProgress));
    }

    [Test]
    public void Complete_FromInProgress_Succeeds()
    {
        var nomination = CreateTestNomination();
        nomination.MarkScheduled();
        nomination.MarkInProgress();

        nomination.Complete();

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.Completed));
    }

    [Test]
    public void MarkScheduled_FromInProgress_Throws()
    {
        var nomination = CreateTestNomination();
        nomination.MarkScheduled();
        nomination.MarkInProgress();

        Assert.Throws<InvalidOperationException>(() => nomination.MarkScheduled());
    }

    [Test]
    public void Complete_FromSubmitted_Throws()
    {
        var nomination = CreateTestNomination();

        Assert.Throws<InvalidOperationException>(() => nomination.Complete());
    }

    [Test]
    public void Reject_FromSubmitted_Succeeds()
    {
        var nomination = CreateTestNomination();

        nomination.Reject("Volume exceeds contract limit");

        Assert.That(nomination.Status, Is.EqualTo(NominationStatus.Rejected));
        Assert.That(nomination.RejectionReason, Is.EqualTo("Volume exceeds contract limit"));
    }

    [Test]
    public void Reject_FromCompleted_Throws()
    {
        var nomination = CreateTestNomination();
        nomination.MarkScheduled();
        nomination.MarkInProgress();
        nomination.Complete();

        Assert.Throws<InvalidOperationException>(() => nomination.Reject("Too late"));
    }

    private static Nomination CreateTestNomination()
    {
        var contractRef = new ContractReference(Guid.NewGuid(), "CTR-2025-001");
        var productCode = new ProductCode("C3", "Propane", "bbl");
        var volume = new Volume(1000m, new UnitOfMeasure("bbl", "Barrels", 1.0m));

        return new Nomination
        {
            Id = Guid.NewGuid(),
            NominationNumber = "NOM-2025-000001",
            ContractReference = contractRef,
            ProductCode = productCode,
            NominatedVolume = volume,
            NominationDate = DateTime.Now,
            ScheduledDeliveryDate = DateTime.Now.AddDays(7),
        };
    }
}
