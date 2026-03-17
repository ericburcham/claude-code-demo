namespace MidstreamHub.Movements.Tests.Unit.Application;

using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Movements.Application.Commands.ConfirmMovement;
using MidstreamHub.Movements.Domain.Entities;
using MidstreamHub.Movements.Domain.Enums;
using MidstreamHub.Movements.Domain.Repositories;
using NServiceBus;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class ConfirmMovementCommandHandlerTests
{
    [Test]
    public async Task Handle_ValidCommand_ConfirmsMovement()
    {
        var movement = CreateDeliveredMovement();
        var repo = new FakeMovementRepository(movement);
        var messageSession = new FakeMessageSession();

        var handler = new ConfirmMovementCommandHandler(repo, messageSession);

        var command = new ConfirmMovementCommand
        {
            MovementId = movement.Id,
            ActualVolume = 950m,
            MeasurementGravity = 0.5077m,
            MeasurementTemperature = 60.0m,
        };

        await handler.Handle(command, CancellationToken.None);

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.Confirmed));
        Assert.That(movement.ActualVolume, Is.Not.Null);
        Assert.That(movement.ActualVolume!.Amount, Is.EqualTo(950m));
        Assert.That(repo.Updated, Is.Not.Null);
        Assert.That(messageSession.Published, Is.Not.Null);
    }

    [Test]
    public void Handle_MovementNotFound_ThrowsKeyNotFoundException()
    {
        var repo = new FakeMovementRepository(null);
        var messageSession = new FakeMessageSession();

        var handler = new ConfirmMovementCommandHandler(repo, messageSession);

        var command = new ConfirmMovementCommand
        {
            MovementId = Guid.NewGuid(),
            ActualVolume = 950m,
            MeasurementGravity = 0.5077m,
            MeasurementTemperature = 60.0m,
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(command, CancellationToken.None).AsTask());
    }

    private static Movement CreateDeliveredMovement()
    {
        var contractRef = new ContractReference(Guid.NewGuid(), "CTR-2025-001");
        var productCode = new ProductCode("C3", "Propane", "bbl");
        var uom = new UnitOfMeasure("bbl", "bbl", 1.0m);
        var volume = new Volume(1000m, uom);

        var movement = new Movement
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

        movement.BeginTransit();
        movement.Deliver();
        return movement;
    }

    private class FakeMovementRepository : IMovementRepository
    {
        private readonly Movement? _existing;

        public FakeMovementRepository(Movement? existing)
        {
            _existing = existing;
        }

        public Movement? Updated { get; private set; }

        public Task<Movement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (_existing is not null && id == _existing.Id)
            {
                return Task.FromResult<Movement?>(_existing);
            }

            return Task.FromResult<Movement?>(null);
        }

        public Task AddAsync(Movement entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateAsync(Movement entity, CancellationToken cancellationToken = default)
        {
            Updated = entity;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Movement entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<Movement?> GetByMovementNumberAsync(string movementNumber, CancellationToken cancellationToken = default) =>
            Task.FromResult<Movement?>(null);

        public Task<List<Movement>> GetListAsync(MovementStatus? status = null, Guid? nominationId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Movement>());
    }

    private class FakeMessageSession : IMessageSession
    {
        public object? Published { get; private set; }

        public Task Publish(object message, PublishOptions options, CancellationToken cancellationToken = default)
        {
            Published = message;
            return Task.CompletedTask;
        }

        public Task Publish<T>(Action<T> messageConstructor, PublishOptions publishOptions, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task Send(object message, SendOptions options, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task Send<T>(Action<T> messageConstructor, SendOptions options, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task Subscribe(Type eventType, SubscribeOptions options, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task Unsubscribe(Type eventType, UnsubscribeOptions options, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
