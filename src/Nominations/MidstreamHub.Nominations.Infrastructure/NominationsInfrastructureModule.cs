namespace MidstreamHub.Nominations.Infrastructure;

using Autofac;
using Microsoft.EntityFrameworkCore;
using MidstreamHub.Nominations.Application.Services;
using MidstreamHub.Nominations.Domain.Repositories;
using MidstreamHub.Nominations.Infrastructure.HttpClients;
using MidstreamHub.Nominations.Infrastructure.Persistence;
using MidstreamHub.Nominations.Infrastructure.Repositories;

public class NominationsInfrastructureModule : Module
{
    private readonly string _connectionString;
    private readonly string _contractsApiBaseUrl;

    public NominationsInfrastructureModule(string connectionString, string contractsApiBaseUrl)
    {
        _connectionString = connectionString;
        _contractsApiBaseUrl = contractsApiBaseUrl;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.Register(c =>
        {
            var optionsBuilder = new DbContextOptionsBuilder<NominationsDbContext>();
            optionsBuilder.UseSqlServer(_connectionString);
            return new NominationsDbContext(optionsBuilder.Options);
        }).AsSelf().InstancePerLifetimeScope();

        builder.RegisterType<NominationRepository>()
            .As<INominationRepository>()
            .InstancePerLifetimeScope();

        builder.Register(c =>
        {
            var httpClient = new HttpClient
            {
                BaseAddress = new Uri(_contractsApiBaseUrl),
            };
            return new ContractsApiClient(httpClient);
        }).As<IContractsApiClient>().InstancePerLifetimeScope();

        builder.RegisterType<Persistence.NominationsDataSeeder>()
            .AsSelf()
            .InstancePerLifetimeScope();
    }
}
