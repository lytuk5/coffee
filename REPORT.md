# Dưa Hấu Coffee · Kết quả mới nhất ngày 21/12/2026

**Đã chạy cả 39 ca còn mở.** Có 37 ca đạt trong môi trường thử, 2 ca đã chạy nhưng còn giới hạn. Tổng hợp [63 ca](docs/TEST-RESULTS.md) có 40 đạt trên máy thử, 21 đạt mức thành phần và 2 kiểm tra một phần. Ca 40 được nâng từ mức thành phần sau khi kiểm tra thao tác hủy đơn đã pha một phần. Không còn ca chưa chạy.

| Phạm vi | Kết quả và bằng chứng |
|---|---|
| Website | [47 phép thử đạt](docs/QA-EVIDENCE.md) qua 9 nhóm trong tests/live. Chrome, Playwright, Kestrel, POST theo phiên, SQLite và webhook thử trên loopback. Nhiều phép thử cùng kiểm tra một ca. |
| Mã ứng dụng | Release 0 lỗi, 0 cảnh báo. 47 kiểm tra OrderChecks, 12 kiểm tra mô hình và 24 kiểm tra JavaScript đều đạt. |
| Cơ sở dữ liệu | Migration 20261221074002_DeliverySupport thêm DeliveryChanges và DeliveryClaims, cùng tham chiếu Orders.Id. EF tạo được SQL và báo không còn thay đổi mô hình. Chưa áp dụng lên dữ liệu thật. |
| Giới hạn | Ca 38 có hai phiên Admin độc lập nhưng ứng dụng chỉ hỗ trợ một tài khoản quản trị. Ca 55 đã thử nhập và chạm ở 360 × 340 với ô địa chỉ có tiêu điểm. Chưa thử bàn phím hệ điều hành trên điện thoại vật lý. |
| Phát hành | Chưa xác nhận môi trường SQL Server thực, gồm khóa giao dịch và áp dụng migration. Chủ dự án đã yêu cầu đưa mã lên GitHub. Đẩy tu trước, xác minh mã commit rồi cập nhật main theo quy trình bàn giao để hai nhánh nhận đúng cùng bản mã. Việc này chưa xác nhận đủ điều kiện triển khai. |

## Quyết định kỹ thuật và lý do

- Giữ đúng ổ D. Codex tự thử, sửa và kiểm tra lại. Không điều khiển Antigravity trên C. Không dùng bản đồ, SMS hoặc giao dịch tiền thật. Dùng bản sao tách biệt và không chuyển đổi cơ sở dữ liệu của ứng dụng chính sang SQLite.
- Giữ quy tắc phân quyền Admin. Hai trình duyệt đăng nhập độc lập cùng duyệt và từ chối, chỉ một quyết định có hiệu lực. Bản ghi quản trị ngoài cấu hình không được tự cấp quyền. Đã sửa truy vấn lấy duy nhất toàn bảng gây lỗi khi có thêm một hàng thử.
- Đối chiếu số lượng ban đầu khi sửa số lượng tuyệt đối để tab cũ không ghi đè giỏ. Cộng hoặc trừ tương đối vẫn áp dụng trên số mới. Kiểm tra phiên bằng mã băm công khai khi chuyển tài khoản, dọn bản nháp và nội dung cũ. Mã này không dùng để phân quyền.
- Chrome có thể phục hồi tab khách kèm cookie và tiêu đề cùng nguồn. Thêm dấu hiệu điều hướng ngắn hạn và kiểm tra lại phiên trước khi trả tài liệu. Trước sửa còn một đơn khách cũ. Sau sửa Chrome mở lại đúng /Orders, không còn giỏ hay lịch sử cũ. Đã chạy lại F5, nhiều tab, Back và đóng tab cuối. Cảnh báo khi không dùng được bộ nhớ phiên.
- Tách số tiền báo chuyển với tiền đã xác nhận. Hiện tổng các khoản sai số tiền chưa xử lý cùng mã đơn trên mọi trang đối soát. Không tự khớp khi số tài khoản sai hoặc một khoản có nhiều mã đơn. Không tự động hoàn tiền.
- Đổi điểm giao khi đang giao cần quán đề nghị và người đặt xác nhận đúng phiên bản trước giờ hẹn. Giữ nguyên phí chuyển khoản để tránh lệch tiền đã thu. Với COD cho đổi phí, cập nhật tổng đúng một lần. Bỏ ghim và dữ liệu tuyến đường cũ. Quán cần kiểm tra lộ trình và phí thủ công. Giới hạn một thay đổi đã xác nhận cho mỗi đơn.
- Sự cố sau giao cho phép một yêu cầu có ảnh và một phản hồi mỗi đơn. Chỉ chủ đơn và Admin xem được ảnh. Kiểm tra nội dung JPG/PNG, giới hạn kích thước và mã hóa lại thành JPEG trước khi lưu riêng trong CSDL. Quán có bộ lọc yêu cầu chưa trả lời. Chưa đặt thời hạn tự xóa ảnh. Cần quy định thời hạn lưu trước khi triển khai thực tế.
- Đổi nút nhắn quán sang xử lý sự kiện trên trang để nút vẫn hoạt động sau khi cập nhật thẻ đơn. Thành viên có thể mở chat với mã đơn sẵn. Chưa có hotline/Zalo đã xác minh cho khách vãng lai.
- Khi thử khởi động lại, bản sao dùng khóa tạm mới. Một lượt ghi cảnh báo token chống giả mạo cũ. Kiểm tra lại bằng đăng nhập mới và mã checkout ban đầu cho thấy chỉ có một đơn, tồn kho chỉ trừ một lần. Không vô hiệu hóa xác thực để làm thử nghiệm.

