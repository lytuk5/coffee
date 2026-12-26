# Kiểm tra giao dịch và quyền riêng tư của Dưa Hấu Coffee

## Phạm vi

Kiểm thử phòng thủ trên máy cục bộ với dữ liệu giả. Các ca trình duyệt chạy trong môi trường riêng với SQLite và dịch vụ tính đường mô phỏng. Một lượt mua bổ sung chạy trên SQL Server LocalDB với cơ sở dữ liệu thử mới. Không dùng giao dịch ngân hàng thật, không gửi yêu cầu kiểm tra vào trang công khai. Kết quả chỉ phản ánh các điều kiện bên dưới.

## Kết quả kiểm thử

| Nhóm | Số ca đạt |
|---|---:|
| Đơn hàng và nghiệp vụ trên máy chủ | 90 |
| Xử lý địa chỉ và tuyến đường với dịch vụ mô phỏng | 48 |
| JavaScript phía khách | 29 |
| Chrome trong môi trường thử (có một nhóm dùng tài khoản duyệt giả lập) | 214 |
| **Tổng, mỗi nhóm chỉ tính một lượt** | **381** |

Bản Release biên dịch không có lỗi hoặc cảnh báo. Ba đơn được đối chiếu riêng trên LocalDB, ngoài bảng trên. Trong lần đo chuyển danh mục cuối, cả 17 khung hình Chrome đều có nội dung. Chế độ giảm chuyển động cũng được kiểm tra. Kết quả không bao phủ mọi thiết bị hoặc điều kiện mạng.

So với phiên bản đầu nhánh `375df60`, dữ liệu tĩnh theo Git giảm từ 11,38 MB xuống 1,69 MB sau khi bỏ 56 tệp Bootstrap và jQuery không dùng. Hai lần đóng gói Release trong lượt kiểm tra này cho kết quả 604,07 MB trước và 304,20 MB sau khi bỏ ký hiệu gỡ lỗi SkiaSharp. Đã giải mã thành công ảnh Bạc xỉu 356 × 356 bằng thư viện của bản rút gọn. Dung lượng đóng gói gồm cả thư viện máy chủ.

## Tình huống và cách xử lý

| Tình huống | Cách xử lý và kết quả quan sát | Kiểm thử trong `tests/live` |
|---|---|---|
| Khách khác biết mã đơn | Chỉ chủ đơn hoặc người được phân quyền được xem hóa đơn. Phiên khách khác không có chi tiết món hay tổng tiền. | `billdetails.cjs`, `shopper.cjs` |
| Khách nhận 3 điểm đăng ký, mốc đổi là 5 điểm | Sau 2 đơn giao thành công, khách có 5 điểm. Đổi ưu đãi đưa số dư về 0. Đăng nhập lại không nhận thêm quà. | `registrationbonus.cjs` |
| Nhân viên đặt hộ khách có đủ điểm | Tài khoản được chỉ định có thể nhận điểm khi giao thành công. Chỉ chủ tài khoản được quyết định tiêu điểm. Tài khoản nhận điểm không mặc nhiên có quyền quản lý đơn đặt hộ. | `loyaltychoice.cjs`, `roles.cjs` |
| Hai phiên cùng dùng một ưu đãi hoặc khách xác nhận hủy hai lần | Máy chủ tính lại ưu đãi trước khi lưu, kiểm tra ngưỡng, số điểm sẽ dùng và tỷ lệ giảm. Việc hủy chỉ hoàn lại số đã dùng một lần. | `roles.cjs`, `loyaltychoice.cjs` |
| Khách tải lại sau khi chuyển giỏ hoặc giá và tồn kho vừa thay đổi | Kiểm tra lại giỏ khách, giỏ tài khoản và từng dòng được chọn. Không chuyển lặp. Món chưa chọn vẫn ở giỏ khách. | `mergeflow.cjs` |
| Cửa hàng thay đổi mã hoặc khách sửa địa chỉ lúc đang báo giá | Tính lại theo dữ liệu mới, yêu cầu xác nhận nếu hóa đơn thay đổi. Danh sách đề xuất chỉ chứa mã được phép công khai. | `roles.cjs`, `voucherrace.cjs`, `foodcheckout.cjs` |
| Máy dùng chung lưu lại trang cá nhân | Trang động gửi `private, no-store`. Trình duyệt chỉ lưu dài hạn CSS và JavaScript có phiên bản khớp. Các phản hồi HTML dùng nonce riêng và chặn nhúng trang trong khung. | `protections.cjs`, `accountflows.cjs` |
| Quán tạm dừng hoặc mở lại khi khách vẫn đang xem | Giữ giỏ, đổi lời mời đặt hàng và cập nhật trạng thái. Kiểm tra lại lượng hàng còn bán trước khi mở nút chọn món. | `storehours.cjs` |

## Đối chiếu tiền trên đơn thử

Một ly Bạc xỉu M giá 25.000đ được quán giảm 2.500đ. Điểm thành viên giảm 2.250đ. Mã SALE10 giảm 2.025đ trên số tiền còn lại. Phí giao 17.000đ đưa tổng thanh toán lên **35.225đ**. Tổng tiết kiệm là **6.775đ**. Nếu dùng mã FREE giảm toàn bộ tiền món thì khách giữ nguyên điểm và chỉ trả **17.000đ**. Với ngưỡng 5 điểm và số dư 7 điểm, khách có thể giữ cả 7 điểm hoặc dùng hết 7 điểm để nhận một lần giảm giá. Khi dùng ưu đãi, số dư về 0. Hủy đơn sẽ hoàn lại 7 điểm.

Đơn mới ghi giá gốc theo kích cỡ tại thời điểm mua. Đơn cũ thiếu giá gốc chỉ hiển thị những khoản còn xác minh được. Chi tiết hóa đơn không lấy giá mới của thực đơn để suy ra lịch sử.

## Kiểm tra lại sau khi thay đổi

- Chạy `dotnet build Coffe.slnx -c Release`, sau đó chạy hai dự án `tests/OrderChecks` và `tests/GrabMapsTests` với cấu hình mặc định.
- Chạy `node --test tests/shop-client.test.cjs`. Các ca trình duyệt ở bảng trên dùng trình chạy `tests/live/run.ps1` với môi trường thử riêng.
- Đối chiếu hóa đơn trên dữ liệu thử sau khi EF Core áp dụng migration `20261222000004_OrderItemOriginalPrice`. Sao lưu cơ sở dữ liệu trước khi cập nhật máy vận hành.
- Kiểm tra lại luồng thanh toán với dịch vụ bản đồ và môi trường ngân hàng thử nghiệm của quán trước khi đưa vào vận hành. Kiểm thử cục bộ không xác nhận hoạt động của dịch vụ bên ngoài.
