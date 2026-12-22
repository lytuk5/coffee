using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using CafeDuaHau.Controllers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.Security.Claims;
using static CafeDuaHau.Models.OrderStatus;
using static CafeDuaHau.Services.OrderStatusUpdateResult;

void Check(bool ok, string name)
{
    if (!ok) throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name);
}
var shop = new OnlineSettings { Opens = new(22,0), Closes = new(2,0), PricePerKm = 5000, FreeKm = 2, Coupons = "SALE=10" };
Check(shop.Vouchers["sale"] == 10, "19 voucher case");
Check(!shop.IsOpen(new(21,0)), "25 before open");
Check(shop.IsOpen(new(22,0)), "26 at open");
Check(shop.IsOpen(new(0,0)) && shop.IsOpen(new(1,0)), "27 midnight");
Check(!shop.IsOpen(new(2,0)), "28 at close");
shop.Opens = shop.Closes;
var open = shop.IsOpen(new(12,0));
shop.Paused = true;
Check(open && !shop.IsOpen(new(12,0)), "29 pause");
Check(shop.FeeFor(1999)==0 && shop.FeeFor(2000)==0 && shop.FeeFor(2001)==5, "30 delivery fee");

// Local test quote with ephemeral keys. No external routing or persisted keys.
var config=new ConfigurationBuilder().Build();
var protection=new EphemeralDataProtectionProvider();
var routes=new DeliveryRoutes(protection,new(config,null!,null!),new(config,null!,null!));
var pricing=new OnlineSettings { Coupons="SALE=100",PricePerKm=5000, Revision=Guid.NewGuid() };
var model=new CheckoutViewModel { Address="Test, tầng 1, cổng phụ",Voucher="sale",
    CheckoutToken=Guid.NewGuid(),DeliveryPin="10,106" };
model.RouteToken=protection.CreateProtector("CafeDuaHau.Delivery.Quote.v3","Geoapify:drive")
    .ToTimeLimitedDataProtector().Protect(System.Text.Json.JsonSerializer.Serialize(new {
        pricing.Revision,Cart=model.CheckoutToken,model.Address,Pin=model.DeliveryPin,Meters=3000
    }),TimeSpan.FromMinutes(1));
string? Quote()=>CheckoutPricing.Apply(model,40000,pricing,routes,true);
Check(Quote()==null && model.Total==15000 && model.QuotedVoucher==40000,"20 delivery after voucher");
Check(model.Address=="Test, tầng 1, cổng phụ","17 address text");
pricing.PricePerKm=0;
Check(Quote()==null && model.Total==0,"21 zero bill");
pricing.Coupons="SALE=50";
Check(Quote()==null && model.Total==20000 && model.QuotedVoucher==20000,"22 recalculate voucher");
pricing.Paused=true;
Check(Quote()!=null,"closed during checkout");
pricing.Paused=false;
model.CheckoutToken=Guid.NewGuid();
Check(Quote()!=null && model.RouteToken==null,"07 reject stale cart quote");

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
connection.CreateCollation("Latin1_General_100_CI_AS", StringComparer.OrdinalIgnoreCase.Compare);
var options = new DbContextOptionsBuilder<CafeDbContext>().UseSqlite(connection).Options;
using var db = new CafeDbContext(options);
db.Database.EnsureCreated();
db.Database.ExecuteSqlRaw("CREATE TABLE OrderEvents(OrderId TEXT, Actor TEXT, Detail TEXT)");
var repo = new OrderRepository(db);
var account = Guid.NewGuid();
db.CustomerAccounts.Add(new() { Id=account, UserName="demo" });
var item = db.MenuItems.Include(i=>i.Sizes).AsEnumerable().First(i=>!i.HasSizes);
item.StockQuantity=3;
item.IsSoldOut=item.IsPaused=false;
Order Seed(OrderStatus status, int amount=0)
{
    var order = new Order { Id=Guid.NewGuid().ToString("N"), Status=status, CustomerAccountId=account,
        TotalAmount=amount, CustomerPhone="0000000000", PaymentMethod="cash", CreatedAt=new(2026,1,31,23,55,0) };
    db.Orders.Add(order);
    return order;
}
OrderItem Line(string note,int qty=1) => new() { ItemId=item.Id, Name=item.Name, Note=note, Quantity=qty, StockDeducted=true };
var cod=Seed(Pending);
cod.Items.Add(Line("a",2));
var full=Seed(Pending);
full.Items.Add(Line("b"));
var paid=Seed(Cancelled,45000);
paid.TransferConfirmedAtUtc=DateTime.UtcNow;
paid.DeliveredAtUtc=new(2026,1,31,17,10,0);
var delivered=Seed(Delivered,20000);
delivered.DeliveredAtUtc=paid.DeliveredAtUtc;
var free=Seed(Delivered);
free.DeliveredAtUtc=paid.DeliveredAtUtc;
var transfer=Seed(Pending);
transfer.PaymentMethod="transfer";
transfer.TransferReportedAtUtc=DateTime.UtcNow;
var manual=Seed(Pending,30000);
manual.PaymentMethod="transfer";
manual.ManualTransfer=true;
var late=Seed(Pending);
late.CreatedAtUtc=DateTime.UtcNow.AddMinutes(-5);
late.LoyaltyOrdersUsed=2;
var gift=Seed(Delivered);
gift.CustomerAccountId=null;
gift.AssistedCustomerId=account;
var limited=Seed(Cancelled);
limited.Items.Add(Line("allergy",3));
var obsolete=Line("obsolete");
obsolete.Size="not-on-menu";
limited.Items.Add(obsolete);
var old=Seed(Cancelled);
old.Items.AddRange([Line("a"), Line("b"), Line("c")]);
// SQLite cannot generate identity values inside the composite owned key.
int lineId=0;
foreach (var entry in db.ChangeTracker.Entries<OrderItem>())
    entry.Property<int>("Id").CurrentValue=++lineId;
