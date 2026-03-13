namespace MidstreamHub.Accounting.Migrations.Runner;

using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.Options;

public class AccountingVersionTableMetaData : DefaultVersionTableMetaData
{
    public AccountingVersionTableMetaData(IConventionSet conventionSet, IOptions<RunnerOptions> runnerOptions)
        : base(conventionSet, runnerOptions)
    {
    }

    public override string SchemaName => "accounting";
}
