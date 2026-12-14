using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace do_an_1.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261213120000_AutomaticBankTransfer")]
public class AutomaticBankTransfer : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>("BankTransferAccountNumber", "Orders", nullable: true);
        migrationBuilder.AddColumn<long>("BankTransferTransactionId", "Orders", nullable: true);
        migrationBuilder.CreateIndex("IX_Orders_BankTransferTransactionId", "Orders", "BankTransferTransactionId",
            unique: true, filter: "[BankTransferTransactionId] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_Orders_BankTransferTransactionId", "Orders");
        migrationBuilder.DropColumn("BankTransferTransactionId", "Orders");
        migrationBuilder.DropColumn("BankTransferAccountNumber", "Orders");
    }
}
