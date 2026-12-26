namespace CafeDuaHau.Models;

public partial class MenuItem
{
    public const string PlaceholderImage = "/images/menu/placeholder.svg";

    public MenuItem()
    {
        Id = Name = Description = CategoryId = ImageUrl = "";
    }

    public bool HasDrinkOptions => CategoryId != "banh";

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsAvailable => !IsPaused && !IsSoldOut;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string AvailabilityLabel => IsPaused ? "Ngừng bán" : IsSoldOut ? "Hết hàng" : "Còn hàng";

    public int SalePrice(int regularPrice) =>
        (int)Math.Round(regularPrice * (100m - (DiscountPercent ?? 0)) / 100m, MidpointRounding.AwayFromZero);

    public int? GetUnitPrice(string? size)
    {
        int? regularPrice = HasSizes
            ? Sizes.Find(option => option.Label == size)?.Price
            : size == null ? Price : null;
        return regularPrice is int price ? SalePrice(price) : null;
    }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool HasSizes => Sizes.Count > 0;
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int BasePrice => HasSizes ? (Sizes.FirstOrDefault(s => s.Label == "M")?.Price ?? Sizes[0].Price) : Price;
}
