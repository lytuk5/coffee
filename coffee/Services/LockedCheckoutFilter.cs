using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace CafeDuaHau.Services;

// A native form posted just after revocation fails before the checkout action runs.
// Only replace the error page. Never retry the POST or bypass token validation.
public sealed class LockedCheckoutFilter(SessionLockNotices notices) : IAsyncAlwaysRunResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var http = context.HttpContext;
        var headers = http.Request.Headers;
        if (context.Result is IAntiforgeryValidationFailedResult &&
            headers["Sec-Fetch-Dest"] == "document" && headers["Sec-Fetch-Site"] == "same-origin" &&
            http.User.Identity?.IsAuthenticated != true)
        {
            var form = http.Features.Get<IFormFeature>()?.Form;
            var locked = await notices.ForTabAsync(http, form?["checkoutScope"].ToString());
            if (locked != null)
            {
                context.Result = new ViewResult
                {
                    ViewName = "CheckoutLocked",
                    ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
                    {
                        ["CheckoutLock"] = locked
                    }
                };
            }
        }
        await next();
    }
}
