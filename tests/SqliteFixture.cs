using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Data;

public static class SqliteFixture
{
    public static void Configure(ModelBuilder builder)
    {
        // Use SQLite literals, SQL defaults and check constraints from the SQL Server script.
        builder.Entity<Order>().HasIndex(x => x.CreatedAtUtc, "IX_Orders_Expiry")
            .HasFilter("[Status] = 0 AND [PaymentMethod] = 'transfer' AND [TransferConfirmedAtUtc] IS NULL");
        builder.Entity<OrderEventRow>().Property(x => x.OccurredUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Entity<TransferReviewRow>().Property(x => x.ReceivedUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Entity<SecurityEventRow>().Property(x => x.OccurredUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Entity<OrderEventRow>().Property(x => x.IsRefund).HasDefaultValue(false);
        builder.Entity<RefundInstructionRow>().Property(x => x.ChangeRequested).HasDefaultValue(false);
        builder.Entity<TransferReviewRow>().Property(x => x.IsOutgoing).HasDefaultValue(false);
        builder.Entity<MenuReview>().ToTable(t => t.HasCheckConstraint("CK_MenuReviews_Rating", "[Rating] BETWEEN 1 AND 5"));
        builder.Entity<ChatMessage>().ToTable(t => t.HasCheckConstraint("CK_ChatMessages_Owner",
            "([CustomerAccountId] IS NULL) <> ([GuestId] IS NULL)"));
        builder.Entity<Category>().Property(x => x.Name).UseCollation("NOCASE");
    }

    public static void Seed(CafeDbContext db)
    {
        db.AddRange(new OnlineSettings(), new LoyaltySettings(), new PaymentSettings());
        db.Categories.AddRange(SqliteMenu.Categories);
        foreach (var item in SqliteMenu.Items)
        {
            for (var i = 0; i < item.Sizes.Count; i++) item.Sizes[i].Id = i + 1;
            db.MenuItems.Add(item);
        }
        db.SaveChanges();
        db.ChangeTracker.Clear();
    }
}
