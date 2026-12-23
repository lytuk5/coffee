using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Controllers;

public class MenuController(CafeDbContext database, IWebHostEnvironment environment, ILogger<MenuController> logger) : Controller
{
    private static readonly SemaphoreSlim LegacyThumbnailLock = new(1);
    private string BannerPath => Path.Combine(environment.ContentRootPath, "App_Data", "menu-banner");
    private string HeroPath => BannerPath + ".hero";
    private string BannerIntroPath => BannerPath + ".txt";
    private string BannerCopyPath => BannerPath + ".json";
    private sealed record BannerCopy(string Title, string Intro);

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Banner(CancellationToken cancellationToken)
    {
        try
        {
            var content = await System.IO.File.ReadAllBytesAsync(HeroPath, cancellationToken);
            if (MenuPhoto.DetectContentType(content) is string contentType)
            {
                Response.Headers["X-Content-Type-Options"] = "nosniff";
                return File(content, contentType);
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "Could not read the custom banner image. Using the default image.");
        }

        return LocalRedirect(Url.Content("~/images/catalog/banner.jpg"));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UpdateBanner(IFormFile? image, CancellationToken cancellationToken)
    {
        if (image is null || image.Length is <= 0 or > 5 * 1024 * 1024)
        {
            TempData["Error"] = "Chọn ảnh banner có dung lượng tối đa 5 MB.";
            return RedirectToAction(nameof(Index));
        }

        using var buffer = new MemoryStream((int)image.Length);
        await image.CopyToAsync(buffer, cancellationToken);
        var content = buffer.ToArray();
        if (MenuPhoto.DetectContentType(content) is null)
        {
            TempData["Error"] = "Chỉ nhận ảnh JPG, PNG hoặc WebP.";
            return RedirectToAction(nameof(Index));
        }

        await SaveBannerFileAsync(HeroPath, content, cancellationToken);
        TempData["Success"] = "Đã cập nhật ảnh banner.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateBannerIntro(string? title, string? intro, CancellationToken cancellationToken)
    {
        title = title?.Trim();
        intro = intro?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > 60)
            TempData["Error"] = "Tiêu đề banner cần có từ 1 đến 60 ký tự.";
        else if (string.IsNullOrEmpty(intro) || intro.Length > 160)
            TempData["Error"] = "Câu giới thiệu cần có từ 1 đến 160 ký tự.";
        else
        {
            var content = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new BannerCopy(title, intro));
            await SaveBannerFileAsync(BannerCopyPath, content, cancellationToken);
            TempData["Success"] = "Đã cập nhật nội dung banner.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static async Task SaveBannerFileAsync(string path, byte[] content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            await System.IO.File.WriteAllBytesAsync(temporaryPath, content, cancellationToken);
            System.IO.File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            System.IO.File.Delete(temporaryPath);
        }

    }

