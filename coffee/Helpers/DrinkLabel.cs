namespace CafeDuaHau.Helpers;

public static class DrinkLabel
{
    public static string Format(int? sugar, int? ice, string? topping = null) =>
        string.Join(" · ", new[] { sugar.HasValue ? $"Đường {sugar}%" : null,
            ice.HasValue ? $"Đá {ice}%" : null, topping }.Where(s => s != null));
}
