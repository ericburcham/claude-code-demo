namespace MidstreamHub.Nominations.Migrations.Runner;

using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.Options;

public class NominationsVersionTableMetaData : DefaultVersionTableMetaData
{
    public NominationsVersionTableMetaData(IConventionSet conventionSet, IOptions<RunnerOptions> runnerOptions)
        : base(conventionSet, runnerOptions)
    {
    }

    public override string SchemaName => "nominations";
}