[Hướng dẫn chạy lại](docs/TEST-PLAN.md) · [Lỗi và nguyên nhân](docs/BUG-REPORT.md) · [Bàn giao](docs/TIEP-TUC.md)

---

## Các mốc trước đợt kiểm tra 39 ca

Số liệu bên dưới được giữ làm lịch sử. Kết quả mới nhất nằm ở đầu tài liệu.


**Chưa đủ bằng chứng phát hành.** Nhánh tu, nền 2b637bb và thay đổi cục bộ. Giữ các chỉnh sửa có sẵn. Chưa commit, push hoặc đổi main. Git không có tệp chưa hợp nhất và diff --check đạt.

Build Release thành công, 0 lỗi, 0 cảnh báo. 47 kiểm tra C# trong OrderChecks, 12 kiểm tra mô hình đơn hàng và 24 kiểm tra Node.js đều đạt. Các nhóm có phần trùng nghiệp vụ. Trong [63 tình huống](docs/TEST-RESULTS.md), 22 đạt mức thành phần, 29 kiểm tra một phần và 12 chưa chạy. Chưa kiểm tra toàn hệ thống.

[Kế hoạch](docs/TEST-PLAN.md) · [Lỗi và kiểm tra lại](docs/BUG-REPORT.md) · [Bàn giao](docs/TIEP-TUC.md)

## Quyết định và lý do

