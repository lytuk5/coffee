using ClosedXML.Excel;

namespace CafeDuaHau.Models;

public record SalesDay(DateTime Date, long Cash, long Transfer, int Count);
public record SalesProduct(string Id, string Name, long Units, long Amount);
public record Sale(string Id, DateTime At, string Method, long Amount, List<OrderItem> Lines)
{
    public long Units => Lines.Sum(l => (long)l.Quantity);
    public string Items => string.Join(", ", Lines.Select(l => $"{l.Quantity} × {l.Name}"));
}

public class RevenueReport(DateTime start, DateTime end, List<Sale> sales, List<Sale> prior)
{
    public DateTime Start => start;
    public DateTime End => end;
    public int Days => (end - start).Days + 1;
    public List<Sale> Sales => sales;
    public long Total => sales.Sum(s => s.Amount);
    public long Units => sales.Sum(s => s.Units);
    public long Cash => sales.Where(s => s.Method == "Tiền mặt").Sum(s => s.Amount);
    public long Transfer => Total - Cash;
    public long PreviousTotal => prior.Sum(s => s.Amount);
    public int PreviousCount => prior.Count;
    public long PreviousUnits => prior.Sum(s => s.Units);
    public Dictionary<string,string> Images { get; set; } = new();
    public List<SalesDay> Trend { get; } = BuildTrend(start, end, sales);
    public List<SalesProduct> Products { get; } = Allocate(sales)
        .GroupBy(p => p.Id).Select(g => new SalesProduct(g.Key, g.First().Name,
            g.Sum(p => p.Units), g.Sum(p => p.Amount))).OrderByDescending(p => p.Units)
        .ThenByDescending(p => p.Amount).ToList();

    static List<SalesDay> BuildTrend(DateTime start, DateTime end, List<Sale> sales)
    {
        var lookup = sales.ToLookup(s => s.At.Date);
        return Enumerable.Range(0, (end-start).Days+1).Select(i => {
            var date = start.AddDays(i);
            var day = lookup[date];
            var cash = day.Where(s => s.Method == "Tiền mặt").Sum(s => s.Amount);
            return new SalesDay(date, cash, day.Sum(s => s.Amount) - cash, day.Count());
        }).ToList();
    }

    // Round cumulative shares to preserve the exact discounted order total.
    static IEnumerable<SalesProduct> Allocate(IEnumerable<Sale> orders)
    {
        foreach (var sale in orders)
        {
            long gross = sale.Lines.Sum(l => (long)l.Quantity*l.Price), sum = 0, allocated = 0;
            foreach (var line in sale.Lines)
            {
                sum += (long)line.Quantity * line.Price;
                var target = gross == 0 ? 0 : (long)Math.Round((decimal)sum * sale.Amount / gross);
                yield return new(line.ItemId, line.Name, line.Quantity, target - allocated);
                allocated = target;
            }
        }
    }

    public byte[] Excel()
    {
        using var book = new XLWorkbook();
        var daily = book.AddWorksheet("Doanh thu ngày");
        var products = book.AddWorksheet("Sản phẩm");
        var orders = book.AddWorksheet("Đơn đã giao");
        static void Row(IXLWorksheet sheet, int idx, params XLCellValue[] values)
        {
            for (int i=0; i<values.Length; i++) sheet.Cell(idx,i+1).Value = values[i];
        }
        Row(daily,1,"Ngày","Số đơn","Tiền mặt (đ)","Chuyển khoản (đ)","Doanh thu (đ)");
        int r=2;
        foreach (var d in Trend) Row(daily,r++,d.Date,d.Count,d.Cash,d.Transfer,d.Cash+d.Transfer);
        Row(daily,r,"Tổng cộng",Sales.Count,Cash,Transfer,Total);
        daily.Row(r).Style.Font.Bold=true;
        Row(products,1,"Tên món","Số phần","Doanh thu sau giảm (đ)");
        r=2;
        foreach (var p in Products) Row(products,r++,p.Name,p.Units,p.Amount);
        Row(orders,1,"Mã đơn","Thời gian giao","Sản phẩm","Thanh toán","Tổng tiền (đ)");
        r=2;
        foreach (var s in Sales) Row(orders,r++,s.Id,s.At,s.Items,s.Method,s.Amount);
        foreach (var sheet in book.Worksheets)
        {
            var header=sheet.FirstRowUsed()!.RowUsed()!;
            header.Style.Fill.BackgroundColor=XLColor.FromHtml("#784626");
            header.Style.Font.FontColor=XLColor.White;
            header.Style.Font.Bold=true;
            sheet.SheetView.FreezeRows(1);
            sheet.ColumnsUsed().Width=23;
            sheet.ColumnsUsed().Style.NumberFormat.Format="#,##0";
        }
        daily.Column(1).Style.DateFormat.Format="dd/mm/yyyy";
        products.Column(1).Width=38;
        orders.Column(1).Width=40;
        orders.Column(2).Style.DateFormat.Format="dd/mm/yyyy hh:mm";
        orders.Column(3).Width=55;
        orders.Column(3).Style.Alignment.WrapText=true;
        using var buffer = new MemoryStream();
        book.SaveAs(buffer);
        return buffer.ToArray();
    }
}
