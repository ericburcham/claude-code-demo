namespace MidstreamHub.Nominations.Tests.Unit.Application;

using MidstreamHub.Nominations.Application.Commands.CreateNomination;
using MidstreamHub.Nominations.Application.DTOs;
using MidstreamHub.Nominations.Application.Services;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Enums;
using MidstreamHub.Nominations.Domain.Repositories;
using NServiceBus;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class CreateNominationCommandHandlerTests
{
    [Test]
    public async Task Handle_ValidCommand_ReturnsNewNominationId()
    {
        var contractId = Guid.NewGuid();
        var nominationRepo = new FakeNominationRepository();
        var contractsApi = new FakeContractsApiClient(contractId);
        var messageSession = new FakeMessageSession();

        var handler = new CreateNominationCommandHandler(nominationRepo, contractsApi, messageSession);

        var command = new CreateNominationCommand
        {
            ContractId = contractId,
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            ScheduledDeliveryDate = DateTime.Now.AddDays(7),
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.That(result, Is.Not.EqualTo(Guid.Empty));
        Assert.That(nominationRepo.Added, Is.Not.Null);
        Assert.That(nominationRepo.Added!.NominatedVolume.Amount, Is.EqualTo(1000m));
        Assert.That(messageSession.PublishedMessages.Count, Is.EqualTo(1));
    }

    [Test]
    public void Handle_ContractNotFound_ThrowsKeyNotFoundException()
    {
        var nominationRepo = new FakeNominationRepository();
        var contractsApi = new FakeContractsApiClient(null);
        var messageSession = new FakeMessageSession();

        var handler = new CreateNominationCommandHandler(nominationRepo, contractsApi, messageSession);

        var command = new CreateNominationCommand
        {
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            ScheduledDeliveryDate = DateTime.Now.AddDays(7),
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(command, CancellationToken.None).AsTask());
    }

    [Test]
    public void Handle_InactiveContract_ThrowsInvalidOperationException()
    {
        var contractId = Guid.NewGuid();
        var nominationRepo = new FakeNominationRepository();
        var contractsApi = new FakeContractsApiClient(contractId, status: "Draft");
        var messageSession = new FakeMessageSession();

        var handler = new CreateNominationCommandHandler(nominationRepo, contractsApi, messageSession);

        var command = new CreateNominationCommand
        {
            ContractId = contractId,
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            ScheduledDeliveryDate = DateTime.Now.AddDays(7),
        };

        Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(command, CancellationToken.None).AsTask());
    }

    [Test]
    public void Handle_VolumeExceedsMax_ThrowsInvalidOperationException()
    {
        var contractId = Guid.NewGuid();
        var nominationRepo = new FakeNominationRepository();
        var contractsApi = new FakeContractsApiClient(contractId, maxVolume: 500m);
        var messageSession = new FakeMessageSession();

        var handler = new CreateNominationCommandHandler(nominationRepo, contractsApi, messageSession);

        var command = new CreateNominationCommand
        {
            ContractId = contractId,
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            ScheduledDeliveryDate = DateTime.Now.AddDays(7),
        };

        Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(command, CancellationToken.None).AsTask());
    }

    private class FakeNominationRepository : INominationRepository
    {
        public Nomination? Added { get; private set; }

        public Task<Nomination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Nomination?>(null);

        public Task AddAsync(Nomination entity, CancellationToken cancellationToken = default)
        {
            Added = entity;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Nomination entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAsync(Nomination entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<Nomination?> GetByNominationNumberAsync(string nominationNumber, CancellationToken cancellationToken = default) =>
            Task.FromResult<Nomination?>(null);

        public Task<List<Nomination>> GetListAsync(NominationStatus? status = null, Guid? contractId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Nomination>());
    }

    private class FakeContractsApiClient : IContractsApiClient
    {
        private readonly Guid? _existingContractId;
        private readonly string _status;
        private readonly decimal _maxVolume;

        public FakeContractsApiClient(Guid? existingContractId, string status = "Active", decimal maxVolume = 50000m)
        {
            _existingContractId = existingContractId;
            _status = status;
            _maxVolume = maxVolume;
        }

        public Task<ContractInfoDto?> GetContractByIdAsync(Guid contractId, CancellationToken cancellationToken = default)
        {
            if (_existingContractId.HasValue && contractId == _existingContractId.Value)
            {
                return Task.FromResult<ContractInfoDto?>(new ContractInfoDto
                {
                    Id = _existingContractId.Value,
                    ContractNumber = "CTR-2025-001",
                    ProductCode = "C3",
                    ProductName = "Propane",
                    Status = _status,
                    MaxVolumeAmount = _maxVolume,
                    MaxVolumeUnitOfMeasure = "bbl",
                });
            }

            return Task.FromResult<ContractInfoDto?>(null);
        }
    }

    private class FakeMessageSession : IMessageSession
    {
        public List<object> PublishedMessages { get; } = new();

        public Task Send(object message, SendOptions options, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task Send<T>(Action<T> messageConstructor, SendOptions options, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task Publish(object message, PublishOptions options, CancellationToken cancellationToken = default)
        {
            PublishedMessages.Add(message);
            return Task.CompletedTask;
        }

        public Task Publish<T>(Action<T> messageConstructor, PublishOptions options, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task Subscribe(Type eventType, SubscribeOptions options, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task Unsubscribe(Type eventType, UnsubscribeOptions options, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