db.SaveChanges();
db.ChangeTracker.Clear();
var feb=new DateTime(2026,2,1);
Check(repo.GetRevenue(feb.AddDays(-1),feb)==0,"49 exclude previous day");
Check(repo.GetRevenue(feb,feb.AddMonths(1))==20000,"50-52 month, free and cancelled");
var stage=repo.Stages(new(account,null),[transfer.Id])[transfer.Id];
Check(stage.Reported && !stage.Confirmed && repo.Stages(new(Guid.NewGuid(),null),[transfer.Id]).Count==0,"31 report, ownership");
int? Stock()=>db.MenuItems.Where(i=>i.Id==item.Id).Select(i=>i.StockQuantity).Single();
Check(repo.SetStatus(cod.Id,Preparing,false,Pending)==Updated,"61 prepare");
Check(repo.SetStatus(cod.Id,Cancelled,false,Pending)==Unchanged && Stock()==3,"61 stale tab");
Check(repo.SetStatus(cod.Id,Cancelled,false,null)==Unchanged,"61 missing stage");
Check(repo.SetStatus(cod.Id,Cancelled,false,Preparing)==Unchanged && Stock()==3,"40 missing usage");
Check(repo.SetStatus(cod.Id,Cancelled,false,Preparing,new() { [item.Id]=3 })==Unchanged && Stock()==3,"40 invalid waste rollback");
Check(repo.SetStatus(cod.Id,Cancelled,false,Preparing,new() { [item.Id]=1 })==Updated && Stock()==4,"61 restore once");
Check(repo.SetStatus(cod.Id,Cancelled,false,Preparing)==Unchanged && Stock()==4,"61 duplicate");
db.MenuItems.Where(i=>i.Id==item.Id).ExecuteUpdate(u=>u.SetProperty(i=>i.StockQuantity,int.MaxValue));
Check(repo.SetStatus(full.Id,Cancelled,false,Pending)==StockLimitExceeded && Stock()==int.MaxValue &&
    db.Orders.Single(o=>o.Id==full.Id).Status==Pending,"41 overflow rollback");
