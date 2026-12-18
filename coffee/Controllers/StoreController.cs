using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

[Authorize(Roles = "Admin")]
public class StoreController(CafeDbContext db) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(db.OnlineSettings.Single());

    [HttpPost]
    public IActionResult Index(OnlineSettings settings)
    {
        settings.ShopAddress = settings.ShopAddress?.Trim();
        if (!ModelState.IsValid) return View(settings);
        settings.Id = 1;
        db.Update(settings);
        settings.Revision = Guid.NewGuid();
        try { db.SaveChanges(); TempData["Success"] = "Đã lưu cài đặt bán online."; }
        catch (DbUpdateConcurrencyException) { TempData["Error"] = "Cài đặt đã thay đổi. Vui lòng kiểm tra lại."; }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet, ResponseCache(NoStore = true)]
    public IActionResult Latest() => Json(db.Orders.OrderByDescending(o => o.CreatedAt)
        .ThenByDescending(o => o.Id).Select(o => o.Id).FirstOrDefault() ?? "");
}

[Authorize(Roles = "Customer")]
public class AddressesController(CafeDbContext db) : Controller
{
    private IQueryable<SavedAddress> Mine => db.SavedAddresses.Where(a => a.CustomerId == CustomerIdentity.GetId(User));

    [HttpGet]
    public IActionResult Index() => View(Mine.OrderByDescending(a => a.IsDefault).ToList());

    [HttpPost]
    public IActionResult Save(string? address, string? deliveryPin, bool primary, Guid? id)
    {
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        if (!MapPin.Valid(deliveryPin) || address?.Trim().Length < 6)
        {
            TempData["Error"] = "Nhập địa chỉ đầy đủ và ghim lại điểm giao trước khi lưu.";
            return RedirectToAction(nameof(Index));
        }
        var current = Mine.ToList();
        var row = current.Find(a => a.Id == id);
        if (id.HasValue && row == null) return NotFound();
        if (string.IsNullOrWhiteSpace(address) || address.Length > 400 || (row == null && current.Count >= 10))
        {
            TempData["Error"] = "Kiểm tra địa chỉ và giới hạn 10 địa chỉ.";
            return RedirectToAction(nameof(Index));
        }
        if (primary && row?.IsDefault != true)
            Mine.Where(a => a.IsDefault).ExecuteUpdate(s => s.SetProperty(a => a.IsDefault, false));
        if (row == null)
        {
            row = new SavedAddress { CustomerId = CustomerIdentity.GetId(User) };
            db.Add(row);
        }
        row.DeliveryPin = deliveryPin;
        row.Address = address.Trim();
        row.IsDefault = primary || current.Count == 0 || row.IsDefault;
        db.SaveChanges();
        tx.Commit();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Delete(Guid id)
    {
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        if (Mine.Where(a => a.Id == id).ExecuteDelete() > 0 && !Mine.Any(a => a.IsDefault))
        {
            var next = Mine.OrderBy(a => a.Id).FirstOrDefault();
            if (next != null) next.IsDefault = true;
            db.SaveChanges();
        }
        tx.Commit();
        return RedirectToAction(nameof(Index));
    }
}
