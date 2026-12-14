namespace CafeDuaHau.Services;

public static class MenuImages
{
    public static string Existing(IWebHostEnvironment environment, string url) =>
        url.StartsWith("/images/menu/", StringComparison.OrdinalIgnoreCase) &&
        !environment.WebRootFileProvider.GetFileInfo(url.TrimStart('/')).Exists
            ? "/images/menu/placeholder.svg"
            : url;
}
