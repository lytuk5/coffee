# Kết quả kiểm thử 63 tình huống

Codex chạy trên nhánh tu, nền 2b637bb cùng thay đổi ở máy. Đã thử toàn bộ 39 ca còn mở. Trong số này, 37 đạt theo phạm vi máy thử, 2 còn giới hạn ở ca 38 và 55. Không còn ca chưa chạy.

Trong cả bảng, 40 ca đạt trên máy thử, 21 ca đạt ở mức thành phần và 2 ca kiểm tra một phần. Đây là số tình huống duy nhất. Ca 40 đã chuyển từ kiểm tra thành phần sang kiểm tra giao dịch qua website. Ca 61 và 62 là hai ca đã đạt ở vòng trình duyệt trước.

Các nhóm trong tests/live dùng Chrome, Playwright, Kestrel, một số POST trực tiếp từ phiên trình duyệt, đối chiếu SQLite, dữ liệu giả và webhook cục bộ. Ca 11 dùng Chrome for Testing khôi phục tab thật. Các bài thành phần ở tests/OrderChecks, tests/order-model.ps1 và tests/shop-client.test.cjs. Chưa có lượt xác nhận toàn hệ thống SQL Server. Xem [kế hoạch](TEST-PLAN.md) và [báo cáo](../REPORT.md).

