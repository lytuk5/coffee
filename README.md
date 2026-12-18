# Dưa Hấu Coffee

[Trạng thái dự án, kết quả kiểm thử và việc cần tiếp tục](docs/PROJECT-STATUS.md)

Website đặt món và quản lý quán cà phê. Khách có thể xem thực đơn, đặt món và theo dõi đơn hàng. Chủ quán có trang quản lý riêng để cập nhật món, xử lý đơn và trả lời tin nhắn của khách.

## Giao hàng theo đường đi với Leaflet, OpenStreetMap và OSRM

Trong **Đơn hàng → Cài đặt bán online**, nhập địa chỉ, ghim vị trí quán và lưu đơn giá, km miễn phí, km tối đa (0 nghĩa là không giới hạn). Mọi đơn mới cần báo giá OSRM hợp lệ. Đơn giá 0 đồng vẫn yêu cầu tuyến hợp lệ.

Khách nhập số nhà và tên đường hoặc tên địa điểm, ví dụ “287 Phan Văn Hớn, Quận 12” hoặc “Bến xe An Sương”. Hóa đơn dưới mã giảm giá tự cập nhật. Máy chủ tra địa chỉ cục bộ từ dữ liệu OpenStreetMap và tính đường bằng OSRM. Không cần đăng nhập để xem hóa đơn và đặt hàng. Khi không tìm thấy địa chỉ, khách có thể dùng vị trí hiện tại nếu đang ở điểm nhận (cần HTTPS hoặc localhost và quyền định vị). Khách có tài khoản cũng có thể chọn địa chỉ đã lưu. Cấu hình Osrm:AddressAliases liên kết địa chỉ cũ của địa điểm công cộng với tên trong dữ liệu OSM. Giỏ thành viên được lưu theo tài khoản trong SQL Server. Khi đăng xuất, website giữ giỏ thành viên và hiển thị lại giỏ khách vãng lai của phiên hiện tại. Không tự lấy tâm đường để tính phí.

Máy chủ hỏi OSRM theo hồ sơ ô tô, tìm đường trong phạm vi 250 m quanh mỗi ghim và kiểm tra giới hạn trước khi làm tròn đến mét. Phí bằng `max(0, km đường đi − km miễn phí) × đơn giá`, làm tròn đến đồng. Với 2.562 m, miễn 1 km và 5.000đ/km, phí là 7.810đ. Voucher tính trên tiền món sau ưu đãi điểm. Sửa địa chỉ sẽ xóa ghim cũ. Trang thanh toán tự làm mới báo giá khi gần hết hạn và nhắc khách kiểm tra lại tổng tiền. Báo giá được bảo vệ trong 10 phút, gắn với giỏ, cấu hình, địa chỉ và ghim. Máy chủ tính lại phí từ số mét đã xác thực. Khi OSRM mất kết nối, báo giá hợp lệ còn hạn vẫn dùng được, không cấp báo giá mới.

Dữ liệu địa chỉ © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL. Chạy lại Setup-OSRM.bat sau khi cập nhật để tạo tệp hcm/addresses.tsv. Trên VPS, chép tệp này và đặt Osrm__AddressIndex trỏ đến đường dẫn mà ứng dụng đọc được. Khởi động lại web sau khi thay tệp.

### Cài OSRM tự động trên Windows

1. Cài Docker Desktop, hoàn tất thiết lập ban đầu và chọn Linux containers. Máy cần Internet khi tải dữ liệu lần đầu.
2. Nhấp đúp [Setup-OSRM.bat](Setup-OSRM.bat) ở thư mục gốc của dự án. Giữ nguyên thư mục `scripts` đi kèm. Chương trình mở Docker nếu cần, tải bản đồ Việt Nam từ Geofabrik, kiểm tra tệp, cắt vùng TP.HCM và chạy ba bước xử lý OSRM.
3. Đợi dòng màu xanh `OK - http://127.0.0.1:5050` kèm số mét của tuyến thử. Sau đó chạy Visual Studio bằng F5. Trên cơ sở dữ liệu mới, nhớ lưu địa chỉ, ghim quán và giá giao hàng trong trang quản trị.

