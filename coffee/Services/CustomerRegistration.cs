using System.Text.RegularExpressions;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

// Both registration screens create only customers. The caller owns the sign-in decision.
public static class CustomerRegistration
{
    public static async Task<CustomerAccount?> TryCreateAsync(CafeDbContext database, RegisterForm form,
        ModelStateDictionary modelState, CancellationToken ct)
    {
        if (!modelState.IsValid) return null;

        var name = form.UserName.Trim();
        var normalized = name.ToUpperInvariant();
        const string duplicate = "Tên đăng nhập đã được sử dụng.";
        if (!Regex.IsMatch(name, @"\A[A-Za-z0-9_.-]{3,64}\z"))
            modelState.AddModelError(nameof(form.UserName),
                "Tên đăng nhập phải có 3–64 ký tự gồm chữ không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang.");
        if (form.Password.Length < 8 || string.IsNullOrWhiteSpace(form.Password))
            modelState.AddModelError(nameof(form.Password), "Mật khẩu phải có ít nhất 8 ký tự.");
        if (normalized == AdminSetup.UserName.ToUpperInvariant() ||
            (modelState.IsValid && await database.CustomerAccounts.AsNoTracking()
                .AnyAsync(account => account.NormalizedUserName == normalized, ct)))
            modelState.AddModelError(nameof(form.UserName), duplicate);
        if (!modelState.IsValid) return null;

        var customer = new CustomerAccount
        {
            UserName = name,
            NormalizedUserName = normalized,
            FullName = string.IsNullOrWhiteSpace(form.FullName) ? null : form.FullName.Trim(),
            PhoneNumber = form.PhoneNumber,
            RegisteredAtUtc = DateTime.UtcNow,
            RegistrationBonusPoints = await database.LoyaltySettings
                .Select(rule => rule.RegistrationBonusPoints).SingleAsync(ct)
        };
        customer.PasswordHash = new PasswordHasher<CustomerAccount>().HashPassword(customer, form.Password);
        database.CustomerAccounts.Add(customer);
        try
        {
            await database.SaveChangesAsync(ct);
            return customer;
        }
        catch (DbUpdateException error) when (
            error.InnerException is SqlException { Number: 2601 or 2627 } ||
            database.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            // Concurrent submissions are resolved by the unique index.
            if (!await database.CustomerAccounts.AsNoTracking()
                    .AnyAsync(account => account.NormalizedUserName == normalized, ct))
                throw;
            modelState.AddModelError(nameof(form.UserName), duplicate);
            return null;
        }
    }
}
