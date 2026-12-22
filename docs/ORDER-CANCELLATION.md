# Hủy toàn bộ đơn hàng

Thời hạn bắt đầu từ lúc tạo đơn trên máy chủ. Khi khách mở lịch sử đơn, nút hủy tự biến mất khi hết thời gian. Máy chủ kiểm tra thời hạn lần nữa khi nhận yêu cầu.

| Tình huống | Hành động |
| --- | --- |
| COD chờ xử lý, chưa đủ 5 phút | Khách có thể tự hủy. |
| Đúng 5 phút hoặc muộn hơn | Ẩn nút và từ chối mọi yêu cầu mới của khách, kể cả từ tab cũ. Yêu cầu đã tiếp nhận trước hạn vẫn được quán xử lý. |
| Đang pha chế hoặc đang giao | Cần quán duyệt, kể cả trong 5 phút đầu. |
| Chờ xử lý và đã xác nhận chuyển khoản, chưa đủ 5 phút | Hủy ngay, hoàn kho và đưa vào danh sách chờ hoàn tiền một lần. |
| Chuyển khoản thủ công chưa xác nhận, chưa đủ 5 phút | Quán kiểm tra sao kê. Nếu đã nhận tiền, xác nhận thanh toán trước khi duyệt và đối soát hoàn tiền sau khi hủy. |
| Đã giao hoặc đã hủy | Không nhận yêu cầu mới. |

Chỉ chủ đơn trong phiên khách hoặc tài khoản đặt hàng được gửi yêu cầu. Tra cứu bằng mã đơn và số điện thoại không cấp quyền hủy. Trạng thái chờ duyệt giữ nguyên hàng đã trừ. Trong lúc chờ, quản trị viên xử lý yêu cầu trước khi chuyển bước giao hàng.

Trong Quản lý đơn hàng, chọn bộ lọc Chờ duyệt hủy. Duyệt hủy sẽ hoàn tồn kho trong cùng giao dịch. Nếu từ chối, đơn giữ trạng thái hiện tại và khách liên hệ quán khi cần xem xét lại. Khi đã nhận chuyển khoản, quán phải hoàn tiền riêng. Không có lệnh tự chuyển tiền.

Bản cập nhật có migration OrderCancellationApproval thêm ba trường tùy chọn vào Orders. Ứng dụng áp dụng migration khi khởi động. Cần sao lưu cơ sở dữ liệu khi triển khai thật.

Kiểm thử riêng dùng nhóm Cancellation trong tests/run-isolated.ps1. Chỉ chạy khi môi trường kiểm thử được phép sử dụng SQL Server LocalDB, Chrome và Playwright. Không chạy trong môi trường giới hạn ổ đĩa nếu các chương trình hoặc dữ liệu tạm nằm ngoài ổ được phép.
