# Kế hoạch kiểm thử

[Bảng 63 ca](TEST-RESULTS.md) tập hợp thao tác và tiêu chí từ KIEM-THU-60-CA.md và TIEP-TUC.md. Xem [quyết định môi trường](../REPORT.md).

## Cách chạy bản thường và người duyệt giả lập

Trong môi trường thử ổ D đã chuẩn bị, chạy lệnh sau ở gốc dự án để kiểm tra tất cả các nhóm trình duyệt.

~~~powershell
& ./tests/live/run.ps1
~~~

Nếu danh sách có cả review38 và nhóm khác, lệnh tạo hai thư mục suite riêng. Dòng QA BUILD regular liệt kê các nhóm dùng AccountController.cs giống bản gốc. Dòng QA BUILD synthetic chỉ dành cho review38. Trước khi mở máy chủ, mỗi bản phải qua kiểm tra mã băm và dấu hiệu tài khoản thử phụ. Nếu một nhóm thất bại, nhóm kia vẫn được thử và lệnh tổng báo lỗi. Dùng lệnh sau để chạy riêng ba nhóm liên quan đến tài khoản và chat.

~~~powershell
& ./tests/live/run.ps1 -Cases @('review38','accountflows','conversations')
~~~

## Tái kiểm tra thành phần

Chạy PowerShell từ gốc dự án trên D với môi trường đã chuẩn bị. SQLite trong bộ nhớ dùng đối chiếu tên danh mục không phân biệt hoa thường, tự gán khóa dòng món và tạo bảng sự kiện tối giản. Không chạy website.

~~~powershell
$env:TEMP=$env:TMP=$env:HOME=$env:USERPROFILE=$env:APPDATA=$env:LOCALAPPDATA=$env:DOTNET_CLI_HOME='D:\coffee-qa'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='true'
$env:MSBUILDDISABLENODEREUSE='1'
$env:NODE_COMPILE_CACHE='D:\coffee-qa\node'
$env:DOTNET_ROOT='D:\coffee-qa\sdk'
$env:Path="$env:DOTNET_ROOT;D:\node.js"
$env:NUGET_PACKAGES='D:\coffee-qa\packages'
$env:DOTNET_NOLOGO='1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='false'
$env:NUGET_PLUGINS_CACHE_PATH='D:\coffee-qa\plugins'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0';
dotnet build tests/OrderChecks --no-restore -c Release --artifacts-path D:\coffee-qa\artifacts -p:UseSharedCompilation=false
if ($LASTEXITCODE) { throw 'Build failed' }
dotnet D:\coffee-qa\artifacts\bin\OrderChecks\release\OrderChecks.dll
if ($LASTEXITCODE) { throw 'OrderChecks failed' }
./tests/order-model.ps1 -Dll D:\coffee-qa\artifacts\bin\do_an_1\release\do_an_1.dll
node --test tests/shop-client.test.cjs
~~~

## Toàn hệ thống còn chờ

Dùng SQL Server thử riêng với dữ liệu, log, tempdb và hồ sơ nằm trên D. Tách cache, crash dump và hồ sơ trình duyệt sang D. Bộ chạy tests/run-isolated.ps1 hiện chỉ định LocalDB mặc định. Không dùng SMS, chuyển tiền thật hoặc tài khoản khách thật.

1. Chạy Cancellation và Online trước. Đối chiếu tồn kho theo mã món, lịch sử, trạng thái và số lần ghi đơn.
2. Thử khách vãng lai, thành viên, Admin đặt hộ, người nhận khác người đặt. Xác minh vai trò nhân viên trước khi thử. Dùng hai phiên độc lập, màn hình điện thoại và máy tính, bàn phím, mất mạng, phản hồi trễ, F5 và Back.
3. Thử hai POST cùng lúc, lần cuối còn hàng, máy chủ khởi động lại và chuyển khoản trễ hoặc lệch. So sánh dữ liệu trước và sau. SQLite không kiểm chứng khóa SQL Server.
4. Ghi bằng chứng ẩn dữ liệu nhạy cảm theo từng mã sau mỗi lần sửa.

## Bộ chạy website riêng trên D

