namespace CafeDuaHau.Models;

public partial class CustomerCart
{
    public CustomerCart()
    {
        ItemsJson = "[]";
        Revision = Guid.NewGuid();
    }
}