    [HttpGet, AllowAnonymous, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Hours(CancellationToken cancellationToken)
    {
        var shop = await database.OnlineSettings.AsNoTracking()
            .Where(s => s.Id == 1)
            .Select(s => new OnlineSettings { Paused = s.Paused, Opens = s.Opens, Closes = s.Closes })
            .SingleAsync(cancellationToken);
        return Json(StoreHours.Current(shop));
    }

    // GET /  hoặc  /Menu?category=ca-phe&q=sữa
    public async Task<IActionResult> Index(string? category, string? q, int page = 1, string? sort = null,
        bool available = false, bool discount = false, CancellationToken cancellationToken = default)
    {
        var active = string.IsNullOrWhiteSpace(category) ? "all" : category;
        var keyword = System.Text.RegularExpressions.Regex.Replace(q?.Trim() ?? "", @"\s+", " ");

        var items = database.MenuItems.AsNoTracking();

        if (active != "all")
            items = items.Where(item => EF.Functions.Collate(item.CategoryId, "Latin1_General_100_BIN2") == active);

        if (available)
            items = items.Where(item => !item.IsPaused && !item.IsSoldOut && (item.StockQuantity == null || item.StockQuantity > 0));
        if (discount)
            items = items.Where(item => item.DiscountPercent > 0);
        ViewData["Available"] = available;
        ViewData["Discount"] = discount;

        // Match words independently, including e.g. "tra cam sa" in "Trà đào cam sả".
        // Bound the number of SQL predicates for arbitrary search strings.
        var terms = System.Text.RegularExpressions.Regex.Replace(keyword, @"(?i)\bcaf[eé]\b", "ca phe")
            .Replace('đ', 'd').Replace('Đ', 'D').Split(' ', 10, StringSplitOptions.RemoveEmptyEntries);
        foreach (var search in terms.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            items = items.Where(item => EF.Functions.Collate(item.Name.Replace("đ", "d").Replace("Đ", "D"), "Latin1_General_100_CI_AI").Contains(search));
        }

        const int pageSize = MenuIndexViewModel.PageSize;
        sort = sort is "low" or "high" or "name" ? sort : "popular";
        var itemCount = await items.CountAsync(cancellationToken);
        var pageCount = Math.Max(1, (int)Math.Ceiling(itemCount / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var ordered = items.OrderBy(item => item.IsPaused || item.IsSoldOut || item.StockQuantity == 0);
        if (sort == "popular")
        {
            var sales = database.Orders.Where(o => o.Status == OrderStatus.Delivered).SelectMany(o => o.Items);
            ordered = ordered.ThenByDescending(item => sales.Where(line => line.ItemId == item.Id)
                .Sum(line => (long)line.Quantity)).ThenByDescending(item => item.IsHot);
        }
        else if (sort is "low" or "high")
        {
            var direction = sort == "low" ? 1 : -1;
            // Match the lowest displayed size price, rounded as in MenuItem.SalePrice.
            ordered = ordered.ThenBy(item => direction *
                (((long)(item.Sizes.Min(s => (int?)s.Price) ?? item.Price) * (100 - (item.DiscountPercent ?? 0)) + 50) / 100));
        }
        List<MenuItem> visibleItems = itemCount == 0 ? [] : await ordered
            .ThenBy(item => item.Name).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var ids = visibleItems.Select(item => item.Id).ToList();
        var soldQuantities = ids.Count == 0
            ? new Dictionary<string, long>()
            : await database.Orders.Where(order => order.Status == OrderStatus.Delivered)
                .SelectMany(order => order.Items)
                .Where(line => ids.Contains(line.ItemId))
                .GroupBy(line => line.ItemId)
                .Select(group => new { Id = group.Key, Quantity = group.Sum(line => (long)line.Quantity) })
                .ToDictionaryAsync(group => group.Id, group => group.Quantity, cancellationToken);

        var model = new MenuIndexViewModel
        {
            Categories = await database.Categories.AsNoTracking().OrderBy(category => category.Name).ToListAsync(cancellationToken),
            Items = visibleItems,
            CardImages = visibleItems.ToDictionary(item => item.Id, item => Services.MenuImages.Thumbnail(environment, Url, item.ImageUrl)),
            SoldQuantities = soldQuantities,
            ActiveCategory = active,
            Keyword = keyword,
            Page = page,
            TotalItems = itemCount,
            Sort = sort,
            PageCount = pageCount
        };

        try
        {
            if (System.IO.File.Exists(BannerCopyPath))
            {
                var content = await System.IO.File.ReadAllTextAsync(BannerCopyPath, cancellationToken);
                var copy = System.Text.Json.JsonSerializer.Deserialize<BannerCopy>(content);
                if (copy is not null && !string.IsNullOrWhiteSpace(copy.Title) && !string.IsNullOrWhiteSpace(copy.Intro))
                {
                    model.BannerTitle = copy.Title;
                    model.BannerIntro = copy.Intro;
                }
                else
                    logger.LogWarning("Custom banner content is incomplete. Using the default copy.");
            }
            else
                model.BannerIntro = await System.IO.File.ReadAllTextAsync(BannerIntroPath, cancellationToken);
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            logger.LogWarning(error, "Could not read custom banner content. Using the default copy.");
        }

        return View(model);
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Portions([FromServices] CartService cart, [FromQuery] string[] ids,
        CancellationToken cancellationToken)
    {
        if (ids.Length is 0 or > MenuIndexViewModel.PageSize || ids.Any(id => string.IsNullOrEmpty(id) || id.Length > 32))
            return BadRequest();
        var rows = await database.MenuItems.AsNoTracking().Where(item => ids.Contains(item.Id))
            .Select(item => new { item.Id, Stock = item.IsSoldOut || item.IsPaused ? 0 : item.StockQuantity })
            .ToListAsync(cancellationToken);
        var selected = cart.GetItems().ToLookup(i => i.ItemId);
        return Json(new
        {
            scope = CustomerIdentity.ViewScope(User),
            items = rows.Select(row => new MenuPortions(row.Id, row.Stock, selected[row.Id].Sum(i => i.Quantity)))
        });
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(string id, int? rating = null, int page = 1,
        CancellationToken cancellationToken = default)
    {
        var details = await database.MenuItems.AsNoTracking().Where(item => item.Id == id)
            .LeftJoin(database.Categories, item => item.CategoryId, category => category.Id,
                (item, category) => new { Item = item, CategoryName = category == null ? null : category.Name })
            .SingleOrDefaultAsync(cancellationToken);
        if (details is null)
            return NotFound();

        var item = details.Item;
        ViewData["CategoryName"] = details.CategoryName;

        var photoIds = await database.MenuPhotos
            .Where(photo => photo.MenuItemId == id)
            .OrderBy(photo => photo.Position).ThenBy(photo => photo.Id)
            .Select(photo => photo.Id).ToListAsync(cancellationToken);
        var photos = photoIds.Select(photoId => Url.Action(nameof(Photo), new { id = photoId })!).ToList();
        if (photos.Count == 0)
            photos.Add(Services.MenuImages.Existing(environment, item.ImageUrl));

        var reviewsQuery = database.MenuReviews.Where(review => review.MenuItemId == id);
        var ratingCounts = await reviewsQuery.GroupBy(review => review.Rating)
            .Select(group => new { Rating = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Rating, group => group.Count, cancellationToken);
        int? selectedRating = rating is >= 1 and <= 5 ? rating : null;
        var visibleCount = selectedRating.HasValue
            ? ratingCounts.GetValueOrDefault(selectedRating.Value)
            : ratingCounts.Values.Sum();
        const int pageSize = 10;
        var pageCount = Math.Max(1, (int)Math.Ceiling(visibleCount / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        if (selectedRating.HasValue)
            reviewsQuery = reviewsQuery.Where(review => review.Rating == selectedRating.Value);

        List<MenuReviewEntry> reviews = visibleCount == 0 ? [] : await
            (from review in reviewsQuery
             join customer in database.CustomerAccounts on review.CustomerAccountId equals customer.Id
             orderby review.CreatedAt descending, review.CustomerAccountId
             select new MenuReviewEntry(review.CustomerAccountId, customer.UserName, review.Rating, review.Comment, review.CreatedAt))
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        Guid? customerId = User.IsInRole("Customer") ? CustomerIdentity.GetId(User) : null;
        ViewData["ReviewCustomerId"] = customerId;
        var canReview = customerId.HasValue && await CanReviewAsync(id, customerId.Value, cancellationToken);
        return View(new MenuDetailsViewModel(item, photos, reviews, canReview, selectedRating, ratingCounts, page, pageCount));
    }

    [HttpGet]
    public async Task<IActionResult> Photo(Guid id, CancellationToken cancellationToken)
    {
        var photo = await database.MenuPhotos.Where(photo => photo.Id == id)
            .Select(photo => new { photo.Content, photo.ContentType }).SingleOrDefaultAsync(cancellationToken);
        return photo is null ? NotFound() : ServePhoto(photo.Content, photo.ContentType);
    }

    [HttpGet]
    public async Task<IActionResult> Thumbnail(Guid id, CancellationToken cancellationToken)
    {
        var query = database.MenuPhotos.Where(photo => photo.Id == id);
        var photo = await query.Select(photo => new { photo.Thumbnail }).SingleOrDefaultAsync(cancellationToken);
        if (photo is null)
            return NotFound();
        if (photo.Thumbnail is { Length: > 0 } thumbnail)
            return ServePhoto(thumbnail, "image/webp");
        if (photo.Thumbnail is not null)
            return await Photo(id, cancellationToken);

        // A single conversion at a time bounds decoding memory for older photos.
        await LegacyThumbnailLock.WaitAsync(cancellationToken);
        try
        {
            photo = await query.Select(photo => new { photo.Thumbnail }).SingleOrDefaultAsync(cancellationToken);
            if (photo is null)
                return NotFound();
            if (photo.Thumbnail is { Length: > 0 } saved)
                return ServePhoto(saved, "image/webp");

            var original = await query.Select(photo => new { photo.Content, photo.ContentType }).SingleOrDefaultAsync(cancellationToken);
            if (original is null)
                return NotFound();
            if (photo.Thumbnail is not null)
                return ServePhoto(original.Content, original.ContentType);

            byte[] generated = [];
            if (original.Content.Length <= 5 * 1024 * 1024)
                MenuPhotoThumbnail.TryCreate(original.Content, out generated);
            var updated = await query.Where(photo => photo.Thumbnail == null)
                .ExecuteUpdateAsync(update => update.SetProperty(photo => photo.Thumbnail, generated), cancellationToken);
            if (updated == 0 && !await query.AnyAsync(cancellationToken))
                return NotFound();

            return generated.Length > 0
                ? ServePhoto(generated, "image/webp")
                : ServePhoto(original.Content, original.ContentType);
        }
        finally
        {
            LegacyThumbnailLock.Release();
        }
    }

    private FileContentResult ServePhoto(byte[] bytes, string contentType)
    {
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "public, max-age=86400";
        return File(bytes, contentType);
    }



    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Review(string id, MenuReviewForm form, bool fromOrders = false, int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (!await database.MenuItems.AnyAsync(item => item.Id == id, cancellationToken))
            return NotFound();

        var customerId = CustomerIdentity.GetId(User);
        if (!await CanReviewAsync(id, customerId, cancellationToken))
            TempData["Error"] = "Bạn chỉ có thể đánh giá một lần cho mỗi món đã nhận.";
        else if (!ModelState.IsValid)
            TempData["Error"] = ModelState.Values.SelectMany(value => value.Errors).First().ErrorMessage;
        else
        {
            // Two tabs may both pass CanReviewAsync. Reserve the unique key during insertion.
            var added = await database.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO MenuReviews(MenuItemId,CustomerAccountId,Rating,Comment,CreatedAt)
                SELECT {id},{customerId},{form.Rating},{form.Comment.Trim()},{DateTime.UtcNow.AddHours(7)}
                WHERE NOT EXISTS (
                    SELECT 1 FROM MenuReviews WITH (UPDLOCK,HOLDLOCK)
                    WHERE MenuItemId={id} AND CustomerAccountId={customerId})
                """, cancellationToken);
            if (added == 1) TempData["Success"] = "Đã gửi đánh giá.";
            else TempData["Error"] = "Bạn đã đánh giá món này.";
        }

        return AfterReview(id, fromOrders, page);
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    public IActionResult EditReview(string id, MenuReviewForm form, bool fromOrders = false, int page = 1)
    {
        var customerId = CustomerIdentity.GetId(User);
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(value => value.Errors).First().ErrorMessage;
            return AfterReview(id, fromOrders, page);
        }

        var updated = database.MenuReviews
            .Where(review => review.MenuItemId == id && review.CustomerAccountId == customerId)
            .ExecuteUpdate(update => update
                .SetProperty(review => review.Rating, form.Rating)
                .SetProperty(review => review.Comment, form.Comment.Trim()));
        if (updated == 0)
            return NotFound();

        TempData["Success"] = "Đã cập nhật đánh giá.";
        return AfterReview(id, fromOrders, page);
    }

    [HttpPost]
    [Authorize(Roles = "Customer,Admin")]
    public IActionResult DeleteReview(string id, Guid? authorId, bool fromOrders = false, int page = 1)
    {
        if (User.IsInRole("Admin"))
        {
            if (!authorId.HasValue)
                return BadRequest();
        }
        else
        {
            var customerId = CustomerIdentity.GetId(User);
            if (authorId.HasValue && authorId.Value != customerId)
                return Forbid();
            authorId = customerId;
        }

        var deleted = database.MenuReviews
            .Where(review => review.MenuItemId == id && review.CustomerAccountId == authorId)
            .ExecuteDelete();
        if (deleted == 0)
            return NotFound();

        TempData["Success"] = "Đã xóa đánh giá.";
        return AfterReview(id, fromOrders, page);
    }

    private IActionResult AfterReview(string id, bool fromOrders, int page) =>
        fromOrders
            ? RedirectToAction("Index", "Orders", new { page })
            : RedirectToAction(nameof(Details), controllerName: null, routeValues: new { id }, fragment: "reviews");

    private Task<bool> CanReviewAsync(string itemId, Guid customerId, CancellationToken cancellationToken) =>
        database.Orders.AnyAsync(order => order.CustomerAccountId == customerId &&
            order.Status == OrderStatus.Delivered && order.Items.Any(item => item.ItemId == itemId) &&
            !database.MenuReviews.Any(review => review.CustomerAccountId == customerId && review.MenuItemId == itemId),
            cancellationToken);
}