db.MenuItems.Where(i=>i.Id==item.Id).ExecuteUpdate(u=>u.SetProperty(i=>i.StockQuantity,null as int?));
var owner=new OrderOwner(account,null);
Check(repo.Find(gift.Id,owner)==null && repo.GetPoints(account)==1,"13 assisted points without ownership");
Check(repo.Cancel(late.Id,owner,false)==Requested,"37 deadline becomes request");
var ticket=db.Orders.AsNoTracking().Single(o=>o.Id==late.Id).CancellationRequestId!.Value;
Check(repo.ReviewCancellation(late.Id,ticket,true,false,false,false,"demo")==Updated &&
    repo.ReviewCancellation(late.Id,ticket,false,false,false,false,"demo")==Unchanged,"38 only first decision");
Check(repo.GetPoints(account)==3,"24 release points once");
Check(repo.Cancel(manual.Id,owner,true)==Requested && repo.ReportTransfer(manual.Id,owner) &&
    !repo.ReportTransfer(manual.Id,owner),"32 duplicate report");
var request=db.Orders.AsNoTracking().Single(o=>o.Id==manual.Id).CancellationRequestId!.Value;
Check(repo.ReviewCancellation(manual.Id,request,true,false,false,true,"demo")==Unchanged &&
    repo.ReviewCancellation(manual.Id,request,true,false,true,false,"demo")==Unchanged &&
    repo.ReviewCancellation(manual.Id,request,true,false,true,true,"demo")==Updated,"33 stale statement review");
// Compare the actual MVC action and its workbook on a fixed Vietnam day.
{
    using var revenueDb = new CafeDbContext(options);
    using var isolatedSales = revenueDb.Database.BeginTransaction();
    var reportDay = new DateOnly(2024, 1, 1);
    var dayStart = new DateTime(2023, 12, 31, 17, 0, 0);
    var revenueController = new AdminOrdersController(new OrderRepository(revenueDb), revenueDb, null!);
    Order AddSale(DateTime at, int amount, int quantity, int fee=0)
    {
        var sale = new Order { Id=Guid.NewGuid().ToString("N"), Status=Delivered, DeliveredAtUtc=at,
            CustomerPhone="0000000000", PaymentMethod="cash", TotalAmount=amount, DeliveryFee=fee,
            CreatedAt=at, UpdatedAt=at.AddHours(7) };
        var line=Line("QA",quantity);
        line.Price=30000;
        sale.Items.Add(line);
        revenueDb.Orders.Add(sale);
        // SQLite cannot generate the second column of an owned composite key.
        revenueDb.Entry(line).Property<int>("Id").CurrentValue=1;
        return sale;
    }
    AddSale(dayStart.AddSeconds(-1), 30000, 1);
    AddSale(dayStart, 59000, 2, 5000);
    AddSale(dayStart.AddDays(1).AddSeconds(-1), 30000, 1).PaymentMethod="transfer";
    AddSale(dayStart.AddHours(5), 0, 1).DeliveredAtUtc=null;
    AddSale(dayStart.AddDays(1), 10000, 1);
    AddSale(dayStart.AddHours(1), 5000, 1).Status=Cancelled;
    revenueDb.SaveChanges();
    RevenueReport Report() => (RevenueReport)((Microsoft.AspNetCore.Mvc.ViewResult)
        revenueController.Revenue(reportDay,reportDay,null,default).GetAwaiter().GetResult()).Model!;
    var summary=Report();
    Check(summary.Sales.Count==3 && summary.Units==4 && summary.Total==89000 && summary.Cash==59000 &&
        summary.Transfer==30000 && summary.Products.Sum(p=>p.Amount)==84000 && summary.PreviousTotal==30000 &&
        summary.PreviousCount==1 && summary.PreviousUnits==1,"Revenue Vietnam year boundary, discount, legacy and free");
    var file=(Microsoft.AspNetCore.Mvc.FileContentResult)revenueController.Revenue(reportDay,reportDay,"excel",default).GetAwaiter().GetResult();
    using var workbook=new ClosedXML.Excel.XLWorkbook(new MemoryStream(file.FileContents));
    Check(workbook.Worksheet(1).Cell(3,5).GetDouble()==summary.Total &&
        workbook.Worksheet(2).Cell(2,3).GetDouble()==84000 &&
        workbook.Worksheet(3).LastRowUsed()!.RowNumber()==4 &&
        workbook.Worksheet(3).Range("E2:E4").Cells().Sum(c=>c.GetDouble())==summary.Total &&
        workbook.Worksheet(3).Range("F2:F4").Cells().Sum(c=>c.GetDouble())==5000,"Revenue Excel matches displayed model");
    for(int i=0;i<2000;i++) AddSale(dayStart.AddHours(-2),60000,2);
    revenueDb.SaveChanges();
    revenueDb.ChangeTracker.Clear();
    var warm=Report();
    Check(warm.PreviousTotal==120030000 && warm.PreviousCount==2001 && warm.PreviousUnits==4001 &&
        warm.Total==89000,"Revenue prior period 2001 orders");
    var watch=System.Diagnostics.Stopwatch.StartNew();
    long allocated=GC.GetTotalAllocatedBytes(true);
    for(int i=0;i<5;i++) Report();
    Console.WriteLine($"Revenue 5 runs ms={watch.ElapsedMilliseconds} allocated={GC.GetTotalAllocatedBytes(true)-allocated}");
    isolatedSales.Rollback();
}
var empty=new RevenueReport(feb,feb,[]);
using(var book=new ClosedXML.Excel.XLWorkbook(new MemoryStream(empty.Excel())))
    Check(book.Worksheets.Count==3 && book.Worksheet(1).Cell(3,5).GetDouble()==0 &&
        book.Worksheet(3).LastRowUsed()!.RowNumber()==1,"54 empty Excel roundtrip");
