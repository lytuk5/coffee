using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace do_an_1.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261214120000_AssistedPoints")]
public sealed class AssistedPoints : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>("AssistedCustomerId", "Orders", nullable: true);
        migrationBuilder.CreateIndex("IX_Orders_AssistedCustomerId", "Orders", "AssistedCustomerId");
        migrationBuilder.AddForeignKey("FK_Orders_CustomerAccounts_AssistedCustomerId",
            "Orders", "AssistedCustomerId", "CustomerAccounts", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_Orders_CustomerAccounts_AssistedCustomerId", "Orders");
        migrationBuilder.DropIndex("IX_Orders_AssistedCustomerId", "Orders");
        migrationBuilder.DropColumn("AssistedCustomerId", "Orders");
    }
}
