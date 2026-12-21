# Lỗi và kiểm tra lại

Các vấn đề ban đầu được nhận diện qua đọc mã và bàn giao. Kết quả dưới đây là kiểm tra sau sửa. Xem [bảng đối chiếu](TEST-RESULTS.md) để biết phần chưa xác minh.

| Mức | Tái hiện và nguy cơ | Thay đổi | Kiểm tra lại |
|---|---|---|---|
| Cao · 61 | Mở hai tab, chuyển đơn sang pha chế rồi hủy ở tab chờ. Trước đây nhánh hủy chỉ xét nhóm trạng thái hoạt động. | So trạng thái lúc mở form trong UPDATE. | SQLite chặn form cũ và thiếu trạng thái. Hủy lặp không tăng kho. |
| Cao · 40–41 | Đã pha một trong hai phần rồi hủy. Trước đây hoàn cả hai. | Trừ lượng đã dùng, ghi nhật ký cùng giao dịch. | Hoàn một phần. Vượt mức, thiếu số lượng và tràn kho đều bị chặn. |
| Cao · 07–09 | Hai thiết bị đọc cùng giỏ rồi lưu khác nhau. Tranh chấp Revision có thể trả lỗi hoặc báo nhầm đổi giá. | Xử lý xung đột, giữ bản mới, tải lại khi HTTP 409. | Hai DbContext kiểm tra cập nhật cũ. Chưa xác minh INSERT đồng thời hay checkout với SQL Server. |
| Cao · 31–33 | Báo chuyển ở một tab, tab khác vẫn hiện lời mời vì trạng thái đơn chưa đổi. | Truyền cả báo chuyển và xác nhận trong Stages. | JS thay thẻ khi từng cờ đổi. SQLite chặn duyệt theo thông tin báo chuyển cũ. |
| Vừa · 01–06 | Giỏ đầy vẫn đặt lại món khác do chưa kiểm tra trần dòng. | Dùng chung giới hạn, thông báo phần bỏ qua, giữ ghi chú. | Đã thử 49 và 50 dòng, 98 phần, hết chỗ và size cũ. |
| Vừa · 62 | Mất thông báo, tạo ba đơn và một yêu cầu hủy. Một mã mới nhất không thể cho biết tổng việc tồn. | API trả thêm hai số đếm. | API và JS đạt riêng, chưa thử SignalR thật. |
| Vừa · 63 | Nhập mã và tài khoản đặt hộ rồi tải lại làm mất hai trường. | Giữ đúng giỏ và yêu cầu báo giá lại khi mã thay đổi. | JS khôi phục cùng giỏ và bỏ nháp khi đổi giỏ. |

Các vấn đề còn mở gồm giao dịch nhiều khoản, xác nhận đổi địa chỉ và kiểm thử thực tế. Không kết luận đã xử lý hết sự cố chỉ từ các kiểm tra thành phần.

## Vòng kiểm tra lại với hai trình duyệt · 21/12/2026

Codex giữ cả vai trò điều phối và review kỹ thuật. Chưa có kết nối Claude. Antigravity đang chạy từ C nên không điều khiển. Không có báo cáo độc lập của hai ứng dụng.

Codex dùng Chrome Headless Shell và Playwright trên D, Kestrel chạy bản sao dùng SQLite và địa chỉ thử. Đã kiểm tra hủy trước và sau 5 phút, gửi trùng, quyền sở hữu, duyệt và từ chối đồng thời trong một phiên, yêu cầu sao kê, trạng thái QR hai tab, tab Admin cũ, số phần đã dùng và F5 đặt hộ. Một số thao tác dùng POST trong phiên trình duyệt. Giờ tạo đơn được điều chỉnh trên dữ liệu giả để kiểm tra ngưỡng. Không có giao dịch tiền thật.

Ca 62 phát hiện khi có mạng lại, thông báo SignalR đến giữa lúc truy vấn khiến kết quả cũ bị bỏ và phải chờ chu kỳ kế tiếp. Lượt đầu mất 26.353 giây. Chỉ thêm sự kiện online vẫn mất 30.031 giây. Đã gom thông báo trong 250 ms, hủy truy vấn cũ và đặt giới hạn chờ 10 giây. Lượt đo sau sửa mất 283 ms để hiện đúng ba đơn và một yêu cầu hủy. Đây là lần đo cục bộ, chưa phải cam kết hiệu năng.