var store=new StoreController(db);
var before=db.Orders.Count(o=>o.Status==Pending);
for (int i=0;i<3;i++) Seed(Pending);
var pendingCancel=Seed(Pending);
pendingCancel.CancellationRequestId=Guid.NewGuid();
db.SaveChanges();
using(var summary=System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(
    ((Microsoft.AspNetCore.Mvc.JsonResult)store.Latest()).Value)))
    Check(summary.RootElement.GetProperty("pending").GetInt32()==before+3 &&
        summary.RootElement.GetProperty("cancellations").GetInt32()==1,"62 pending and cancellations");
Check(repo.RecordIncident(full.Id,"contact","10:30",null,null,"demo") &&
    repo.RecordIncident(full.Id,"address","confirm fee",null,null,"demo"),"43-44 delivery log");
Check(repo.RecordIncident(full.Id,"refused","demo",null,null,"demo") &&
    !repo.RecordIncident(manual.Id,"refused","demo",null,null,"demo"),"45 COD only");
Check(repo.RecordIncident(manual.Id,"retry","demo",null,null,"demo") &&
    repo.RecordIncident(manual.Id,"refund","demo",null,null,"demo") &&
    repo.GetRevenue(feb,feb.AddMonths(1))==20000,"46 notes leave revenue unchanged");
Check(repo.RecordIncident(old.Id,"missing","demo",item.Id,1,"demo") &&
    !repo.RecordIncident(old.Id,"missing","demo",item.Id,4,"demo") &&
    !repo.RecordIncident(old.Id,"missing","demo","other",1,"demo"),"47 missing quantity");
Check(repo.RecordIncident(old.Id,"spill","demo",item.Id,2,"demo") &&
    !repo.RecordIncident(old.Id,"spill","demo",item.Id,0,"demo"),"48 spills");
var http = new DefaultHttpContext { User=new ClaimsPrincipal(new ClaimsIdentity([
    new Claim(ClaimTypes.Role,"Customer"), new Claim(ClaimTypes.NameIdentifier,account.ToString("N"))],"test")) };
var accessor=new HttpContextAccessor { HttpContext=http };
var cart=new CartService(accessor,db);
var controller=new OrdersController(repo,db,cart,null!,null!) {
    ControllerContext=new() { HttpContext=http }, TempData=new TempDataDictionary(http,new FakeTemp()) };
