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
// Verify the scaffolded SQL Server model without opening a connection.
using (var sqlModel = new CafeDbContext(new DbContextOptionsBuilder<CafeDbContext>()
    .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=CafeDuaHauTest_ModelOnly;Integrated Security=true").Options))
{
    var entities = sqlModel.Model.GetEntityTypes().ToList();
    Check(!sqlModel.Database.GetMigrations().Any(), "Database First has no runtime migrations");
    Check(entities.Count == 24 && entities.Sum(t => t.GetProperties().Count()) == 187 &&
        entities.Sum(t => t.GetForeignKeys().Count()) == 14, "SQL Server schema coverage");
    Check(sqlModel.Model.FindEntityType(typeof(CustomerAccount))?.FindProperty(nameof(CustomerAccount.IsLocked))
        is { IsNullable: false, ClrType: var flagType } && flagType == typeof(bool), "non-nullable customer lock flag");
    var member = new CustomerAccount { IsLocked = true };
    var instant = DateTime.UtcNow;
    Check(member.IsAccessLocked(instant), "lock without expiration");
    member.LockedUntilUtc = instant;
    Check(member.IsAccessLocked(instant.AddTicks(-1)) && !member.IsAccessLocked(instant), "lock ends exactly at its UTC deadline");
    Check(entities.Single(t => t.ClrType == typeof(SavedAddress)).GetForeignKeys().Single().IsUnique == false,
        "one customer may have multiple addresses");
    Check(new[] { typeof(OnlineSettings), typeof(CustomerCart), typeof(DeliveryChange) }
        .All(t => sqlModel.Model.FindEntityType(t)!.FindProperty("Revision")!.IsConcurrencyToken), "revision checks");
    Check(sqlModel.RefundInstructions.Select(r => r.ChangeRequested).ToQueryString().Contains("[RefundInstructions]") &&
          sqlModel.TransferReviews.Select(r => r.IsOutgoing).ToQueryString().Contains("[TransferReviews]") &&
          sqlModel.OrderEvents.Select(r => r.Kind).ToQueryString().Contains("[OrderEvents]"), "refund audit mappings");
    Check(sqlModel.CustomerAccounts.Select(c => new { c.RegistrationBonusPoints, c.RegistrationBonusNotified })
          .ToQueryString().Contains("[RegistrationBonusNotified]"), "registration bonus mappings");
    Check(sqlModel.Orders.Select(o => o.FreeShippingDiscount).ToQueryString().Contains("[FreeShippingDiscount]"),
        "free shipping mapping");
}
Check(new SavedAddress().Id == Guid.Empty, "address form keeps drafts until saved");
var shop = new OnlineSettings { Opens = new(22,0), Closes = new(2,0), PricePerKm = 5000, FreeKm = 2, Coupons = "SALE=10" };
Check(shop.ReadVouchers()["sale"] == 10, "19 voucher case");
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
pricing.Coupons="SALE=50\nSHIP=FREESHIP";
model.AvailableLoyaltyPercent = 10;
model.AvailableLoyaltyCost = 5;
pricing.Coupons = "SALE=100";
Check(Quote()==null && model.AvailableLoyaltySavings==0 && model.QuotedLoyaltyCost==0 &&
    model.QuotedLoyaltyPercent==0 && model.QuotedVoucher==40000 && model.Total==0, "voucher covers full subtotal without spending points");
pricing.Coupons = "SALE=50\nSHIP=FREESHIP";
model.SkipLoyalty = true;
Check(Quote()==null && model.QuotedLoyaltyCost==0 && model.AvailableLoyaltySavings==2000 &&
    model.Total==20000, "saving points recalculates voucher");
model.SkipLoyalty = false;
Check(Quote()==null && model.QuotedLoyaltyCost==5 && model.QuotedLoyaltyPercent==10 &&
    model.QuotedVoucher==18000 && model.Total==18000, "points reduce subtotal before voucher");
model.Voucher = " ship ";
Check(Quote()==null && model.FreeShippingDiscount==0 && model.QuotedFee==0 && model.Total==36000,
    "already free route does not discount food");
pricing.PricePerKm=5000;
Check(Quote()==null && model.FreeShippingDiscount==15000 && model.QuotedVoucher==0 && model.QuotedFee==0 && model.Total==36000,
    "free shipping removes delivery fee only after points");
model.Voucher = "sale";
Check(Quote()==null && model.FreeShippingDiscount==null && model.QuotedVoucher==18000 && model.QuotedFee==15000 && model.Total==33000,
    "switching to percentage restores full delivery fee");
Check(model.Offers.Count == 0, "legacy vouchers stay private");
var publicCodes = CouponInput.Read(pricing.Coupons);
publicCodes[0].ShowAtCheckout = true;
pricing.Coupons = CouponInput.Serialize(publicCodes, out var publicError);
Check(publicError == null && Quote() == null && model.Offers.Single() is { Code: "SALE", Amount: 18000, Percent: 50 },
    "visible discount uses net subtotal after membership");
publicCodes[1].ShowAtCheckout = true;
pricing.Coupons = CouponInput.Serialize(publicCodes, out publicError);
Check(publicError == null && Quote() == null && model.Offers[1].Percent == null &&
    CouponInput.Read(pricing.Coupons).All(c => c.ShowAtCheckout), "shipping suggestion survives settings roundtrip");
pricing.Coupons = "SALE=50\nSHIP=FREESHIP";
model.Voucher = "SHIP";
pricing.Paused=true;
Check(Quote()!=null,"closed during checkout");
pricing.Paused=false;
model.CheckoutToken=Guid.NewGuid();
Check(Quote()!=null && model.RouteToken==null,"07 reject stale cart quote");

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
connection.CreateCollation("Latin1_General_100_CI_AS", StringComparer.OrdinalIgnoreCase.Compare);
var options = new DbContextOptionsBuilder<CafeDbContext>().UseSqlite(connection).Options;
using var db = new FixtureContext(options);
db.Database.EnsureCreated();
SqliteFixture.Seed(db);
using (var tx = db.Database.BeginTransaction())
{
    var addressOwner = new CustomerAccount { UserName = "address-test", NormalizedUserName = "ADDRESS-TEST" };
    var first = new SavedAddress { Customer = addressOwner, Address = "First", IsDefault = true };
    var next = new SavedAddress { Customer = addressOwner, Address = "Second" };
    db.AddRange(first, next);
    db.SaveChanges();
    db.ChangeTracker.Clear();
    var saved = db.SavedAddresses.Where(a => a.CustomerId == addressOwner.Id).ToList();
    Check(saved.Count == 2 && saved.All(a => a.Id != Guid.Empty) && saved.Count(a => a.IsDefault) == 1,
        "multiple saved addresses have distinct generated keys and one default");
    tx.Rollback();
    db.ChangeTracker.Clear();
}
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
manual.CreatedAtUtc=DateTime.UtcNow;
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
// SQLite cannot generate identity values inside the composite key.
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
Check(repo.Cancel(late.Id,owner,false)==Unchanged && repo.Cancel(late.Id,owner,true)==Unchanged &&
    repo.Find(late.Id,owner) is { Status:Pending,CancellationRequestId:null } && repo.GetPoints(account)==1,"37 reject late cancellation and approval");
db.Orders.Where(o=>o.Id==late.Id).ExecuteUpdate(u=>u.SetProperty(o=>o.CreatedAtUtc,DateTime.UtcNow));
Check(repo.Cancel(late.Id,owner,true)==Requested,"timely review request");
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
    using var revenueDb = new FixtureContext(options);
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
var lookupClock = new LookupClock(new DateTimeOffset(2026,2,15,0,0,0,TimeSpan.Zero));
var controller=new OrdersController(repo,db,cart,null!,null!,protection,lookupClock) {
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
using var second=new FixtureContext(options);
var stale=new CartService(accessor,second);
var snapshot=stale.GetItems();
cart.Save(Rows(7));
try { stale.Save(snapshot.Take(1).ToList()); throw new Exception("lost update"); }
catch(CartConflictException) { db.ChangeTracker.Clear(); Check(cart.GetItems().Count==7,"09 revision conflict"); }

db.ChangeTracker.Clear();
var guestHttp=new DefaultHttpContext { Session=new EmptySession() };
var guest=new OrdersController(repo,db,cart,null!,null!,protection,lookupClock) {
    ControllerContext=new() { HttpContext=guestHttp }, TempData=new TempDataDictionary(guestHttp,new FakeTemp()) };
var sampleName = "Nguyễn Hạ Vy";
var sampleAddress = "10 Đường Thử Nghiệm, Phường 5, Quận 3, Thành phố Hồ Chí Minh";
foreach (var prefix in new[]{'a','b'})
    db.Orders.Add(new Order { Id=new string(prefix,26)+"abcdef",CustomerPhone="0000000000",CreatedByStaff=false,CustomerKey=new string(prefix,64),
        CustomerName=sampleName, DeliveryAddress=sampleAddress, PaymentMethod="transfer",
        CreatedAt=new(2026,2,prefix=='a'?1:2,10,30,0), DeliveryFee=5000, TotalAmount=63000,
        Items=[new OrderItem { ItemId=item.Id, Name="Cà phê sữa", Size="M", Price=29000, Quantity=2, Sugar=25, Ice=50, Note="Ít sữa đặc" }] });
foreach (var entry in db.ChangeTracker.Entries<OrderItem>())
    entry.Property<int>("Id").CurrentValue=++lineId;
db.SaveChanges();
await guest.Lookup("ABCDEF");
Check(guest.ViewData["LookupFailed"] is true && guest.ViewData["LookupResult"]==null,"16 ambiguous suffix");
await guest.Lookup("#"+new string('a',26)+"ABCDEF");
OrderLookupPage LookupResult(OrdersController c) => (OrderLookupPage)c.ViewData["LookupResult"]!;
Check(LookupResult(guest).Orders.Single() is { Code:"ABCDEF", Total:null, Phone:null, Name:null, Address:null, Payment:null, Items.Count:0 }, "public code shows a summary without recipient data");
await guest.Lookup("0000000000");
Check(LookupResult(guest).Orders.All(o => o.Total == null && o.Name == null && o.Phone == null && o.Items.Count == 0)
    && LookupResult(guest).Total == 2, "public guest history has no private details");
guestHttp.Session=new EmptySession(new string('a',64));
await guest.Lookup("#"+new string('a',26)+"ABCDEF");
var receipt=LookupResult(guest).Orders.Single();
Check(guest.ViewData["LookupFailed"] is false && receipt.Code=="ABCDEF","15-16 full order code");
Check(receipt.Name=="N*** H*** V***" && receipt.Phone=="00*****000" &&
    receipt.Address=="***, Phường 5, Quận 3, Thành phố Hồ Chí Minh" && guest.ViewData["LookupInput"]==null,"guest masks contact and street");
Check(LookupResult(guest).Images[item.Id] == item.ImageUrl, "lookup menu image");
Check(receipt.Placed==new DateTime(2026,2,1,10,30,0) && receipt.Total==63000 && receipt.Payment=="Chuyển khoản" &&
    receipt.Items.Single()==new LookupItem(item.Id,"Cà phê sữa","M",29000,2,"Đường 25% · Đá 50%","Ít sữa đặc"),"lookup order items, date, total and method");
await guest.Lookup("000 000-00.00");
Check(LookupResult(guest).Orders.Single(o=>o.Total.HasValue).Placed.Day==1,"phone details isolated by session");
await guest.Lookup(old.Id);
Check(guest.ViewData["LookupResult"]==null,"member order not public");
await controller.Lookup(old.Id);
Check(LookupResult(controller).Orders.Single().Phone=="00*****000","member masks phone on own order");
await controller.Lookup(new string('a',26)+"abcdef");
Check(controller.ViewData["LookupResult"]==null,"customer scope excludes guest orders");
guestHttp.User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role,"Admin")],"test"));
await guest.Lookup(new string('a',26)+"abcdef");
var unmasked=LookupResult(guest).Orders.Single();
Check(unmasked.Name==sampleName && unmasked.Phone=="0000000000" && unmasked.Address==sampleAddress,"admin sees full recipient");
guestHttp.User=new ClaimsPrincipal();
guestHttp.Session=new EmptySession(new string('f',64));
for(var n=0;n<11;n++) db.Orders.Add(new Order {
    Id=new string('e',26)+n.ToString("x6"),CreatedByStaff=false,CustomerPhone="0901234567",CustomerKey=new string('f',64),
    CreatedAt=new DateTime(2026,2,1),CustomerName="Ý",DeliveryAddress="123 đường A" });
