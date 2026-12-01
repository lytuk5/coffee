using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace do_an_1.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261201120000_MenuItemPause")]
public class MenuItemPause : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<bool>("IsPaused", "MenuItems", nullable: false, defaultValue: false);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn("IsPaused", "MenuItems");
}
