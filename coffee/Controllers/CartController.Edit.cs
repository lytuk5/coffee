using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

public partial class CartController
{
    [HttpPost]
    public IActionResult EditLine(string key, Guid revision, int editCount, string? size, int? sugar, int? ice,
        string? note, string expectedName, int? expectedPrice, bool? drink)
    {
        var items = cart.GetItems();
        if (revision == Guid.Empty || revision != cart.GetVersion()) return StaleCart(items);

        // Cart keys include notes. Browsers submit form line breaks as CRLF.
        var line = items.Find(i => i.Key == key);
        if (line == null && key != null)
        {
            var normalized = key.ReplaceLineEndings();
            var matches = items.Where(i => i.Key.ReplaceLineEndings() == normalized).ToList();
            if (matches.Count == 1) line = matches[0];
        }
        if (line == null) return StaleCart(items);

        IActionResult Reject(string message)
        {
            TempData["Error"] = message;
            return CartResponse(items);
        }

        if (!ModelState.IsValid || editCount < 1 || editCount > line.Quantity || note?.Length > 200 ||
            sugar is not (null or 0 or 25 or 50 or 75 or 100) || ice is not (null or 0 or 25 or 50 or 75 or 100))
            return Reject("Kiểm tra số phần, tùy chọn và ghi chú tối đa 200 ký tự.");

        var item = database.MenuItems.AsNoTracking().SingleOrDefault(i => i.Id == line.ItemId);
        if (item == null || !item.IsAvailable)
            return Reject("Quán đã ngừng bán món này. Vui lòng xóa món khỏi giỏ.");
        if (item.StockQuantity is int stock && QuantityInCart(items, line) > stock)
            return Reject($"Món này chỉ còn {stock} phần. Hãy giảm số lượng trong giỏ trước khi sửa.");

        // Only the current menu determines the price. A stale selection must be reviewed again.
        if (item.GetUnitPrice(size) is not int price || price != expectedPrice || item.Name != expectedName ||
            drink != item.HasDrinkOptions || (!item.HasDrinkOptions && (sugar.HasValue || ice.HasValue)))
            return Reject("Giá hoặc tùy chọn món đã thay đổi. Vui lòng mở lại phần sửa món để kiểm tra.");

        var replacement = new CartItem
        {
            ItemId = item.Id, Name = item.Name, ImageUrl = item.ImageUrl, Price = price,
            Size = size, Sugar = sugar, Ice = ice, Note = note?.Trim() ?? "", Quantity = editCount
        };
        if (line.Key == replacement.Key) return CartResponse(items);

        var existing = items.Find(i => i.Key == replacement.Key);
        var split = editCount < line.Quantity;
        if (split && InvalidSelection(line, item, out _) != null)
            return Reject("Tùy chọn cũ đã ngừng bán. Hãy sửa toàn bộ số phần của dòng này.");
        if (existing == null && split && items.Count >= CartService.MaxLines)
            return Reject("Giỏ đã có 50 dòng. Hãy sửa cả dòng hoặc bỏ bớt món trước khi tách.");
        if (existing != null && existing.Quantity + editCount > 99)
            return Reject("Gộp các phần cùng tùy chọn sẽ vượt quá 99 phần. Hãy giảm số lượng trước.");

        var index = items.IndexOf(line);
        if (split) line.Quantity -= editCount;
        else items.RemoveAt(index);
        if (existing == null)
            items.Insert(split ? index + 1 : index, replacement);
        else
        {
            replacement.Quantity += existing.Quantity;
            items[items.IndexOf(existing)] = replacement;
        }

        cart.Save(items);
        ViewData["EditedKey"] = replacement.Key;
        ViewData["EditedMessage"] = existing != null ? $"Đã gộp thành {replacement.Quantity} phần cùng tùy chọn." :
            split ? $"Đã tách và sửa {editCount} phần." : "Đã cập nhật món.";
        return CartResponse(items);
    }
}
