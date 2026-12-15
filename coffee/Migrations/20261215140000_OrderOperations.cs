using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace do_an_1.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261215140000_OrderOperations")]
public sealed class OrderOperations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE OrderEvents (
            Id bigint IDENTITY PRIMARY KEY, OrderId nvarchar(32) NOT NULL,
            OccurredUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
            Actor nvarchar(128) NOT NULL, Detail nvarchar(512) NOT NULL,
            IsRefund bit NOT NULL DEFAULT 0
        );
        CREATE INDEX IX_OrderEvents_Order ON OrderEvents(OrderId, Id);
        CREATE UNIQUE INDEX UX_OrderEvents_Refund ON OrderEvents(OrderId) WHERE IsRefund = 1;
        CREATE TABLE TransferReviews (
            TransactionId bigint PRIMARY KEY, OrderId nvarchar(32) NULL,
            Amount int NOT NULL, Expected int NULL, Reason nvarchar(128) NOT NULL,
            ReceivedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
            Resolution nvarchar(256) NULL, ResolvedUtc datetime2 NULL, ResolvedBy nvarchar(128) NULL
        );
        CREATE INDEX IX_Orders_Expiry ON Orders(CreatedAtUtc)
            WHERE Status = 0 AND PaymentMethod = N'transfer' AND TransferConfirmedAtUtc IS NULL;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP INDEX IX_Orders_Expiry ON Orders;
        DROP TABLE TransferReviews, OrderEvents;
        """);
}