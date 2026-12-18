using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace do_an_1.Migrations
{
    /// <inheritdoc />
    public partial class LocalRouting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProtectedMapsKey",
                table: "OnlineSettings");

            migrationBuilder.AddColumn<string>(
                name: "DeliveryPin",
                table: "SavedAddresses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryPin",
                table: "Orders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RouteMeters",
                table: "Orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "MaxKm",
                table: "OnlineSettings",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "ShopPin",
                table: "OnlineSettings",
                type: "nvarchar(48)",
                maxLength: 48,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "OnlineSettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "MaxKm", "ShopPin" },
                values: new object[] { 0.0, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveryPin",
                table: "SavedAddresses");

            migrationBuilder.DropColumn(
                name: "DeliveryPin",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RouteMeters",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "MaxKm",
                table: "OnlineSettings");

            migrationBuilder.DropColumn(
                name: "ShopPin",
                table: "OnlineSettings");

            migrationBuilder.AddColumn<string>(
                name: "ProtectedMapsKey",
                table: "OnlineSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "OnlineSettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "ProtectedMapsKey",
                value: null);
        }
    }
}
