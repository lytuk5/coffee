using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Data;

namespace CafeDuaHau.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(CafeDbContext database) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login() => RedirectToAction("Login", "Account");

    [HttpGet]
    public IActionResult Index(string? q, string? category, int page = 1, string? stockFilter = null, int stockPage = 1, string? state = null)
    {
        const int pageSize = 10;
        var keyword = q?.Trim();
        var items = database.MenuItems.AsNoTracking();

        var counts = items.GroupBy(m => 1).Select(g => new
        {
            All = g.Count(), Active = g.Count(m => !m.IsPaused && !m.IsSoldOut),
            SoldOut = g.Count(m => m.IsSoldOut && !m.IsPaused),
            Offers = g.Count(m => m.IsHot || m.DiscountPercent != null)
        }).SingleOrDefault();
        ViewData["MenuCounts"] = new[] { counts?.All ?? 0, counts?.Active ?? 0, counts?.SoldOut ?? 0, counts?.Offers ?? 0 };
        ViewData["State"] = state;
        items = state switch
        {
            "active" => items.Where(m => !m.IsPaused && !m.IsSoldOut),
            "out" => items.Where(m => m.IsSoldOut && !m.IsPaused),
            "paused" => items.Where(m => m.IsPaused),
            "promo" => items.Where(m => m.IsHot || m.DiscountPercent != null),
            _ => items
        };
        if (!string.IsNullOrEmpty(keyword))
            items = items.Where(item => item.Name.Contains(keyword) || item.Id.Contains(keyword));
        if (!string.IsNullOrEmpty(category))
            items = items.Where(item => item.CategoryId == category);

        var total = items.Count();
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        ViewData["Keyword"] = keyword;
        ViewData["Category"] = category;
        ViewData["Page"] = page;
        ViewData["Total"] = total;
        ViewData["PageCount"] = pageCount;

        LoadCategories();
        ViewData["LoyaltySettings"] = database.LoyaltySettings.AsNoTracking().Single();
        var stock = database.MenuItems.AsNoTracking();
        stock = stockFilter switch
        {
            "low" => stock.Where(item => !item.IsSoldOut && item.StockQuantity >= 1 && item.StockQuantity <= 5),
            "out" => stock.Where(item => item.IsSoldOut),
            _ => stock
        };
        var stockPageCount = Math.Max(1, (int)Math.Ceiling(stock.Count() / (double)pageSize));
        stockPage = Math.Clamp(stockPage, 1, stockPageCount);
        ViewData["StockFilter"] = stockFilter is "low" or "out" ? stockFilter : "all";
        ViewData["StockPage"] = stockPage;
        ViewData["StockPageCount"] = stockPageCount;
        ViewData["StockItems"] = stock.OrderBy(item => item.Name).ThenBy(item => item.Id)
            .Skip((stockPage - 1) * pageSize).Take(pageSize)
            .Select(item => new StockRow(item.Id, item.Name, item.StockQuantity, item.IsSoldOut)).ToList();

        return View(items.OrderBy(item => item.CategoryId).ThenBy(item => item.Name).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToList());
    }

    [HttpGet]
    public IActionResult Edit(string? id)
    {
        if (id is null)
            return MenuFormView(new AdminMenuForm());

        var item = database.MenuItems.AsNoTracking().SingleOrDefault(item => item.Id == id);
        if (item is null)
            return NotFound();

        ViewData["ItemId"] = id;
        ViewData["SavedPhotos"] = GetSavedPhotos(item);
        return MenuFormView(new AdminMenuForm
        {
            Name = item.Name,
            Description = item.Description,
            CategoryId = item.CategoryId,
            Price = item.HasSizes ? null : item.Price,
            MediumPrice = item.Sizes.SingleOrDefault(size => size.Label == "M")?.Price,
            LargePrice = item.Sizes.SingleOrDefault(size => size.Label == "L")?.Price,
            ExtraLargePrice = item.Sizes.SingleOrDefault(size => size.Label == "XL")?.Price
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(string? id, AdminMenuForm form, CancellationToken cancellationToken)
    {
        var categoryId = form.CategoryId;
        Category? newCategory = null;
        if (categoryId == AdminMenuForm.NewCategoryOption)
        {
            var name = form.NewCategoryName?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > 80)
                ModelState.AddModelError(nameof(form.NewCategoryName), "Nhập tên danh mục từ 1 đến 80 ký tự.");
            else
            {
                var existing = await database.Categories.AsNoTracking()
                    .SingleOrDefaultAsync(category => category.Name == name, cancellationToken);
                if (existing != null)
                    categoryId = existing.Id;
                else
                {
                    newCategory = new Category { Id = Guid.NewGuid().ToString("N"), Name = name };
                    categoryId = newCategory.Id;
                }
            }
        }

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (newCategory is null && categoryId != AdminMenuForm.NewCategoryOption &&
            !await database.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken))
            ModelState.AddModelError(nameof(form.CategoryId), "Danh mục không hợp lệ.");

        var hasSizes = form.MediumPrice.HasValue || form.LargePrice.HasValue || form.ExtraLargePrice.HasValue;
        if (form.Price.HasValue == hasSizes)
            ModelState.AddModelError("", "Nhập giá chung hoặc giá theo size M/L.");

        if (hasSizes && !form.MediumPrice.HasValue)
            ModelState.AddModelError(nameof(form.MediumPrice), "Vui lòng nhập giá size M để làm giá mặc định.");

        ViewData["ItemId"] = id;
        var item = id is null
            ? new MenuItem { Id = Guid.NewGuid().ToString("N"), ImageUrl = MenuItem.PlaceholderImage, StockQuantity = 0, IsSoldOut = true }
            : FindMenuItemForUpdate(id);
        if (item is null)
            return NotFound();

        var savedPhotos = GetSavedPhotos(item);
        ViewData["SavedPhotos"] = savedPhotos;
        if (!ModelState.IsValid)
            return MenuFormView(form);

        var nextPosition = await database.MenuPhotos.Where(photo => photo.MenuItemId == item.Id)
            .Select(photo => (int?)photo.Position).MaxAsync(cancellationToken) ?? 0;
        if (form.Photos.Count > 5 || savedPhotos.Count(photo => photo.Id.HasValue) + form.Photos.Count > 8)
        {
            ModelState.AddModelError(nameof(form.Photos), "Chọn tối đa 5 ảnh mỗi lần và 8 ảnh cho mỗi món.");
            return MenuFormView(form);
        }

        var photos = new List<MenuPhoto>();
        foreach (var upload in form.Photos)
        {
            if (upload.Length is <= 0 or > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(nameof(form.Photos), "Mỗi ảnh phải nhỏ hơn hoặc bằng 5 MB.");
                return MenuFormView(form);
            }

            using var buffer = new MemoryStream((int)upload.Length);
            await upload.CopyToAsync(buffer, cancellationToken);
            var bytes = buffer.ToArray();
            var type = MenuPhoto.DetectContentType(bytes);
            if (type is null)
            {
                ModelState.AddModelError(nameof(form.Photos), "Chỉ nhận ảnh JPG, PNG hoặc WebP.");
                return MenuFormView(form);
            }

            if (!MenuPhotoThumbnail.TryCreate(bytes, out var thumbnail))
            {
                ModelState.AddModelError(nameof(form.Photos), "Ảnh bị lỗi hoặc vượt quá 24 triệu điểm ảnh.");
                return MenuFormView(form);
            }

            photos.Add(new MenuPhoto
            {
                MenuItemId = item.Id,
                Position = ++nextPosition,
                ContentType = type,
                Content = bytes,
                Thumbnail = thumbnail
            });
        }

        if (photos.Count > 0 && photos[0].Position == 1)
            item.ImageUrl = Url.Action("Photo", "Menu", new { id = photos[0].Id })!;

        item.Name = form.Name.Trim();
        item.Description = form.Description?.Trim() ?? "";
        item.CategoryId = categoryId;
        item.Price = form.Price ?? 0;
        SetSize(item, "M", form.MediumPrice);
        SetSize(item, "L", form.LargePrice);
        SetSize(item, "XL", form.ExtraLargePrice);
        if (id is null)
            database.MenuItems.Add(item);

        if (newCategory != null)
            database.Categories.Add(newCategory);
        database.MenuPhotos.AddRange(photos);
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException error) when (newCategory != null &&
            error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            await transaction.RollbackAsync(cancellationToken);
            ModelState.AddModelError(nameof(form.NewCategoryName), "Danh mục vừa được thêm. Vui lòng chọn danh mục đó và lưu lại.");
            return MenuFormView(form);
        }
        TempData["Success"] = "Đã lưu món.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(string id, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var deleted = await database.Categories.Where(category => category.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
            return NotFound("Danh mục đã bị xóa hoặc không tồn tại.");

        if (await database.MenuItems.AnyAsync(item => item.CategoryId == id, cancellationToken))
            return Conflict("Danh mục còn món. Hãy chuyển các món sang danh mục khác trước khi xóa.");

        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private void LoadCategories() =>
        ViewData["Categories"] = database.Categories.AsNoTracking().OrderBy(category => category.Name).ToList();

    private IActionResult MenuFormView(AdminMenuForm form)
    {
        LoadCategories();
        if (Request.Headers["X-Menu-Dialog"] == "1")
        {
            ViewData["MenuDialog"] = true;
            return PartialView("_MenuForm", form);
        }

        return View("Edit", form);
    }

    [HttpPost]
    public IActionResult SetStock(string id, int? originalQuantity, int? quantity,
        string? q, string? category, int page = 1, string? stockFilter = null, int stockPage = 1, string? state = null)
    {
        if (!ModelState.IsValid || quantity is null or < 0)
        {
            TempData["StockMessage"] = "Vui lòng nhập số lượng nguyên từ 0 trở lên.";
        }
        else
        {
            var updated = database.MenuItems
                .Where(item => item.Id == id && item.StockQuantity == originalQuantity)
                .ExecuteUpdate(update => update
                    .SetProperty(item => item.StockQuantity, quantity)
                    .SetProperty(item => item.IsSoldOut, quantity == 0));
            if (updated == 1)
                TempData["StockMessage"] = "Đã lưu số lượng tồn kho.";
            else
                TempData["StockMessage"] = "Tồn kho vừa thay đổi hoặc món đã bị xóa. Vui lòng kiểm tra lại.";
        }

        return RedirectToAction(nameof(Index), controllerName: null, routeValues: new { q, category, page, stockFilter, stockPage, state }, fragment: "stock-dialog");
    }

    [HttpPost]
    public IActionResult SetLoyalty(int? requiredOrders, int? discountPercent, int? registrationBonusPoints)
    {
        if (registrationBonusPoints is null or < 0)
        {
            TempData["LoyaltyMessage"] = "Số điểm tặng phải là số nguyên từ 0 trở lên.";
        }
        else if (!ModelState.IsValid || requiredOrders is null or < 1 || discountPercent is null or < 0 or > 100)
        {
            TempData["LoyaltyMessage"] = "Nhập ít nhất 1 điểm và mức giảm từ 0 đến 100%.";
        }
        else
        {
            database.LoyaltySettings.Where(rule => rule.Id == LoyaltySettings.SettingsId)
                .ExecuteUpdate(update => update
                    .SetProperty(rule => rule.RegistrationBonusPoints, registrationBonusPoints.Value)
                    .SetProperty(rule => rule.RequiredOrders, requiredOrders.Value)
                    .SetProperty(rule => rule.DiscountPercent, discountPercent.Value));
            TempData["LoyaltyMessage"] = "Đã lưu ưu đãi khách hàng thân thiết.";
        }

        return RedirectToAction(nameof(Index), controllerName: null, routeValues: null, fragment: "loyalty-dialog");
    }

    [HttpPost]
    public IActionResult SetPromotion(string id, bool isHot, bool hasDiscount, int? discountPercent, string? q, string? category, string? state, int page = 1)
    {
        if (!ModelState.IsValid || (hasDiscount && discountPercent is null or < 1 or > 100))
        {
            TempData["Error"] = "Nhập mức giảm từ 1 đến 100%.";
            return RedirectToAction(nameof(Index), new { q, category, state, page });
        }

        var discount = hasDiscount ? discountPercent : null;
        var updated = database.MenuItems.Where(item => item.Id == id)
            .ExecuteUpdate(update => update
                .SetProperty(item => item.IsHot, isHot)
                .SetProperty(item => item.DiscountPercent, discount));
        if (updated == 0)
            return NotFound();

        TempData["Success"] = "Đã lưu khuyến mãi của món.";
        return RedirectToAction(nameof(Index), new { q, category, state, page });
    }

    [HttpPost]
    public IActionResult SetMenuPaused(string id, bool? paused, string? q, string? category, string? state, int page = 1)
    {
        if (!ModelState.IsValid || paused is not bool isPaused)
            return BadRequest();

        var updated = database.MenuItems.Where(item => item.Id == id)
            .ExecuteUpdate(update => update.SetProperty(item => item.IsPaused, isPaused));
        if (updated == 0)
            return NotFound();

        TempData["Success"] = isPaused ? "Đã ngừng bán món." : "Đã bỏ tạm ngừng bán.";
        return RedirectToAction(nameof(Index), new { q, category, state, page });
    }

    [HttpPost]
    public IActionResult Delete(string id, string? q, string? category, string? state, int page = 1)
    {
        // A checkout updates the same menu row before inserting its order. Wait for
        // that transaction before reading reservations, and hold the lock until delete.
        using var transaction = database.Database.BeginTransaction();
        var item = database.Database.IsSqlServer()
            ? FindMenuItemForUpdate(id)
            : database.MenuItems.SingleOrDefault(item => item.Id == id);
        if (item is null)
            return NotFound();

        if (database.Orders.Any(order =>
                (order.Status == OrderStatus.Pending || order.Status == OrderStatus.Preparing ||
                 order.Status == OrderStatus.Shipping) &&
                order.Items.Any(line => line.ItemId == id && line.StockDeducted)))
        {
            TempData["Error"] = "Món còn trong đơn đang xử lý. Hãy tạm ngừng bán để vẫn có thể hoàn kho khi hủy đơn.";
            return RedirectToAction(nameof(Index), new { q, category, state, page });
        }

        database.MenuItems.Remove(item);
        database.SaveChanges();
        transaction.Commit();
        TempData["Success"] = "Đã xóa món.";
        return RedirectToAction(nameof(Index), new { q, category, state, page });
    }

    [HttpPost]
    public IActionResult DeletePhoto(string id, Guid? photoId)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        using var transaction = database.Database.BeginTransaction();
        var item = FindMenuItemForUpdate(id);
        if (item is null)
            return NotFound();

        var photos = GetSavedPhotos(item);
        var photo = photos.Find(entry => entry.Id == photoId);
        if (photo is null)
            return NotFound();

        if (photo.Id is Guid uploadedId)
            database.MenuPhotos.Remove(new MenuPhoto { Id = uploadedId });
        if (photo.IsCover)
            item.ImageUrl = photos.FirstOrDefault(entry => entry.Id != photoId)?.Url ?? MenuItem.PlaceholderImage;

        database.SaveChanges();
        transaction.Commit();
        TempData["Success"] = "Đã xóa ảnh.";
        return RedirectToAction(nameof(Edit), controllerName: null, routeValues: new { id }, fragment: "edit-photos");
    }

    // Serialize edits, photo changes and deletion against order stock updates.
    private MenuItem? FindMenuItemForUpdate(string id) =>
        database.MenuItems.FromSqlInterpolated($"SELECT * FROM dbo.MenuItems WITH (UPDLOCK) WHERE Id = {id}")
            .SingleOrDefault();

    private List<AdminMenuPhoto> GetSavedPhotos(MenuItem item)
    {
        var ids = database.MenuPhotos.Where(photo => photo.MenuItemId == item.Id)
            .OrderBy(photo => photo.Position).ThenBy(photo => photo.Id)
            .Select(photo => photo.Id).ToList();

        if (ids.Count == 0 && !string.IsNullOrWhiteSpace(item.ImageUrl) && item.ImageUrl != MenuItem.PlaceholderImage)
            return [new AdminMenuPhoto(null, item.ImageUrl, true)];

        return ids.Select((id, index) =>
            new AdminMenuPhoto(id, Url.Action("Photo", "Menu", new { id })!, index == 0)).ToList();
    }

    private static void SetSize(MenuItem item, string label, int? price)
    {
        var size = item.Sizes.SingleOrDefault(size => size.Label == label);
        if (price is null)
        {
            if (size is not null)
                item.Sizes.Remove(size);
        }
        else if (size is null)
            item.Sizes.Add(new MenuSize { Label = label, Price = price.Value });
        else
            size.Price = price.Value;
    }
}
