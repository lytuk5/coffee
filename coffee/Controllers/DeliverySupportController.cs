using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace CafeDuaHau.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DeliverySupportController(CafeDbContext db, OrderRepository orders) : Controller
{
    private bool Owns(string id) => orders.Exists(id, OrderOwner.From(HttpContext));

    private IActionResult Back(string id, string message, bool ok = false)
    {
        TempData[ok ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index), new { id });
    }

    [HttpGet]
    public IActionResult Index(string id)
    {
        if (!User.IsInRole("Admin") && !Owns(id)) return NotFound();
        var order = db.Orders.AsNoTracking().SingleOrDefault(o => o.Id == id);
        if (order == null) return NotFound();
        ViewData["Owner"] = Owns(id);
        ViewData["Change"] = db.DeliveryChanges.AsNoTracking().SingleOrDefault(c => c.OrderId == id);
        ViewData["Claim"] = db.DeliveryClaims.Where(c => c.OrderId == id)
            .Select(c => new DeliveryClaim { OrderId = c.OrderId, Description = c.Description,
                SubmittedUtc = c.SubmittedUtc, Reply = c.Reply, RepliedUtc = c.RepliedUtc }).SingleOrDefault();
        return View(order);
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public IActionResult Propose(string id, string address, int? fee, DateTime? localTime, Guid? previous)
    {
        var order = db.Orders.AsNoTracking().SingleOrDefault(o => o.Id == id);
        if (order == null) return NotFound();
        if (!ModelState.IsValid || order.Status != OrderStatus.Shipping || order.CancellationPending ||
            string.IsNullOrWhiteSpace(address) || address.Trim().Length is < 5 or > 400 ||
            fee is null or < 0 || (long)order.TotalAmount - order.DeliveryFee + fee > int.MaxValue ||
            localTime == null || localTime <= DateTime.UtcNow.AddHours(7) ||
            (order.PaymentMethod != "cash" && fee != order.DeliveryFee))
            return Back(id, "Kiểm tra trạng thái đơn, địa chỉ, phí và giờ hẹn. Giữ nguyên phí với đơn chuyển khoản.");

        var change = db.DeliveryChanges.Find(id);
        if (change?.Revision != previous || change?.AcceptedUtc != null)
            return Back(id, "Đề nghị đã thay đổi hoặc đã được xác nhận. Vui lòng kiểm tra lại.");
        if (change == null)
        {
            change = new DeliveryChange { OrderId = id };
            db.DeliveryChanges.Add(change);
        }
        change.Address = address.Trim();
        change.Fee = fee.Value;
        change.ScheduledUtc = DateTime.SpecifyKind(localTime.Value.AddHours(-7), DateTimeKind.Utc);
        change.Revision = Guid.NewGuid();
        try { db.SaveChanges(); }
        catch (DbUpdateException) when (db.DeliveryChanges.AsNoTracking().Any(c => c.OrderId == id))
        { return Back(id, "Một đề nghị khác vừa được lưu. Vui lòng kiểm tra lại."); }
        return Back(id, "Đã gửi đề nghị. Đơn giữ nguyên cho đến khi người đặt xác nhận.", true);
    }

    [HttpPost]
    public IActionResult Accept(string id, Guid revision)
    {
        if (!Owns(id)) return NotFound();
        using var tx = db.Database.BeginTransaction();
        var now = DateTime.UtcNow;
        var change = db.DeliveryChanges.AsNoTracking().SingleOrDefault(c => c.OrderId == id &&
            c.Revision == revision && c.AcceptedUtc == null && c.ScheduledUtc > now);
        if (change == null) return Back(id, "Đề nghị đã hết hạn hoặc thay đổi.");
        var updated = db.Orders.Where(o => o.Id == id && o.Status == OrderStatus.Shipping &&
            (o.CancellationRequestId == null || o.CancellationDeniedUtc != null) &&
            (o.PaymentMethod == "cash" || o.DeliveryFee == change.Fee) &&
            (long)o.TotalAmount - o.DeliveryFee + change.Fee <= int.MaxValue)
            .ExecuteUpdate(set => set.SetProperty(o => o.DeliveryAddress, change.Address)
                .SetProperty(o => o.TotalAmount, o => o.TotalAmount - o.DeliveryFee + change.Fee)
                .SetProperty(o => o.DeliveryFee, change.Fee)
                .SetProperty(o => o.DeliveryPin, (string?)null)
                .SetProperty(o => o.RouteMeters, (int?)null)
                .SetProperty(o => o.Zone, (string?)null)
                .SetProperty(o => o.UpdatedAt, now.AddHours(7)));
        if (updated != 1 || db.DeliveryChanges.Where(c => c.OrderId == id && c.Revision == revision &&
            c.AcceptedUtc == null).ExecuteUpdate(set => set.SetProperty(c => c.AcceptedUtc, now)) != 1)
            return Back(id, "Đơn hoặc đề nghị vừa thay đổi. Không áp dụng địa chỉ mới.");
        var detail = $"Xác nhận đổi địa chỉ. Phí {change.Fee} đ. Hẹn {change.ScheduledUtc.AddHours(7):dd/MM/yyyy HH:mm}.";
        db.Database.ExecuteSqlInterpolated($"INSERT INTO OrderEvents(OrderId,Actor,Detail,Kind) VALUES({id},{"Người đặt"},{detail},'Delivery')");
        tx.Commit();
        return Back(id, "Đã cập nhật địa chỉ, phí và giờ hẹn.", true);
    }

    [HttpPost, RequestSizeLimit(3_200_000)]
    public IActionResult Claim(string id, string description, IFormFile? photo)
    {
        if (!Owns(id)) return NotFound();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(description) || description.Length > 400 ||
            photo is not { Length: > 0 and <= 3000000 } ||
            !db.Orders.Any(o => o.Id == id && o.Status == OrderStatus.Delivered) ||
            db.DeliveryClaims.Any(c => c.OrderId == id))
            return Back(id, "Kiểm tra mô tả, ảnh và trạng thái đơn. Mỗi đơn đã giao nhận một yêu cầu.");
        using var stream = photo.OpenReadStream();
        using var codec = SKCodec.Create(stream);
        if (codec == null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png) ||
            codec.Info.Width <= 0 || codec.Info.Height <= 0 || (long)codec.Info.Width * codec.Info.Height > 12000000)
            return Back(id, "Chọn ảnh JPG hoặc PNG tối đa 3 MB và 12 triệu điểm ảnh.");
        using var pixels = new SKBitmap(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (codec.GetPixels(pixels.Info, pixels.GetPixels()) != SKCodecResult.Success)
            return Back(id, "Ảnh không đọc được. Vui lòng chọn ảnh khác.");
        using var image = SKImage.FromBitmap(pixels);
        using var clean = image.Encode(SKEncodedImageFormat.Jpeg, 82);
        if (clean == null || clean.Size > 3000000) return Back(id, "Vui lòng dùng ảnh nhỏ hơn.");
        db.DeliveryClaims.Add(new DeliveryClaim { OrderId = id, Description = description.Trim(),
            Evidence = clean.ToArray(), SubmittedUtc = DateTime.UtcNow });
        try { db.SaveChanges(); }
        catch (DbUpdateException) when (db.DeliveryClaims.Any(c => c.OrderId == id))
        { return Back(id, "Quán đã nhận yêu cầu này."); }
        return Back(id, "Đã gửi ảnh. Quay lại trang này để xem phản hồi.", true);
    }

    [HttpGet]
    public IActionResult Photo(string id)
    {
        if (!User.IsInRole("Admin") && !Owns(id)) return NotFound();
        var image = db.DeliveryClaims.Where(c => c.OrderId == id).Select(c => c.Evidence).SingleOrDefault();
        return image == null ? NotFound() : File(image, "image/jpeg");
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public IActionResult Reply(string id, string reply)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(reply) || reply.Length > 400)
            return Back(id, "Nhập phản hồi tối đa 400 ký tự.");
        var message = reply.Trim();
        var changed = db.DeliveryClaims.Where(c => c.OrderId == id && c.RepliedUtc == null)
            .ExecuteUpdate(s => s.SetProperty(c => c.Reply, message).SetProperty(c => c.RepliedUtc, DateTime.UtcNow));
        return changed == 1 ? Back(id, "Đã gửi phản hồi.", true) : Back(id, "Không còn yêu cầu chờ phản hồi.");
    }
}
