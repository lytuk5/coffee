namespace CafeDuaHau.Models;

public partial class SavedAddress
{
    // The address editor uses Guid.Empty until EF adds the new row.
    public SavedAddress() => Address = "";
}
