using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using CafeDuaHau.Data;

namespace CafeDuaHau.Migrations;

[DbContext(typeof(CafeDbContext))]
[Migration("20261222000001_GuestChat")]
public class GuestChat : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE ChatMessages DROP CONSTRAINT FK_ChatMessages_CustomerAccounts_CustomerAccountId;
            DROP INDEX IX_ChatMessages_CustomerAccountId_Id ON ChatMessages;
            ALTER TABLE ChatMessages ALTER COLUMN CustomerAccountId uniqueidentifier NULL;
            ALTER TABLE ChatMessages ADD GuestId uniqueidentifier NULL;
            ALTER TABLE ChatMessages ADD CONSTRAINT FK_ChatMessages_CustomerAccounts_CustomerAccountId
                FOREIGN KEY (CustomerAccountId) REFERENCES CustomerAccounts(Id) ON DELETE CASCADE;
            CREATE INDEX IX_ChatMessages_CustomerAccountId_Id ON ChatMessages(CustomerAccountId, Id);
            """);
        migrationBuilder.Sql("""
            ALTER TABLE ChatMessages ADD CONSTRAINT CK_ChatMessages_Owner CHECK
                ((CustomerAccountId IS NULL AND GuestId IS NOT NULL) OR
                 (CustomerAccountId IS NOT NULL AND GuestId IS NULL));
            CREATE INDEX IX_ChatMessages_GuestId_Id ON ChatMessages(GuestId, Id);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF EXISTS (SELECT 1 FROM ChatMessages WHERE GuestId IS NOT NULL)
                THROW 50001, 'Archive guest messages before rolling back.', 1;
            ALTER TABLE ChatMessages DROP CONSTRAINT CK_ChatMessages_Owner;
            DROP INDEX IX_ChatMessages_GuestId_Id ON ChatMessages;
            ALTER TABLE ChatMessages DROP COLUMN GuestId;
            ALTER TABLE ChatMessages DROP CONSTRAINT FK_ChatMessages_CustomerAccounts_CustomerAccountId;
            DROP INDEX IX_ChatMessages_CustomerAccountId_Id ON ChatMessages;
            ALTER TABLE ChatMessages ALTER COLUMN CustomerAccountId uniqueidentifier NOT NULL;
            ALTER TABLE ChatMessages ADD CONSTRAINT FK_ChatMessages_CustomerAccounts_CustomerAccountId
                FOREIGN KEY (CustomerAccountId) REFERENCES CustomerAccounts(Id) ON DELETE CASCADE;
            CREATE INDEX IX_ChatMessages_CustomerAccountId_Id ON ChatMessages(CustomerAccountId, Id);
            """);
    }
}
