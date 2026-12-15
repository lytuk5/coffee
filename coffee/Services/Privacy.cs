namespace CafeDuaHau.Services;

public static class Privacy
{
    public static string Phone(string? number) => number is { Length: > 4 } ? "•••• ••" + number[^4..] : "••••";
}
