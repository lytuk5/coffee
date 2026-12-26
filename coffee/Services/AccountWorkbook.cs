using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using CafeDuaHau.Models;

namespace CafeDuaHau.Services;

// Write the rows directly into the compressed worksheet, keeping only the finished file in memory.
internal static class AccountWorkbook
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Relations = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string Package = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string Type = "application/vnd.openxmlformats-officedocument.spreadsheetml.";
    private static readonly string[] Headers = ["Tên đăng nhập", "Họ và tên", "Số điện thoại", "Đơn hàng",
        "Chi tiêu (đ)", "Trạng thái", "Ngày đăng ký (VN)", "Đăng nhập gần nhất (VN)"];

    public static async Task<MemoryStream> WriteAsync(IAsyncEnumerable<AccountRow> rows, CancellationToken ct)
    {
        var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            await using var data = rows.GetAsyncEnumerator(ct);
            var more = await data.MoveNextAsync();
            var sheets = 0;
            do
            {
                using var xml = XmlWriter.Create(zip.CreateEntry($"xl/worksheets/sheet{++sheets}.xml").Open(),
                    new XmlWriterSettings { CloseOutput = true, Encoding = new UTF8Encoding(false) });
                xml.WriteStartElement("worksheet", Main);
                xml.WriteRaw("""
                    <sheetViews><sheetView workbookViewId="0">
                      <pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/>
                    </sheetView></sheetViews>
                    <cols>
                      <col min="1" max="1" width="25" customWidth="1"/>
                      <col min="2" max="2" width="34" customWidth="1"/>
                      <col min="3" max="3" width="20" customWidth="1"/>
                      <col min="4" max="4" width="15" customWidth="1"/>
                      <col min="5" max="5" width="20" customWidth="1"/>
                      <col min="6" max="6" width="18" customWidth="1"/>
                      <col min="7" max="8" width="29" customWidth="1"/>
                    </cols>
                    """);
                xml.WriteStartElement("sheetData", Main);
                xml.WriteStartElement("row", Main);
                xml.WriteAttributeString("ht", "26");
                xml.WriteAttributeString("customHeight", "1");
                for (var i = 0; i < Headers.Length; i++)
                    Text(xml, $"{(char)('A' + i)}1", Headers[i], "1");
                xml.WriteEndElement();

                int row = 1;
                while (more && row < 1_048_576)
                {
                    ct.ThrowIfCancellationRequested();
                    var account = data.Current;
                    row++;
                    xml.WriteStartElement("row", Main);
                    xml.WriteAttributeString("r", row.ToString(CultureInfo.InvariantCulture));
                    Text(xml, $"A{row}", account.UserName);
                    Text(xml, $"B{row}", account.FullName);
                    Text(xml, $"C{row}", account.PhoneNumber);
                    Number(xml, $"D{row}", account.OrderCount, "2");
                    Number(xml, $"E{row}", account.Spending, "2");
                    Text(xml, $"F{row}", account.IsLocked ? "Đã khóa" : "Hoạt động");
                    if (account.RegisteredAtUtc is DateTime registered)
                        Number(xml, $"G{row}", registered.AddHours(7).ToOADate(), "3");
                    if (account.LastLoginUtc is DateTime login)
                        Number(xml, $"H{row}", login.AddHours(7).ToOADate(), "3");
                    xml.WriteEndElement();
                    more = await data.MoveNextAsync();
                }
                xml.WriteEndElement();
                xml.WriteRaw($"<autoFilter ref=\"A1:H{row}\"/>");
                xml.WriteEndElement();
            } while (more);
            WriteParts(zip, sheets);
        }
        output.Position = 0;
        return output;
    }

    // Inline strings keep the leading zero in a phone number and prevent formulas in user text.
    private static void Text(XmlWriter xml, string cell, string? text, string style = "0")
    {
        if (string.IsNullOrEmpty(text)) return;
        xml.WriteStartElement("c", Main);
        xml.WriteAttributeString("r", cell);
        xml.WriteAttributeString("s", style);
        xml.WriteAttributeString("t", "inlineStr");
        xml.WriteStartElement("is", Main);
        var safe = Regex.Replace(text, @"_(?=[xX][a-fA-F0-9]{4}_)|[\x00-\x08\x0B\x0C\x0E-\x1F\uFFFE\uFFFF]",
            match => $"_x{(int)match.Value[0]:X4}_");
        xml.WriteElementString("t", Main, safe);
        xml.WriteEndElement();
        xml.WriteEndElement();
    }

    private static void Number(XmlWriter xml, string cell, IFormattable value, string style)
    {
        xml.WriteStartElement("c", Main);
        xml.WriteAttributeString("r", cell);
        xml.WriteAttributeString("s", style);
        xml.WriteElementString("v", Main, value.ToString(null, CultureInfo.InvariantCulture));
        xml.WriteEndElement();
    }

    private static void WriteParts(ZipArchive zip, int sheets)
    {
        void Part(string name, string value)
        {
            using var file = zip.CreateEntry(name).Open();
            file.Write(Encoding.UTF8.GetBytes(value));
        }

        string Each(Func<int, string> part) => string.Concat(Enumerable.Range(1, sheets).Select(part));
        Part("[Content_Types].xml", $"""
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
              <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
              <Default Extension="xml" ContentType="application/xml"/>
              <Override PartName="/xl/workbook.xml" ContentType="{Type}sheet.main+xml"/>
              <Override PartName="/xl/styles.xml" ContentType="{Type}styles+xml"/>
              {Each(n => $"<Override PartName=\"/xl/worksheets/sheet{n}.xml\" ContentType=\"{Type}worksheet+xml\"/>")}
            </Types>
            """);
        Part("_rels/.rels", $"""
            <Relationships xmlns="{Package}">
              <Relationship Id="book" Type="{Relations}/officeDocument" Target="xl/workbook.xml"/>
            </Relationships>
            """);
        Part("xl/_rels/workbook.xml.rels", $"""
            <Relationships xmlns="{Package}">
              {Each(n => $"<Relationship Id=\"s{n}\" Type=\"{Relations}/worksheet\" Target=\"worksheets/sheet{n}.xml\"/>")}
              <Relationship Id="styles" Type="{Relations}/styles" Target="styles.xml"/>
            </Relationships>
            """);
        Part("xl/workbook.xml", $"""
            <workbook xmlns="{Main}" xmlns:r="{Relations}">
              <bookViews><workbookView/></bookViews>
              <sheets>{Each(n => $"<sheet name=\"Khách hàng {n}\" sheetId=\"{n}\" r:id=\"s{n}\"/>")}</sheets>
            </workbook>
            """);
        Part("xl/styles.xml", $"""
            <styleSheet xmlns="{Main}">
              <numFmts count="1"><numFmt numFmtId="164" formatCode="dd/mm/yyyy hh:mm"/></numFmts>
              <fonts count="2">
                <font><sz val="11"/><name val="Calibri"/></font>
                <font><b/><sz val="11"/><color rgb="FFFFFFFF"/><name val="Calibri"/></font>
              </fonts>
              <fills count="3">
                <fill><patternFill patternType="none"/></fill>
                <fill><patternFill patternType="gray125"/></fill>
                <fill><patternFill patternType="solid"><fgColor rgb="FF105A44"/></patternFill></fill>
              </fills>
              <borders count="1"><border/></borders>
              <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
              <cellXfs count="4">
                <xf xfId="0" numFmtId="0" fontId="0" fillId="0" borderId="0"/>
                <xf xfId="0" numFmtId="0" fontId="1" fillId="2" borderId="0" applyFont="1" applyFill="1" applyAlignment="1">
                  <alignment vertical="center"/>
                </xf>
                <xf xfId="0" numFmtId="3" fontId="0" fillId="0" borderId="0" applyNumberFormat="1"/>
                <xf xfId="0" numFmtId="164" fontId="0" fillId="0" borderId="0" applyNumberFormat="1"/>
              </cellXfs>
              <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
            </styleSheet>
            """);
    }
}