| Quyết định | Lý do và giới hạn |
|---|---|
| Codex thực hiện độc lập | Không thấy tiến trình, CLI hoặc kết nối sẵn dùng của Claude và Antigravity. Bộ cài không chứng minh kết nối. Không khởi chạy hoặc điều khiển hai ứng dụng vì chưa bảo đảm không ghi lên C. Chỉ tham khảo bàn giao. |
| Chuẩn bị SDK 10.0.405 tại D:\coffee-qa | D ban đầu chỉ tìm thấy runtime. Kiểm tra SHA-512 gói SDK với metadata phát hành trước khi giải nén. Đặt gói NuGet, thư mục tạm và đầu ra build trên D. |
| Dùng SQLite trong bộ nhớ và DOM mô phỏng | Chưa xác minh được SQL Server và trình duyệt chỉ ghi D. Bộ chạy mặc định dùng LocalDB. Không chạy website mặc định vì tự migrate. Không thay đổi Docker, gọi bản đồ, gửi SMS, dùng dữ liệu thật hay chuyển tiền. |
| Hủy theo trạng thái lúc mở form | Kiểm tra ngay trong UPDATE. Tab cũ, trạng thái thiếu và yêu cầu trùng không được hoàn kho. Giữ mốc 5 phút và đối soát sao kê thủ công. |
| Hoàn phần chưa dùng theo mã món | Khi đang pha, số đã dùng mặc định 0. Khi đang giao, mặc định toàn bộ. Admin phải kiểm tra và sửa theo thực tế trước khi hủy. Thiếu số liệu bắt buộc, số âm, vượt lượng đã trừ hoặc tràn tồn kho đều chặn giao dịch. Nhật ký ghi phần đã dùng. |
| Chặn ghi đè giỏ theo Revision | Tránh tự gộp số lượng khi hai thiết bị sửa cùng giỏ. Giữ khóa checkout và cơ chế chống gửi trùng. Đặt lại chỉ thêm phần còn chỗ, tối đa 50 dòng và 99 phần mỗi dòng. |
| Tách đã báo chuyển và đã nhận tiền | Thẻ lịch sử cập nhật khi một trong hai cờ đổi. Giữ quyền báo đã chuyển để đối chiếu. Không tự xác nhận khoản lệch, phân bổ hoặc hoàn tiền. |
| Giữ nháp theo tab, đường dẫn và phiên bản giỏ trong 60 giây | F5 giữ voucher và tài khoản đặt hộ. Mã khác báo giá mới sẽ khóa xác nhận đến khi tính lại. Máy chủ vẫn kiểm tra quyền và giá. |
| Hiện riêng đơn chờ và yêu cầu hủy | Khi nối lại, kiểm tra mỗi 30 giây giúp nhận biết công việc dù tắt chuông. Hai nhóm không đếm trùng. Store/Latest chuyển từ chuỗi sang đối tượng latest, pending, cancellations. Triển khai frontend và backend cùng lúc. |
| Lưu sự cố vào OrderEvents | Tái sử dụng nhật ký có giờ và người ghi. Số phần được kiểm tra theo món. Đề nghị đổi địa chỉ, giao lại hoặc hoàn chỉ là ghi nhận, chưa tự điều chỉnh phí, lịch giao hay dòng tiền. |
| Chưa đẩy GitHub | Bàn giao yêu cầu chỉ push khi có chỉ thị mới, tu trước main. Còn thay đổi có sẵn chưa commit và kiểm thử toàn hệ thống chưa hoàn tất. |

## Đối chiếu trải nghiệm

