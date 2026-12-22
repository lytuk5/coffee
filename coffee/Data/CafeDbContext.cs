using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Data;

public class CafeDbContext(DbContextOptions<CafeDbContext> options) : DbContext(options)
{
    public DbSet<OnlineSettings> OnlineSettings => Set<OnlineSettings>();
    public DbSet<CustomerCart> CustomerCarts => Set<CustomerCart>();
    public DbSet<SavedAddress> SavedAddresses => Set<SavedAddress>();
    public DbSet<DeliveryChange> DeliveryChanges => Set<DeliveryChange>();
    public DbSet<DeliveryClaim> DeliveryClaims => Set<DeliveryClaim>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<PaymentSettings> PaymentSettings => Set<PaymentSettings>();
    public DbSet<LoyaltySettings> LoyaltySettings => Set<LoyaltySettings>();

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<AdminAccount> AdminAccounts => Set<AdminAccount>();

    public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();

    public DbSet<MenuPhoto> MenuPhotos => Set<MenuPhoto>();
    public DbSet<MenuReview> MenuReviews => Set<MenuReview>();

    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OnlineSettings>().Property(s => s.Id).ValueGeneratedNever();
        modelBuilder.Entity<OnlineSettings>().HasData(new OnlineSettings());
        modelBuilder.Entity<CustomerCart>().HasOne<CustomerAccount>().WithOne().HasForeignKey<CustomerCart>(c => c.CustomerId);
        modelBuilder.Entity<SavedAddress>().HasOne<CustomerAccount>().WithMany().HasForeignKey(a => a.CustomerId);
        modelBuilder.Entity<SavedAddress>().HasIndex(a => a.CustomerId).IsUnique().HasFilter("[IsDefault] = 1");
        modelBuilder.Entity<PaymentSettings>(settings =>
        {
            settings.Property(item => item.Id).ValueGeneratedNever();
            settings.Property(item => item.BankName).HasMaxLength(80);
            settings.Property(item => item.BankCode).HasMaxLength(20);
            settings.Property(item => item.AccountNumber).HasMaxLength(19);
            settings.Property(item => item.AccountName).HasMaxLength(80);
            settings.HasData(new PaymentSettings());
        });

        modelBuilder.Entity<LoyaltySettings>(settings =>
        {
            settings.Property(rule => rule.Id).ValueGeneratedNever();
            settings.HasData(new LoyaltySettings());
        });

        modelBuilder.Entity<AdminAccount>().Property(account => account.UserName).HasMaxLength(64);

        modelBuilder.Entity<CustomerAccount>(account =>
        {
            account.Property(customer => customer.UserName).HasMaxLength(64);
            account.Property(customer => customer.NormalizedUserName).HasMaxLength(64);
            account.HasIndex(customer => customer.NormalizedUserName).IsUnique();
            account.Property(customer => customer.PhoneNumber).HasMaxLength(10);
            account.Property(customer => customer.ExternalProvider).HasMaxLength(16);
            account.Property(customer => customer.ExternalSubject).HasMaxLength(255);
            account.HasIndex(customer => new { customer.ExternalProvider, customer.ExternalSubject }).IsUnique();
        });

        modelBuilder.Entity<Category>(category =>
        {
            category.Property(item => item.Id).HasMaxLength(32);
            category.Property(item => item.Name).HasMaxLength(80).UseCollation("Latin1_General_100_CI_AS");
            category.HasIndex(item => item.Name).IsUnique();
            category.HasData(MenuData.Categories);
        });

        modelBuilder.Entity<MenuItem>(menu =>
        {
            menu.Property(item => item.Id).HasMaxLength(32);
            menu.Property(item => item.IsPaused).HasDefaultValue(false);
            menu.HasData(MenuData.Items.Select(item => new
            {
                item.Id,
                item.Name,
                item.Description,
                item.CategoryId,
                item.Price,
                item.ImageUrl,
                item.IsHot,
                item.IsSoldOut
            }));
            menu.OwnsMany(item => item.Sizes, sizes =>
            {
                sizes.ToTable("MenuSizes");
                sizes.HasData(MenuData.Items.SelectMany(item => item.Sizes.Select((size, index) => new
                {
                    MenuItemId = item.Id,
                    Id = index + 1,
                    size.Label,
                    size.Price
                })));
            });
        });

        modelBuilder.Entity<MenuPhoto>(photo =>
        {
            photo.HasOne<MenuItem>().WithMany().HasForeignKey(image => image.MenuItemId);
            photo.HasIndex(image => new { image.MenuItemId, image.Position });
            photo.Property(image => image.ContentType).HasMaxLength(20);
        });

        modelBuilder.Entity<MenuReview>(review =>
        {
            review.HasKey(entry => new { entry.MenuItemId, entry.CustomerAccountId });
            review.HasOne<MenuItem>().WithMany().HasForeignKey(entry => entry.MenuItemId);
            review.HasOne<CustomerAccount>().WithMany().HasForeignKey(entry => entry.CustomerAccountId);
            review.Property(entry => entry.Comment).HasMaxLength(1000);
            review.ToTable(table => table.HasCheckConstraint("CK_MenuReviews_Rating", "[Rating] BETWEEN 1 AND 5"));
        });

        modelBuilder.Entity<ChatMessage>(chat =>
        {
            chat.HasOne<CustomerAccount>().WithMany().HasForeignKey(message => message.CustomerAccountId).OnDelete(DeleteBehavior.Cascade);
            chat.HasIndex(message => new { message.GuestId, message.Id });
            chat.HasIndex(message => new { message.CustomerAccountId, message.Id });
            chat.Property(message => message.Text).HasMaxLength(1000);
        });

        modelBuilder.Entity<Order>(order =>
        {
            order.Property(o => o.Id).HasMaxLength(32);
            order.Property(o => o.CustomerKey).HasMaxLength(64);
            order.Property(o => o.BankTransferBankCode).HasMaxLength(20);
            order.HasIndex(o => o.BankTransferTransactionId).IsUnique()
                .HasFilter("[BankTransferTransactionId] IS NOT NULL");
            order.HasIndex(o => o.AssistedCustomerId);
            order.HasOne<CustomerAccount>().WithMany().HasForeignKey(o => o.AssistedCustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            order.HasIndex(o => new { o.CustomerAccountId, o.CreatedAt });
            order.HasIndex(o => new { o.DeliveredAtUtc, o.UpdatedAt })
                .HasDatabaseName("IX_Orders_Revenue")
                .HasFilter($"[Status] = {(int)OrderStatus.Delivered}")
                .IncludeProperties(o => o.TotalAmount);
            order.HasOne<CustomerAccount>().WithMany()
                .HasForeignKey(o => o.CustomerAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            order.OwnsMany(o => o.Items, items => items.ToTable("OrderItems"));
        });
    }
}
