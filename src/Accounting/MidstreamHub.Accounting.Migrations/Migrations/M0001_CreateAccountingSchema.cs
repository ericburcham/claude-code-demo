namespace MidstreamHub.Accounting.Migrations.Migrations;

using FluentMigrator;

[Migration(1)]
public class M0001_CreateAccountingSchema : Migration
{
    public override void Up()
    {
        IfDatabase("SqlServer").Execute.Sql("IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'accounting') EXEC('CREATE SCHEMA accounting')");
    }

    public override void Down()
    {
        IfDatabase("SqlServer").Execute.Sql("DROP SCHEMA IF EXISTS accounting");
    }
}
