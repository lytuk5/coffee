using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CafeDuaHau.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261222000003_FreeShippingDiscount")]
public class FreeShippingDiscount : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<int>("FreeShippingDiscount", "Orders", type: "int", nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn("FreeShippingDiscount", "Orders");
}