List<CartItem> Rows(int n)=>Enumerable.Range(0,n).Select(x=>new CartItem { ItemId=item.Id,Note=x.ToString(),Quantity=1 }).ToList();
cart.Save(Rows(50));
controller.Reorder(old.Id);
Check(cart.GetItems().Select(i=>i.Note).SequenceEqual(Rows(50).Select(i=>i.Note)),"01 full cart");
cart.Save(Rows(49));
controller.Reorder(old.Id);
Check(cart.GetItems().Count==50 && cart.GetItems().Count(i=>!int.TryParse(i.Note,out _))==1 && controller.TempData.ContainsKey("Error"),"02 partial reorder");
cart.Save([new CartItem { ItemId=item.Id,Note="allergy",Quantity=98 }]);
controller.Reorder(limited.Id);
Check(cart.GetItems().Single().Quantity==99 && controller.TempData["Error"]!.ToString()!.Contains("thiếu 2"),"03 cap per line");
Check(cart.GetItems().Single().Note=="allergy" && controller.TempData["Success"]!.ToString()!.Contains("dị ứng"),"05-06 obsolete size and note");
cart.Save([]);
db.MenuItems.Where(i=>i.Id==item.Id).ExecuteUpdate(u=>u.SetProperty(i=>i.StockQuantity,2));
controller.Reorder(old.Id);
Check(cart.GetItems().Sum(i=>i.Quantity)==2,"04 shared stock across variants");
using var second=new CafeDbContext(options);
var stale=new CartService(accessor,second);
var snapshot=stale.GetItems();
cart.Save(Rows(7));
try { stale.Save(snapshot.Take(1).ToList()); throw new Exception("lost update"); }
catch(CartConflictException) { db.ChangeTracker.Clear(); Check(cart.GetItems().Count==7,"09 revision conflict"); }

db.ChangeTracker.Clear();
var guestHttp=new DefaultHttpContext { Session=new EmptySession() };
var guest=new OrdersController(repo,db,cart,null!,null!) {
    ControllerContext=new() { HttpContext=guestHttp }, TempData=new TempDataDictionary(guestHttp,new FakeTemp()) };
foreach (var prefix in new[]{'a','b'})
    db.Orders.Add(new Order { Id=new string(prefix,26)+"abcdef",CustomerPhone="0000000000",CustomerKey=new string(prefix,64) });
db.SaveChanges();
await guest.Lookup("ABCDEF");
Check(guest.ViewData["LookupFailed"] is true && guest.ViewData["LookupResult"]==null,"16 ambiguous suffix");
await guest.Lookup(new string('a',26)+"abcdef");
Check(guest.ViewData["LookupFailed"] is false && guest.ViewData["LookupResult"]?.ToString()?.Contains("#ABCDEF")==true,"15-16 full order code");
await guest.Lookup("0000000000");
Check(guest.ViewData["LookupFailed"] is false && guest.ViewData["LookupResult"]?.ToString()?.StartsWith("Đơn gần nhất")==true,"15-16 latest guest order by phone");
db.CustomerAccounts.Where(c=>c.Id==account).ExecuteUpdate(u=>u.SetProperty(c=>c.PhoneNumber,"0000000001"));
Check(db.Orders.AsNoTracking().Single(o=>o.Id==old.Id).CustomerPhone==old.CustomerPhone,"18 phone snapshot");

MenuReview Review()=>new() { MenuItemId=item.Id,CustomerAccountId=account,Rating=5,Comment="demo" };
db.MenuReviews.Add(Review());
db.SaveChanges();
db.ChangeTracker.Clear();
db.MenuReviews.Add(Review());
try { db.SaveChanges(); throw new Exception("duplicate review accepted"); }
catch(DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode:19 })
{
    db.ChangeTracker.Clear();
    Check(db.MenuReviews.Count(r=>r.CustomerAccountId==account && r.MenuItemId==item.Id)==1,"57 unique review");
}

class EmptySession : ISession
{
    public bool IsAvailable=>true;
    public string Id=>"test";
    public IEnumerable<string> Keys=>[];
    public void Clear() {}
    public void Remove(string key) {}
    public void Set(string key,byte[] value)=>throw new NotSupportedException();
    public bool TryGetValue(string key,out byte[] value) { value=null!; return false; }
    public Task LoadAsync(CancellationToken token=default)=>Task.CompletedTask;
    public Task CommitAsync(CancellationToken token=default)=>Task.CompletedTask;
}

class FakeTemp : ITempDataProvider
{
    public IDictionary<string,object> LoadTempData(HttpContext context) => new Dictionary<string,object>();
    public void SaveTempData(HttpContext context,IDictionary<string,object> values) {}
}
