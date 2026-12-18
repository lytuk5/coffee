using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace do_an_1.Migrations
{
    /// <inheritdoc />
    public partial class RoutePricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "FreeKm",
                table: "OnlineSettings",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<int>(
                name: "PricePerKm",
                table: "OnlineSettings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ProtectedMapsKey",
                table: "OnlineSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ShopAddress",
                table: "OnlineSettings",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "UseMaps",
                table: "OnlineSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "OnlineSettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "FreeKm", "PricePerKm", "ProtectedMapsKey", "ShopAddress", "UseMaps" },
                values: new object[] { 0.0, 0, null, null, false });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FreeKm",
                table: "OnlineSettings");

            migrationBuilder.DropColumn(
                name: "PricePerKm",
                table: "OnlineSettings");

            migrationBuilder.DropColumn(
                name: "ProtectedMapsKey",
                table: "OnlineSettings");

            migrationBuilder.DropColumn(
                name: "ShopAddress",
                table: "OnlineSettings");

            migrationBuilder.DropColumn(
                name: "UseMaps",
                table: "OnlineSettings");
        }
    }
}
