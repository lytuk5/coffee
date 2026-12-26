using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

public sealed partial class AdminAccountsController
{
    [HttpGet]
    public IActionResult Create() => View(new RegisterForm());

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] RegisterForm form, CancellationToken ct)
    {
        var customer = await CustomerRegistration.TryCreateAsync(database, form, ModelState, ct);
        if (customer == null) return View(form);

        TempData["Success"] = $"Đã tạo tài khoản khách hàng {customer.UserName}.";
        return RedirectToAction(nameof(Index), new { q = customer.UserName });
    }

    [HttpPost]
    public async Task<IActionResult> Export(string? q, string? state, string? sort, CancellationToken ct)
    {
        q = q?.Trim();
        if (q?.Length > 100) return BadRequest();
        var utcNow = DateTime.UtcNow;
        var accounts = DirectoryRows(q, state, sort, utcNow).AsAsyncEnumerable();
        var workbook = await AccountWorkbook.WriteAsync(accounts, ct);
        return File(workbook, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Tai-khoan-{utcNow.AddHours(7):yyyyMMdd-HHmmss}.xlsx");
    }
}