Ưu tiên `D:\OSRM`. Nếu không có ổ D, chương trình dùng `%LOCALAPPDATA%\OSRM`. Có thể chép thư mục `hcm` đã xử lý vào đó trước khi chạy để tiết kiệm thời gian. Nếu đã có container `coffee-osrm`, chương trình dùng lại và kiểm tra tuyến thật. Nếu bị gián đoạn lúc xử lý, chạy lại file BAT. Nếu trùng cổng hoặc container cũ lỗi, kiểm tra `docker ps -a` và `docker logs coffee-osrm`. Chương trình không tự xóa container cũ.

### Chạy trên Windows với Docker Desktop

Mở Docker Desktop ở D:\Docker\App và chờ `docker info` trả về thông tin máy chủ Linux. Nếu container đã có, chỉ cần chạy các lệnh PowerShell sau. Cấu hình `unless-stopped` khởi động lại cùng Docker trừ khi đã chủ động dừng container.

```powershell
docker start coffee-osrm
docker logs --tail 8 coffee-osrm
$r = Invoke-RestMethod 'http://127.0.0.1:5050/route/v1/driving/106.698200,10.772500;106.705600,10.787800?overview=false&radiuses=250;250'
$r.code
$r.routes[0].distance
```

Đợi log báo `running and waiting for requests`. Kết quả mong đợi là `Ok` và khoảng cách tính bằng mét. Bản TP.HCM và vùng lân cận lưu ở D:\OSRM\hcm, giới hạn kinh độ 106.1–107.35 và vĩ độ 10.25–11.4. Tuyến sát biên có thể thiếu đường. Với quán ngoài vùng này, mở rộng hoặc thay vùng cắt rồi xử lý lại.

### Tạo mới dữ liệu khi chưa có container

Đặt tệp Việt Nam tại D:\OSRM\data\vn.osm.pbf. Dùng thư mục đích trống và cùng phiên bản image cho cả bốn lệnh OSRM. Nếu đã có bộ hcm, chọn tên thư mục khác để tránh ghi đè. Không ghép các tệp của hai lần xử lý.

```powershell
$img = 'ghcr.io/project-osrm/osrm-backend@sha256:e1929ae2818226284d7ef007329098a30851c11528ab3712bc9c8d68da78278b'
$dir = 'D:\OSRM\hcm'
New-Item -ItemType Directory -Path $dir -ErrorAction Stop
docker run --rm -v D:\OSRM\data:/source:ro -v "${dir}:/data" $img sh -c 'apt-get update && apt-get install -y --no-install-recommends osmium-tool && osmium extract -s complete_ways -b 106.1,10.25,107.35,11.4 /source/vn.osm.pbf -o /data/hcm.osm.pbf'
if ($LASTEXITCODE) { throw 'osmium' }
docker run --rm -v "${dir}:/data" $img osrm-extract -t 3 -p /opt/car.lua /data/hcm.osm.pbf
if ($LASTEXITCODE) { throw 'extract' }
foreach ($step in 'osrm-partition','osrm-customize') {
    docker run --rm -v "${dir}:/data" $img $step -t 3 /data/hcm.osrm
    if ($LASTEXITCODE) { throw $step }
}
docker run -d --name coffee-osrm --restart unless-stopped -p 127.0.0.1:5050:5000 -v "${dir}:/data:ro" $img osrm-routed --algorithm mld /data/hcm.osrm
```

Cấu hình khu vực và topping cũ được lưu riêng trong LegacyDeliverySettings và LegacyAddressZones khi nâng cấp. Đơn lịch sử giữ nguyên thông tin lúc bán.

### Triển khai trên VPS

1. Sao lưu SQL Server và khóa Data Protection. Khi khởi động, ứng dụng tự chạy EF migrations tới TransferReviewAndRouteOnly. Kiểm tra trước trên bản sao, đặc biệt nếu từng lưu khóa bản đồ cũ vì migration bỏ cột ProtectedMapsKey.
2. Chép toàn bộ `hcm.osrm*` lên VPS vào /srv/osrm. Dùng lệnh docker run cuối ở trên với volume `/srv/osrm:/data:ro` và đúng image theo digest. Chạy lại kiểm tra tuyến ngay trên VPS. Không cần máy Windows cá nhân hoạt động.
3. Nếu web chạy trực tiếp trên VPS, giữ `Osrm__BaseUrl=http://127.0.0.1:5050`. Nếu cả hai cùng chạy Docker, nối chung mạng Docker riêng, bỏ phần -p và đặt `Osrm__BaseUrl=http://coffee-osrm:5000` trong container web. Không mở cổng định tuyến ra Internet.
4. Chạy `dotnet publish coffee/do_an_1.csproj -c Release -o publish`. Cài ASP.NET Core 10 trên máy chủ và cấu hình `ConnectionStrings__CafeDatabase` trỏ đến SQL Server thay cho LocalDB. Bật HTTPS cho Kestrel, kể cả kết nối từ reverse proxy nếu dùng cấu hình hiện tại. Giữ thư mục khóa Data Protection bền vững và giới hạn truy cập nhật ký vì URL OSRM có tọa độ.
5. Kiểm tra đăng nhập, lưu ghim, báo phí, tổng tiền và đặt đơn trước khi mở nhận đơn. Với lưu lượng lớn, bố trí máy chủ bản đồ nền phù hợp và giữ ghi công OpenStreetMap. Dịch vụ định tuyến và máy chủ ảnh bản đồ hoạt động độc lập.