db.SaveChanges();
await guest.Lookup("#00000A");
Check(LookupResult(guest).Orders.Single() is { Code:"00000A",Name:"***",Address:"***" },"unique short code, single letter, unstructured address");
await guest.Lookup("0901234567");
var results=LookupResult(guest);
Check(results is {Total:11,Pages:2,Orders.Count:10,Cursor:not null} && !results.Cursor.Contains("0901234567"),"phone pagination");
db.Orders.Add(new Order { Id=new string('e',26)+"00000b",CustomerPhone="0901234567",
    CustomerKey=new string('f',64),CreatedByStaff=false,CreatedAt=new DateTime(2026,2,1) });
db.SaveChanges();
await guest.Lookup(null, results.Cursor, 2);
Check(LookupResult(guest).Orders.Single().Code=="000000","second phone results page");
await guest.Lookup(null, LookupResult(guest).Cursor, 1);
Check(LookupResult(guest).Orders.Select(o=>o.Code).SequenceEqual(results.Orders.Select(o=>o.Code)),"no duplicates on back after concurrent insert at same timestamp");
guestHttp.Session=new EmptySession(new string('d',64));
await guest.Lookup(null, results.Cursor, 2);
Check(guest.ViewData["LookupResult"]==null,"paging token bound to owner");
var assistedPhone="0901234001";
foreach (var staff in new bool?[]{null,true})
    db.Orders.Add(new Order {Id=Guid.NewGuid().ToString("N"),CreatedByStaff=staff,CustomerPhone=assistedPhone,
        CustomerKey=new string('c',64),CreatedAt=lookupClock.Now.UtcDateTime.AddDays(-1)});
