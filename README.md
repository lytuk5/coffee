# Dưa Hấu Coffee

## Tra cứu đơn và quyền sở hữu

Mục **Tra cứu đơn hàng** chỉ tìm đơn đặt trong 1 tháng gần nhất tính đến thời điểm tra cứu theo giờ Việt Nam, áp dụng cho cả số điện thoại và mã đơn. Giới hạn này không xóa đơn cũ và không thay đổi lịch sử cá nhân hay trang quản lý đơn của quán.

Tra cứu theo số điện thoại người nhận hiển thị các đơn vãng lai tự đặt, gồm cả đơn hủy. Người ngoài phiên chỉ thấy mã ngắn, thời gian và trạng thái. Mã trùng cần số điện thoại hoặc mã đầy đủ. Tài khoản khách chỉ tra đơn của mình. Riêng bản Demo chạy trên máy cục bộ với LocalDB CafeDuaHauTest_WebDemo còn cho xem danh sách món và tổng tiền đơn tự đặt ngoài phiên, đồng thời ẩn thông tin người nhận và thao tác quản lý đơn. Phân trang tra cứu dùng mốc thời gian và mã đơn được bảo vệ, gắn với phiên và có hạn 10 phút.

Cột `Orders.CreatedByStaff` đánh dấu đơn do quán tạo, kể cả không có tài khoản nhận điểm. Đơn cũ không đủ dữ liệu xác định nguồn chỉ hiện trong lịch sử của chủ đơn và với quản trị viên. Xem [quy tắc hủy và hoàn tiền](docs/ORDER-CANCELLATION.md).

[Trạng thái dự án, kết quả kiểm thử và việc cần tiếp tục](docs/PROJECT-STATUS.md)

Website đặt món và quản lý quán cà phê. Khách có thể xem thực đơn, đặt món và theo dõi đơn hàng. Chủ quán có trang quản lý riêng để cập nhật món, xử lý đơn và trả lời tin nhắn của khách.

## Giao hàng với Geoapify

Xem [hướng dẫn cấu hình](docs/GEOAPIFY.md). Máy chủ cần Internet và khóa Geoapify. Trong cài đặt bán online, lưu ghim quán, đơn giá, số km miễn phí và giới hạn giao. Khách nhập địa chỉ người nhận. Sau khoảng 800 ms, website tự tra địa chỉ và tính tuyến ô tô. Phí bằng số km vượt phần miễn phí nhân đơn giá, làm tròn đến đồng. Báo giá có hiệu lực 10 phút. Nếu địa chỉ mơ hồ hoặc không tính được tuyến, website yêu cầu kiểm tra lại trước khi tạo đơn.

## Bán online

Vào **Đơn hàng → Cài đặt bán online** bằng tài khoản quản trị. Bấm **Thêm mã** để tạo thêm dòng. Nhập tên mã và mức giảm từ 1 đến 100% hoặc chọn **Freeship** để miễn toàn bộ phí giao trong phạm vi phục vụ. Bật Freeship sẽ xóa và khóa ô phần trăm của dòng đó. Bỏ chọn để nhập lại phần trăm. Bấm biểu tượng thùng rác để xóa một dòng, rồi **Lưu cài đặt**. Tên mã không phân biệt chữ hoa và chữ thường. Giờ bán dùng giờ Việt Nam, hỗ trợ ca qua đêm. Tạm ngừng nhận đơn vẫn cho phép xem món và giữ giỏ hàng.

Món mới tính theo giá kích cỡ sau khuyến mãi, giữ lựa chọn đường và đá. Cột `OrderItems.OriginalPrice` lưu đơn giá gốc theo kích cỡ khi tạo đơn mới. Đơn cũ thiếu giá gốc giữ nguyên số tiền đã lưu. Hóa đơn tách phần quán giảm, điểm thành viên, mã giảm và phí giao. Khi đặt lại đơn cũ, topping không được thêm vào giỏ hoặc tính tiền. Điểm thân thiết được trừ trước mã giảm giá. Mã áp dụng nhiều lần, mỗi đơn một mã, đến khi quản trị viên gỡ mã. Mã phần trăm chỉ giảm tiền món. Mã Freeship đưa phí giao về 0đ và giữ nguyên tiền món sau ưu đãi thành viên. Trong báo cáo, tổng thu bao gồm tiền giao hàng, doanh thu theo từng món loại trừ khoản này.

