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
    public IActionResult Index(OnlineSettings settings, List<CouponInput> offers, bool editCoupons)
    {
        if (editCoupons || offers.Count > 0)
        {
            ViewData["CouponRows"] = offers;
            if (settings.Coupons != null)
                ModelState.AddModelError(nameof(settings.Coupons), "Chỉ dùng một định dạng danh sách mã.");
            settings.Coupons = CouponInput.Serialize(offers, out var error);
            if (error != null) ModelState.AddModelError(nameof(settings.Coupons), error);
        }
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
    public IActionResult Latest()
    {
        var latest = db.Orders.OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id).Select(o => o.Id).FirstOrDefault() ?? "";
        var active = db.Orders.Where(o => o.Status == OrderStatus.Pending ||
            o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Shipping);
        var cancellations = active.Count(o => o.CancellationRequestId != null && o.CancellationDeniedUtc == null);
        var pending = active.Count(o => o.Status == OrderStatus.Pending &&
            (o.CancellationRequestId == null || o.CancellationDeniedUtc != null));
        return Json(new { latest, pending, cancellations });
    }
}

[Authorize(Roles = "Customer")]
public class AddressesController(CafeDbContext db, AddressLookup lookup) : Controller
{
    private IQueryable<SavedAddress> Mine => db.SavedAddresses.Where(a => a.CustomerId == CustomerIdentity.GetId(User));

    [HttpGet]
    public IActionResult Index() => View(Mine.OrderByDescending(a => a.IsDefault).ToList());

    [HttpPost]
    public async Task<IActionResult> Save(string? address, bool primary, Guid? id)
    {
        address = address?.Trim() ?? "";
        var match = await lookup.Find(address, HttpContext.RequestAborted);
        if (match.Error != null || match.Pin == null)
        {
            ViewData["DraftId"] = id ?? Guid.Empty;
            ViewData["DraftText"] = address.Length > 400 ? address[..400] : address;
            ViewData["DraftPrimary"] = primary;
            ViewData["AddressError"] = match.Error ?? "Không tìm thấy điểm giao.";
            return View("Index", Mine.OrderByDescending(a => a.IsDefault).ToList());
        }
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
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
        row.DeliveryPin = match.Pin;
        row.Address = address;
        row.IsDefault = primary || current.Count == 0 || row.IsDefault;
        db.SaveChanges();
        tx.Commit();
        TempData["Success"] = "Đã lưu địa chỉ.";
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
