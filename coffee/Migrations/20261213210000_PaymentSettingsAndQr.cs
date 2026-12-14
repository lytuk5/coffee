using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace do_an_1.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261213210000_PaymentSettingsAndQr")]
public sealed class PaymentSettingsAndQr : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PaymentSettings",
            columns: table => new
            {
                Id = table.Column<int>(nullable: false),
                BankName = table.Column<string>(maxLength: 80, nullable: false),
                BankCode = table.Column<string>(maxLength: 20, nullable: false),
                AccountNumber = table.Column<string>(maxLength: 19, nullable: false),
                AccountName = table.Column<string>(maxLength: 80, nullable: false),
                ReferenceImage = table.Column<byte[]>(nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_PaymentSettings", entry => entry.Id));
        migrationBuilder.InsertData("PaymentSettings",
            new[] { "Id", "BankName", "BankCode", "AccountNumber", "AccountName" },
            new[] { "int", "nvarchar(80)", "nvarchar(20)", "nvarchar(19)", "nvarchar(80)" },
            new object[] { 1, "", "", "", "" });

        migrationBuilder.AddColumn<string>("BankTransferBankCode", "Orders", maxLength: 20, nullable: true);
        migrationBuilder.AddColumn<bool>("BankTransferDemo", "Orders", nullable: false, defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("BankTransferDemo", "Orders");
        migrationBuilder.DropColumn("BankTransferBankCode", "Orders");
        migrationBuilder.DropTable("PaymentSettings");
    }
}
