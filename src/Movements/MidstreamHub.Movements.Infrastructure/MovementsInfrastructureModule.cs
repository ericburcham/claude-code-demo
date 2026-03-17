namespace MidstreamHub.Movements.Infrastructure;

using Autofac;
using Microsoft.EntityFrameworkCore;
using MidstreamHub.Movements.Application.Services;
using MidstreamHub.Movements.Domain.Repositories;
using MidstreamHub.Movements.Infrastructure.HttpClients;
using MidstreamHub.Movements.Infrastructure.Persistence;
using MidstreamHub.Movements.Infrastructure.Repositories;

public class MovementsInfrastructureModule : Module
{
    private readonly string _connectionString;
    private readonly string _contractsApiBaseUrl;

    public MovementsInfrastructureModule(string connectionString, string contractsApiBaseUrl)
    {
        _connectionString = connectionString;
        _contractsApiBaseUrl = contractsApiBaseUrl;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.Register(c =>
        {
            var optionsBuilder = new DbContextOptionsBuilder<MovementsDbContext>();
            optionsBuilder.UseSqlServer(_connectionString);
            return new MovementsDbContext(optionsBuilder.Options);
        }).AsSelf().InstancePerLifetimeScope();

        builder.RegisterType<MovementRepository>()
            .As<IMovementRepository>()
            .InstancePerLifetimeScope();

        builder.Register(c =>
        {
            var httpClient = new HttpClient
            {
                BaseAddress = new Uri(_contractsApiBaseUrl),
            };
            return new ContractsApiClient(httpClient);
        }).As<IContractsApiClient>().InstancePerLifetimeScope();

        builder.RegisterType<Persistence.MovementsDataSeeder>()
            .AsSelf()
            .InstancePerLifetimeScope();
    }
}
