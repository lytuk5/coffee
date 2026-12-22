using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CafeDuaHau.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261222000002_OrderOrigin")]
public class OrderOrigin : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("CreatedByStaff", "Orders", type: "bit", nullable: true);
        // Old anonymous checkouts did not reliably record the actor. Leave them private.
        migrationBuilder.Sql("""
            UPDATE Orders SET CreatedByStaff = CASE WHEN AssistedCustomerId IS NOT NULL THEN 1 ELSE 0 END
            WHERE AssistedCustomerId IS NOT NULL OR CustomerAccountId IS NOT NULL
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn("CreatedByStaff", "Orders");
}
