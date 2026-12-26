using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Data;

public partial class CafeDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // New addresses have an empty key in the form. Assign a GUID on insert.
        modelBuilder.Entity<SavedAddress>().Property(x => x.Id).ValueGeneratedOnAdd();

        // These GUIDs are application-managed concurrency tokens, not SQL rowversions.
        modelBuilder.Entity<CustomerCart>().Property(x => x.Revision).IsConcurrencyToken();
        modelBuilder.Entity<OnlineSettings>().Property(x => x.Revision).IsConcurrencyToken();
        modelBuilder.Entity<DeliveryChange>().Property(x => x.Revision).IsConcurrencyToken();

        // Pricing and order processing expect the full set of child rows.
        modelBuilder.Entity<MenuItem>().Navigation(x => x.Sizes).AutoInclude();
        modelBuilder.Entity<Order>().Navigation(x => x.Items).AutoInclude();

        modelBuilder.Entity<Order>().HasOne(x => x.CustomerAccount)
            .WithMany(x => x.OrderCustomerAccounts).HasForeignKey(x => x.CustomerAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Order>().HasOne(x => x.AssistedCustomer)
            .WithMany(x => x.OrderAssistedCustomers).HasForeignKey(x => x.AssistedCustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