Khách đăng nhập mở **Đơn của tôi → Sổ địa chỉ** để lưu tối đa 10 địa chỉ. Khi đổi mã, bấm **Cập nhật tiền** trước khi xác nhận. Trang lịch sử kiểm tra trạng thái đơn đang xử lý mỗi 5 giây khi tab hiển thị. Quản trị viên nhận thông báo trong trang qua SignalR. Nhấn **Bật chuông** trong trang Đơn hàng để nghe âm báo trong lần mở trang đó.

Chạy `./tests/checkout-regression.ps1 -Database CafeDuaHauTest_Online -Online` trên cơ sở dữ liệu thử mới theo hướng dẫn bên dưới để kiểm tra quy trình bán online.

## Tính năng

| Khách hàng | Chủ quán |
| --- | --- |
| Tìm món theo tên, lọc theo danh mục và xem ảnh, mô tả, giá theo kích cỡ. | Thêm, sửa, xóa món, tải nhiều ảnh, đổi giá, xóa ảnh, bật nhãn HOT hoặc đặt mức giảm giá theo phần trăm. |
| Khi đăng nhập, khách có thể sửa tên và số điện thoại đã điền sẵn cho từng đơn. | Tìm tài khoản theo tên đăng nhập hoặc số điện thoại, xem điểm và đơn gần đây, khóa, mở khóa hoặc đăng xuất trên mọi thiết bị. |
| Đăng ký bằng số điện thoại và đăng nhập bằng mật khẩu. | Tra cứu đơn theo mã đơn, tài khoản khách, tên người nhận hoặc số điện thoại. |
| Thêm món vào giỏ, nhập thông tin giao hàng trong hộp thoại và theo dõi đơn của mình. | Xem món, số lượng, giá tiền và thông tin giao hàng. Hủy đơn đang chờ hoặc xác nhận đã giao. |
| Đánh giá công khai từ 1 đến 5 sao và viết nhận xét cho món đã nhận. | Xem đánh giá của khách và có thể xóa tin nhắn do khách gửi. |

### Quản lý tài khoản và thông tin người nhận

Đăng nhập bằng tài khoản quản trị rồi chọn **Tài khoản** trên thanh điều hướng hoặc **Quản lý tài khoản** trong hồ sơ. Trang `/AdminAccounts` chỉ liệt kê khách hàng. Tìm theo tên đăng nhập, họ tên hoặc số điện thoại. Các thẻ thống kê tính trên kết quả tìm kiếm. Chọn **mới tháng này** để lọc theo giờ Việt Nam. Tài khoản cũ chưa có ngày đăng ký hiển thị **Chưa ghi nhận**.

- **Thêm tài khoản** tạo tài khoản khách theo quy tắc đăng ký và mức thưởng hiện hành. Quản trị viên vẫn giữ phiên đăng nhập của mình.
- Danh sách che số điện thoại. Nút sao chép lấy số đầy đủ. Nút xuất Excel tải toàn bộ kết quả theo bộ lọc đang áp dụng, gồm số đầy đủ. Chỉ chia sẻ tệp với người được phép xem dữ liệu khách.
- **Chi tiết** hiển thị điểm, thời gian đăng ký, lần đăng nhập gần nhất và lịch sử đơn có lọc theo ngày hoặc trạng thái, gồm cả đơn quán đặt hộ có gắn tài khoản. Chi tiêu và ba món thường mua tính từ đơn đã giao, loại đơn đã hoàn tiền. Ghi chú nội bộ chỉ dành cho quản trị viên. Trạng thái trực tuyến dựa trên kết nối chat tại lúc tải trang.
- **Khóa** yêu cầu lý do và kết thúc các phiên hiện có. Khách đang dùng trang sẽ thấy lý do và giờ mở khóa (nếu có) theo giờ Việt Nam. Bấm **Về thực đơn** hoặc nhấn Esc để tiếp tục với tư cách khách. Trang kiểm tra phiên khi kết nối chat bị ngắt, khi có mạng trở lại, khi quay lại tab và mỗi 15 giây khi tab đang hiển thị. Chọn 1 giờ, 24 giờ, 7 ngày, 30 ngày hoặc chờ mở khóa thủ công. Sau khi hết hạn hoặc **Mở khóa**, khách có thể đăng nhập lại. **Buộc đăng xuất** kết thúc tất cả phiên của khách mà vẫn cho phép đăng nhập lại ngay. Các thao tác có bước xác nhận và được ghi vào nhật ký bảo mật. Đơn hàng và điểm vẫn được giữ nguyên.

