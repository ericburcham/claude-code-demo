namespace MidstreamHub.Accounting.Api.Modules;

using Autofac;
using MidstreamHub.Accounting.Application;
using MidstreamHub.Accounting.Infrastructure;

public class AccountingModule : Module
{
    private readonly string _connectionString;
    private readonly string _nominationsApiBaseUrl;

    public AccountingModule(string connectionString, string nominationsApiBaseUrl)
    {
        _connectionString = connectionString;
        _nominationsApiBaseUrl = nominationsApiBaseUrl;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterModule<AccountingDomainModule>();
        builder.RegisterModule<AccountingApplicationModule>();
        builder.RegisterModule(new AccountingInfrastructureModule(_connectionString, _nominationsApiBaseUrl));
    }
}
