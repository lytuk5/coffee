using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CafeDuaHau.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261222000004_OrderItemOriginalPrice")]
public class OrderItemOriginalPrice : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<int>("OriginalPrice", "OrderItems", type: "int", nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn("OriginalPrice", "OrderItems");
}