Đọc hướng dẫn công khai, chưa thao tác trực tiếp các ứng dụng. [Shopee](https://help.shopee.vn/portal/4/article/79182-%5B%C4%90%C6%A1n-h%C3%A0ng%5D-T%C3%B4i-c%C3%B3-th%E1%BB%83-h%E1%BB%A7y-%C4%91%C6%A1n-h%C3%A0ng-kh%C3%B4ng) có bước chờ phản hồi người bán trong một số trạng thái. [TikTok Shop](https://seller-vn.tiktok.com/university/essay?knowledge_id=2863846680299281) cho phép duyệt tự động theo điều kiện. Quán phân biệt hủy ngay, chờ duyệt và từ chối. [GrabFood](https://help.grab.com/passenger/vi-vn/360001018427) giới hạn hủy khi bắt đầu làm món. Quán vẫn cho gửi đề nghị và ghi nhận phần đã dùng. [ShopeeFood](https://shopeefood.vn/regulation-now) hướng dẫn hủy từ chi tiết đơn hoặc qua hỗ trợ. Quán có nút hủy và hướng dẫn liên hệ, chưa có kênh liên hệ khách vãng lai được chủ quán xác minh.

## Dữ liệu và việc còn mở

Snapshot EF có 15 ánh xạ ToTable. Migration 20261215140000 tạo thêm OrderEvents và TransferReviews. Migration 20261215160000 thêm AdminFactors và SecurityEvents. AdminFactors.AdminId tham chiếu AdminAccounts.Id và xóa theo tài khoản. OrderEvents.OrderId và TransferReviews.OrderId liên kết nghiệp vụ với Orders.Id, không khai báo khóa ngoại trong hai đoạn SQL này. Chỉ mục UX_OrderEvents_Refund giới hạn một bản ghi hoàn mỗi đơn. Đây là đối chiếu migration, chưa kiểm kê SQL Server đang chạy.

Ưu tiên chạy 07–09, 23, 31–41, 53 và 59–63 trên hệ thống cô lập. Còn thiếu đối chiếu nhiều giao dịch cho cùng đơn, phân bổ một giao dịch cho nhiều đơn, xác nhận phí và giờ giao mới, thử thiết bị thật và kiểm tra quyền nhân viên riêng. Không tự cấp quyền Admin cho nhân viên. Chưa xác minh hành vi đồng thời, phục hồi sau COMMIT, mạng yếu và giao diện di động trên trình duyệt thực.

## Cập nhật kiểm thử trình duyệt ngày 21/12/2026

Antigravity hiện chạy từ ổ C, khác lần kiểm tra đầu. Chủ dự án giữ quy định chỉ dùng D. Codex không điều khiển ứng dụng, chưa giao việc hoặc nhận kết quả. [Đề bài cho Antigravity](docs/ANTIGRAVITY-USER-QA.md) đang chờ môi trường phù hợp.

Codex chạy độc lập Playwright với Chrome Headless Shell trên D và website Kestrel ở loopback. Lượt cuối có 9 dòng PASS trong D:\coffee-qa\live\test4.log. Tại 390 và 1440 px đã thử chọn size, cập nhật địa chỉ, HTTP 429, mất mạng, phản hồi đến trễ, voucher và đổi phương thức thanh toán. Khách, thành viên và Admin đặt COD theo địa chỉ người nhận không cần GPS. Đọc lại SQLite thấy đúng 3 mã đơn khác nhau. Đã thử F5, nhiều tab, đóng tab cuối và khởi động lại trình duyệt cùng hồ sơ khách.

Bản sao thử đặt tại D:\coffee-qa\live, không dùng cấu hình thật. Thay SQL Server bằng SQLite, tạo bảng hỗ trợ và khóa dòng món riêng, bỏ khóa đặc thù SQL Server và tác vụ hết hạn chuyển khoản trong bản sao. Dịch vụ địa chỉ dùng dữ liệu thử cục bộ. Hai lượt đầu quá hạn mở Menu ở 1440 px. Lượt cuối chặn tài nguyên bên ngoài và đóng trang giữa hai kích thước. Chưa kết luận nguyên nhân. Nhật ký máy chủ có TaskCanceledException khi SignalR gọi GetConversations, chưa xác nhận ảnh hưởng tới người dùng. Chưa kiểm thử đầy đủ 63 ca, SQL Server, điện thoại vật lý hoặc trải nghiệm độc lập của Antigravity. Số liệu thành phần phía trên là mốc trước lượt trình duyệt này.

## Vòng kiểm tra lại với hai trình duyệt · 21/12/2026

Codex giữ cả vai trò điều phối và review kỹ thuật. Chưa có kết nối Claude. Antigravity đang chạy từ C nên không điều khiển. Không có báo cáo độc lập của hai ứng dụng.

Codex dùng Chrome Headless Shell và Playwright trên D, Kestrel chạy bản sao dùng SQLite và địa chỉ thử. Đã kiểm tra hủy trước và sau 5 phút, gửi trùng, quyền sở hữu, duyệt và từ chối đồng thời trong một phiên, yêu cầu sao kê, trạng thái QR hai tab, tab Admin cũ, số phần đã dùng và F5 đặt hộ. Một số thao tác dùng POST trong phiên trình duyệt. Giờ tạo đơn được điều chỉnh trên dữ liệu giả để kiểm tra ngưỡng. Không có giao dịch tiền thật.

Ca 62 phát hiện khi có mạng lại, thông báo SignalR đến giữa lúc truy vấn khiến kết quả cũ bị bỏ và phải chờ chu kỳ kế tiếp. Lượt đầu mất 26.353 giây. Chỉ thêm sự kiện online vẫn mất 30.031 giây. Đã gom thông báo trong 250 ms, hủy truy vấn cũ và đặt giới hạn chờ 10 giây. Lượt đo sau sửa mất 283 ms để hiện đúng ba đơn và một yêu cầu hủy. Đây là lần đo cục bộ, chưa phải cam kết hiệu năng.

Bằng chứng trong D:\coffee-qa\live gồm reconnect.log, diag.log, final62.log và finalplus.log. Hai tệp cuối có 12 dòng PASS cho các nhóm kiểm tra, không tương đương 12 mã mới. Tài nguyên ngoài máy bị chặn và một số tải tài nguyên bị ngắt khi chuyển trang. Bộ JS đạt 24/24. Bảng mới trong docs/TEST-RESULTS.md có 22 ca đạt mức thành phần, 2 ca đạt trên trình duyệt thử, 27 ca một phần và 12 chưa chạy. Chưa xác nhận đầy đủ SQL Server, thiết bị vật lý, hoàn tiền thật hoặc toàn bộ 63 ca. Chưa push.
