# Dưa Hấu Coffee · Bàn giao kiểm thử mua hàng

Thư mục D:\học tập\lập trình web\do_an\Coffe. Kho lytuk5/coffee. Lúc bàn giao đang ở nhánh tu, nền 2b637bb. Chủ dự án đã yêu cầu đồng bộ tu rồi main. Đối chiếu hai nhánh trên GitHub để xác định phiên bản hiện tại. Kiểm tra git status -sb và git diff trước khi làm tiếp. Không ghi đè thay đổi của người dùng. Chỉ mở các file liên quan.

## Ràng buộc
- Chỉ dùng ổ D kể cả thư mục làm việc, tệp tạm, cache và dữ liệu thử. Không mở ứng dụng ghi hồ sơ ổ C. Không chạy website mặc định vì Program.cs tự migrate SQL lúc khởi động.
- Dùng dữ liệu giả và SQL Server thử riêng. Không chuyển tiền, SMS, lộ khóa, lưu mật khẩu hoặc thay đổi dữ liệu thật. Tạm dừng bản đồ, giữ Docker. Chỉ push khi được yêu cầu mới, tu trước rồi xác minh mới lên main.
- Hủy cả đơn. Khi còn chờ xử lý, chưa trả tiền và không phải chuyển khoản thủ công, khách tự hủy trước 5 phút. Từ 5 phút, đang làm, đang giao hoặc cần đối chiếu tiền phải qua admin. Đọc thêm ORDER-CANCELLATION.md nếu sửa nghiệp vụ này.

## Đã sửa trên máy

| Tình huống | Rủi ro trước đây | Cách xử lý và vị trí |
|---|---|---|
| Khách yêu cầu hủy khi đang chờ chuyển tiền | Vẫn có thể mở QR | OrdersController.cs chặn Payment, TransferQr và báo awaiting=false ở PaymentStatus. Views/Orders/_OrderHeading.cshtml ẩn lời mời thanh toán. Vẫn cho báo đã chuyển để đối chiếu. Không thay đổi AwaitsTransfer hay tự hoàn tiền. |
| Mở ngân hàng, máy ngủ rồi quay lại | Đồng hồ tab có thể chạy chậm | customer-orders.js kiểm tra thời gian thực khi quay lại, ẩn QR hết hạn hoặc khi máy chủ báo dừng, điều hướng một lần. |
| Mất mạng, yêu cầu tính phí bị treo | Khách phải gõ lại địa chỉ | online.js và Views/Cart/Checkout.cshtml thêm nút tính lại, ngắt yêu cầu sau 15 giây, khóa đặt đơn khi chưa có phí. HTTP 429 vẫn tự thử lại một lần. |

