using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CafeDuaHau.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261223000003_RegistrationBonusPoints")]
public sealed class RegistrationBonusPoints : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>("RegistrationBonusPoints", "LoyaltySettings", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>("RegistrationBonusPoints", "CustomerAccounts", nullable: false, defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("RegistrationBonusPoints", "CustomerAccounts");
        migrationBuilder.DropColumn("RegistrationBonusPoints", "LoyaltySettings");
    }
}