db.SaveChanges();
await guest.Lookup(assistedPhone);
Check(guest.ViewData["LookupFailed"] is true && guest.ViewData["LookupResult"]==null,"staff without points and unknown legacy excluded");
guestHttp.Session=new EmptySession(new string('c',64));
await guest.Lookup(assistedPhone);
Check(LookupResult(guest).Orders.Single().Origin=="Đơn cũ chưa rõ nguồn","legacy owner keeps own history");
Check(Privacy.OrderArea("81 Nguyễn Huệ, P. Bến Nghé, Q. 1, TP.HCM")=="***, Phường Bến Nghé, Quận 1, Thành phố HCM" &&
    Privacy.OrderArea("31 Test, P.3, Q12, TP. Hà Nội, 0900000009")=="***, Phường 3, Quận 12, Thành phố Hà Nội","abbreviated area only");
await guest.Lookup(null, "expired", 2);
Check(guest.ViewData["LookupResult"]==null && guest.ViewData["LookupFailed"] is true,"invalid page token rejected");
await guest.Lookup("not a code");
Check(guest.ViewData["LookupResult"]==null && guest.ViewData["LookupFailed"] is true,"invalid search clears results");
db.CustomerAccounts.Where(c=>c.Id==account).ExecuteUpdate(u=>u.SetProperty(c=>c.PhoneNumber,"0000000001"));
Check(db.Orders.AsNoTracking().Single(o=>o.Id==old.Id).CustomerPhone==old.CustomerPhone,"18 phone snapshot");


