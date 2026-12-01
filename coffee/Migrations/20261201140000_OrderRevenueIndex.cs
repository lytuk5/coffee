using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace do_an_1.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261201140000_OrderRevenueIndex")]
public class OrderRevenueIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.CreateIndex(
            name: "IX_Orders_Revenue",
            table: "Orders",
            columns: new[] { "DeliveredAtUtc", "UpdatedAt" },
            filter: "[Status] = 2")
            .Annotation("SqlServer:Include", new[] { "TotalAmount" });

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropIndex("IX_Orders_Revenue", "Orders");
}
