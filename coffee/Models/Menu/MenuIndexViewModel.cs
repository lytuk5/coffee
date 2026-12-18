namespace CafeDuaHau.Models;

public class MenuIndexViewModel
{
    public const int PageSize = 18;
    public int TotalItems { get; set; }
    public string Sort { get; set; } = "popular";
    public string BannerTitle { get; set; } = "Tươi mát mỗi ngày, đậm đà vị tự nhiên";
    public string BannerIntro { get; set; } = "Trải nghiệm hương vị độc đáo từ cà phê phin mộc và dưa hấu tươi mát.";
    public List<Category> Categories { get; set; } = new();
    public List<MenuItem> Items { get; set; } = new();
    public Dictionary<string, string> CardImages { get; set; } = new();
    public Dictionary<string, long> SoldQuantities { get; set; } = new();
    public string ActiveCategory { get; set; } = "all";
    public string Keyword { get; set; } = "";
    public int Page { get; set; } = 1;
    public int PageCount { get; set; } = 1;
}
