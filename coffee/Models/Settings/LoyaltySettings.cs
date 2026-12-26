namespace CafeDuaHau.Models;

public class LoyaltySettings
{
    public const int SettingsId = 1;
    public int Id { get; set; } = SettingsId;
    public int RegistrationBonusPoints { get; set; }
    public int RequiredOrders { get; set; } = 5;
    public int DiscountPercent { get; set; }
}
