namespace MidstreamHub.Movements.Migrations.Runner;

using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.Options;

public class MovementsVersionTableMetaData : DefaultVersionTableMetaData
{
    public MovementsVersionTableMetaData(IConventionSet conventionSet, IOptions<RunnerOptions> runnerOptions)
        : base(conventionSet, runnerOptions)
    {
    }

    public override string SchemaName => "movements";
}
