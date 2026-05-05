namespace MidstreamHub.Movements.Tests.Unit.Application;

using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Movements.Application.Commands.BeginTransit;
using MidstreamHub.Movements.Domain.Entities;
using MidstreamHub.Movements.Domain.Enums;
using MidstreamHub.Movements.Domain.Repositories;
using NServiceBus.Testing;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class BeginTransitCommandHandlerTests
{
    [Test]
    public async Task Handle_ValidCommand_TransitionsToInTransitAndPublishesEvent()
    {
        var movement = CreateScheduledMovement();
        var repo = new FakeMovementRepository(movement);
        var messageSession = new TestableMessageSession();

        var handler = new BeginTransitCommandHandler(repo, messageSession);

        var command = new BeginTransitCommand
        {
            MovementId = movement.Id,
        };

        await handler.Handle(command, CancellationToken.None);

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.InTransit));
        Assert.That(repo.Updated, Is.Not.Null);
        Assert.That(messageSession.PublishedMessages, Has.Length.EqualTo(1));

        var evt = messageSession.PublishedMessages[0].Message as MovementInTransit;
        Assert.That(evt, Is.Not.Null);
        Assert.That(evt!.MovementId, Is.EqualTo(movement.Id));
        Assert.That(evt.NominationId, Is.EqualTo(movement.NominationId));
    }

    [Test]
    public void Handle_NotFound_ThrowsKeyNotFoundException()
    {
        var repo = new FakeMovementRepository(null);
        var messageSession = new TestableMessageSession();

        var handler = new BeginTransitCommandHandler(repo, messageSession);

        var command = new BeginTransitCommand
        {
            MovementId = Guid.NewGuid(),
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(command, CancellationToken.None).AsTask());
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
}
