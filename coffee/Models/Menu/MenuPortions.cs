namespace CafeDuaHau.Models;

// Stock applies across sizes, recipes and individual notes. A cart does not reserve stock.
public sealed record MenuPortions(string Id, [property: System.Text.Json.Serialization.JsonIgnore] int? Stock, int Selected)
{
    public int Maximum => Stock is int remaining ? Math.Clamp(remaining - Selected, 0, 99) : 99;

    public string Hint => (Selected, Maximum) switch
    {
        (0, 0) => "Tạm hết món",
        (> 0, 0) => $"Đã có {Selected} phần trong giỏ · Không thể thêm",
        (> 0, < 99) => $"Trong giỏ {Selected} · Thêm tối đa {Maximum} phần",
        (> 0, _) => $"Trong giỏ {Selected} phần",
        (0, <= 5) => $"Còn {Maximum} phần",
        _ => ""
    };
}
