using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace do_an_1.Migrations
{
    /// <inheritdoc />
    public partial class TransferReviewAndRouteOnly : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Preserve legacy settings for rollback without exposing them to new checkouts.
            migrationBuilder.Sql("""
                SELECT Id, Extras, Zones, UseMaps INTO LegacyDeliverySettings FROM OnlineSettings;
                SELECT Id, Zone INTO LegacyAddressZones FROM SavedAddresses WHERE Zone IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "Zone",
                table: "SavedAddresses");

            migrationBuilder.DropColumn(
                name: "Extras",
                table: "OnlineSettings");

            migrationBuilder.DropColumn(
                name: "UseMaps",
                table: "OnlineSettings");

            migrationBuilder.DropColumn(
                name: "Zones",
                table: "OnlineSettings");

            migrationBuilder.AddColumn<DateTime>(
                name: "TransferReportedAtUtc",
                table: "Orders",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TransferReportedAtUtc",
                table: "Orders");

            migrationBuilder.AddColumn<string>(
                name: "Zone",
                table: "SavedAddresses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Extras",
                table: "OnlineSettings",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "UseMaps",
                table: "OnlineSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Zones",
                table: "OnlineSettings",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "OnlineSettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Extras", "UseMaps", "Zones" },
                values: new object[] { null, false, null });
            migrationBuilder.Sql("""
                UPDATE s SET Extras=l.Extras, Zones=l.Zones, UseMaps=l.UseMaps
                FROM OnlineSettings s JOIN LegacyDeliverySettings l ON s.Id=l.Id;
                UPDATE a SET Zone=l.Zone FROM SavedAddresses a JOIN LegacyAddressZones l ON a.Id=l.Id;
                DROP TABLE LegacyDeliverySettings, LegacyAddressZones;
                """);
        }
    }
}