var boundaryNow = new DateTimeOffset(2024, 3, 30, 17, 30, 0, TimeSpan.Zero); // 00:30 on March 31 in Vietnam
var boundaryUtc = new DateTime(2024, 2, 28, 17, 30, 0, DateTimeKind.Utc); // 00:30 on February 29
var boundaryLocal = boundaryUtc.AddHours(7);
lookupClock.Now = boundaryNow;
const string windowPhone = "0902222222";
const string windowKey = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
Order WindowOrder(char prefix, string suffix, DateTime? utc, DateTime local)
{
    var order = new Order { Id=new string(prefix,26)+suffix, CustomerPhone=windowPhone, CustomerKey=windowKey,
        CreatedByStaff=false, CreatedAt=local, CreatedAtUtc=utc, Status=Cancelled };
    db.Orders.Add(order);
    return order;
}
var expiredUtc = WindowOrder('1',"abc123",boundaryUtc.AddSeconds(-1),boundaryLocal.AddDays(4));
var recentUtc = WindowOrder('2',"abc123",boundaryUtc,boundaryLocal.AddDays(-4));
var expiredLegacy = WindowOrder('3',"abc124",null,boundaryLocal.AddSeconds(-1));
var recentLegacy = WindowOrder('4',"abc125",null,boundaryLocal);
var futureUtc = WindowOrder('5',"abc126",boundaryNow.UtcDateTime.AddMinutes(1),boundaryLocal);
var futureLegacy = WindowOrder('6',"abc127",null,boundaryNow.UtcDateTime.AddHours(7).AddMinutes(1));
db.SaveChanges();
guestHttp.Session=new EmptySession(windowKey);
await guest.Lookup(windowPhone);
Check(LookupResult(guest) is { Total:2, Pages:1, Orders.Count:2 } &&
    LookupResult(guest).Orders.All(o => o.Placed==boundaryLocal && o.Stage==Cancelled),
    "one calendar month, Vietnam midnight and leap day, includes cancelled orders exactly at cutoff");