| Mã | Tình huống | Mong đợi | Kết quả | Bằng chứng hoặc phần còn thiếu |
|---|---|---|---|---|
| 01 | Giỏ có 50 dòng, đặt lại món khác | Chặn dòng thứ 51 và giữ nguyên giỏ | Đạt thành phần | 50 dòng giữ nguyên khi đặt lại |
| 02 | Giỏ 49 dòng, đặt lại 3 món mới | Nêu rõ món thêm được và món bị bỏ qua | Đạt thành phần | 49 dòng chỉ thêm 1 dòng mới và có cảnh báo |
| 03 | Một dòng 98 phần, đặt lại thêm 3 | Chỉ thêm 1 và báo thiếu 2 | Đạt thành phần | 98 + 3 thành 99, báo thiếu 2 |
| 04 | Hai size cùng dùng 3 suất tồn kho | Tổng hai size không vượt 3 | Đạt môi trường thử | ux3 · Cùng món, M × 2 rồi L × 2 bị chặn. L × 1 được thêm, tổng 3 phần. |
| 05 | Đặt lại món đã xóa hoặc bỏ size | Bỏ qua đúng dòng, không tự thay size | Đạt môi trường thử | ux3 · Hủy rồi xóa size L khỏi thực đơn thử. Đặt lại chỉ có 2 phần M. |
| 06 | Ghi chú dị ứng khi đặt lại | Hiện lại ghi chú và yêu cầu khách kiểm tra | Đạt thành phần | Giữ ghi chú và nhắc kiểm tra dị ứng |
| 07 | Điện thoại đổi giỏ khi máy tính đang xác nhận | Báo giỏ thay đổi, tải lại đúng giỏ, không trừ kho | Đạt môi trường thử | cart3 · Thiết bị thứ hai thêm món trong lúc xác nhận. Máy chủ báo giỏ đã đổi, không có đơn mới hay trừ kho. |
| 08 | Hai thiết bị đồng thời tạo giỏ đầu tiên | Không lỗi máy chủ, báo xung đột nếu cần tải lại | Đạt môi trường thử | cart3 · Hai phiên cùng thành viên thêm lần đầu, tổng 2 phần. Chưa kiểm chứng hai máy chủ SQL Server độc lập. |
| 09 | Hai tab cùng sửa số lượng | Không âm thầm mất cập nhật hoặc trả lỗi 500 | Đạt môi trường thử | cart3 · Sau khi đổi lên 4, tab cũ sửa thành 7 bị chặn. Hai thao tác tăng tương đối vẫn cộng đủ. |
| 10 | Tab cũ quay lại sau đăng xuất và đổi tài khoản | Không hiện thông tin người nhận cũ | Đạt môi trường thử | cart3 · Đổi tài khoản từ thành viên sang Admin ở tab khác. Tab cũ gỡ nội dung người nhận. |
| 11 | Trình duyệt khôi phục tab sau khi tắt hẳn | Không lộ giỏ hoặc đơn khách trước | Đạt môi trường thử | native · Chrome for Testing khôi phục đúng tab /Orders sau khi đóng hẳn. Lịch sử và giỏ khách đều trống. |
| 12 | Trình duyệt chặn lưu trữ phiên | Có hướng dẫn rõ khi không thể duy trì giỏ | Đạt môi trường thử | ux3 · Chặn sessionStorage trước khi mở trang, hiển thị hướng dẫn bật cookie và lưu trữ. |
| 13 | Admin đặt hộ có tên tích điểm | Đúng người hưởng điểm, không chuyển quyền sở hữu đơn | Đạt môi trường thử | roles · Đơn giao xong có AssistedCustomerId, không gán CustomerAccountId. Thành viên không nhìn thấy đơn, điểm được dùng ở ca 23. |
| 14 | Đặt hộ với tên tài khoản không tồn tại | Yêu cầu sửa trước khi tạo đơn | Đạt môi trường thử | roles · Tên chưa đăng ký bị chặn trước khi ghi đơn. |
| 15 | Khách tặng quà dùng số người nhận | Nêu rõ số nào dùng để tra cứu | Đạt môi trường thử | ux3 · Đối chiếu hướng dẫn tra đơn bằng số điện thoại người nhận. |
| 16 | Hai đơn trùng sáu ký tự cuối và cùng số điện thoại | Yêu cầu mã đầy đủ, không trả nhầm đơn | Đạt thành phần | Trùng mã ngắn không trả đơn, mã đủ tra được |
| 17 | Địa chỉ có số căn, tầng và cổng phụ | Giữ đúng chỉ dẫn cho người giao | Đạt môi trường thử | roles · Địa chỉ chứa số căn, tầng, cổng phụ được lưu nguyên vẹn trên đơn. |
| 18 | Khách đổi số điện thoại sau đặt | Thông tin giao của đơn đã đặt không đổi âm thầm | Đạt thành phần | Đổi số hồ sơ không sửa số trên đơn |
| 19 | Mã SALE nhập sale | Nhận đúng mức giảm | Đạt thành phần | Mã sale khớp SALE |
| 20 | Voucher 100% còn phí giao | Tổng còn đúng phí giao nếu mã chỉ giảm món | Đạt thành phần | Giảm hết tiền món vẫn còn 15.000 đồng phí giả lập |
| 21 | Cả món và giao đều miễn phí | Không yêu cầu chuyển tiền | Đạt môi trường thử | roles · Mã giảm 100% và phí 0. Tùy chọn chuyển khoản bị khóa, tạo và giao đơn 0 đồng. |
| 22 | Đổi mức giảm trong khi khách xác nhận | Yêu cầu xem tổng mới | Đạt môi trường thử | roles · Sau báo giá, đổi mã từ 10% lên 20%. Máy chủ yêu cầu xác nhận lại và chưa tạo đơn. |
| 23 | Hai đơn đồng thời dùng cùng lượt tích điểm | Chỉ một đơn được trừ lượt | Đạt môi trường thử | roles · Hai phiên đồng thời xác nhận cùng giỏ với 2 điểm. Chỉ một đơn, trừ kho một lần và dùng đúng 2 lượt. Chưa kiểm chứng khóa SQL Server. |
| 24 | Hủy đơn đã sử dụng điểm | Khôi phục quyền lợi đúng một lần | Đạt thành phần | Hủy trả lại 2 lượt, quyết định lần hai không thay đổi |
| 25 | Quán mở 22h đóng 02h, mua lúc 21h | Chưa nhận đơn | Đạt thành phần | 21h đóng |
| 26 | Mua đúng 22h với lịch trên | Nhận đơn | Đạt thành phần | 22h mở |
| 27 | Mua lúc 00h và 01h với lịch trên | Nhận đơn | Đạt thành phần | 0h và 1h mở |
| 28 | Mua đúng 02h với lịch trên | Ngừng nhận đơn | Đạt thành phần | 2h đóng |
| 29 | Giờ mở bằng giờ đóng, sau đó bật tạm nghỉ | Hiểu là mở 24 giờ, tạm nghỉ ưu tiên cao hơn | Đạt thành phần | Hai mốc bằng nhau và bật tạm nghỉ |
| 30 | Miễn 2 km, giá 5000 đồng/km, đi 1999, 2000 và 2001 m | Phí lần lượt 0, 0 và 5 đồng | Đạt thành phần | 1999, 2000, 2001 mét lần lượt là 0, 0, 5 đồng |
| 31 | Tab A báo đã chuyển, tab B ở lịch sử đơn | Tab B ẩn lời mời trả lại và hiện chờ sao kê | Đạt môi trường thử | cancel4 · Báo chuyển khi không yêu cầu hủy. Tab lịch sử khác tự bỏ liên kết thanh toán. |
| 32 | Mất mạng khi gửi báo đã chuyển | Tải lại để biết kết quả, không khuyên chuyển lần hai | Đạt môi trường thử | cancel4 · Ngắt phản hồi sau POST đã xử lý. Tải lại thấy chờ đối soát, không yêu cầu chuyển lại, chưa xác nhận đã thu. |
| 33 | Khách báo đã chuyển sau khi quán mở trang duyệt hủy | Quán phải xem lại trạng thái mới trước khi hủy | Đạt thành phần | Duyệt với cờ báo chuyển cũ bị từ chối. Duyệt lại sau khi đối chiếu cờ mới thành công qua HTTP. |
| 34 | Chuyển hai đợt cho một đơn | Đối chiếu tổng thực nhận và lưu từng lần | Đạt môi trường thử | payments · Hai giao dịch giả khác mã được giữ riêng. Tổng trên giao diện bằng số tiền đơn và vẫn cần đối soát thủ công. |
| 35 | Một lần chuyển cho hai đơn | Không đánh dấu cả hai đã đủ tiền khi chưa phân bổ | Đạt môi trường thử | payments · Nội dung có hai mã đơn chuyển vào hàng đợi chưa phân bổ, cả hai đơn chưa được đánh dấu đã trả. |
| 36 | Admin đổi tài khoản nhận khi QR cũ đang mở | Đơn cũ giữ dữ liệu đối soát nhất quán | Đạt môi trường thử | payments · Đổi tài khoản nhận. QR cũ vẫn theo tài khoản của đơn, giao dịch sai tài khoản không được xác nhận. |
| 37 | Yêu cầu hủy lúc 4 phút 59 giây, máy chủ nhận lúc 5 phút | Chuyển sang yêu cầu duyệt | Đạt thành phần | Đặt mốc giờ đơn thử, nút đổi sau hạn không cần tải lại. Thử cả yêu cầu ở mốc 300 giây. |
| 38 | Hai quản trị viên cùng duyệt và từ chối | Chỉ một kết quả có hiệu lực | Một phần | cancel4 và review38 · Hai danh tính thử riêng đã qua 4 lượt, gồm gửi đồng thời và gửi lại. Chỉ bản sao thử bật đăng nhập Admin thứ hai. Mỗi lượt chỉ ghi một quyết định đúng người kể cả khi gửi lại. Bản chính vẫn chỉ có một tên Admin. |
| 39 | Từ chối hủy sau khi QR đã hết hạn | Hướng dẫn đối soát, không hiện QR hết hạn | Đạt môi trường thử | cancel4 · Đẩy mốc tạo đơn về trước 17 phút rồi từ chối hủy. Trang hiện hết hạn, API QR trả 404. |
| 40 | Hủy khi đã pha một phần | Chỉ hoàn kho phần chưa sử dụng | Đạt môi trường thử | delivery · Hủy đơn 3 phần sau khi dùng 1, kho chỉ tăng 2 và nhật ký lưu 1/3. |
| 41 | Bổ sung kho tới mức tối đa rồi hủy | Không mất đơn hoặc cập nhật nửa chừng, có cách xử lý | Đạt thành phần | Kho đầy làm giao dịch quay lui, đơn giữ trạng thái cũ |
| 42 | Khách đổi ý muốn rút yêu cầu hủy | Có cách liên hệ quán, không tự bỏ yêu cầu đang xử lý | Đạt môi trường thử | cancel4 · Thành viên mở chat từ thẻ vừa tự cập nhật. Mã đơn được điền, yêu cầu hủy vẫn còn. Chưa có số hỗ trợ khách vãng lai được xác minh. |
| 43 | Người nhận không nghe máy | Ghi lại lần giao và thời điểm liên hệ | Đạt môi trường thử | delivery · Ghi sự cố không liên lạc được và xem dấu thời gian trong lịch sử. |
| 44 | Khách đổi địa chỉ sau khi tài xế đã đi | Xác nhận phí và lịch mới trước khi đổi | Đạt môi trường thử | delivery · Phí và giờ giao mới chờ người đặt duyệt. Chặn xác nhận cũ và người ngoài, xác nhận lặp không cộng phí lần hai. |
| 45 | Khách từ chối nhận COD | Không tính doanh thu đã giao, ghi nhận hao hụt | Đạt môi trường thử | delivery · Khách từ chối COD khi đang giao, ghi nhận 2 phần đã dùng, không hoàn kho và không tính doanh thu. |
| 46 | Đã trả tiền nhưng giao thất bại | Tách quyết định giao lại và hoàn tiền | Đạt môi trường thử | delivery · Đơn chuyển khoản thử đã xác nhận có hai ghi chú riêng về giao lại và đề nghị hoàn. Chưa tự ghi nhận đã hoàn. |
| 47 | Đơn năm ly thiếu một ly | Ghi nhận đúng món và số lượng thiếu | Đạt môi trường thử | delivery · Đơn 5 phần ghi thiếu 1, từ chối số lượng 6. |
| 48 | Khách báo đổ món sau giao | Cho gửi bằng chứng và xem kết quả | Đạt môi trường thử | delivery · Bỏ ảnh giả, nhận JPEG thử, chặn người ngoài xem, Admin đọc ảnh và phản hồi. Người đặt thấy kết quả. |
| 49 | Đặt 23h55, giao 00h10 hôm sau | Doanh thu tính theo ngày giao giờ Việt Nam | Đạt thành phần | Ngày đặt không ghi nhận doanh thu của ngày giao sau nửa đêm |
| 50 | Đơn đặt cuối tháng giao đầu tháng sau | Không ghi nhận hai kỳ | Đạt thành phần | Doanh thu ghi một lần ở tháng giao theo giờ Việt Nam |
| 51 | Đơn miễn phí | Tính số đơn riêng với tiền thực thu | Đạt môi trường thử | roles · Báo cáo có 2 đơn giao, trong đó 1 đơn miễn phí, cơ sở dữ liệu ghi 0 đồng cho đơn đó. |
| 52 | Đơn đã thu rồi hủy | Theo dõi khoản cần hoàn ngoài doanh số giao thành công | Đạt môi trường thử | payments · Đơn đã nhận tiền bị hủy xuất hiện trong danh sách chờ hoàn. Kiểm tra thành phần xác nhận loại khỏi doanh số. |
| 53 | Hai lần ghi nhận cùng khoản hoàn | Không tạo bản ghi hoàn trùng | Đạt môi trường thử | payments · Hai lần ghi cùng khoản hoàn chỉ tạo 1 sự kiện. SQLite dùng chỉ mục duy nhất tương đương, chưa thử khóa SQL Server. |
| 54 | Xuất Excel khi không có đơn | Tệp mở được và hiển thị số liệu rỗng đúng | Đạt thành phần | Xuất rồi mở lại bằng ClosedXML, có 3 trang tính, tổng 0, không có dòng đơn |
| 55 | Điện thoại màn hình nhỏ bật bàn phím | Không che tổng tiền hoặc nút xác nhận | Một phần | ux3 và extra · Thu vùng nhìn còn 360 × 350, 360 × 340, 320 × 300, 375 × 320 và 412 × 360 khi ô địa chỉ có tiêu điểm. Tổng tiền khớp hóa đơn, nút xác nhận bấm được bằng thao tác chạm. Chưa thử bàn phím hệ điều hành trên điện thoại vật lý. |
| 56 | Chỉ dùng bàn phím khi đặt hàng | Thứ tự di chuyển hợp lý và nhìn thấy vị trí đang chọn | Đạt môi trường thử | ux3 · Dùng Tab, nhập thông tin rồi Enter. Nút xác nhận nhận tiêu điểm nhìn thấy được và đơn được tạo. |
| 57 | Mạng chậm khi gửi đánh giá | Không tạo hai đánh giá cho cùng món | Đạt môi trường thử | resilience · Giữ phản hồi 1,2 giây, gửi từ tab thứ hai sau 450 ms. Chỉ có một đánh giá. |
| 58 | Mất kết nối thông báo đơn đến Admin | Tải lại nhận đúng danh sách, không cần âm thanh để nhận biết | Đạt môi trường thử | resilience · Ngắt mạng Admin, thêm 3 đơn và 1 yêu cầu hủy. Kết nối lại và tải lại thấy đủ từng mã, đúng đơn cần duyệt. |
| 59 | Máy chủ khởi động lại sau khi lưu đơn trước phản hồi | Không tạo lại đơn hoặc trừ kho lần hai | Đạt môi trường thử | resilience · Ngắt phản hồi sau khi lưu đơn. Khởi động lại Kestrel, đăng nhập lại và gửi lại mã checkout cũ. Giữ một mã đơn, trừ kho một lần. |
| 60 | Quay lại trang trước sau khi đặt thành công | Không cho gửi giỏ đã thanh toán lần nữa | Đạt môi trường thử | cart3 · Back rồi gửi lại cùng biểu mẫu. Số đơn và tồn kho không đổi, giỏ rỗng. |
| 61 | Admin hủy từ tab cũ | Chặn hủy khi trạng thái đã đổi, hoàn kho tối đa một lần | Đạt môi trường thử | Hai tab Admin, tab cũ hủy sau khi tab kia chuyển sang pha. Trạng thái và tồn kho không đổi. |
| 62 | Mất kết nối, có ba đơn mới và một yêu cầu hủy | Khi nối lại vẫn thấy đủ hai nhóm dù tắt chuông | Đạt môi trường thử | Ngắt mạng Admin, thêm ba đơn và một yêu cầu hủy. Tắt chuông vẫn thấy đủ hai nhóm sau 283 ms ở lần đo sau sửa. |
| 63 | F5 khi nhập voucher và tài khoản tích điểm | Chỉ khôi phục đúng giỏ và xác minh lại ưu đãi | Đạt môi trường thử | roles · F5 giữ tài khoản và voucher, khóa gửi đến khi tính lại. Kiểm tra máy chủ và thông tin lưu cùng ca 13, 14, 22. |

[Nhật ký bộ thử](QA-EVIDENCE.md) ghi các lần chạy bổ sung, gồm hai khách tranh món cuối, thử thêm bản ghi quản trị không được cấp quyền, truy cập đơn từ phiên khách khác và thu nhỏ vùng nhìn khi nhập địa chỉ.
