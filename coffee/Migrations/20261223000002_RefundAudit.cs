using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CafeDuaHau.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261223000002_RefundAudit")]
public sealed class RefundAudit : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("ChangeRequested", "RefundInstructions", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<string>("Kind", "OrderEvents", type: "varchar(32)", nullable: true);
        migrationBuilder.AddColumn<bool>("IsOutgoing", "TransferReviews", nullable: false, defaultValue: false);
        migrationBuilder.Sql("""
            DELETE r FROM RefundInstructions r JOIN Orders o ON r.OrderId=o.Id
            WHERE o.Status<>1 AND r.IssuedUtc IS NULL;
            UPDATE OrderEvents SET Kind=CASE
                WHEN IsRefund=1 THEN 'Refunded'
                WHEN Detail=N'Đã đặt đơn' THEN 'Placed'
                WHEN Detail LIKE N'Đã hủy%' OR Detail LIKE N'Khách hủy%' OR Detail LIKE N'Duyệt hủy%' THEN 'Cancelled'
                WHEN Detail LIKE N'Đã đối chiếu%' OR Detail LIKE N'Khớp tiền ra%' THEN 'Matched'
                WHEN Detail LIKE N'Đã cấp QR%' OR Detail LIKE N'Đã kiểm tra người nhận%' THEN 'RefundPending'
                ELSE NULL END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("ChangeRequested", "RefundInstructions");
        migrationBuilder.DropColumn("Kind", "OrderEvents");
        migrationBuilder.DropColumn("IsOutgoing", "TransferReviews");
    }
}
