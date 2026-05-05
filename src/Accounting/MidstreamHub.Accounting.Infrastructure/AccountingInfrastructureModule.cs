namespace MidstreamHub.Accounting.Infrastructure;

using Autofac;
using Microsoft.EntityFrameworkCore;
using MidstreamHub.Accounting.Application.Services;
using MidstreamHub.Accounting.Domain.Repositories;
using MidstreamHub.Accounting.Infrastructure.HttpClients;
using MidstreamHub.Accounting.Infrastructure.Persistence;
using MidstreamHub.Accounting.Infrastructure.Repositories;

public class AccountingInfrastructureModule : Module
{
    private readonly string _connectionString;
    private readonly string _nominationsApiBaseUrl;

    public AccountingInfrastructureModule(string connectionString, string nominationsApiBaseUrl)
    {
        _connectionString = connectionString;
        _nominationsApiBaseUrl = nominationsApiBaseUrl;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.Register(c =>
        {
            var optionsBuilder = new DbContextOptionsBuilder<AccountingDbContext>();
            optionsBuilder.UseSqlServer(_connectionString);
            return new AccountingDbContext(optionsBuilder.Options);
        }).AsSelf().InstancePerLifetimeScope();

        builder.RegisterType<BalancePeriodRepository>()
            .As<IBalancePeriodRepository>()
            .InstancePerLifetimeScope();

        builder.Register(c =>
        {
            var httpClient = new HttpClient
            {
                BaseAddress = new Uri(_nominationsApiBaseUrl),
            };
            return new NominationsApiClient(httpClient);
        }).As<INominationsApiClient>().InstancePerLifetimeScope();

        builder.RegisterType<Persistence.AccountingDataSeeder>()
            .AsSelf()
            .InstancePerLifetimeScope();
    }
}