Chạy trong PowerShell 7 từ thư mục gốc dự án. Dùng một tiến trình riêng vì bộ chạy đặt biến môi trường dành cho D. Bộ chạy đã có SDK tại D:\coffee-qa\sdk, Node tại D:\node.js, Playwright Core 1.66.1 và hai trình duyệt của Playwright tại D:\coffee-qa\live. Cần hai cổng loopback 39571 và 5898 còn trống. Dùng một lượt chạy tại một thời điểm.

~~~powershell
./tests/live/run.ps1
~~~

Để chạy riêng vài nhóm trong phiên thử mới, dùng lệnh sau.

~~~powershell
./tests/live/run.ps1 -Cases native,cart3,resilience
~~~

- prepare.cjs tạo bản sao trong thư mục suite riêng trên D, bỏ user secrets và không chép appsettings, dữ liệu người dùng hay cơ sở dữ liệu thật. Chỉ bản sao được thay kết nối, cú pháp SQL, định danh dòng món và khóa tạm. Tắt dịch vụ chạy nền quét hết hạn trong bản thử. Kịch bản chỉnh thời gian đơn thử để đi qua ngưỡng hết hạn.
- runner.cjs tạo một cơ sở dữ liệu và thông tin đăng nhập giả riêng cho mỗi nhóm. Không mở cổng ra mạng ngoài. Bản thử dùng địa chỉ giả ở cổng 5898 và webhook cục bộ. Không tái sử dụng tài khoản khách.
- cart3 kiểm tra nhiều thiết bị, Back và đổi tài khoản. roles kiểm tra Admin đặt hộ, điểm, ưu đãi và doanh thu. cancel4 kiểm tra chat khi hủy và hai tab chuyển khoản. delivery kiểm tra điểm giao, ảnh, nhật ký và hoàn kho. native khôi phục phiên bằng Chrome for Testing. payments kiểm tra đối soát. resilience ngắt phản hồi, khởi động lại, thử đánh giá và mạng Admin. ux3 kiểm tra size, lưu trữ và bàn phím. extra kiểm tra tranh món cuối, phân quyền và thao tác chạm.
- Các nhóm trình duyệt có sử dụng HTTP trực tiếp trong phiên đăng nhập và truy vấn kiểm chứng CSDL. Phân biệt với thử thủ công trên điện thoại và với SQL Server. Không dùng bản sao thử để triển khai.

Xem [nhật ký kiểm thử](QA-EVIDENCE.md) và [bảng 63 tình huống](TEST-RESULTS.md).

Để kiểm tra luồng đăng nhập gốc riêng, chạy ./tests/live/run.ps1 -Cases cancel4,extra. Chỉ bản thử dành cho review38 có mã đăng nhập danh tính phụ. Chỉ tiến trình nhóm review38 đặt biến kích hoạt danh tính đó. cancel4 còn kiểm tra khách và thành viên mở QR ở tab thứ hai, ngừng thanh toán khi chờ duyệt hủy và mở lại sau khi từ chối trong hạn.

## Chạy tách biệt danh tính phụ của ca 38

Có thể chạy riêng hai nhóm bằng hai lệnh dưới đây theo thứ tự trong PowerShell 7 trên ổ D. Mỗi lệnh tạo một bản thử riêng. Bản thứ hai chỉ chạy review38. Giữ nguyên các điều kiện về cổng và môi trường đã nêu ở trên.

~~~powershell
./tests/live/run.ps1 -Cases cart3,roles,cancel4,delivery,native,payments,resilience,ux3,extra,shop,survey,preview,checkoutreview,reloadreview,voucherreview,voucherrace,conversations,accountflows,continuity,boundaries,limits,statement
./tests/live/run.ps1 -Cases review38
~~~

## Kiểm tra nhật ký máy chủ

Trong môi trường thử trên ổ D, chạy node --test tests/live/check-server-log.test.cjs để thử bộ đọc nhật ký. Khi chạy tests/live/run.ps1, mỗi nhóm có tệp kết quả và tệp kết thúc bằng -server.log trong thư mục suite. Dòng QA NOTE ghi nhận mẫu ngoại lệ đã đối chiếu với ca đạt. Dòng QA ERROR yêu cầu kiểm tra lại nhật ký gốc và làm lượt chạy thất bại. Giữ nguyên các tệp để điều tra. Không đưa thông tin phiên hoặc dữ liệu cá nhân vào báo cáo.
