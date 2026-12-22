# Dưa Hấu Coffee · 60 tình huống kiểm thử mở rộng

Đây là tiêu chí đề xuất để kiểm thử, gồm cả tính năng chưa có. Chưa chạy toàn bộ trên website. Dùng tài khoản giả, dữ liệu thử riêng, không chuyển tiền thật. Chỉ dùng ổ D. Kiểm tra trước các ca 01, 07–09, 31, 33, 40 và 59.

Đã kiểm tra riêng logic của 19, 25–30 trong DLL Release có sẵn. Với ca 31, đã xác nhận thuộc tính AwaitsTransfer vẫn đúng sau khi báo chuyển tiền. Cần chạy hai tab để kiểm chứng giao diện.


## Giỏ hàng và đặt lại

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 01 | Giỏ có 50 dòng, đặt lại món khác | Chặn dòng thứ 51 và giữ nguyên giỏ |
| 02 | Giỏ 49 dòng, đặt lại 3 món mới | Nêu rõ món thêm được và món bị bỏ qua |
| 03 | Một dòng 98 phần, đặt lại thêm 3 | Chỉ thêm 1 và báo thiếu 2 |
| 04 | Hai size cùng dùng 3 suất tồn kho | Tổng hai size không vượt 3 |
| 05 | Đặt lại món đã xóa hoặc bỏ size | Bỏ qua đúng dòng, không tự thay size |
| 06 | Ghi chú dị ứng khi đặt lại | Hiện lại ghi chú và yêu cầu khách kiểm tra |

## Nhiều thiết bị và phiên khách

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 07 | Điện thoại đổi giỏ khi máy tính đang xác nhận | Báo giỏ thay đổi, tải lại đúng giỏ, không trừ kho |
| 08 | Hai thiết bị đồng thời tạo giỏ đầu tiên | Không lỗi máy chủ, báo xung đột nếu cần tải lại |
| 09 | Hai tab cùng sửa số lượng | Không âm thầm mất cập nhật hoặc trả lỗi 500 |
| 10 | Tab cũ quay lại sau đăng xuất và đổi tài khoản | Không hiện thông tin người nhận cũ |
| 11 | Trình duyệt khôi phục tab sau khi tắt hẳn | Không lộ giỏ hoặc đơn khách trước |
| 12 | Trình duyệt chặn lưu trữ phiên | Có hướng dẫn rõ khi không thể duy trì giỏ |

## Đặt hộ và nhận hàng

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 13 | Admin đặt hộ có tên tích điểm | Đúng người hưởng điểm, không chuyển quyền sở hữu đơn |
| 14 | Đặt hộ với tên tài khoản không tồn tại | Yêu cầu sửa trước khi tạo đơn |
| 15 | Khách tặng quà dùng số người nhận | Nêu rõ số nào dùng để tra cứu |
| 16 | Hai đơn trùng sáu ký tự cuối và cùng số điện thoại | Yêu cầu mã đầy đủ, không trả nhầm đơn |
| 17 | Địa chỉ có số căn, tầng và cổng phụ | Giữ đúng chỉ dẫn cho người giao |
| 18 | Khách đổi số điện thoại sau đặt | Thông tin giao của đơn đã đặt không đổi âm thầm |

## Ưu đãi và giá

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 19 | Mã SALE nhập sale | Nhận đúng mức giảm |
| 20 | Voucher 100% còn phí giao | Tổng còn đúng phí giao nếu mã chỉ giảm món |
| 21 | Cả món và giao đều miễn phí | Không yêu cầu chuyển tiền |
| 22 | Đổi mức giảm trong khi khách xác nhận | Yêu cầu xem tổng mới |
| 23 | Hai đơn đồng thời dùng cùng lượt tích điểm | Chỉ một đơn được trừ lượt |
| 24 | Hủy đơn đã sử dụng điểm | Khôi phục quyền lợi đúng một lần |

## Giờ bán và khoảng cách

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 25 | Quán mở 22h đóng 02h, mua lúc 21h | Chưa nhận đơn |
| 26 | Mua đúng 22h với lịch trên | Nhận đơn |
| 27 | Mua lúc 00h và 01h với lịch trên | Nhận đơn |
| 28 | Mua đúng 02h với lịch trên | Ngừng nhận đơn |
| 29 | Giờ mở bằng giờ đóng, sau đó bật tạm nghỉ | Hiểu là mở 24 giờ, tạm nghỉ ưu tiên cao hơn |
| 30 | Miễn 2 km, giá 5000 đồng/km, đi 1999, 2000 và 2001 m | Phí lần lượt 0, 0 và 5 đồng |