### Kiểm thử định tuyến

Dùng PowerShell 7 và quy trình tạo database thử ở cuối README. Trên mỗi database thử mới, thay tham số kiểm thử bằng `-Routing` để so sánh /Cart/Shipping với OSRM thật, thử sửa phí và ghim, kiểm tra voucher, giới hạn và đơn COD. Lần khác đặt `Osrm__BaseUrl=http://127.0.0.1:5059` (cổng trống) trước khi khởi động web thử, dùng `-RoutingOffline` để kiểm tra chặn đơn. Không chạy bộ thử trên dữ liệu bán hàng.

## Bán online

Vào **Đơn hàng → Cài đặt bán online** bằng tài khoản quản trị. Nhập mã giảm giá mỗi dòng một mã, ví dụ `DUAHAU10=10`. Giờ bán dùng giờ Việt Nam, hỗ trợ ca qua đêm. Tạm ngừng nhận đơn vẫn cho phép xem món và giữ giỏ hàng.

Món mới tính theo giá kích cỡ sau khuyến mãi, giữ lựa chọn đường và đá. Khi đặt lại đơn cũ, topping không được thêm vào giỏ hoặc tính tiền. Điểm thân thiết được trừ trước mã giảm giá. Mã áp dụng nhiều lần, mỗi đơn một mã, đến khi quản trị viên gỡ mã. Phí giao cộng cuối cùng. Trong báo cáo, tổng thu bao gồm tiền giao hàng, doanh thu theo từng món loại trừ khoản này.

Khách đăng nhập mở **Đơn của tôi → Sổ địa chỉ** để lưu tối đa 10 địa chỉ. Khi đổi mã, bấm **Cập nhật tiền** trước khi xác nhận. Trang lịch sử kiểm tra trạng thái đơn đang xử lý mỗi 5 giây khi tab hiển thị. Quản trị viên nhận thông báo trong trang qua SignalR. Nhấn **Bật chuông** trong trang Đơn hàng để nghe âm báo trong lần mở trang đó.

Chạy `./tests/checkout-regression.ps1 -Database CafeDuaHauTest_Online -Online` trên cơ sở dữ liệu thử mới theo hướng dẫn bên dưới để kiểm tra quy trình bán online.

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

Để thử giao diện thanh toán trong Visual Studio với tài khoản thử do bạn cấu hình, chọn profile **Dua Hau Coffee Demo** rồi nhấn F5. Website mở tại http://localhost:5503 và dùng cơ sở dữ liệu riêng CafeDuaHauTest_WebDemo.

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

LocalDB mặc định dùng instance `(localdb)\MSSQLLocalDB`. Cơ sở dữ liệu lưu món, giá theo kích cỡ, ảnh tải lên, tài khoản, đơn hàng, đánh giá và tin nhắn.

- [CafeDuaHau.sql](coffee/Database/CafeDuaHau.sql) tạo lược đồ và dữ liệu mẫu đến migration giảm giá món. Sau khi chạy tệp SQL, hãy khởi động ứng dụng để áp dụng các migration còn lại và hoàn tất cài đặt.
- [Sơ đồ quan hệ](coffee/Database/SoDoDatabase.md) mô tả các bảng và khóa ngoại.

Khi sao lưu hoặc chuyển máy chủ, sao lưu cả cơ sở dữ liệu và các tệp `menu-banner`, `menu-banner.json`, `menu-banner.txt` hiện có trong `coffee/App_Data`. Đơn mới được ghi thời điểm giao theo UTC và báo cáo dùng giờ Việt Nam. Đơn cũ dùng ngày giao đã lưu trước đây.

