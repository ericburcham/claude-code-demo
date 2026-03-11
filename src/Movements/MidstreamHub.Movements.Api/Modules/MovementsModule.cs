namespace MidstreamHub.Movements.Api.Modules;

using Autofac;
using MidstreamHub.Movements.Application;
using MidstreamHub.Movements.Infrastructure;

public class MovementsModule : Module
{
    private readonly string _connectionString;
    private readonly string _contractsApiBaseUrl;

    public MovementsModule(string connectionString, string contractsApiBaseUrl)
    {
        _connectionString = connectionString;
        _contractsApiBaseUrl = contractsApiBaseUrl;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterModule<MovementsDomainModule>();
        builder.RegisterModule<MovementsApplicationModule>();
        builder.RegisterModule(new MovementsInfrastructureModule(_connectionString, _contractsApiBaseUrl));
    }
}
