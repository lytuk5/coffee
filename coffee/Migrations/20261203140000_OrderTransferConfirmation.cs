using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace do_an_1.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261203140000_OrderTransferConfirmation")]
public class OrderTransferConfirmation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<DateTime>("TransferConfirmedAtUtc", "Orders", nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn("TransferConfirmedAtUtc", "Orders");
}
