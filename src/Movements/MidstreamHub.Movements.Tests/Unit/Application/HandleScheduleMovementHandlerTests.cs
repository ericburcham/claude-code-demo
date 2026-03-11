namespace MidstreamHub.Movements.Tests.Unit.Application;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Commands;
using MidstreamHub.Movements.Application.DTOs;
using MidstreamHub.Movements.Application.Handlers;
using MidstreamHub.Movements.Application.Services;
using MidstreamHub.Movements.Domain.Entities;
using MidstreamHub.Movements.Domain.Enums;
using MidstreamHub.Movements.Domain.Repositories;
using NServiceBus.Testing;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class HandleScheduleMovementHandlerTests
{
    [Test]
    public async Task Handle_ValidCommand_CreatesMovementAndPublishesEvent()
    {
        var contractId = Guid.NewGuid();
        var nominationId = Guid.NewGuid();

        var repo = new FakeMovementRepository();
        var contractsApi = new FakeContractsApiClient(contractId);
        var logger = new FakeLogger();

        var handler = new HandleScheduleMovementHandler(repo, contractsApi, logger);

        var context = new TestableMessageHandlerContext();

        var message = new ScheduleMovement
        {
            NominationId = nominationId,
            ContractId = contractId,
            ProductCode = "C3",
            ScheduledVolume = 1000m,
            UnitOfMeasure = "bbl",
            ScheduledDate = DateTime.UtcNow.AddDays(1),
        };

        await handler.Handle(message, context);

        Assert.That(repo.Added, Is.Not.Null);
        Assert.That(repo.Added!.NominationId, Is.EqualTo(nominationId));
        Assert.That(repo.Added.MovementNumber, Does.StartWith("MVT-"));
        Assert.That(repo.Added.Status, Is.EqualTo(MovementStatus.Scheduled));
        Assert.That(context.PublishedMessages.Length, Is.EqualTo(1));
    }

    [Test]
    public void Handle_ContractNotFound_ThrowsKeyNotFoundException()
    {
        var repo = new FakeMovementRepository();
        var contractsApi = new FakeContractsApiClient(null);
        var logger = new FakeLogger();

        var handler = new HandleScheduleMovementHandler(repo, contractsApi, logger);

        var context = new TestableMessageHandlerContext();

        var message = new ScheduleMovement
        {
            NominationId = Guid.NewGuid(),
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            ScheduledVolume = 1000m,
            UnitOfMeasure = "bbl",
            ScheduledDate = DateTime.UtcNow.AddDays(1),
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(message, context));
    }

    private class FakeMovementRepository : IMovementRepository
    {
        public Movement? Added { get; private set; }

        public Task<Movement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Movement?>(null);

        public Task AddAsync(Movement entity, CancellationToken cancellationToken = default)
        {
            Added = entity;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Movement entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAsync(Movement entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<Movement?> GetByMovementNumberAsync(string movementNumber, CancellationToken cancellationToken = default) =>
            Task.FromResult<Movement?>(null);

        public Task<List<Movement>> GetListAsync(MovementStatus? status = null, Guid? nominationId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Movement>());
    }

    private class FakeContractsApiClient : IContractsApiClient
    {
        private readonly Guid? _existingId;

        public FakeContractsApiClient(Guid? existingId)
        {
            _existingId = existingId;
        }

        public Task<ContractInfoDto?> GetContractByIdAsync(Guid contractId, CancellationToken cancellationToken = default)
        {
            if (_existingId.HasValue && contractId == _existingId.Value)
            {
                return Task.FromResult<ContractInfoDto?>(new ContractInfoDto
                {
                    Id = _existingId.Value,
                    ContractNumber = "CTR-2025-001",
                    ProductCode = "C3",
                    ProductName = "Propane",
                    Status = "Active",
                });
            }

            return Task.FromResult<ContractInfoDto?>(null);
        }
    }

    private class FakeLogger : ILogger<HandleScheduleMovementHandler>
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => false;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
        }
    }
}
