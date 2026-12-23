using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CafeDuaHau.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261223000001_RefundInstructions")]
public class RefundInstructions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE RefundInstructions(
            OrderId nvarchar(32) PRIMARY KEY REFERENCES Orders(Id),
            Recipient nvarchar(2048) NOT NULL,
            Memo varchar(24) NOT NULL UNIQUE,
            IssuedUtc datetime2 NULL,
            IssuedBy nvarchar(256) NULL,
            SentBy nvarchar(256) NULL,
            OutgoingId bigint NULL,
            OutgoingRef nvarchar(128) NULL
        );
        CREATE UNIQUE INDEX UX_RefundOutgoing ON RefundInstructions(OutgoingId) WHERE OutgoingId IS NOT NULL;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("RefundInstructions");
}
