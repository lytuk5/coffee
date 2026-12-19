using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Services;

public static class MenuImages
{
    public static string Existing(IWebHostEnvironment environment, string url)
    {
        if (!url.StartsWith("/images/Menu/", StringComparison.OrdinalIgnoreCase)) return url;
        url = "/images/Menu/" + url["/images/Menu/".Length..];
        var catalog = $"images/catalog/{Path.GetFileNameWithoutExtension(url)}.jpg";
        if (environment.WebRootFileProvider.GetFileInfo(catalog).Exists) return "/" + catalog;
        return environment.WebRootFileProvider.GetFileInfo(url.TrimStart('/')).Exists
            ? url : "/images/Menu/placeholder.svg";
    }

    public static string Thumbnail(IWebHostEnvironment environment, Microsoft.AspNetCore.Mvc.IUrlHelper url, string originalUrl)
    {
        var lastSlash = originalUrl.LastIndexOf('/');
        if (url.IsLocalUrl(originalUrl) && lastSlash > 0 &&
            originalUrl.AsSpan(0, lastSlash).EndsWith("/Menu/Photo", StringComparison.OrdinalIgnoreCase) &&
            Guid.TryParse(originalUrl.AsSpan(lastSlash + 1), out var id))
            return url.Action("Thumbnail", "Menu", new { id })!;

        if (originalUrl.StartsWith("/images/Menu/", StringComparison.OrdinalIgnoreCase))
        {
            var name = Path.GetFileNameWithoutExtension(originalUrl);
            var catalog = $"images/catalog/{name}.jpg";
            if (environment.WebRootFileProvider.GetFileInfo(catalog).Exists)
                return url.Content("~/" + catalog);
            var path = $"images/Menu/Thumbs/{name}.webp";
            if (environment.WebRootFileProvider.GetFileInfo(path).Exists)
                return url.Content("~/" + path);
        }

        return Existing(environment, originalUrl);
    }
}
