namespace MidstreamHub.NServiceBus.Migrations.Migrations;

using FluentMigrator;

[Migration(1)]
public class M0001_CreateNsbSchema : Migration
{
    public override void Up()
    {
        IfDatabase("SqlServer").Execute.Sql(
            "IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'nsb') EXEC('CREATE SCHEMA nsb')");

        IfDatabase("SqlServer").Execute.Sql(@"
            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[nsb].[MidstreamHub_Nominations_NominationFulfillmentSaga]') AND type in (N'U'))
            BEGIN
                CREATE TABLE [nsb].[MidstreamHub_Nominations_NominationFulfillmentSaga] (
                    Id uniqueidentifier NOT NULL PRIMARY KEY,
                    Metadata nvarchar(max) NOT NULL,
                    Data nvarchar(max) NOT NULL,
                    PersistenceVersion varchar(23) NOT NULL,
                    SagaTypeVersion varchar(23) NOT NULL,
                    Concurrency int NOT NULL,
                    Correlation_NominationId uniqueidentifier
                );
            END");

        IfDatabase("SqlServer").Execute.Sql(@"
            IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_MidstreamHub_Nominations_NominationFulfillmentSaga_Correlation_NominationId')
            BEGIN
                CREATE UNIQUE INDEX IX_MidstreamHub_Nominations_NominationFulfillmentSaga_Correlation_NominationId
                ON [nsb].[MidstreamHub_Nominations_NominationFulfillmentSaga] (Correlation_NominationId)
                WHERE Correlation_NominationId IS NOT NULL;
            END");
    }

    public override void Down()
    {
        IfDatabase("SqlServer").Execute.Sql(
            "DROP TABLE IF EXISTS [nsb].[MidstreamHub_Nominations_NominationFulfillmentSaga]");
        IfDatabase("SqlServer").Execute.Sql(
            "DROP SCHEMA IF EXISTS nsb");
    }
}
