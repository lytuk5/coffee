using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace CafeDuaHau.Services;

public sealed class CartConflictException : Exception { }

public sealed class CartConflictFilter(ITempDataDictionaryFactory tempData) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not CartConflictException) return;
        var http = context.HttpContext;
        tempData.GetTempData(http)["Error"] = "Giỏ hàng vừa thay đổi trên thiết bị khác. Vui lòng kiểm tra lại trước khi tiếp tục.";
        context.Result = http.Request.Headers["X-Cart-Update"] == "1"
            ? new ConflictResult()
            : new RedirectToActionResult("Index", "Cart", null);
        context.ExceptionHandled = true;
    }
}
