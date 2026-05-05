namespace MidstreamHub.Movements.Tests.Unit.Application;

using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Movements.Application.Commands.DeliverMovement;
using MidstreamHub.Movements.Domain.Entities;
using MidstreamHub.Movements.Domain.Enums;
using MidstreamHub.Movements.Domain.Repositories;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class DeliverMovementCommandHandlerTests
{
    [Test]
    public async Task Handle_ValidCommand_TransitionsToDelivered()
    {
        var movement = CreateInTransitMovement();
        var repo = new FakeMovementRepository(movement);

        var handler = new DeliverMovementCommandHandler(repo);

        var command = new DeliverMovementCommand
        {
            MovementId = movement.Id,
        };

        await handler.Handle(command, CancellationToken.None);

        Assert.That(movement.Status, Is.EqualTo(MovementStatus.Delivered));
        Assert.That(repo.Updated, Is.Not.Null);
    }

    [Test]
    public void Handle_NotFound_ThrowsKeyNotFoundException()
    {
        var repo = new FakeMovementRepository(null);

        var handler = new DeliverMovementCommandHandler(repo);

        var command = new DeliverMovementCommand
        {
            MovementId = Guid.NewGuid(),
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(command, CancellationToken.None).AsTask());
    }

    private static Movement CreateInTransitMovement()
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
}