Khi thanh toán, website điền họ tên trong hồ sơ và số điện thoại đăng ký. Nếu chưa có họ tên, website dùng tên đăng nhập. Khách có thể sửa người nhận cho từng đơn mà vẫn giữ nguyên thông tin hồ sơ. Lần đặt tiếp theo, kể cả khi đặt lại, dùng thông tin tài khoản. Địa chỉ tiếp tục lấy theo địa chỉ mặc định nếu có.

Chat giữa khách và chủ quán dùng SignalR. Bong bóng chat ở góc dưới bên phải, khung chat có thể thu nhỏ, và lịch sử tin nhắn được lưu trong cơ sở dữ liệu.

## Công nghệ

- ASP.NET Core MVC trên .NET 10, Razor, HTML, CSS và JavaScript.
- Entity Framework Core 10 theo hướng Database First và SQL Server Express LocalDB.
- SignalR cho trò chuyện thời gian thực. Xác thực bằng cookie, phân quyền khách hàng và chủ quán.

## Tải và chạy trên Windows

1. Trên GitHub, chọn **Code → Download ZIP**, giải nén, rồi mở thư mục chứa `Coffe.slnx`. Nếu dùng Git, chạy `git clone https://github.com/lytuk5/coffee.git`.
2. Cài .NET 10 SDK, Visual Studio hỗ trợ .NET 10 với workload **ASP.NET and web development**, và SQL Server Express LocalDB.
3. [Chuẩn bị cơ sở dữ liệu](#cơ-sở-dữ-liệu) trước lần chạy đầu tiên. Bản Demo dùng `CafeDuaHauTest_WebDemo`. Nếu máy đã có database Demo đủ 24 bảng nghiệp vụ theo lược đồ hiện tại, có thể dùng lại dữ liệu.
4. Mở [Coffe.slnx](Coffe.slnx) trong Visual Studio. Chọn **Dua Hau Coffee Demo** rồi nhấn **F5** để mở [trang Demo](http://localhost:5503).

Từ thư mục chứa solution, chạy lệnh sau để dùng profile mặc định và thanh toán mô phỏng.

```powershell
dotnet run --project .\coffee\do_an_1.csproj --launch-profile "Dua Hau Coffee Demo"
```

Profile **Dua Hau Coffee** dùng database riêng `CafeDuaHau` trên cổng 5500. Chỉ chọn profile này khi database chính đã có đủ các bảng và cột theo lược đồ hiện tại.

### Tạo tài khoản chủ quán lần đầu

Dừng website trước khi chạy lệnh từ thư mục chứa solution. Chọn đúng bản và nhập mật khẩu dài 12–256 ký tự. Mỗi bản có dữ liệu tài khoản riêng.

**Bản Demo (cổng 5503)**

```powershell
dotnet run --project .\coffee\do_an_1.csproj --launch-profile "Dua Hau Coffee Demo" -- --setup-admin
```

**Bản chính (cổng 5500)**

```powershell
dotnet run --project .\coffee\do_an_1.csproj --no-launch-profile -- --setup-admin
```

Sau đó mở website, chọn **Đăng nhập** và dùng tên `admin`. Khách tự tạo tài khoản bằng nút **Đăng ký**.

### Bật đặt lại mật khẩu qua SMS

Tạo một dịch vụ Twilio Verify có kênh SMS cho số điện thoại Việt Nam. Trong **Manage User Secrets** của dự án web, cấu hình `PasswordResetSms:ServiceSid`, `PasswordResetSms:ApiKey` và `PasswordResetSms:ApiSecret`. Khi triển khai, có thể dùng các biến môi trường `PasswordResetSms__ServiceSid`, `PasswordResetSms__ApiKey` và `PasswordResetSms__ApiSecret`.

Khách có tài khoản đăng nhập bằng mật khẩu có thể vào **Quên mật khẩu**, nhập tên đăng nhập và số điện thoại đã đăng ký, sau đó dùng mã SMS để đặt mật khẩu mới.

## Khi dùng cho quán của bạn, chỉnh ở đâu?

| Bạn muốn đổi | Chỗ thực hiện |
| --- | --- |
| Món, ảnh, giá, tình trạng còn hàng hoặc khuyến mãi | Đăng nhập admin, mở **Quản lý thực đơn**. Giá khuyến mãi tự áp dụng khi khách đặt món. |
| Tên quán và logo trên thanh đầu trang | Sửa [giao diện dùng chung](coffee/Views/Shared/_Layout.cshtml) và thay [ảnh logo](coffee/wwwroot/images/logo.svg). |
| Màu giao diện | Sửa các biến màu trong [global.css](coffee/wwwroot/css/global.css). |
| Tên database hoặc máy chủ SQL | Sửa `ConnectionStrings:CafeDatabase` trong [appsettings.json](coffee/appsettings.json) hoặc cấu hình ghi đè trên máy chạy. |
| Cổng dùng khi chạy thử | Sửa `applicationUrl` trong [launchSettings.json](coffee/Properties/launchSettings.json). |

Đăng ký và đăng nhập bằng mật khẩu dùng được ngay sau khi chạy. Dữ liệu và tài khoản admin của người phát triển không đi kèm khi tải dự án.

## Xử lý lỗi thường gặp

- **Lỗi kết nối LocalDB** — mở PowerShell và chạy `sqllocaldb info` để xem instance. Nếu có `MSSQLLocalDB`, thử `sqllocaldb start MSSQLLocalDB`. Nếu lệnh không có, kiểm tra đã cài SQL Server Express LocalDB chưa.
- **Cổng 5500 đang được sử dụng** — dừng phiên chạy cũ trong Visual Studio bằng **Shift+F5**, hoặc đổi cổng trong `launchSettings.json`.

## Cơ sở dữ liệu

Dự án dùng **Database First** với SQL Server. Ứng dụng đọc kết nối `ConnectionStrings:CafeDatabase` và không tự tạo hoặc cập nhật bảng khi khởi động. Mã nguồn đã có model và DbContext. Chỉ cần sinh lại khi cấu trúc SQL thay đổi.

### Tạo database mới

Trong Visual Studio, mở **View → SQL Server Object Explorer**, kết nối `(localdb)\MSSQLLocalDB`, tạo database trống `CafeDuaHauTest_WebDemo` rồi chạy toàn bộ [CafeDuaHau.sql](coffee/Database/CafeDuaHau.sql) trên database đó. Tệp tạo 24 bảng, các ràng buộc, cấu hình ban đầu và 12 món mẫu. Tệp dừng nếu đã có bảng người dùng.

Nếu dùng PowerShell có `sqlcmd`, chạy từ thư mục chứa `Coffe.slnx`.

```powershell
$server = '(localdb)\MSSQLLocalDB'
sqlcmd -S $server -E -b -Q "CREATE DATABASE [CafeDuaHauTest_WebDemo]"
if ($LASTEXITCODE) { throw 'Kiểm tra database đã có trước khi tiếp tục.' }
sqlcmd -S $server -E -b -I -f 65001 -d CafeDuaHauTest_WebDemo -i .\coffee\Database\CafeDuaHau.sql
```

Để khởi tạo bản chính trên một database mới, thay `CafeDuaHauTest_WebDemo` bằng `CafeDuaHau` trong lệnh tạo database và tham số `-d`. Giữ nguyên tên tệp SQL.

### Nâng cấp từ Code First

Dừng phiên bản cũ và sao lưu database trước khi thay đổi. Nếu bảng `CustomerAccounts` đã có `RegistrationBonusNotified`, kể cả khi đã có `IsLocked`, chạy [UpgradeAccountLocks.sql](coffee/Database/UpgradeAccountLocks.sql) trên đúng database. Tệp bổ sung các cột còn thiếu cho họ tên, mốc thời gian, khóa tài khoản và ghi chú. Chạy lại vẫn giữ nguyên dữ liệu và trạng thái đã lưu.

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -I -f 65001 -d CafeDuaHauTest_WebDemo -i .\coffee\Database\UpgradeAccountLocks.sql
```

Với database có bảng `__EFMigrationsHistory` từ phiên bản `20261218052502_TransferReviewAndRouteOnly` trở đi, chạy [UpgradeFromCodeFirst.sql](coffee/Database/UpgradeFromCodeFirst.sql) trên bản sao trước khi áp dụng cho database đang dùng. Tệp bổ sung các bảng và cột còn thiếu, giữ dữ liệu cùng lịch sử EF cũ. Với bản cũ hơn, cần đối chiếu cấu trúc trước khi nâng cấp.

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -I -f 65001 -d CafeDuaHau -i .\coffee\Database\UpgradeFromCodeFirst.sql
```

### Sinh lại model sau khi sửa SQL

Cập nhật tệp SQL khởi tạo và chuẩn bị lệnh nâng cấp cho database đã có dữ liệu. Áp dụng SQL trên database phát triển rồi chạy PowerShell 7 từ thư mục gốc.

```powershell
.\scripts\Scaffold-Database.ps1 -Server '(localdb)\MSSQLLocalDB' -Database CafeDuaHauTest_WebDemo
dotnet build .\Coffe.slnx -c Release
dotnet run --project .\tests\OrderChecks -c Release
```

[Script scaffold](scripts/Scaffold-Database.ps1) dùng `dotnet ef dbcontext scaffold` và [phiên bản công cụ của dự án](.config/dotnet-tools.json). EF đọc schema `dbo` và sinh [CafeDbContext](coffee/Data/CafeDbContext.cs) cùng [các lớp dữ liệu](coffee/Models/Generated). Đặt logic nghiệp vụ trong các lớp `partial` riêng. [CafeDbContext.Application.cs](coffee/Data/CafeDbContext.Application.cs) cấu hình kiểm tra phiên bản khi ghi và tự nạp kích cỡ, chi tiết đơn. Xem [sơ đồ và danh sách cột](coffee/Database/SoDoDatabase.md).

Khi sao lưu hoặc chuyển máy chủ, sao lưu cả cơ sở dữ liệu và các tệp `menu-banner`, `menu-banner.json`, `menu-banner.txt` hiện có trong `coffee/App_Data`. Đơn mới được ghi thời điểm giao theo UTC và báo cáo dùng giờ Việt Nam. Đơn cũ dùng ngày giao đã lưu trước đây.

Khi đưa dự án lên GitHub, giữ tệp SQL, script scaffold và model đã sinh trong mã nguồn. Bỏ qua các thư mục `.vs/`, `bin/`, `obj/`, các tệp `App_Data/*.mdf`, `App_Data/*.ldf` và các khóa dịch vụ.

### Bật thanh toán chuyển khoản

Profile **Dua Hau Coffee Demo** dùng cơ sở dữ liệu riêng. Mã QR dùng tài khoản đã cấu hình và có thể chuyển tiền thật, kể cả khi chưa liên kết SePay. Khi bản chính trên LocalDB chưa có tài khoản, trang Chuyển khoản gợi ý thông tin từ Demo. Admin cần kiểm tra và lưu bản nháp. Thay đổi sau đó trên Demo không ghi đè bản chính. Khi chưa cấu hình nhận tiền trên bản chính, thanh toán chuyển khoản bị tắt. Sau khi đặt đơn, khách được chuyển đến trang thanh toán. Khách có thể mở lại trang từ **Đơn của tôi** trong thời hạn 15 phút. Khách không thể tự xác nhận đã nhận tiền. Khi thử nghiệm, dùng tài khoản giả và không xác nhận chuyển tiền trong ứng dụng ngân hàng.

Để nhận tiền thật, mở **Chuyển khoản** trên bản chính. Tải một ảnh VietQR chuyển khoản đến tài khoản (PNG, JPG hoặc WebP tối đa 2 MB). Hệ thống đọc ngân hàng và số tài khoản từ mã QR. Kiểm tra lại, nhập tên chủ tài khoản và lưu. Với ảnh chỉ có chữ hoặc không đọc được mã, chọn ngân hàng và nhập thông tin thủ công. Nếu đã lưu ảnh, cần tải ảnh mới khi đổi tài khoản. Máy chủ tra mã ngân hàng theo Services/QrBanks.cs. Mỗi đơn mới dùng số tiền sau ưu đãi và mã đơn riêng để tạo VietQR trực tiếp trên máy chủ của quán. Đổi tài khoản không ảnh hưởng đến các đơn đã tạo.

Khi admin chưa lưu tài khoản, website cũng có thể đọc các biến môi trường `BankTransfer__BankName`, `BankTransfer__AccountNumber`, `BankTransfer__AccountName` và `BankTransfer__BankCode` (mã ngân hàng để tạo QR). QR hết hạn sau 15 phút. Khi chưa có khóa webhook, admin kiểm tra sao kê và chọn **Xác nhận đã nhận tiền** trong **Đơn hàng**. Đơn thủ công giữ kho và điểm đến khi được xử lý. Khách có thể bấm **Tôi đã chuyển khoản** để báo quán. Nút này không xác nhận tiền về. Trong 5 phút đầu, khách có thể gửi yêu cầu hủy đơn thủ công để quán đối chiếu. Nếu quán đã xác nhận tiền và đơn còn chờ xử lý, khách hủy ngay và đơn chuyển sang chờ hoàn tiền. Từ đúng 5 phút, khách không thể gửi thêm yêu cầu hủy. Admin mở **Đơn hàng → Cần đối chiếu** để xử lý các đơn đã báo chuyển hoặc hết hạn QR. Sau khi kiểm tra sao kê, chọn **Xác nhận đã nhận tiền** hoặc **Đã kiểm tra, chưa nhận tiền · Hủy**. Kiểm tra mục này thường xuyên vì đơn thủ công không tự hủy. Nếu chưa nhận tiền sau khi đối chiếu, admin hủy đơn để hoàn kho và điểm. Bật SePay sau đó không làm mất tùy chọn xác nhận của đơn thủ công cũ.

Với đơn đối soát tự động qua SePay, hệ thống giữ kho và điểm thêm 5 phút để chờ thông báo đến trễ. Thời điểm giao dịch lấy từ `transactionDate` theo giờ Việt Nam. Giao dịch quá hạn được chuyển sang xử lý hoàn tiền. Khi ứng dụng chạy, dịch vụ kiểm tra mỗi 15 giây và hủy đơn hết hạn, hoàn kho và trả điểm. Khi nâng cấp, đối chiếu các đơn đang chờ trước khi khởi động vì quy tắc này áp dụng cả cho đơn cũ.

Quán lần lượt xác nhận pha chế, giao hàng và giao thành công. Đơn chuyển khoản phải được xác nhận nhận tiền trước khi pha chế. Trong **Đơn hàng**, mở **Nhật ký đơn hàng** để xem thay đổi từ khi nâng cấp. Mở **Đối soát & hoàn tiền** để kiểm tra giao dịch lệch và các đơn đã hủy nhưng đã nhận tiền. Quán hoàn tiền qua ngân hàng rồi nhập mã giao dịch để ghi nhận. Việc ghi chú đối soát không xác nhận thanh toán.

#### Tự xác nhận chuyển khoản với SePay

1. Kết nối tài khoản nhận của quán với SePay. Tạo webhook sự kiện **Có tiền vào**, định dạng **JSON**, xác thực **API Key**, trỏ tới địa chỉ HTTPS của website tại đường dẫn `/webhooks/sepay`. Bật gửi lại khi máy chủ trả lỗi. Xem [hướng dẫn webhook SePay](https://docs.sepay.vn/tich-hop-webhooks.html).
2. Đặt `BankTransfer__WebhookApiKey` bằng khóa đã cấu hình cho webhook. Giữ khóa trong cấu hình riêng của máy chủ. Kiểm tra tài khoản đã lưu trong trang **Chuyển khoản** đúng với tài khoản đã liên kết rồi khởi động lại ứng dụng.
3. Khi SePay báo có tiền, website đối chiếu tài khoản nhận đã lưu trong đơn, tổng tiền và nội dung `DH` kèm mã đơn đầy đủ. QR dùng nội dung không dấu gạch để khớp với mã ngân hàng nhận được. Đơn cũ dùng dạng `DH-` vẫn đối soát được. Trang **Đơn của tôi** tự cập nhật khi có xác nhận. Chủ quán thấy mã giao dịch SePay trên trang quản trị và vẫn thực hiện bước xác nhận đã giao.

Đổi tài khoản nhận bằng cách cập nhật cấu hình và kết nối tài khoản mới trong SePay. Thay đổi áp dụng cho đơn mới. Duy trì kết nối tài khoản cũ cho các đơn còn chờ đối soát nếu vẫn muốn nhận thông báo về chúng. Đơn cũ tạo trước khi bổ sung trường tài khoản nhận vẫn có thể được đối soát thủ công.

Nếu số tiền hoặc thông tin chuyển khoản không khớp, đơn vẫn chờ đối soát. Khoản đến sau khi hủy vẫn được ghi nhận để chủ quán kiểm tra và xử lý hoàn tiền nếu cần. Đơn giữ trạng thái đã hủy.

### Điểm thân thiết và đặt hộ

- Khách đăng nhập và bấm hình tròn cạnh **Đăng xuất** để xem điểm. Số dư gồm điểm tặng khi đăng ký và điểm tích từ đơn hàng, trừ điểm đã dùng trên các đơn chưa hủy.
- Trong **Quản lý thực đơn → Ưu đãi thân thiết**, quản trị viên đặt điểm tặng đăng ký, ngưỡng điểm và phần trăm giảm. Mỗi tài khoản khách chỉ nhận quà một lần khi đăng ký. Đổi mức tặng chỉ áp dụng cho tài khoản mới. Đặt 0% để tạm tắt giảm giá, điểm vẫn được tích.
- Đơn giao thành công không dùng điểm được cộng 1 điểm. Khi đủ điểm, trang thanh toán chọn sẵn ưu đãi nếu tổng tiền giảm thêm. Dùng ưu đãi sẽ đưa số dư về 0, kể cả điểm vượt ngưỡng. Khách có thể bỏ chọn để giữ điểm. Mã giảm 100% tiền món không làm mất điểm. Đơn đã dùng điểm không tích thêm và được hoàn đúng số điểm đã trừ nếu hủy.
- Khi đặt hộ, quản trị viên nhập tên đăng nhập của khách ở bước thanh toán. Đơn thuộc người đặt, khách chỉ nhận điểm khi giao thành công. Để trống nếu không tích điểm. Xem lại trong **Đơn hàng**, có thể tìm bằng tên đăng nhập.
- Trường `Orders.AssistedCustomerId` lưu tài khoản nhận điểm cho đơn đặt hộ.

### Bảo vệ tài khoản và triển khai

- Bản chính thức cần HTTPS đến ứng dụng. Nếu dùng reverse proxy, cấu hình kết nối HTTPS đến Kestrel hoặc khai báo proxy tin cậy và xử lý giao thức chuyển tiếp trước khi bật chuyển hướng. Chỉ dùng Development khi thử trên máy.
- Đăng nhập admin, mở ảnh đại diện → **Xác thực hai lớp**. Xác nhận mật khẩu, quét QR bằng ứng dụng xác thực, nhập mã mới và cất mã dự phòng một lần ngoài thiết bị. Nếu dùng mã dự phòng, vào trang này để tắt, sau đó bật lại trên thiết bị mới. Lưu bền vững và bảo vệ khóa ASP.NET Core Data Protection khi triển khai, vì khóa này bảo vệ thông tin xác thực.
- Phiên admin có thời hạn trượt 20 phút. **Đăng xuất mọi thiết bị** thu hồi phiên tài khoản. Mục **Nhật ký bảo mật** hiển thị 100 sự kiện gần nhất. Nhật ký đơn hàng lưu kết quả chuyển trạng thái.
- Giới hạn đăng ký 5 lần/phút/IP, đặt hàng 20 lần/phút/IP và gửi chat 30 tin/phút/tài khoản. Các giới hạn và danh sách kết nối đang mở nằm trong bộ nhớ từng máy chủ.
- NuGet kiểm tra cả thư viện gián tiếp khi restore. Dependabot được cấu hình đề xuất cập nhật hằng tuần trên GitHub sau khi đưa cấu hình lên nhánh mặc định.

### Chạy kiểm thử hồi quy đặt hàng

Dùng PowerShell 7, SQL Server LocalDB, sqlcmd, Node.js, Chrome và playwright-core. Chạy `dotnet build coffee -c Release` rồi `./tests/run-isolated.ps1 -Browser`. Mỗi nhóm dùng cơ sở dữ liệu tạm và Geoapify giả lập. Để gọi API thật với địa chỉ công khai, dùng `./tests/run-isolated.ps1 -Cases GeoapifyLive`.

### Giỏ hàng, đồng bộ và tra cứu đơn

Giỏ thành viên được lưu theo tài khoản trên SQL Server và dùng lại được khi đăng nhập trên thiết bị khác. Sau khi đăng nhập hoặc đăng ký, khách có thể chuyển từng dòng từ giỏ khách trong cùng phiên sang giỏ tài khoản hoặc giữ riêng. Hệ thống kiểm tra phiên bản, giá, tùy chọn, số lượng và tồn kho trước khi chuyển. Các dòng chưa chọn vẫn ở giỏ khách. Giỏ quản trị viên tách riêng theo phiên. Khi kết nối trở lại, website đọc lại giỏ từ máy chủ. Thao tác chưa gửi được khi mất mạng cần thực hiện lại sau khi kiểm tra giỏ và đơn đã đặt.

Vào **Đơn của tôi → Tra cứu đơn hàng** và nhập số điện thoại người nhận để xem các đơn trong 1 tháng gần nhất, bao gồm đơn đã hủy. Có thể nhập riêng mã 6 ký tự hoặc mã đầy đủ để tìm một đơn. Khi trùng mã ngắn, hãy dùng mã đầy đủ. Quyền xem chi tiết phụ thuộc vào phiên đặt đơn và tài khoản đăng nhập. Giới hạn 6 lượt mỗi phút trên mỗi IP.

Đơn thành viên đã giao được cộng 1 điểm nếu không dùng điểm giảm giá. Khi đơn dùng điểm bị hủy, ưu đãi được hoàn lại.

### Kiểm tra giao dịch và đóng gói

Xem [tình huống kiểm tra giao dịch, quyền riêng tư và hóa đơn mẫu](docs/KIEM-TRA-GIAO-DICH.md). Khi triển khai, hãy sao lưu dữ liệu trước khi áp dụng thay đổi SQL.

Bản dựng mặc định giữ thư viện xử lý ảnh và bỏ tệp ký hiệu gỡ lỗi gốc `libSkiaSharp.pdb` khỏi thư mục đầu ra. Có thể thêm `-p:IncludeSkiaNativeSymbols=true` vào lệnh build hoặc publish khi cần chẩn đoán thư viện này. CSS và JavaScript kèm phiên bản được lưu dài hạn. Trang chứa thông tin cá nhân được yêu cầu không lưu vào bộ nhớ đệm.
