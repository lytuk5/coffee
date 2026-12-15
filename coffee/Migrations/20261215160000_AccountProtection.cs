using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace do_an_1.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261215160000_AccountProtection")]
public sealed class AccountProtection : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE AdminFactors (
            AdminId int PRIMARY KEY REFERENCES AdminAccounts(Id) ON DELETE CASCADE,
            ProtectedSecret nvarchar(2048) NOT NULL, LastStep bigint NOT NULL,
            RecoveryHash varbinary(32) NULL
        );
        CREATE TABLE SecurityEvents (
            Id bigint IDENTITY PRIMARY KEY, OccurredUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
            Actor nvarchar(128) NOT NULL, Activity nvarchar(128) NOT NULL, Outcome nvarchar(48) NOT NULL
        );
        CREATE INDEX IX_SecurityEvents_Occurred ON SecurityEvents(OccurredUtc);
        """);
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DROP TABLE AdminFactors, SecurityEvents");
}