## Chuyển khoản và đối soát

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 31 | Tab A báo đã chuyển, tab B ở lịch sử đơn | Tab B ẩn lời mời trả lại và hiện chờ sao kê |
| 32 | Mất mạng khi gửi báo đã chuyển | Tải lại để biết kết quả, không khuyên chuyển lần hai |
| 33 | Khách báo đã chuyển sau khi quán mở trang duyệt hủy | Quán phải xem lại trạng thái mới trước khi hủy |
| 34 | Chuyển hai đợt cho một đơn | Đối chiếu tổng thực nhận và lưu từng lần |
| 35 | Một lần chuyển cho hai đơn | Không đánh dấu cả hai đã đủ tiền khi chưa phân bổ |
| 36 | Admin đổi tài khoản nhận khi QR cũ đang mở | Đơn cũ giữ dữ liệu đối soát nhất quán |

## Hủy và vận hành quán

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 37 | Yêu cầu hủy lúc 4 phút 59 giây, máy chủ nhận lúc 5 phút | Từ chối yêu cầu, giữ nguyên đơn, điểm và tồn kho |
| 38 | Hai quản trị viên cùng duyệt và từ chối | Chỉ một kết quả có hiệu lực |
| 39 | Từ chối hủy sau khi QR đã hết hạn | Hướng dẫn đối soát, không hiện QR hết hạn |
| 40 | Hủy khi đã pha một phần | Chỉ hoàn kho phần chưa sử dụng |
| 41 | Bổ sung kho tới mức tối đa rồi hủy | Không mất đơn hoặc cập nhật nửa chừng, có cách xử lý |
| 42 | Khách đổi ý muốn rút yêu cầu hủy | Có cách liên hệ quán, không tự bỏ yêu cầu đang xử lý |

## Giao hàng và hỗ trợ

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 43 | Người nhận không nghe máy | Ghi lại lần giao và thời điểm liên hệ |
| 44 | Khách đổi địa chỉ sau khi tài xế đã đi | Xác nhận phí và lịch mới trước khi đổi |
| 45 | Khách từ chối nhận COD | Không tính doanh thu đã giao, ghi nhận hao hụt |
| 46 | Đã trả tiền nhưng giao thất bại | Tách quyết định giao lại và hoàn tiền |
| 47 | Đơn năm ly thiếu một ly | Ghi nhận đúng món và số lượng thiếu |
| 48 | Khách báo đổ món sau giao | Cho gửi bằng chứng và xem kết quả |

## Báo cáo và kiểm toán

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 49 | Đặt 23h55, giao 00h10 hôm sau | Doanh thu tính theo ngày giao giờ Việt Nam |
| 50 | Đơn đặt cuối tháng giao đầu tháng sau | Không ghi nhận hai kỳ |
| 51 | Đơn miễn phí | Tính số đơn riêng với tiền thực thu |
| 52 | Đơn đã thu rồi hủy | Theo dõi khoản cần hoàn ngoài doanh số giao thành công |
| 53 | Hai lần ghi nhận cùng khoản hoàn | Không tạo bản ghi hoàn trùng |
| 54 | Xuất Excel khi không có đơn | Tệp mở được và hiển thị số liệu rỗng đúng |

## Trải nghiệm và phục hồi

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| 55 | Điện thoại màn hình nhỏ bật bàn phím | Không che tổng tiền hoặc nút xác nhận |
| 56 | Chỉ dùng bàn phím khi đặt hàng | Thứ tự di chuyển hợp lý và nhìn thấy vị trí đang chọn |
| 57 | Mạng chậm khi gửi đánh giá | Không tạo hai đánh giá cho cùng món |
| 58 | Mất kết nối thông báo đơn đến Admin | Tải lại nhận đúng danh sách, không cần âm thanh để nhận biết |
| 59 | Máy chủ khởi động lại sau khi lưu đơn trước phản hồi | Không tạo lại đơn hoặc trừ kho lần hai |
| 60 | Quay lại trang trước sau khi đặt thành công | Không cho gửi giỏ đã thanh toán lần nữa |
