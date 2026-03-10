namespace MidstreamHub.Contracts.Infrastructure;

using Autofac;
using Microsoft.EntityFrameworkCore;
using MidstreamHub.Contracts.Domain.Repositories;
using MidstreamHub.Contracts.Infrastructure.Persistence;
using MidstreamHub.Contracts.Infrastructure.Repositories;

public class ContractsInfrastructureModule : Module
{
    private readonly string _connectionString;

    public ContractsInfrastructureModule(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.Register(c =>
        {
            var optionsBuilder = new DbContextOptionsBuilder<ContractsDbContext>();
            optionsBuilder.UseSqlServer(_connectionString);
            return new ContractsDbContext(optionsBuilder.Options);
        }).AsSelf().InstancePerLifetimeScope();

        builder.RegisterType<ContractRepository>()
            .As<IContractRepository>()
            .InstancePerLifetimeScope();

        builder.RegisterType<CounterpartyRepository>()
            .As<ICounterpartyRepository>()
            .InstancePerLifetimeScope();

        builder.RegisterType<ProductRepository>()
            .As<IProductRepository>()
            .InstancePerLifetimeScope();

        builder.RegisterType<Persistence.ContractsDataSeeder>()
            .AsSelf()
            .InstancePerLifetimeScope();
    }
}
