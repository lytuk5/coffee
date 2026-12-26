namespace CafeDuaHau.Models;

public partial class LoyaltySettings
{
    public const int SettingsId = 1;

    public LoyaltySettings()
    {
        Id = SettingsId;
        RequiredOrders = 5;
    }
}