Bằng chứng trong D:\coffee-qa\live gồm reconnect.log, diag.log, final62.log và finalplus.log. Hai tệp cuối có 12 dòng PASS cho các nhóm kiểm tra, không tương đương 12 mã mới. Tài nguyên ngoài máy bị chặn và một số tải tài nguyên bị ngắt khi chuyển trang. Bộ JS đạt 24/24. Bảng mới trong docs/TEST-RESULTS.md có 22 ca đạt mức thành phần, 2 ca đạt trên trình duyệt thử, 27 ca một phần và 12 chưa chạy. Chưa xác nhận đầy đủ SQL Server, thiết bị vật lý, hoàn tiền thật hoặc toàn bộ 63 ca. Chưa push.

## Đợt chạy lại 39 ca

| Ca | Cách tái hiện | Nguyên nhân và sửa đổi | Kết quả kiểm tra lại |
|---|---|---|---|
| 09 | Mở hai phiên thấy cùng số lượng. Phiên A sửa 4, phiên B gửi 7 dựa trên giá trị cũ. | Mẫu nhập số tuyệt đối thiếu số ban đầu. Đã đối chiếu expectedQuantity với dòng hiện tại. | Giữ 4 và báo thay đổi. Hai thao tác tăng vẫn cộng đủ. |
| 10 | Để trang nhận hàng mở, đăng xuất và đăng nhập khác ở tab thứ hai. | Tab cũ giữ tên người nhận. Thông báo giữa tab và kiểm tra phạm vi phiên rồi gỡ nội dung và nháp cũ. | Không còn tên cũ sau đổi tài khoản. |
| 11 | Bật khôi phục phiên trong Chrome, tạo đơn và thêm món, đóng hẳn rồi mở lại. | Chrome gửi cùng nguồn khi khôi phục. Bổ sung dấu điều hướng ngắn hạn và kiểm tra tab đang mở. | Trước sửa còn 1 đơn. Sau sửa đúng tab được phục hồi, 0 đơn và giỏ rỗng. |
| 12 | Trình duyệt chặn sessionStorage. | Thiếu phản hồi cho người dùng. Thêm hướng dẫn bật cookie và lưu trữ. | Thông báo hiển thị, đặt hàng tiếp qua điều hướng nội bộ được. |
| 34–36 | Báo chuyển thành hai khoản hoặc ghi hai mã đơn. | Thiếu tổng đối soát nhiều khoản. Tính tổng các giao dịch chưa xử lý khớp điều kiện, tránh cộng nhầm tài khoản. | Thấy tổng và từng mã, không tự xác nhận nhầm. |
| 38 | Tạo thêm một hàng quản trị giả và kiểm tra tài khoản chính. | Truy vấn Single trên toàn bảng có thể lỗi. Lọc đúng tài khoản đã cấu hình. | Tài khoản chính dùng được. Chưa hỗ trợ hai danh tính quản trị. |
| 42 | Chờ thẻ đơn tự cập nhật sau khi xin hủy rồi nhấn nhắn quán. | Thẻ thay mới mất sự kiện. Chuyển sang xử lý trên document. | Mở chat đúng mã, yêu cầu hủy giữ nguyên. |
| 44, 48 | Đề nghị đổi địa chỉ hoặc báo đổ món. | Nhật ký trước đây chỉ có phía quán. Bổ sung đề nghị có phiên bản và yêu cầu hỗ trợ riêng tư. | Xác nhận cũ bị chặn, không tính phí lặp. Từ chối tệp sai định dạng, người ngoài không xem được ảnh. |

Xem [kết quả từng ca](TEST-RESULTS.md). Cảnh báo antiforgery trong cart3 xuất hiện khi dùng khóa tạm mới sau khởi động lại. Bộ thử giữ nguyên kiểm tra xác thực.
