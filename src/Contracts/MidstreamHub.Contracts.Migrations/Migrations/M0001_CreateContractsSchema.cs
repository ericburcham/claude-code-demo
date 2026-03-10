namespace MidstreamHub.Contracts.Migrations.Migrations;

using FluentMigrator;

[Migration(1)]
public class M0001_CreateContractsSchema : Migration
{
    public override void Up()
    {
        IfDatabase("SqlServer").Execute.Sql("IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'contracts') EXEC('CREATE SCHEMA contracts')");

        Create.Table("Counterparties").InSchema("contracts")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("Name").AsString(200).NotNullable()
            .WithColumn("ShortCode").AsString(20).NotNullable()
            .WithColumn("IsActive").AsBoolean().NotNullable().WithDefaultValue(true)
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_Counterparties_ShortCode")
            .OnTable("Counterparties").InSchema("contracts")
            .OnColumn("ShortCode").Unique();

        Create.Table("Products").InSchema("contracts")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("Code").AsString(20).NotNullable()
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("DefaultUnitOfMeasure").AsString(20).NotNullable()
            .WithColumn("ApiGravity").AsDecimal(18, 4).NotNullable()
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_Products_Code")
            .OnTable("Products").InSchema("contracts")
            .OnColumn("Code").Unique();

        Create.Table("Contracts").InSchema("contracts")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("ContractNumber").AsString(50).NotNullable()
            .WithColumn("CounterpartyId").AsGuid().NotNullable()
            .WithColumn("ProductCode").AsString(20).NotNullable()
            .WithColumn("ContractType").AsString(20).NotNullable()
            .WithColumn("EffectiveDate").AsDateTime2().NotNullable()
            .WithColumn("ExpirationDate").AsDateTime2().NotNullable()
            .WithColumn("MaxVolumeAmount").AsDecimal(18, 4).NotNullable()
            .WithColumn("MaxVolumeUnitOfMeasure").AsString(20).NotNullable()
            .WithColumn("Status").AsString(20).NotNullable()
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_Contracts_ContractNumber")
            .OnTable("Contracts").InSchema("contracts")
            .OnColumn("ContractNumber").Unique();

        Create.ForeignKey("FK_Contracts_Counterparties")
            .FromTable("Contracts").InSchema("contracts").ForeignColumn("CounterpartyId")
            .ToTable("Counterparties").InSchema("contracts").PrimaryColumn("Id");
    }

    public override void Down()
    {
        Delete.Table("Contracts").InSchema("contracts");
        Delete.Table("Products").InSchema("contracts");
        Delete.Table("Counterparties").InSchema("contracts");
        IfDatabase("SqlServer").Execute.Sql("DROP SCHEMA IF EXISTS contracts");
    }
}
