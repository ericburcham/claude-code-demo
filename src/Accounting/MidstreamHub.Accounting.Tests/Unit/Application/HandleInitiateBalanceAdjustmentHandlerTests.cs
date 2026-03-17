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
public class HandleInitiateBalanceAdjustmentHandlerTests
{
    private IBalancePeriodRepository _repository = null!;
    private HandleInitiateBalanceAdjustmentHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<IBalancePeriodRepository>();
        _handler = new HandleInitiateBalanceAdjustmentHandler(
            _repository,
            NullLogger<HandleInitiateBalanceAdjustmentHandler>.Instance);
    }

    [Test]
    public async Task Handle_ValidAdjustment_AppliesAndPublishesEvent()
    {
        var balancePeriod = new BalancePeriod
        {
            Id = Guid.NewGuid(),
            PeriodStart = DateTime.Now.AddDays(-1),
            PeriodEnd = DateTime.Now,
            NominationId = Guid.NewGuid(),
            MovementId = Guid.NewGuid(),
            PlannedVolumeAmount = 1000m,
            ActualVolumeAmount = 900m,
            UnitOfMeasure = "bbl",
            Variance = -100m,
            VariancePercent = -10.0m,
        };
        balancePeriod.Reconcile(2.0m);

        _repository.GetByIdAsync(balancePeriod.Id, Arg.Any<CancellationToken>())
            .Returns(balancePeriod);

        var context = new TestableMessageHandlerContext();
        var message = new InitiateBalanceAdjustment
        {
            BalancePeriodId = balancePeriod.Id,
            VarianceVolume = -100m,
            UnitOfMeasure = "bbl",
            Reason = "Auto-correction",
        };

        await _handler.Handle(message, context);

        Assert.That(balancePeriod.Status, Is.EqualTo(BalancePeriodStatus.Adjusted));
        Assert.That(balancePeriod.AdjustmentVolumeAmount, Is.EqualTo(-100m));
        Assert.That(context.PublishedMessages.Length, Is.EqualTo(1));
        var evt = context.PublishedMessages[0].Message as BalanceAdjustmentCompleted;
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.NominationId, Is.EqualTo(balancePeriod.NominationId));
        await _repository.Received(1).UpdateAsync(balancePeriod, Arg.Any<CancellationToken>());
    }

    [Test]
    public void Handle_NotFound_ThrowsKeyNotFoundException()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((BalancePeriod?)null);

        var context = new TestableMessageHandlerContext();
        var message = new InitiateBalanceAdjustment
        {
            BalancePeriodId = Guid.NewGuid(),
            VarianceVolume = -100m,
            UnitOfMeasure = "bbl",
            Reason = "Auto-correction",
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => _handler.Handle(message, context));
    }
}
