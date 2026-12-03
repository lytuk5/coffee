# Dưa Hấu Coffee

Website đặt món và quản lý quán cà phê. Khách có thể xem thực đơn, đặt món và theo dõi đơn hàng. Chủ quán có trang quản lý riêng để cập nhật món, xử lý đơn và trả lời tin nhắn của khách.

## Tính năng

| Khách hàng | Chủ quán |
| --- | --- |
| Tìm món theo tên, lọc theo danh mục và xem ảnh, mô tả, giá theo kích cỡ. | Thêm, sửa, xóa món, tải nhiều ảnh, đổi giá, xóa ảnh, bật nhãn HOT hoặc đặt mức giảm giá theo phần trăm. |
| Đăng ký bằng số điện thoại và đăng nhập bằng mật khẩu. | Tra cứu đơn theo mã đơn, tài khoản khách, tên người nhận hoặc số điện thoại. |
| Thêm món vào giỏ, nhập thông tin giao hàng trong hộp thoại và theo dõi đơn của mình. | Xem món, số lượng, giá tiền và thông tin giao hàng. Hủy đơn đang chờ hoặc xác nhận đã giao. |
| Đánh giá công khai từ 1 đến 5 sao và viết nhận xét cho món đã nhận. | Xem đánh giá của khách và có thể xóa tin nhắn do khách gửi. |

Chat giữa khách và chủ quán dùng SignalR. Bong bóng chat ở góc dưới bên phải, khung chat có thể thu nhỏ, và lịch sử tin nhắn được lưu trong cơ sở dữ liệu.

## Công nghệ

- ASP.NET Core MVC trên .NET 10, Razor, HTML, CSS và JavaScript.
- Entity Framework Core và SQL Server Express LocalDB.
- SignalR cho trò chuyện thời gian thực. Xác thực bằng cookie, phân quyền khách hàng và chủ quán.

## Tải và chạy trên Windows

1. Trên GitHub, chọn **Code → Download ZIP**, giải nén, rồi mở thư mục chứa `Coffe.slnx`. Nếu dùng Git, chạy `git clone https://github.com/lytuk5/coffee.git`.
2. Cài .NET 10 SDK, Visual Studio hỗ trợ .NET 10 với workload **ASP.NET and web development**, và SQL Server Express LocalDB.
3. Mở [Coffe.slnx](Coffe.slnx) trong Visual Studio.
4. Chọn profile **Dua Hau Coffee** và nhấn **F5**. Website mở ở `http://localhost:5500`. Ứng dụng tự áp dụng migration để tạo cơ sở dữ liệu `CafeDuaHau` và nạp thực đơn mẫu.

Bạn cũng có thể chạy từ thư mục chứa solution.

```powershell
dotnet run --project .\coffee\do_an_1.csproj --launch-profile "Dua Hau Coffee"
```

### Tạo tài khoản chủ quán lần đầu

Chạy lệnh sau từ thư mục chứa solution và nhập mật khẩu bạn chọn khi được nhắc.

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

LocalDB mặc định dùng instance `(localdb)\MSSQLLocalDB`. Cơ sở dữ liệu lưu món, giá theo kích cỡ, ảnh tải lên, tài khoản, đơn hàng, đánh giá và tin nhắn.

- [CafeDuaHau.sql](coffee/Database/CafeDuaHau.sql) tạo lược đồ và dữ liệu mẫu đến migration giảm giá món. Sau khi chạy tệp SQL, hãy khởi động ứng dụng để áp dụng các migration còn lại và hoàn tất cài đặt.
- [Sơ đồ quan hệ](coffee/Database/SoDoDatabase.md) mô tả các bảng và khóa ngoại.

Khi sao lưu hoặc chuyển máy chủ, sao lưu cả cơ sở dữ liệu và các tệp `menu-banner`, `menu-banner.json`, `menu-banner.txt` hiện có trong `coffee/App_Data`. Đơn mới được ghi thời điểm giao theo UTC và báo cáo dùng giờ Việt Nam. Đơn cũ dùng ngày giao đã lưu trước đây.

Khi đưa dự án lên GitHub, giữ tệp SQL và migrations trong mã nguồn. Bỏ qua các thư mục `.vs/`, `bin/`, `obj/`, các tệp `App_Data/*.mdf`, `App_Data/*.ldf` và các khóa dịch vụ.

### Bật thanh toán chuyển khoản

Đặt đủ ba biến môi trường `BankTransfer__BankName`, `BankTransfer__AccountNumber` và `BankTransfer__AccountName` trước khi khởi động. Khách thấy tài khoản nhận tiền và nội dung chuyển khoản trong chi tiết đơn đang chờ. Chủ quán đối chiếu giao dịch thủ công.

### Chạy kiểm thử hồi quy đặt hàng

Cần PowerShell 7, `sqlcmd` và SQL Server LocalDB. Từ thư mục repo, khởi động một phiên riêng dùng cơ sở dữ liệu thử có tên bắt đầu bằng `CafeDuaHauTest_`:

```powershell
$env:ConnectionStrings__CafeDatabase = 'Server=(localdb)\MSSQLLocalDB;Database=CafeDuaHauTest_Checkout;Integrated Security=True;TrustServerCertificate=True'
$env:BankTransfer__BankName = 'Test Bank'
$env:BankTransfer__AccountNumber = '00000000'
$env:BankTransfer__AccountName = 'Test Account'
dotnet run --project ./coffee/do_an_1.csproj --no-launch-profile --urls http://127.0.0.1:5579
```

Mở terminal khác và chạy `./tests/checkout-regression.ps1 -Database CafeDuaHauTest_Checkout`. Kịch bản tạo tài khoản, đặt đơn và sửa dữ liệu món mẫu trong cơ sở dữ liệu thử.
