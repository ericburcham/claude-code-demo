namespace MidstreamHub.Contracts.Tests.Unit.Application;

using MidstreamHub.Contracts.Application.Commands.CreateContract;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Contracts.Domain.Repositories;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class CreateContractCommandHandlerTests
{
    [Test]
    public async Task Handle_ValidCommand_ReturnsNewContractId()
    {
        var counterpartyId = Guid.NewGuid();
        var contractRepo = new FakeContractRepository();
        var counterpartyRepo = new FakeCounterpartyRepository(counterpartyId);
        var productRepo = new FakeProductRepository();

        var handler = new CreateContractCommandHandler(contractRepo, counterpartyRepo, productRepo);

        var command = new CreateContractCommand
        {
            ContractNumber = "CTR-2025-001",
            CounterpartyId = counterpartyId,
            ProductCode = "C3",
            ContractType = "Supply",
            EffectiveDate = new DateTime(2025, 1, 1),
            ExpirationDate = new DateTime(2025, 12, 31),
            MaxVolume = 1000m,
            UnitOfMeasure = "bbl",
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.That(result, Is.Not.EqualTo(Guid.Empty));
        Assert.That(contractRepo.Added, Is.Not.Null);
        Assert.That(contractRepo.Added!.ContractNumber, Is.EqualTo("CTR-2025-001"));
        Assert.That(contractRepo.Added.ProductCode, Is.EqualTo("C3"));
    }

    [Test]
    public void Handle_CounterpartyNotFound_ThrowsKeyNotFoundException()
    {
        var contractRepo = new FakeContractRepository();
        var counterpartyRepo = new FakeCounterpartyRepository(null);
        var productRepo = new FakeProductRepository();

        var handler = new CreateContractCommandHandler(contractRepo, counterpartyRepo, productRepo);

        var command = new CreateContractCommand
        {
            ContractNumber = "CTR-2025-001",
            CounterpartyId = Guid.NewGuid(),
            ProductCode = "C3",
            ContractType = "Supply",
            EffectiveDate = new DateTime(2025, 1, 1),
            ExpirationDate = new DateTime(2025, 12, 31),
            MaxVolume = 1000m,
            UnitOfMeasure = "bbl",
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(command, CancellationToken.None).AsTask());
    }

    [Test]
    public void Handle_ProductNotFound_ThrowsKeyNotFoundException()
    {
        var counterpartyId = Guid.NewGuid();
        var contractRepo = new FakeContractRepository();
        var counterpartyRepo = new FakeCounterpartyRepository(counterpartyId);
        var productRepo = new FakeProductRepository();

        var handler = new CreateContractCommandHandler(contractRepo, counterpartyRepo, productRepo);

        var command = new CreateContractCommand
        {
            ContractNumber = "CTR-2025-002",
            CounterpartyId = counterpartyId,
            ProductCode = "INVALID",
            ContractType = "Supply",
            EffectiveDate = new DateTime(2025, 1, 1),
            ExpirationDate = new DateTime(2025, 12, 31),
            MaxVolume = 1000m,
            UnitOfMeasure = "bbl",
        };

        Assert.ThrowsAsync<KeyNotFoundException>(() => handler.Handle(command, CancellationToken.None).AsTask());
    }

    private class FakeContractRepository : IContractRepository
    {
        public Contract? Added { get; private set; }

        public Task<Contract?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Contract?>(null);

        public Task AddAsync(Contract entity, CancellationToken cancellationToken = default)
        {
            Added = entity;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Contract entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAsync(Contract entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<Contract?> GetByContractNumberAsync(string contractNumber, CancellationToken cancellationToken = default) =>
            Task.FromResult<Contract?>(null);

        public Task<List<Contract>> GetListAsync(ContractStatus? status = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Contract>());
    }

    private class FakeCounterpartyRepository : ICounterpartyRepository
    {
        private readonly Guid? _existingId;

        public FakeCounterpartyRepository(Guid? existingId)
        {
            _existingId = existingId;
        }

        public Task<Counterparty?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (_existingId.HasValue && id == _existingId.Value)
            {
                return Task.FromResult<Counterparty?>(
                    new Counterparty { Id = _existingId.Value, Name = "ACME Corp", ShortCode = "ACME", IsActive = true });
            }

            return Task.FromResult<Counterparty?>(null);
        }

        public Task AddAsync(Counterparty entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateAsync(Counterparty entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAsync(Counterparty entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<List<Counterparty>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Counterparty>());

        public Task<List<Counterparty>> GetAllActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Counterparty>());
    }

    private class FakeProductRepository : IProductRepository
    {
        public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Product?>(null);

        public Task AddAsync(Product entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateAsync(Product entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAsync(Product entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<List<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<Product>());

        public Task<Product?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
        {
            if (code == "C3")
            {
                return Task.FromResult<Product?>(
                    new Product { Id = Guid.NewGuid(), Code = "C3", Name = "Propane", DefaultUnitOfMeasure = "bbl", ApiGravity = 0.5077m });
            }

            return Task.FromResult<Product?>(null);
        }
    }
}
