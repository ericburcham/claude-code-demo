namespace MidstreamHub.Nominations.Migrations.Migrations;

using FluentMigrator;

[Migration(1)]
public class M0001_CreateNominationsSchema : Migration
{
    public override void Up()
    {
        IfDatabase("SqlServer").Execute.Sql("IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'nominations') EXEC('CREATE SCHEMA nominations')");

        Create.Table("Nominations").InSchema("nominations")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("NominationNumber").AsString(50).NotNullable()
            .WithColumn("ContractId").AsGuid().NotNullable()
            .WithColumn("ContractNumber").AsString(50).NotNullable()
            .WithColumn("ProductCode").AsString(20).NotNullable()
            .WithColumn("ProductName").AsString(100).NotNullable()
            .WithColumn("NominatedVolumeAmount").AsDecimal(18, 4).NotNullable()
            .WithColumn("NominatedVolumeUnitOfMeasure").AsString(20).NotNullable()
            .WithColumn("NominationDate").AsDateTime2().NotNullable()
            .WithColumn("ScheduledDeliveryDate").AsDateTime2().NotNullable()
            .WithColumn("Status").AsString(20).NotNullable()
            .WithColumn("RejectionReason").AsString(500).Nullable()
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_Nominations_NominationNumber")
            .OnTable("Nominations").InSchema("nominations")
            .OnColumn("NominationNumber").Unique();

        Create.Index("IX_Nominations_ContractId")
            .OnTable("Nominations").InSchema("nominations")
            .OnColumn("ContractId");

        Create.Index("IX_Nominations_Status")
            .OnTable("Nominations").InSchema("nominations")
            .OnColumn("Status");
    }

    public override void Down()
    {
        Delete.Table("Nominations").InSchema("nominations");
        IfDatabase("SqlServer").Execute.Sql("DROP SCHEMA IF EXISTS nominations");
    }
}
