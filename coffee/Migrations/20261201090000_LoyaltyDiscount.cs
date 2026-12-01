using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace do_an_1.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261201090000_LoyaltyDiscount")]
public class LoyaltyDiscount : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>("LoyaltyDiscountPercent", "Orders", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>("LoyaltyDiscountAmount", "Orders", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<long>("LoyaltyOrdersUsed", "Orders", nullable: false, defaultValue: 0L);

        migrationBuilder.CreateTable(
            name: "LoyaltySettings",
            columns: table => new
            {
                Id = table.Column<int>(nullable: false),
                RequiredOrders = table.Column<int>(nullable: false),
                DiscountPercent = table.Column<int>(nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_LoyaltySettings", rule => rule.Id));
        migrationBuilder.InsertData("LoyaltySettings",
            new[] { "Id", "RequiredOrders", "DiscountPercent" },
            new[] { "int", "int", "int" },
            new object[] { 1, 5, 0 });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("LoyaltySettings");
        migrationBuilder.DropColumn("LoyaltyDiscountPercent", "Orders");
        migrationBuilder.DropColumn("LoyaltyDiscountAmount", "Orders");
        migrationBuilder.DropColumn("LoyaltyOrdersUsed", "Orders");
    }
}