await guest.Lookup("#ABC123");
Check(LookupResult(guest).Orders.Single().HistoryId==recentUtc.Id,"expired suffix does not make a recent short code ambiguous");
await guest.Lookup("#"+recentLegacy.Id);
Check(LookupResult(guest).Orders.Single().HistoryId==recentLegacy.Id,"legacy local time can match by full ID");
foreach (var code in new[]{ expiredUtc.Id, "#ABC124", expiredLegacy.Id, futureUtc.Id, futureLegacy.Id })
{
    await guest.Lookup(code);
    Check(guest.ViewData["LookupFailed"] is true && guest.ViewData["LookupResult"]==null && guest.ViewData["LookupError"]==null,
        "expired and future orders return the usual no-match result for "+code[^6..]);
}
guestHttp.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role,"Admin")],"test"));
await guest.Lookup(expiredUtc.Id);
Check(guest.ViewData["LookupResult"]==null,"lookup window applies to staff in the customer search form");
guestHttp.User = new ClaimsPrincipal();
for (var i=0; i<10; i++)
    WindowOrder('7',"abba"+i.ToString("x2"),boundaryUtc.AddDays(2),boundaryLocal.AddDays(2));
db.SaveChanges();
await guest.Lookup(windowPhone);
var firstPage = LookupResult(guest);
Check(firstPage is { Total:12, Pages:2, Orders.Count:10, Cursor:not null },"only orders inside the window count toward lookup pages");
await guest.Lookup(null,firstPage.Cursor,2);
Check(LookupResult(guest).Orders.Count==2,"only in-window orders appear on the last page");
lookupClock.Now = boundaryNow.AddSeconds(1);
await guest.Lookup(null,firstPage.Cursor,2);
Check(guest.ViewData["LookupResult"]==null,"a valid pagination cursor cannot bring back orders that just expired");
await guest.Lookup(windowPhone);
Check(LookupResult(guest) is { Total:10, Pages:1, Cursor:null },"expired orders no longer contribute to totals or pagination");
Check(db.Orders.Count(o=>o.CustomerPhone==windowPhone)==16,"lookup does not delete older orders");
lookupClock.Now = new DateTimeOffset(2026,2,15,0,0,0,TimeSpan.Zero);

foreach (var isManual in new[]{true,false})
{
    var wire=Seed(Pending,39000);
    wire.PaymentMethod="transfer";
    wire.ManualTransfer=isManual;
    wire.CreatedAtUtc=DateTime.UtcNow.AddMinutes(-6);
    wire.TransferConfirmedAtUtc=DateTime.UtcNow.AddMinutes(-5);
    var line=Line("paid");
    wire.Items.Add(line);
    db.ChangeTracker.DetectChanges();
    db.Entry(line).Property<int>("Id").CurrentValue=++lineId;
    db.SaveChanges();
    db.ChangeTracker.Clear();
    var left=Stock();
    Check(repo.Cancel(wire.Id,owner,false)==Unchanged && repo.Cancel(wire.Id,owner,true)==Unchanged &&
        repo.Find(wire.Id,owner) is { Status:Pending,CancellationRequestId:null } && Stock()==left,"expired paid order stays active "+isManual);
    db.Orders.Where(o=>o.Id==wire.Id).ExecuteUpdate(u=>u.SetProperty(o=>o.CreatedAtUtc,DateTime.UtcNow.AddMinutes(-4)));
    Check(repo.Cancel(wire.Id,new(Guid.NewGuid(),null),true)==Unchanged,"foreign paid order blocked "+isManual);
    Check(repo.Cancel(wire.Id,owner,isManual)==PaidCancellation &&
        repo.Cancel(wire.Id,owner,false)==Unchanged && Stock()==left+1 &&
        repo.Find(wire.Id,owner) is {Status:Cancelled,TransferConfirmedAtUtc:not null,CancellationRequestId:null},
        "confirmed transfer cancels once "+isManual);
    Check(repo.Operations("refunds",wire.Id,1).Refunds.Single().TotalAmount==39000,
        "cancelled transfer enters refund ledger "+isManual);
}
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

class EmptySession(string? guestKey=null) : ISession
{
    public bool IsAvailable=>true;
    public string Id=>"test";
    public IEnumerable<string> Keys=>[];
    public void Clear() {}
    public void Remove(string key) {}
    public void Set(string key,byte[] value)=>throw new NotSupportedException();
    public bool TryGetValue(string key,out byte[] value) { if (key=="guest:orders" && guestKey!=null) { value=System.Text.Encoding.UTF8.GetBytes(guestKey); return true; } value=null!; return false; }
    public Task LoadAsync(CancellationToken token=default)=>Task.CompletedTask;
    public Task CommitAsync(CancellationToken token=default)=>Task.CompletedTask;
}

class FakeTemp : ITempDataProvider
{
    public IDictionary<string,object> LoadTempData(HttpContext context) => new Dictionary<string,object>();
    public void SaveTempData(HttpContext context,IDictionary<string,object> values) {}
}

sealed class LookupClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}


sealed class FixtureContext(DbContextOptions<CafeDbContext> options) : CafeDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        SqliteFixture.Configure(modelBuilder);
    }
}
