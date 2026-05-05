namespace MidstreamHub.Movements.Tests.Unit.Domain;

using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Movements.Domain.Entities;
using MidstreamHub.Movements.Domain.Enums;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class MovementTests
{
    [Test]
    public void Constructor_SetsStatusToScheduled()
    {
        var movement = CreateScheduledMovement();

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.Scheduled));
    }

    [Test]
    public void BeginTransit_FromScheduled_SetsStatusToInTransit()
    {
        var movement = CreateScheduledMovement();

        movement.BeginTransit();

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.InTransit));
    }

    [Test]
    public void BeginTransit_FromInTransit_ThrowsInvalidOperationException()
    {
        var movement = CreateScheduledMovement();
        movement.BeginTransit();

        Assert.Throws<InvalidOperationException>(() => movement.BeginTransit());
    }

    [Test]
    public void Deliver_FromInTransit_SetsStatusToDelivered()
    {
        var movement = CreateScheduledMovement();
        movement.BeginTransit();

        movement.Deliver();

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.Delivered));
    }

    [Test]
    public void Deliver_FromScheduled_ThrowsInvalidOperationException()
    {
        var movement = CreateScheduledMovement();

        Assert.Throws<InvalidOperationException>(() => movement.Deliver());
    }

    [Test]
    public void Confirm_FromDelivered_SetsStatusAndMeasurementData()
    {
        var movement = CreateScheduledMovement();
        movement.BeginTransit();
        movement.Deliver();

        movement.Confirm(950m, 0.5077m, 60.0m);

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.Confirmed));
        Assert.That(movement.ActualVolume, Is.Not.Null);
        Assert.That(movement.ActualVolume!.Amount, Is.EqualTo(950m));
        Assert.That(movement.MeasurementGravity, Is.EqualTo(0.5077m));
        Assert.That(movement.MeasurementTemperature, Is.EqualTo(60.0m));
        Assert.That(movement.ConfirmedDate, Is.Not.Null);
    }

    [Test]
    public void Confirm_FromScheduled_ThrowsInvalidOperationException()
    {
        var movement = CreateScheduledMovement();

        Assert.Throws<InvalidOperationException>(() => movement.Confirm(950m, 0.5077m, 60.0m));
    }

    [Test]
    public void Reject_FromScheduled_SetsStatusAndReason()
    {
        var movement = CreateScheduledMovement();

        movement.Reject("Volume mismatch");

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.Rejected));
        Assert.That(movement.RejectionReason, Is.EqualTo("Volume mismatch"));
    }

    [Test]
    public void Reject_FromInTransit_SetsStatusAndReason()
    {
        var movement = CreateScheduledMovement();
        movement.BeginTransit();

        movement.Reject("Pipeline issue");

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.Rejected));
    }

    [Test]
    public void Reject_FromDelivered_SetsStatusAndReason()
    {
        var movement = CreateScheduledMovement();
        movement.BeginTransit();
        movement.Deliver();

        movement.Reject("Quality issue");

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.Rejected));
    }

    [Test]
    public void Reject_FromConfirmed_ThrowsInvalidOperationException()
    {
        var movement = CreateScheduledMovement();
        movement.BeginTransit();
        movement.Deliver();
        movement.Confirm(950m, 0.5077m, 60.0m);

        Assert.Throws<InvalidOperationException>(() => movement.Reject("Too late"));
    }

    [Test]
    public void Reject_FromRejected_ThrowsInvalidOperationException()
    {
        var movement = CreateScheduledMovement();
        movement.Reject("First rejection");

        Assert.Throws<InvalidOperationException>(() => movement.Reject("Second rejection"));
    }

    private static Movement CreateScheduledMovement()
    {
        var contractRef = new ContractReference(Guid.NewGuid(), "CTR-2025-001");
        var productCode = new ProductCode("C3", "Propane", "bbl");
        var uom = new UnitOfMeasure("bbl", "bbl", 1.0m);
        var volume = new Volume(1000m, uom);

        return new Movement
        {
            Id = Guid.NewGuid(),
            MovementNumber = "MVT-2025-ABC123",
            NominationId = Guid.NewGuid(),
            ContractReference = contractRef,
            ProductCode = productCode,
            ScheduledVolume = volume,
            ScheduledDate = DateTime.Now.AddDays(1),
            ReceiptPoint = "Receipt-A",
            DeliveryPoint = "Delivery-B",
        };
    }
}
