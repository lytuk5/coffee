using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Controllers;

public partial class AccountController
{
    [HttpPost, Authorize(Roles = "Customer"), ValidateAntiForgeryToken]
    public IActionResult TransferCart(Guid guestRevision, Guid accountRevision, string[] choices,
        bool keepSeparate, string? returnUrl)
    {
        var offer = cart.GuestOffer();
        if (offer == null || offer.Revision != guestRevision)
            throw new CartConflictException();
        if (keepSeparate)
        {
            cart.DismissGuestCart();
            TempData["Success"] = "Đã giữ riêng giỏ khách trên trình duyệt này.";
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Menu");
        }

        if (!ModelState.IsValid || accountRevision != offer.AccountRevision ||
            !cart.TransferGuestCart(offer, choices))
            TempData["Error"] = "Chưa chuyển món. Hãy chọn lại và kiểm tra giá, số lượng còn bán và giỏ tài khoản.";
        else
            TempData["Success"] = "Đã chuyển các món bạn chọn vào giỏ tài khoản.";
        return RedirectToAction("Index", "Cart");
    }
}