Tham khảo [GrabFood](https://help.grab.com/passenger/vi-vn/360001018427) về hạn chế hủy khi bắt đầu chuẩn bị và [TikTok Shop](https://seller-vn.tiktok.com/university/essay?knowledge_id=963525829347074&lang=vi-VN) về quản lý yêu cầu hủy. Mốc 5 phút là quy định riêng của quán.

## Đã chạy
- D:\node.js\node.exe --test tests/shop-client.test.cjs đạt 20/20. Mô phỏng DOM, mạng và đồng hồ. Có khách mới, tab đang mở, F5, đổi giỏ, phí giao, voucher, mốc hủy và chuyển khoản.
- PowerShell 7 chạy ./tests/order-model.ps1 đạt 12/12 trên DLL Release net10.0 có sẵn. Kiểm tra thời hạn, trạng thái, đơn cũ, đặt lại. Không kiểm tra controller hay SQL. Chạy lại trong tiến trình mới khi build lại.
- tests/browser-cancellation.cjs đã thêm kiểm tra nút thanh toán, HTTP 302, 404, JSON và chỉ kiểm tra cú pháp. Chưa build thay đổi C#/Razor, chưa chạy website đầy đủ. Ổ D có runtime .NET 10 nhưng chưa có bộ SDK, SQL Server và trình duyệt thử được xác minh dùng thuần D.

## Việc kế tiếp
1. Xác minh môi trường trên D. Khi đủ điều kiện, build Release và kiểm tra tests/run-isolated.ps1 trước khi chạy. LocalDB, Chrome và các lệnh mặc định có thể ghi ổ C. Chỉ chạy khi bảo đảm mọi vị trí dữ liệu trên D. Ưu tiên Cancellation và Online với Browser. Không dùng cơ sở dữ liệu thật.
2. Kiểm tra khách và thành viên trên di động, máy tính. Hai tab cùng đơn, một tab xin hủy, tab kia đang mở QR. Xác nhận QR biến mất khi nhận trạng thái mới. Từ chối hủy trong hạn thì cho thanh toán lại, quá hạn thì không. Duyệt hai lần chỉ hoàn kho một lần. Trường hợp đã chuyển trước khi hủy phải đối chiếu thủ công.
3. Kiểm tra đặt trùng khi bấm liên tục, mất mạng sau gửi đơn, hai khách mua món cuối, voucher hết hạn, quán đóng cửa giữa thanh toán, đặt lại món hết hàng. Ghi kết quả thực tế và sửa lỗi trước khi mở rộng phạm vi.
4. Cập nhật file này sau mỗi đợt. Không coi kiểm thử mô phỏng là kết quả thực tế toàn hệ thống.

## Cập nhật sau các vòng review

Nhánh tu ở 2b637bb. Thay đổi ứng dụng, bài kiểm thử và hai tài liệu bàn giao vẫn ở máy, chưa commit. Dùng đúng thư mục hiện có. Xem [60 tình huống](KIEM-THU-60-CA.md) theo mã, không coi 60 ca là đã đạt. Các phát hiện bên dưới dựa trên mã, cần tái hiện trước khi sửa.

### Ưu tiên kiểm tra

1. Admin mở đơn COD ở hai tab. Tab A chuyển sang đang pha hoặc đang giao. Tab B còn hiển thị chờ xử lý và bấm hủy. OrderRepository.SetStatus nhánh Cancelled kiểm tra trạng thái còn hoạt động và cờ thanh toán nhưng chưa đối chiếu trạng thái lúc mở form. Cần chặn thao tác cũ, yêu cầu tải lại. ApplyChange đang hoàn toàn bộ dòng đã trừ kho. Tách xử lý hao hụt cho món đã pha, không tự đổi quy tắc kinh doanh khi chưa chốt.
2. Ca 31 và 33. WaitingIds ở OrderRepository và OrderStage chưa truyền đủ trạng thái khách đã báo chuyển. Thử tab lịch sử, tab QR và trang Admin cùng lúc. Phân biệt đã báo với đã nhận tiền. Đối soát thủ công, giữ chức năng báo đã chuyển. Kiểm tra tiền trễ, dư, thiếu, trùng.
3. Ca 07–09 và 59. Xung đột Revision ở CustomerCart, tạo giỏ đồng thời và thông báo nhầm đổi giá khi ExecuteDelete không khớp. Giữ cơ chế CheckoutToken, khóa giao dịch và bảo vệ tồn kho đang có.
4. Ca 01–02. OrdersController.Reorder chưa thấy kiểm tra trần 50 dòng như CartService.TryAdd. Giữ giỏ cũ và thông báo phần không thêm được.
5. Bổ sung ca 61–63 bên dưới. Sau đó rà lại sơ đồ database, vì snapshot EF có 15 bảng nhưng migration SQL còn tạo OrderEvents, TransferReviews, AdminFactors và SecurityEvents. Xác minh trước khi sửa sơ đồ. Đã có nhật ký, hàng đợi đối soát SePay và ràng buộc chống ghi nhận hoàn tiền trùng. Không xây lại từ đầu.

### Ba ca bổ sung ngoài bảng 60

- 61. Admin thao tác trên tab cũ như mục 1. Kỳ vọng không hủy nhầm đơn đang giao và không hoàn kho hai lần.
- 62. Ngắt kết nối thông báo Admin rồi tạo ba đơn và một yêu cầu hủy. StoreController.Latest chỉ trả một mã mới nhất. Kiểm tra sau kết nối lại có nhận biết đủ việc đang chờ hay không, kể cả khi tắt chuông.
- 63. F5 khi nhập voucher hoặc tài khoản tích điểm đặt hộ. Bản nháp online.js không chứa Voucher và PointsUserName. Kiểm tra trên trình duyệt, tránh âm thầm mất ưu đãi hoặc gán sai người. Luôn xác minh lại giá và quyền trên server.

Đã thử riêng giờ bán qua đêm, tạm nghỉ, biên phí giao và mã giảm giá không phân biệt hoa thường trên DLL Release có sẵn. Không cộng các phép thử này thành kết quả kiểm thử trình duyệt. Giữ yêu cầu chỉ dùng kết quả Claude và Antigravity đã gửi, không mở ứng dụng có thể ghi vào C.

## Cập nhật ngày 21/12/2026 · nhánh tu

Mốc mới thay thế tình trạng môi trường cũ. SDK 10.0.405 trên D đã build Release thành công. Codex chạy độc lập 47 kiểm tra C#, 12 kiểm tra mô hình và 24 kiểm tra JS. Chưa chạy SQL Server hoặc trình duyệt thật. Mã đang ở máy, chưa push. Xem [báo cáo](../REPORT.md), [63 ca](TEST-RESULTS.md), [quy trình](TEST-PLAN.md) và [lỗi](BUG-REPORT.md) trước khi tiếp tục.

Vòng hai trình duyệt đã cập nhật trong ../REPORT.md và TEST-RESULTS.md. Codex trực tiếp kiểm thử và sửa độ trễ ca 62. Bản chạy thử riêng ở D:\coffee-qa\live. Không dùng bản sao SQLite để phát hành.

## Bàn giao mới nhất ngày 21/12/2026

Đã chạy 39 ca còn mở. Toàn bảng có 40 ca đạt môi trường thử, 21 đạt mức thành phần, 2 ca kiểm tra một phần (38, 55). Đọc [quyết định mới](../REPORT.md), [kết quả](TEST-RESULTS.md), [bằng chứng](QA-EVIDENCE.md) và [bộ chạy](TEST-PLAN.md). Mã cục bộ nhánh tu chưa push. Migration DeliverySupport đã kiểm tra mô hình và tạo SQL ngoại tuyến, chưa áp dụng lên dữ liệu thật. Trước triển khai cần kiểm tra SQL Server cô lập và quy định lưu ảnh. Chưa có hai tài khoản Admin riêng để thử đồng thời hoặc điện thoại vật lý để xác nhận bàn phím. Không gán kết quả của Codex cho Antigravity.
