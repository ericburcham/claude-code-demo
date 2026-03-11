namespace MidstreamHub.Contracts.Migrations.Runner;

using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.Options;

public class ContractsVersionTableMetaData : DefaultVersionTableMetaData
{
    public ContractsVersionTableMetaData(IConventionSet conventionSet, IOptions<RunnerOptions> runnerOptions)
        : base(conventionSet, runnerOptions)
    {
    }

    public override string SchemaName => "contracts";
}
