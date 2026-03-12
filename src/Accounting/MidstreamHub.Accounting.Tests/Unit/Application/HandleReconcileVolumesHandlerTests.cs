namespace MidstreamHub.Accounting.Tests.Unit.Application;

using Microsoft.Extensions.Logging.Abstractions;
using MidstreamHub.Accounting.Application.Handlers;
using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Enums;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Contracts.Messages.Events;
using NServiceBus.Testing;
using NSubstitute;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class HandleReconcileVolumesHandlerTests
{
    private IBalancePeriodRepository _repository = null!;
    private HandleReconcileVolumesHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<IBalancePeriodRepository>();
        _handler = new HandleReconcileVolumesHandler(
            _repository,
            NullLogger<HandleReconcileVolumesHandler>.Instance);
    }

    [Test]
    public async Task Handle_WithinThreshold_PublishesVolumesReconciled()
    {
        var context = new TestableMessageHandlerContext();
        var message = new ReconcileVolumes
        {
            MovementId = Guid.NewGuid(),
            NominationId = Guid.NewGuid(),
            PlannedVolume = 1000m,
            ActualVolume = 995m,
            UnitOfMeasure = "bbl",
            PeriodStart = DateTime.UtcNow.AddDays(-1),
            PeriodEnd = DateTime.UtcNow,
        };

        await _handler.Handle(message, context);

        Assert.That(context.PublishedMessages.Length, Is.EqualTo(1));
        var evt = context.PublishedMessages[0].Message as VolumesReconciled;
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(message.NominationId));
        Assert.That(evt.VariancePercent, Is.EqualTo(-0.5m));
        await _repository.Received(1).AddAsync(Arg.Is<BalancePeriod>(bp => bp.Status == BalancePeriodStatus.Reconciled), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_ExceedsThreshold_PublishesVarianceThresholdExceeded()
    {
        var context = new TestableMessageHandlerContext();
        var message = new ReconcileVolumes
        {
            MovementId = Guid.NewGuid(),
            NominationId = Guid.NewGuid(),
            PlannedVolume = 1000m,
            ActualVolume = 900m,
            UnitOfMeasure = "bbl",
            PeriodStart = DateTime.UtcNow.AddDays(-1),
            PeriodEnd = DateTime.UtcNow,
        };

        await _handler.Handle(message, context);

        Assert.That(context.PublishedMessages.Length, Is.EqualTo(1));
        var evt = context.PublishedMessages[0].Message as VarianceThresholdExceeded;
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(message.NominationId));
        Assert.That(evt.ThresholdPercent, Is.EqualTo(2.0m));
        Assert.That(evt.VariancePercent, Is.EqualTo(-10.0m));
        await _repository.Received(1).AddAsync(Arg.Is<BalancePeriod>(bp => bp.Status == BalancePeriodStatus.AdjustmentRequired), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_ZeroPlannedVolume_PublishesVolumesReconciled()
    {
        var context = new TestableMessageHandlerContext();
        var message = new ReconcileVolumes
        {
            MovementId = Guid.NewGuid(),
            NominationId = Guid.NewGuid(),
            PlannedVolume = 0m,
            ActualVolume = 100m,
            UnitOfMeasure = "bbl",
            PeriodStart = DateTime.UtcNow.AddDays(-1),
            PeriodEnd = DateTime.UtcNow,
        };

        await _handler.Handle(message, context);

        Assert.That(context.PublishedMessages.Length, Is.EqualTo(1));
        var evt = context.PublishedMessages[0].Message as VolumesReconciled;
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.VariancePercent, Is.EqualTo(0m));
    }
}
