namespace MidstreamHub.Contracts.Api.Modules;

using Autofac;
using MidstreamHub.Contracts.Application;
using MidstreamHub.Contracts.Infrastructure;

public class ContractsModule : Module
{
    private readonly string _connectionString;

    public ContractsModule(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterModule<ContractsDomainModule>();
        builder.RegisterModule<ContractsApplicationModule>();
        builder.RegisterModule(new ContractsInfrastructureModule(_connectionString));
    }
}
