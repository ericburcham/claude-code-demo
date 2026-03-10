namespace MidstreamHub.Nominations.Api.Modules;

using Autofac;
using MidstreamHub.Nominations.Application;
using MidstreamHub.Nominations.Infrastructure;

public class NominationsModule : Module
{
    private readonly string _connectionString;
    private readonly string _contractsApiBaseUrl;

    public NominationsModule(string connectionString, string contractsApiBaseUrl)
    {
        _connectionString = connectionString;
        _contractsApiBaseUrl = contractsApiBaseUrl;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterModule<NominationsDomainModule>();
        builder.RegisterModule<NominationsApplicationModule>();
        builder.RegisterModule(new NominationsInfrastructureModule(_connectionString, _contractsApiBaseUrl));
    }
}
