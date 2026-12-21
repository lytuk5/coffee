# Dưa Hấu Coffee — Trạng thái dự án

**Cập nhật bản đồ trên bản làm việc sau 8dfe3df** — Geoapify là dịch vụ mặc định. Xem [cấu hình và giới hạn kiểm thử](GEOAPIFY.md). Các kết quả định tuyến cục bộ của phiên bản trước chỉ có giá trị lịch sử.

**Mốc mã nguồn đã kiểm tra trước đây** [f1bb38b](https://github.com/lytuk5/coffee/commit/f1bb38b6c168aa3bbb038cc9438afb7e7de871e3) trên [main](https://github.com/lytuk5/coffee/tree/main). Tài liệu ghi nhận kết quả các đợt phát triển và kiểm thử đến mốc này. Khi tiếp tục, đối chiếu với HEAD hiện tại.

**Sau khi hoàn thiện luồng địa chỉ bên dưới**, chạy kiểm thử hồi quy trên bản clone sạch và tự động hóa các tình huống nhiều thiết bị, mất mạng, tranh tồn kho. Đã có bản chạy thử cục bộ. Chưa xác nhận khả năng chịu tải hay vận hành trên VPS.

## Ưu tiên tiếp theo — Tự nhận địa chỉ và báo phí giao hàng

**Yêu cầu cần triển khai và kiểm thử.** Trang đặt hàng đã có xử lý khi nhập địa chỉ trong [online.js](../coffee/wwwroot/js/online.js). Kiểm tra và hoàn thiện luồng hiện có. Chưa xác nhận tự lưu địa chỉ quán hoặc triển khai VPS.

### Câu lệnh để tiếp tục trong Codex

> Hãy hoàn thiện việc tự nhận địa chỉ quán và địa chỉ giao hàng cho Dưa Hấu Coffee. Khi đặt hàng, khách vãng lai, thành viên và Admin đặt hàng hoặc đặt hộ chỉ cần nhập địa chỉ nhận. Sau khi người dùng ngừng gõ, hệ thống tự tìm tọa độ, lấy vị trí quán đã lưu, tính quãng đường thực tế bằng Geoapify và cập nhật ngay phí ship cùng tổng hóa đơn. Không yêu cầu nhấn Enter, rời ô nhập, chọn gợi ý, ghim bản đồ hay bấm nút tính phí khi địa chỉ đã đủ rõ. Giữ thao tác xác nhận đơn hàng riêng.
>
> Khi Admin nhập hoặc sửa địa chỉ quán, tự xác định tọa độ, cập nhật ghim và tự lưu cặp địa chỉ–tọa độ hợp lệ trên máy chủ. Hiển thị trạng thái đang tìm, đã lưu hoặc cần bổ sung thông tin. Không yêu cầu Admin mở trình duyệt hay bật máy cá nhân liên tục. Chuẩn bị triển khai website, SQL Server, và kết nối Geoapify trên hạ tầng chạy liên tục, độc lập với máy Admin. Kiểm thử thực tế và ghi rõ phần nào đã chạy được, phần nào còn thiếu hạ tầng.

### Tiêu chí nghiệm thu

- Thử gõ, dán, tự điền, chọn địa chỉ đã lưu, sửa và xóa địa chỉ ở cả ba vai trò. Khi địa chỉ đủ rõ, hóa đơn dưới mã giảm giá tự hiện chi tiết món, số lượng, khoảng cách, phí giao, giảm giá và tổng tiền. Không tự gửi đơn.
- Chờ người dùng ngừng gõ khoảng 800 ms trước khi tra cứu. Hủy hoặc bỏ qua phản hồi cũ. Khi địa chỉ thay đổi, xóa báo giá cũ ngay. Nếu kết quả mơ hồ, yêu cầu nhập thêm phường/xã hoặc tỉnh/thành phố, không tự đoán tọa độ.
- Chỉ Admin được sửa vị trí quán. Lưu địa chỉ và tọa độ cùng lúc khi kết quả rõ ràng, không lưu theo các cài đặt khác đang sửa. Giữ vị trí hợp lệ trước đó nếu tra cứu thất bại. Tải lại trang và đăng nhập từ máy khác để xác nhận đã lưu.
- Tính từ quán đến điểm nhận theo công thức ở mục 4. Máy chủ kiểm tra lại báo giá, giới hạn giao, tọa độ và phí trước khi tạo đơn. Khi quán đổi vị trí hoặc đơn giá, vô hiệu báo giá cũ và tính lại. Không cho đặt với phí chưa xác định, kể cả khi Geoapify mất kết nối.
- Kiểm tra trên điện thoại và máy tính. Sau khi triển khai, tắt máy cá nhân của Admin, dùng thiết bị khác qua mạng ngoài để thử nhập địa chỉ và nhận báo giá. Đóng tab Admin khi máy chủ vẫn chạy cục bộ chưa đủ để xác nhận tiêu chí này.

## 1. Bắt đầu phiên làm việc mới

1. Mở đúng thư mục chứa `Coffe.slnx`. Trên máy phát triển, thư mục là `D:\học tập\lập trình web\do_an\Coffe`. Đọc [README](../README.md), tài liệu này và [các bài kiểm thử](../tests/).
2. Kiểm tra nhánh, thay đổi chưa commit và lịch sử trước khi sửa. Giữ nguyên thay đổi của người dùng. Nếu HEAD đã thay đổi, rà lại các phần liên quan kể từ mốc trên.
3. Dùng SQL Server riêng cho kiểm thử. Ứng dụng tự chạy migration khi khởi động. Kiểm tra chuỗi kết nối trước khi mở ứng dụng, kể cả khi dùng Visual Studio.
4. Dùng tài khoản, đơn, cấu hình ngân hàng giả và cổng web riêng. Giữ nguyên dữ liệu thật, mật khẩu Admin và bản demo đang chạy. Không gửi SMS, email hay chuyển tiền thật. **Twilio thật đang tạm hoãn theo yêu cầu.**

```powershell
git status -sb
git remote -v
git log -5 --oneline
git diff --stat f1bb38b HEAD
dotnet --list-sdks
dotnet build .\Coffe.slnx -c Release
dotnet run --project tests/GrabMapsTests -c Release
```

## 2. Kiến trúc và phạm vi

- Website **chỉ bán online, giao tận nơi**. Giữ tiếng Việt, giao diện hiện tại, bố cục gọn trên điện thoại. Thực đơn máy tính bố trí 4 món mỗi hàng.
- ASP.NET Core MVC .NET 10, Razor, EF Core và SQL Server LocalDB, SignalR, JavaScript và CSS. Dự án web ở [coffee/do_an_1.csproj](../coffee/do_an_1.csproj). Cấu hình dịch vụ, giới hạn yêu cầu, phiên và migration ở [Program.cs](../coffee/Program.cs).
- Database mặc định `CafeDuaHau`. Migration mới nhất ở mốc này là [CustomerCarts](../coffee/Migrations/20261218141811_CustomerCarts.cs), chỉ thêm bảng giỏ thành viên. Sao lưu và thử nâng cấp trên bản sao trước khi triển khai dữ liệu thật.
- Không đưa lại bán tại quán, Google Maps, topping hay phí theo khu vực. Giữ bản đồ cho quản trị và sổ địa chỉ. Biểu mẫu đặt hàng ưu tiên nhập địa chỉ trực tiếp.
- Ưu tiên ổ D cho công cụ và dữ liệu lớn. Không commit khóa, thông tin khách, tệp database, log hoặc dữ liệu bản đồ.

## 3. Các chức năng đã triển khai

| Nhóm | Hành vi và nơi kiểm tra |
|---|---|
| Tài khoản | Đăng ký, đăng nhập, đăng xuất, phân quyền khách hàng và Admin, quản lý phiên, xác thực bổ sung, khôi phục mật khẩu qua SMS. Xem các tệp AccountController trong [Controllers](../coffee/Controllers/). |
| Thực đơn | Quản lý món, ảnh, danh mục, giá, giảm giá, size, trạng thái bán và tồn kho. Tìm kiếm không dấu, chuẩn hóa khoảng trắng, hỗ trợ “cafe”. Bánh thuộc danh mục `banh` bỏ tùy chọn đường và đá ở giao diện và máy chủ. |
| Giỏ | [CartService](../coffee/Services/CartService.cs) lưu giỏ thành viên theo tài khoản trong SQL Server. Giỏ vãng lai và Admin dùng khóa phiên riêng, phiên nhàn rỗi 8 giờ. Đăng xuất giữ giỏ thành viên, trả về giỏ khách. Không tự gộp hai giỏ. |
| Đồng bộ | Khi mở giỏ, cập nhật giá và kiểm tra kho. Các tab trao đổi thông báo qua BroadcastChannel. Khi có mạng lại, [site.js](../coffee/wwwroot/js/site.js) đọc trạng thái từ máy chủ. Thiết bị khác thấy giỏ đã lưu khi tải lại. Chưa có cập nhật tức thời liên tục giữa các thiết bị. |
| Đặt đơn | Khách vãng lai và thành viên đều đặt được. Dưới mã giảm giá có chi tiết món, số lượng, giá, phí và tổng. Máy chủ kiểm tra giá, báo giá, điểm, voucher, kho và phiên bản giỏ. [OrderRepository](../coffee/Services/OrderRepository.cs) xử lý trừ kho, xóa giỏ thành viên và tạo đơn trong một giao dịch. |
| Địa chỉ | Sổ địa chỉ, chọn mặc định, tự chọn địa chỉ còn lại khi xóa mặc định, ghim tọa độ và định vị khi được cấp quyền. Tra cứu địa chỉ cục bộ, hỗ trợ bí danh địa điểm. |
| Theo dõi | Đơn đã đặt nằm trong SQL Server. Khách chưa đăng nhập dùng phiên tạm. Khi khách mở lại trang sau khi đóng tab cuối cùng, Chrome bắt đầu lượt mới và xóa giỏ cùng quyền xem lịch sử khách trước đó. Đơn vẫn tra được bằng mã và số điện thoại. |
| Tra cứu khách | Trong **Đơn của tôi**, dùng mã 6 ký tự hoặc mã đầy đủ cùng số điện thoại. Khi trùng mã ngắn và số điện thoại, cần mã đầy đủ. Chỉ hiện mã ngắn, trạng thái, thời gian và tổng tiền. Giới hạn 6 lượt/phút/IP. Không cấp quyền xem lịch sử khác, không dùng OTP ở bước này. |
| Thanh toán | COD, QR chuyển khoản, đối soát thủ công và hỗ trợ SePay. Xem README về cấu hình, thời hạn, cách xử lý chuyển khoản đến trễ và hoàn tiền. Chưa xác nhận giao dịch thật trong đợt kiểm thử này. |
| Điểm và đánh giá | Thành viên được cộng 1 điểm cho đơn đã giao nếu không dùng điểm. Đơn dùng điểm được giảm theo chính sách, không cộng thêm điểm. Hủy hợp lệ hoàn điểm và kho. Lịch sử hiển thị điểm đã cộng hoặc đã sử dụng. Đánh giá món sau khi nhận hàng. |
| Quản trị | Quản lý trạng thái đơn, giờ mở cửa, tạm ngừng nhận đơn, voucher, ưu đãi, vị trí quán, giá giao hàng, chuyển khoản và thống kê doanh thu. Quán ngừng nhận đơn vẫn cho xem món và giữ giỏ. |
| Thời gian thực | SignalR cho chat khách–Admin và báo đơn mới. Trang khách kiểm tra thay đổi trạng thái định kỳ và cập nhật thẻ đơn. |

## 4. Bản đồ và phí giao hàng

- [Geoapify](GEOAPIFY.md) tra địa chỉ và tính tuyến ô tô. Leaflet hiển thị vị trí quán. Không cần dịch vụ bản đồ cục bộ.
- Khóa đặt trong User Secrets khi phát triển hoặc Geoapify__ApiKey trên máy chủ.
- Kiểm thử Chrome bằng tests/run-isolated.ps1 -Cases GeoapifyLive trên LocalDB riêng.
- Số nhà trong hẻm chưa có dữ liệu tin cậy phải được xác minh trước khi tính phí.
- Phí bằng `max(0, km đường đi − km miễn phí) × đơn giá mỗi km`, làm tròn đến đồng. Kiểm tra giới hạn giao, báo giá có hiệu lực 10 phút. Khi thiếu tuyến hợp lệ, báo lỗi và chặn đặt đơn. Không tự miễn phí khi Geoapify lỗi.
- Đọc [AddressLookup](../coffee/Services/AddressLookup.cs), [DeliveryRoutes](../coffee/Services/DeliveryRoutes.cs) và [CartController](../coffee/Controllers/CartController.cs) khi xử lý lỗi định vị hoặc hóa đơn.

## 5. Bằng chứng kiểm thử đã có

Các kết quả dưới đây đến từ nhiều lượt trên LocalDB riêng. Đây là danh sách tình huống đã quan sát, chưa phải thống kê toàn bộ bộ kiểm thử. Không cộng các lượt chạy lại thành số ca độc lập.

| Cách thử | Kết quả đã quan sát |
|---|---|
| Build Release ở thư mục riêng | 0 lỗi, 0 cảnh báo. Bản demo cũ từng khóa DLL mặc định. Có thể dùng `dotnet build .\coffee\do_an_1.csproj -c Release -o D:\OSRM\work\qa-build` nếu cần tách đầu ra. |
| PowerShell, web và OSRM thật | Đơn COD giả lập tại 331 Quốc lộ 1A có tuyến 41 m **với tọa độ quán thử**. Đã kiểm tra địa chỉ lưu, voucher, tổng tiền, tạm ngừng và quyền xem trạng thái. |
| Giỏ và tra cứu | Phân tách khách, hai thành viên và Admin. Phiên mới tra được bằng mã ngắn và đầy đủ. Từ chối sai số, đơn thuộc tài khoản và mã mơ hồ. Lượt thứ 7 trong phút nhận HTTP 429. |
| Edge, hai phiên độc lập | Cùng tài khoản thấy cùng giỏ. Một phiên mất mạng, phiên kia tăng từ 1 lên 2 món. Có mạng lại thấy 2 món. Chặn xác nhận giỏ cũ. Đặt thành công xóa giỏ ở lần đọc tiếp theo. |
| Giá và kho | Hai ly đổi từ 29.000đ lên 59.000đ/ly, giỏ cập nhật thành 118.000đ. Hai khách tranh phần Tiramisu cuối chỉ tạo một đơn, kho về 0. |
| Hủy và điểm | Với chính sách thử 1 điểm giảm 10%, đơn 45.000đ còn 40.500đ. Hủy đúng chủ hoàn kho và điểm. Hủy lần hai hoặc bằng tài khoản khác bị từ chối. Đã thấy thông báo cộng 1 điểm sau khi giao. |
| Đánh giá, chat, trạng thái | Chặn đánh giá trước khi giao và từ người chưa mua. Sau giao đánh giá được. Chat hai chiều, khách khác không thấy tin. Admin nhận mã đơn mới, khách thấy trạng thái đang pha chế. |
| Gián đoạn mạng | Mô phỏng mất mạng khi thêm hoặc sửa giỏ và cắt phản hồi sau khi lưu đơn. Gửi lại cùng yêu cầu không tạo đơn thứ hai. Không tự phát lại thao tác chưa được máy chủ xác nhận. |
| Khôi phục mật khẩu | Dùng bộ giả lập SMS trong bản thử riêng. Mã sai và mã dùng lại bị từ chối. Mật khẩu mới đăng nhập được, mật khẩu cũ bị từ chối. Chưa thử nhà mạng thật. |
| Giao diện | Một số trang khách và biểu mẫu tra cứu không tràn ngang tại 320, 390, 768 và 1440 px trên Edge. Chưa xác nhận đầy đủ điện thoại thật, bàn phím ảo hay toàn bộ trang Admin. |

## 6. Chạy lại kiểm thử

Dùng PowerShell 7 và làm theo mục **Chạy kiểm thử hồi quy đặt hàng** trong [README](../README.md). Mỗi kịch bản bên dưới cần một ứng dụng thử trỏ tới một database mới tương ứng. Tên database truyền vào script **không tự đổi kết nối của website**. Kiểm tra cổng và biến `ConnectionStrings__CafeDatabase` trong tiến trình web trước khi chạy.

```powershell
# Lượt 1, chỉ khi web ở cổng 5579 đã dùng CafeDuaHauTest_Cart01
./tests/checkout-regression.ps1 -Database CafeDuaHauTest_Cart01 -Port 5579 -Guest -CartIsolation

# Lượt 2, khởi động lại web thử với CafeDuaHauTest_Online01 trước khi chạy
./tests/checkout-regression.ps1 -Database CafeDuaHauTest_Online01 -Port 5579 -Online
```

Các kịch bản khác nằm trong [routing.ps1](../tests/routing.ps1), [order-operations.ps1](../tests/order-operations.ps1) và [security-regression.ps1](../tests/security-regression.ps1). Đọc tham số và điều kiện riêng của từng tệp. Các lượt Edge nhiều phiên, ngắt mạng và SMS giả lập từng dùng công cụ ngoài repo. Cần chuyển thành bài kiểm thử có thể chạy lại trên bản clone mới.

## 7. Danh sách việc cần tiếp tục

| Ưu tiên | Việc cần làm | Điều kiện kiểm tra |
|---|---|---|
| P0 trước khi triển khai | Clone sạch, kiểm tra migration từ database cũ trên bản sao, sao lưu và khôi phục thử | Khởi động được, giữ nguyên đơn và tài khoản cũ, giỏ mới dùng được sau khi khởi động lại |
| P0 | Tự động hóa tranh kho, sửa cùng giỏ đồng thời, 2 thiết bị cùng dùng điểm, bấm đặt nhiều lần, hủy đồng thời với đổi trạng thái | Không âm kho, không mất thay đổi âm thầm, không trừ hoặc hoàn hai lần, không tạo đơn trùng |
| P0 | Kiểm tra quyền riêng tư và phiên hết hạn khi mở nhiều tab, đổi tài khoản, đăng xuất, mất cookie | Không lộ giỏ, địa chỉ, đơn, chat hoặc quyền thao tác của tài khoản trước |
| P0 | Kiểm tra Geoapify trên máy mới, địa chỉ trùng, hẻm, chung cư, ngoài vùng, sát ngưỡng miễn phí và giới hạn giao, báo giá hết hạn, đổi địa chỉ nhanh | Không đoán sai điểm giao hay giữ báo giá cũ. Lỗi định tuyến không tạo đơn miễn phí |
| P1 | Kiểm thử mất mạng, khởi động lại dịch vụ, mở nhiều tab Admin, chat và SignalR kết nối lại | Không mất nội dung đang nhập, không nhân đôi thông báo, hiển thị đúng trạng thái sau kết nối lại |
| P1 | Đối chiếu doanh thu và Excel với SQL theo ngày, tháng, năm và múi giờ Việt Nam | Phân biệt đơn hủy, chưa giao, đã giao, giảm giá, phí ship và hoàn tiền |
| P1 | Kiểm thử Admin sửa đồng thời, upload ảnh lỗi, đổi size, thay đổi giá và giờ mở cửa qua nửa đêm | Cảnh báo xung đột, bảo toàn dữ liệu, chặn đơn khi quán đóng |
| P1 | Rà giao diện khách và Admin ở 320, 375, 390, 430, 768, 1024, 1366, 1440, 1920 px và điện thoại thật | Kiểm tra popup, bàn phím ảo, nút bị che, loading, trạng thái trống, lỗi mạng và nội dung dài |
| P1 | Đo tải tăng dần trên môi trường riêng, theo dõi thời gian phản hồi, truy vấn SQL, CPU, RAM, lỗi HTTP và JavaScript | Ghi số liệu trước và sau tối ưu. Không thử tải lên hệ thống công khai |
| P2 | Chuẩn bị VPS, HTTPS, sao lưu định kỳ, lưu khóa Data Protection, giám sát SQL, Geoapify và log | Diễn tập khởi động máy chủ và phục hồi khi dịch vụ lỗi, không phụ thuộc máy cá nhân |
| Tạm hoãn | SMS Twilio thật và giao dịch tiền thật | Chỉ tiếp tục khi có yêu cầu riêng và môi trường phù hợp |

### Đặt cho người nhà ở địa chỉ khác — câu lệnh cho phiên sau

> Khi khách gõ hoặc dán vào ô “Địa chỉ nhận hàng”, tự tra cứu sau khoảng 800 ms ngừng nhập, ngay cả khi con trỏ vẫn ở trong ô. Nếu xác định được duy nhất địa chỉ hợp lệ, tự tính tuyến từ quán đến địa chỉ vừa nhập và cập nhật quãng đường, phí giao, tổng tiền. Không cần bấm “Dùng vị trí hiện tại”, cấp quyền GPS, nhấn Enter, rời ô hay chọn gợi ý. Áp dụng cho khách vãng lai, thành viên và Admin, kể cả khi đặt hộ người nhà ở nơi khác. Nếu chưa nhận diện được địa chỉ, hướng dẫn bổ sung thông tin ngay dưới ô nhập rồi tự tra lại khi khách gõ tiếp. Không chuyển sang dùng vị trí thiết bị. Chỉ gửi đơn khi người mua xác nhận.

**Phương án xử lý đề xuất, chưa triển khai**

1. Phân biệt lỗi nhận dạng văn bản với thiếu dữ liệu. Khi kiểm tra bản chỉ mục cục bộ, có đường Nguyễn Văn Quá nhưng thiếu số nhà trong ảnh. Việc bỏ phần tổ hoặc khu phố không tự bổ sung được tọa độ. OSRM cần tọa độ trước khi tính đường.
2. Giữ nguyên địa chỉ đầy đủ cho người giao hàng. Tạo riêng chuỗi tra cứu đã chuẩn hóa dấu, khoảng trắng, “Tổ”, “KP”, “khu phố”, phường và quận. Thử khớp số nhà, hẻm và tên đường, dùng thông tin hành chính để loại kết quả sai. Không bỏ số hẻm, chữ cái sau số nhà hoặc bỏ qua quận mâu thuẫn.
3. Nếu thiếu số nhà, ưu tiên cập nhật chỉ mục địa chỉ hoặc bổ sung điểm đã xác minh. Nếu cần dịch vụ tra cứu khác, đánh giá độ phủ, chi phí và quyền riêng tư trước khi tích hợp. Không lấy tọa độ nhà gần nhất hoặc tâm đường làm điểm giao chính xác.
4. Nếu còn nhiều kết quả, hiện gợi ý ngay dưới ô nhập và cho bổ sung phường/quận. Nếu vẫn không có điểm khớp, cho phép dán tọa độ hoặc liên kết vị trí do người nhận chia sẻ, hoặc chọn một địa điểm giao cụ thể gần nhà mà người nhận đồng ý. Chỉ dùng điểm thay thế khi người mua xác nhận. Không yêu cầu dùng nút GPS để giải quyết lỗi tra cứu địa chỉ.
5. Máy chủ xác minh điểm giao, tính lại tuyến, giới hạn và phí. Khi sửa địa chỉ, hủy yêu cầu cũ và bỏ tọa độ cũ kể cả khi đã dùng GPS. Nếu chưa xác định được B, giải thích bước tiếp theo, không hiển thị phí 0đ hay cho xác nhận đơn sai vị trí.

**Kiểm thử bắt buộc** — thử từ chối quyền GPS, giả lập GPS ở A cách xa B, nhập địa chỉ có và không có tổ/khu phố, số nhà chưa có trong dữ liệu, đường trùng tên, đổi từ GPS sang địa chỉ B và sửa nhanh B thành C. Đối chiếu điểm cuối Geoapify, phí trên hóa đơn và điểm giao lưu trong đơn. Cùng điểm B và cùng cấu hình quán phải cho cùng quãng đường, phí giao ở cả ba vai trò, bất kể người đặt đang ở đâu.

### Hồ sơ cho đợt QA tiếp theo

Tạo `docs/TEST-PLAN.md`, `docs/TEST-RESULTS.md` và `docs/BUG-REPORT.md` khi bắt đầu đợt kiểm thử toàn diện. Ghi phiên bản, môi trường, dữ liệu giả, các bước, mong đợi, thực tế, mức độ, nguyên nhân, cách sửa và kết quả chạy lại. Tách ca đạt, lỗi, bị chặn và chưa chạy. Không ghi thông tin cá nhân hoặc khóa bí mật.

Sau mỗi đợt, cập nhật mốc mã nguồn, bằng chứng và việc còn mở trong tài liệu này. Kiểm tra `git diff --check`, build, kiểm thử hồi quy và đối chiếu commit với GitHub sau khi đẩy.

## Cập nhật ngày 21/12/2026 · nhánh tu

Mốc mới thay thế tình trạng môi trường cũ. SDK 10.0.405 trên D đã build Release thành công. Codex chạy độc lập 47 kiểm tra C#, 12 kiểm tra mô hình và 24 kiểm tra JS. Chưa chạy SQL Server hoặc trình duyệt thật. Mã đang ở máy, chưa push. Xem [báo cáo](../REPORT.md), [63 ca](TEST-RESULTS.md), [quy trình](TEST-PLAN.md) và [lỗi](BUG-REPORT.md) trước khi tiếp tục.

## Bàn giao mới nhất ngày 21/12/2026

Đã chạy 39 ca còn mở. Toàn bảng có 40 ca đạt môi trường thử, 21 đạt mức thành phần, 2 ca kiểm tra một phần (38, 55). Đọc [quyết định mới](../REPORT.md), [kết quả](TEST-RESULTS.md), [bằng chứng](QA-EVIDENCE.md) và [bộ chạy](TEST-PLAN.md). Mã cục bộ nhánh tu chưa push. Migration DeliverySupport đã kiểm tra mô hình và tạo SQL ngoại tuyến, chưa áp dụng lên dữ liệu thật. Trước triển khai cần kiểm tra SQL Server cô lập và quy định lưu ảnh. Chưa có hai tài khoản Admin riêng để thử đồng thời hoặc điện thoại vật lý để xác nhận bàn phím. Không gán kết quả của Codex cho Antigravity.