Khi đưa dự án lên GitHub, giữ tệp SQL và migrations trong mã nguồn. Bỏ qua các thư mục `.vs/`, `bin/`, `obj/`, các tệp `App_Data/*.mdf`, `App_Data/*.ldf` và các khóa dịch vụ.

### Bật thanh toán chuyển khoản

Profile **Dua Hau Coffee Demo** dùng cơ sở dữ liệu riêng. Mã QR dùng tài khoản đã cấu hình và có thể chuyển tiền thật, kể cả khi chưa liên kết SePay. Khi bản chính trên LocalDB chưa có tài khoản, trang Chuyển khoản gợi ý thông tin từ Demo. Admin cần kiểm tra và lưu bản nháp. Thay đổi sau đó trên Demo không ghi đè bản chính. Khi chưa cấu hình nhận tiền trên bản chính, thanh toán chuyển khoản bị tắt. Sau khi đặt đơn, khách được chuyển đến trang thanh toán. Khách có thể mở lại trang từ **Đơn của tôi** trong thời hạn 15 phút. Khách không thể tự xác nhận đã nhận tiền. Khi thử nghiệm, dùng tài khoản giả và không xác nhận chuyển tiền trong ứng dụng ngân hàng.

Để nhận tiền thật, mở **Chuyển khoản** trên bản chính. Tải một ảnh VietQR chuyển khoản đến tài khoản (PNG, JPG hoặc WebP tối đa 2 MB). Hệ thống đọc ngân hàng và số tài khoản từ mã QR. Kiểm tra lại, nhập tên chủ tài khoản và lưu. Với ảnh chỉ có chữ hoặc không đọc được mã, chọn ngân hàng và nhập thông tin thủ công. Nếu đã lưu ảnh, cần tải ảnh mới khi đổi tài khoản. Máy chủ tra mã ngân hàng theo Services/QrBanks.cs. Mỗi đơn mới dùng số tiền sau ưu đãi và mã đơn riêng để tạo VietQR trực tiếp trên máy chủ của quán. Đổi tài khoản không ảnh hưởng đến các đơn đã tạo.

Khi admin chưa lưu tài khoản, website cũng có thể đọc các biến môi trường `BankTransfer__BankName`, `BankTransfer__AccountNumber`, `BankTransfer__AccountName` và `BankTransfer__BankCode` (mã ngân hàng để tạo QR). QR hết hạn sau 15 phút. Khi chưa có khóa webhook, admin kiểm tra sao kê và chọn **Xác nhận đã nhận tiền** trong **Đơn hàng**. Đơn thủ công giữ kho và điểm đến khi được xử lý. Khách có thể bấm **Tôi đã chuyển khoản** để báo quán. Nút này không xác nhận tiền về. Khách cần liên hệ quán để hủy đơn thủ công. Admin mở **Đơn hàng → Cần đối chiếu** để xử lý các đơn đã báo chuyển hoặc hết hạn QR. Sau khi kiểm tra sao kê, chọn **Xác nhận đã nhận tiền** hoặc **Đã kiểm tra, chưa nhận tiền · Hủy**. Kiểm tra mục này thường xuyên vì đơn thủ công không tự hủy. Nếu chưa nhận tiền sau khi đối chiếu, admin hủy đơn để hoàn kho và điểm. Bật SePay sau đó không làm mất tùy chọn xác nhận của đơn thủ công cũ.

Với đơn đối soát tự động qua SePay, hệ thống giữ kho và điểm thêm 5 phút để chờ thông báo đến trễ. Thời điểm giao dịch lấy từ `transactionDate` theo giờ Việt Nam. Giao dịch quá hạn được chuyển sang xử lý hoàn tiền. Khi ứng dụng chạy, dịch vụ kiểm tra mỗi 15 giây và hủy đơn hết hạn, hoàn kho và trả điểm. Khi nâng cấp, đối chiếu các đơn đang chờ trước khi khởi động vì quy tắc này áp dụng cả cho đơn cũ.

