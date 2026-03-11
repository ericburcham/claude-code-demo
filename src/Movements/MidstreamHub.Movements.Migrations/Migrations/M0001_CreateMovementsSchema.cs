namespace MidstreamHub.Movements.Migrations.Migrations;

using FluentMigrator;

[Migration(1)]
public class M0001_CreateMovementsSchema : Migration
{
    public override void Up()
    {
        IfDatabase("SqlServer").Execute.Sql("IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'movements') EXEC('CREATE SCHEMA movements')");

        Create.Table("Movements").InSchema("movements")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("MovementNumber").AsString(50).NotNullable()
            .WithColumn("NominationId").AsGuid().NotNullable()
            .WithColumn("ContractId").AsGuid().NotNullable()
            .WithColumn("ContractNumber").AsString(50).NotNullable()
            .WithColumn("ProductCode").AsString(20).NotNullable()
            .WithColumn("ProductName").AsString(100).NotNullable()
            .WithColumn("ScheduledVolumeAmount").AsDecimal(18, 4).NotNullable()
            .WithColumn("ScheduledVolumeUnitOfMeasure").AsString(20).NotNullable()
            .WithColumn("ActualVolumeAmount").AsDecimal(18, 4).Nullable()
            .WithColumn("ActualVolumeUnitOfMeasure").AsString(20).Nullable()
            .WithColumn("ScheduledDate").AsDateTime2().NotNullable()
            .WithColumn("ConfirmedDate").AsDateTime2().Nullable()
            .WithColumn("MeasurementGravity").AsDecimal(18, 4).Nullable()
            .WithColumn("MeasurementTemperature").AsDecimal(18, 4).Nullable()
            .WithColumn("ReceiptPoint").AsString(100).NotNullable()
            .WithColumn("DeliveryPoint").AsString(100).NotNullable()
            .WithColumn("Status").AsString(20).NotNullable()
            .WithColumn("RejectionReason").AsString(500).Nullable()
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_Movements_MovementNumber")
            .OnTable("Movements").InSchema("movements")
            .OnColumn("MovementNumber").Unique();

        Create.Index("IX_Movements_NominationId")
            .OnTable("Movements").InSchema("movements")
            .OnColumn("NominationId");

        Create.Index("IX_Movements_Status")
            .OnTable("Movements").InSchema("movements")
            .OnColumn("Status");
    }

    public override void Down()
    {
        Delete.Table("Movements").InSchema("movements");
        IfDatabase("SqlServer").Execute.Sql("DROP SCHEMA IF EXISTS movements");
    }
}
