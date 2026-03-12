namespace MidstreamHub.Accounting.Migrations.Migrations;

using FluentMigrator;

[Migration(2)]
public class M0002_CreateBalancePeriodsTable : Migration
{
    public override void Up()
    {
        Create.Table("BalancePeriods").InSchema("accounting")
            .WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
            .WithColumn("PeriodStart").AsDateTime2().NotNullable()
            .WithColumn("PeriodEnd").AsDateTime2().NotNullable()
            .WithColumn("NominationId").AsGuid().NotNullable()
            .WithColumn("MovementId").AsGuid().NotNullable()
            .WithColumn("PlannedVolumeAmount").AsDecimal(18, 4).NotNullable()
            .WithColumn("ActualVolumeAmount").AsDecimal(18, 4).NotNullable()
            .WithColumn("UnitOfMeasure").AsString(20).NotNullable()
            .WithColumn("Variance").AsDecimal(18, 4).NotNullable()
            .WithColumn("VariancePercent").AsDecimal(18, 4).NotNullable()
            .WithColumn("Status").AsString(30).NotNullable()
            .WithColumn("AdjustmentVolumeAmount").AsDecimal(18, 4).Nullable()
            .WithColumn("AdjustmentReason").AsString(500).Nullable()
            .WithColumn("CreatedAt").AsDateTime2().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime2().NotNullable();

        Create.Index("IX_BalancePeriods_NominationId")
            .OnTable("BalancePeriods").InSchema("accounting")
            .OnColumn("NominationId");

        Create.Index("IX_BalancePeriods_MovementId")
            .OnTable("BalancePeriods").InSchema("accounting")
            .OnColumn("MovementId");
    }

    public override void Down()
    {
        Delete.Table("BalancePeriods").InSchema("accounting");
    }
}