Quán lần lượt xác nhận pha chế, giao hàng và giao thành công. Đơn chuyển khoản phải được xác nhận nhận tiền trước khi pha chế. Trong **Đơn hàng**, mở **Nhật ký đơn hàng** để xem thay đổi từ khi nâng cấp. Mở **Đối soát & hoàn tiền** để kiểm tra giao dịch lệch và các đơn đã hủy nhưng đã nhận tiền. Quán hoàn tiền qua ngân hàng rồi nhập mã giao dịch để ghi nhận. Việc ghi chú đối soát không xác nhận thanh toán.

#### Tự xác nhận chuyển khoản với SePay

1. Kết nối tài khoản nhận của quán với SePay. Tạo webhook sự kiện **Có tiền vào**, định dạng **JSON**, xác thực **API Key**, trỏ tới địa chỉ HTTPS của website tại đường dẫn `/webhooks/sepay`. Bật gửi lại khi máy chủ trả lỗi. Xem [hướng dẫn webhook SePay](https://docs.sepay.vn/tich-hop-webhooks.html).
2. Đặt `BankTransfer__WebhookApiKey` bằng khóa đã cấu hình cho webhook. Giữ khóa trong cấu hình riêng của máy chủ. Kiểm tra tài khoản đã lưu trong trang **Chuyển khoản** đúng với tài khoản đã liên kết rồi khởi động lại ứng dụng.
3. Khi SePay báo có tiền, website đối chiếu tài khoản nhận đã lưu trong đơn, tổng tiền và nội dung `DH` kèm mã đơn đầy đủ. QR dùng nội dung không dấu gạch để khớp với mã ngân hàng nhận được. Đơn cũ dùng dạng `DH-` vẫn đối soát được. Trang **Đơn của tôi** tự cập nhật khi có xác nhận. Chủ quán thấy mã giao dịch SePay trên trang quản trị và vẫn thực hiện bước xác nhận đã giao.

Đổi tài khoản nhận bằng cách cập nhật cấu hình và kết nối tài khoản mới trong SePay. Thay đổi áp dụng cho đơn mới. Duy trì kết nối tài khoản cũ cho các đơn còn chờ đối soát nếu vẫn muốn nhận thông báo về chúng. Đơn cũ tạo trước khi bổ sung trường tài khoản nhận vẫn có thể được đối soát thủ công.

Nếu số tiền hoặc thông tin chuyển khoản không khớp, đơn vẫn chờ đối soát. Khoản đến sau khi hủy vẫn được ghi nhận để chủ quán kiểm tra và xử lý hoàn tiền nếu cần. Đơn giữ trạng thái đã hủy.

### Điểm thân thiết và đặt hộ

- Khách đăng nhập và bấm hình tròn cạnh **Đăng xuất** để xem điểm. Số điểm được tính từ lịch sử đơn, kể cả đơn đã giao trước khi cập nhật.
- Trong **Quản lý thực đơn → Ưu đãi**, quản trị viên đặt ngưỡng điểm và phần trăm giảm. Đặt 0% để tạm tắt giảm giá, điểm vẫn được tích.
- Đơn giao thành công cộng 1 điểm. Khi đủ điểm, đơn có giá trị tiếp theo của khách tự động dùng hết điểm. Đơn này không tích thêm điểm. Nếu hủy, hệ thống hoàn số điểm đã dùng.
- Khi đặt hộ, quản trị viên nhập tên đăng nhập của khách ở bước thanh toán. Đơn thuộc người đặt, khách chỉ nhận điểm khi giao thành công. Để trống nếu không tích điểm. Xem lại trong **Đơn hàng**, có thể tìm bằng tên đăng nhập.
- Ứng dụng tự áp dụng migration `20261214120000_AssistedPoints` khi khởi động. Trường `Orders.AssistedCustomerId` lưu tài khoản nhận điểm cho đơn đặt hộ.

### Bảo vệ tài khoản và triển khai

- Bản chính thức cần HTTPS đến ứng dụng. Nếu dùng reverse proxy, cấu hình kết nối HTTPS đến Kestrel hoặc khai báo proxy tin cậy và xử lý giao thức chuyển tiếp trước khi bật chuyển hướng. Chỉ dùng Development khi thử trên máy.
- Đăng nhập admin, mở ảnh đại diện → **Xác thực hai lớp**. Xác nhận mật khẩu, quét QR bằng ứng dụng xác thực, nhập mã mới và cất mã dự phòng một lần ngoài thiết bị. Nếu dùng mã dự phòng, vào trang này để tắt, sau đó bật lại trên thiết bị mới. Lưu bền vững và bảo vệ khóa ASP.NET Core Data Protection khi triển khai, vì khóa này bảo vệ thông tin xác thực.
- Phiên admin có thời hạn trượt 20 phút. **Đăng xuất mọi thiết bị** thu hồi phiên tài khoản. Mục **Nhật ký bảo mật** hiển thị 100 sự kiện gần nhất. Nhật ký đơn hàng lưu kết quả chuyển trạng thái.
- Giới hạn đăng ký 5 lần/phút/IP, đặt hàng 20 lần/phút/IP và gửi chat 30 tin/phút/tài khoản. Các giới hạn và danh sách kết nối đang mở nằm trong bộ nhớ từng máy chủ.
- NuGet kiểm tra cả thư viện gián tiếp khi restore. Dependabot được cấu hình đề xuất cập nhật hằng tuần trên GitHub sau khi đưa cấu hình lên nhánh mặc định.

### Chạy kiểm thử hồi quy đặt hàng

Khởi động OSRM với dữ liệu TP.HCM trước khi thử đặt đơn.

Cần PowerShell 7, `sqlcmd` và SQL Server LocalDB. Từ thư mục repo, khởi động một phiên riêng dùng cơ sở dữ liệu thử có tên bắt đầu bằng `CafeDuaHauTest_`:

```powershell
$env:ConnectionStrings__CafeDatabase = 'Server=(localdb)\MSSQLLocalDB;Database=CafeDuaHauTest_Checkout;Integrated Security=True;TrustServerCertificate=True'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:BankTransfer__Demo = 'false'
$env:BankTransfer__BankName = 'Vietcombank'
$env:BankTransfer__BankCode = 'VCB'
$env:BankTransfer__WebhookApiKey = [guid]::NewGuid().ToString('N')
$env:BankTransfer__AccountNumber = '00000000'
$env:BankTransfer__AccountName = 'Test Account'
dotnet run --project ./coffee/do_an_1.csproj --no-launch-profile --urls http://127.0.0.1:5579
```

Mở terminal khác và chạy `./tests/checkout-regression.ps1 -Database CafeDuaHauTest_Checkout`. Thêm `-Guest` để kiểm thử đặt hàng không đăng nhập và kiểm tra trình duyệt khác không thể xem hoặc hủy đơn. Kịch bản tạo tài khoản, đặt đơn và sửa dữ liệu món mẫu trong cơ sở dữ liệu thử.

Để mô phỏng tự xác nhận chuyển khoản, dùng bộ dữ liệu giả ở trên. Trước khi chạy ứng dụng, đặt thêm `BankTransfer__WebhookApiKey` bằng một khóa ngẫu nhiên dành riêng cho phiên thử. Trong terminal kiểm thử, đặt `BankTransfer__WebhookApiKey`, `BankTransfer__BankCode` và `BankTransfer__AccountNumber` cùng giá trị như ở terminal chạy ứng dụng. Chạy lệnh kiểm thử với tham số `-Webhook` (có thể kết hợp -Guest). Kịch bản gửi giao dịch JSON thử vào localhost và kiểm tra kết quả trong LocalDB.

### Giỏ hàng, đồng bộ và tra cứu đơn

Khi khởi động, EF Core tự tạo bảng `CustomerCarts` qua migration cùng tên. Giỏ thành viên được lưu theo tài khoản trên SQL Server và dùng lại được khi đăng nhập trên thiết bị khác. Giỏ khách và giỏ quản trị viên vẫn tách riêng theo phiên. Khi kết nối trở lại, website đọc lại giỏ từ máy chủ. Thao tác chưa gửi được khi mất mạng cần thực hiện lại sau khi kiểm tra giỏ và đơn đã đặt.

Khách chưa đăng nhập vào **Đơn của tôi → Tra cứu đơn hàng**, nhập mã 6 ký tự hoặc mã đầy đủ đã sao chép cùng số điện thoại của đơn. Khi trùng mã ngắn, hãy dùng mã đầy đủ. Kết quả chỉ gồm mã ngắn, trạng thái, thời gian và tổng tiền. Giới hạn 6 lượt mỗi phút trên mỗi IP.

Đơn thành viên đã giao được cộng 1 điểm nếu không dùng điểm giảm giá. Khi đơn dùng điểm bị hủy, ưu đãi được hoàn lại.
