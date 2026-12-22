# Kết quả kiểm thử 63 tình huống

Nhánh tu, nền 015ac0e kèm thay đổi cục bộ. Đã kiểm tra cả 63 tình huống. Xem [nhật ký và phạm vi](../REPORT.md).

61 ca đạt trong môi trường thử theo phạm vi từng dòng và 2 ca một phần (38, 55). Có 21 ca được bổ sung bằng chứng tích hợp. Chưa xác minh SQL Server hoặc thiết bị thật.

Các nhóm trong tests/live dùng Chrome, Playwright, Kestrel, một số POST trực tiếp từ phiên trình duyệt, đối chiếu SQLite, dữ liệu giả và webhook cục bộ. Ca 11 dùng Chrome for Testing khôi phục tab thật. Các bài thành phần ở tests/OrderChecks, tests/order-model.ps1 và tests/shop-client.test.cjs. Chưa có lượt xác nhận toàn hệ thống SQL Server. Xem [kế hoạch](TEST-PLAN.md) và [báo cáo](../REPORT.md).

| Mã | Tình huống | Mong đợi | Kết quả | Bằng chứng hoặc phần còn thiếu |
|---|---|---|---|---|
| 01 | Giỏ có 50 dòng, đặt lại món khác | Chặn dòng thứ 51 và giữ nguyên giỏ | Đạt môi trường thử | limits · Đối chiếu 50 biểu mẫu trước và sau đặt lại món khác, tổng phần và 49 ghi chú ban đầu. |
| 02 | Giỏ 49 dòng, đặt lại 3 món mới | Nêu rõ món thêm được và món bị bỏ qua | Đạt môi trường thử | limits · 49 dòng thêm 1 trong 3 dòng Bạc xỉu M, giữ 49 dòng cũ và báo thiếu 2 phần. |
| 03 | Một dòng 98 phần, đặt lại thêm 3 | Chỉ thêm 1 và báo thiếu 2 | Đạt môi trường thử | limits · 98 phần thêm 3, tổng 99 và báo thiếu 2. |
| 04 | Hai size cùng dùng 3 suất tồn kho | Tổng hai size không vượt 3 | Đạt môi trường thử | ux3 · Cùng món, M × 2 rồi L × 2 bị chặn. L × 1 được thêm, tổng 3 phần. |
| 05 | Đặt lại món đã xóa hoặc bỏ size | Bỏ qua đúng dòng, không tự thay size | Đạt môi trường thử | ux3 · Hủy rồi xóa size L khỏi thực đơn thử. Đặt lại chỉ có 2 phần M. |
| 06 | Ghi chú dị ứng khi đặt lại | Hiện lại ghi chú và yêu cầu khách kiểm tra | Đạt môi trường thử | limits · Giữ ghi chú Dị ứng đậu phộng và nhắc kiểm tra dị ứng. |
| 07 | Điện thoại đổi giỏ khi máy tính đang xác nhận | Báo giỏ thay đổi, tải lại đúng giỏ, không trừ kho | Đạt môi trường thử | cart3 · Thiết bị thứ hai thêm món trong lúc xác nhận. Máy chủ báo giỏ đã đổi, không có đơn mới hay trừ kho. |
| 08 | Hai thiết bị đồng thời tạo giỏ đầu tiên | Không lỗi máy chủ, báo xung đột nếu cần tải lại | Đạt môi trường thử | cart3 · Hai phiên cùng thành viên thêm lần đầu, tổng 2 phần. Chưa kiểm chứng hai máy chủ SQL Server độc lập. |
| 09 | Hai tab cùng sửa số lượng | Không âm thầm mất cập nhật hoặc trả lỗi 500 | Đạt môi trường thử | cart3 · Sau khi đổi lên 4, tab cũ sửa thành 7 bị chặn. Hai thao tác tăng tương đối vẫn cộng đủ. |
| 10 | Tab cũ quay lại sau đăng xuất và đổi tài khoản | Không hiện thông tin người nhận cũ | Đạt môi trường thử | cart3 · Đổi tài khoản từ thành viên sang Admin ở tab khác. Tab cũ gỡ nội dung người nhận. |
| 11 | Trình duyệt khôi phục tab sau khi tắt hẳn | Không lộ giỏ hoặc đơn khách trước | Đạt môi trường thử | native · Chrome for Testing khôi phục đúng tab /Orders sau khi đóng hẳn. Lịch sử và giỏ khách đều trống. |
| 12 | Trình duyệt chặn lưu trữ phiên | Có hướng dẫn rõ khi không thể duy trì giỏ | Đạt môi trường thử | ux3 · Chặn sessionStorage trước khi mở trang, hiển thị hướng dẫn bật cookie và lưu trữ. |
| 13 | Admin đặt hộ có tên tích điểm | Đúng người hưởng điểm, không chuyển quyền sở hữu đơn | Đạt môi trường thử | roles · Đơn giao xong có AssistedCustomerId, không gán CustomerAccountId. Thành viên không nhìn thấy đơn, điểm được dùng ở ca 23. |
| 14 | Đặt hộ với tên tài khoản không tồn tại | Yêu cầu sửa trước khi tạo đơn | Đạt môi trường thử | roles · Tên chưa đăng ký bị chặn trước khi ghi đơn. |
| 15 | Khách tặng quà dùng số người nhận | Nêu rõ số nào dùng để tra cứu | Đạt môi trường thử | ux3 · Đối chiếu hướng dẫn tra đơn bằng số điện thoại người nhận. |
| 16 | Hai đơn trùng sáu ký tự cuối và cùng số điện thoại | Yêu cầu mã đầy đủ, không trả nhầm đơn | Đạt môi trường thử | limits · Hai bản ghi khách giả trùng số và đuôi. Mã ngắn báo lỗi, mã đủ trả đúng tiền. |
| 17 | Địa chỉ có số căn, tầng và cổng phụ | Giữ đúng chỉ dẫn cho người giao | Đạt môi trường thử | roles · Địa chỉ chứa số căn, tầng, cổng phụ được lưu nguyên vẹn trên đơn. |
| 18 | Khách đổi số điện thoại sau đặt | Thông tin giao của đơn đã đặt không đổi âm thầm | Đạt môi trường thử | limits · Thay số hồ sơ trực tiếp trong SQLite sau đặt, đọc lịch sử thành viên và kiểm tra số người nhận vẫn giữ trong đơn. Hồ sơ chỉ hiển thị số đã che. accountflows kiểm tra hai lần đặt hộ qua giao diện, hai người nhận khác nhau trên cùng tài khoản, số đăng ký không đổi. |
| 19 | Mã SALE nhập sale | Nhận đúng mức giảm | Đạt môi trường thử | boundaries · Nhập sale, xem trước giảm 10%, số tiền lưu khớp trang. |
| 20 | Voucher 100% còn phí giao | Tổng còn đúng phí giao nếu mã chỉ giảm món | Đạt môi trường thử | boundaries · FREE giảm toàn bộ tiền món, đơn còn đúng 17.000đ phí mô phỏng. |
| 21 | Cả món và giao đều miễn phí | Không yêu cầu chuyển tiền | Đạt môi trường thử | roles · Mã giảm 100% và phí 0. Tùy chọn chuyển khoản bị khóa, tạo và giao đơn 0 đồng. |
| 22 | Đổi mức giảm trong khi khách xác nhận | Yêu cầu xem tổng mới | Đạt môi trường thử | roles · Sau báo giá, đổi mã từ 10% lên 20%. Máy chủ yêu cầu xác nhận lại và chưa tạo đơn. |
| 23 | Hai đơn đồng thời dùng cùng lượt tích điểm | Chỉ một đơn được trừ lượt | Đạt môi trường thử | roles · Hai phiên đồng thời xác nhận cùng giỏ với 2 điểm. Chỉ một đơn, trừ kho một lần và dùng đúng 2 lượt. Chưa kiểm chứng khóa SQL Server. |
| 24 | Hủy đơn đã sử dụng điểm | Khôi phục quyền lợi đúng một lần | Đạt môi trường thử | roles · Hủy lặp chỉ tăng kho một lần. Lần mua sau giảm 10% và tiêu hai lượt, lần kế không còn giảm. |
| 25 | Quán mở 22h đóng 02h, mua lúc 21h | Chưa nhận đơn | Đạt môi trường thử | boundaries · Đồng hồ thử 21h, API báo đóng và thêm món không tăng giỏ. |
| 26 | Mua đúng 22h với lịch trên | Nhận đơn | Đạt môi trường thử | boundaries · Đồng hồ thử 22h, API báo mở và thêm món tăng giỏ. |
| 27 | Mua lúc 00h và 01h với lịch trên | Nhận đơn | Đạt môi trường thử | boundaries · Đồng hồ thử 0h và 1h, API báo mở và thêm món được cả hai lần. |
| 28 | Mua đúng 02h với lịch trên | Ngừng nhận đơn | Đạt môi trường thử | boundaries · Đồng hồ thử 2h, API báo đóng và thêm món không tăng giỏ. |
| 29 | Giờ mở bằng giờ đóng, sau đó bật tạm nghỉ | Hiểu là mở 24 giờ, tạm nghỉ ưu tiên cao hơn | Đạt môi trường thử | boundaries · Hai mốc bằng nhau, thêm món được ở 4 thời điểm. Tạm nghỉ chặn thêm món, mở lại thêm được. |
| 30 | Miễn 2 km, giá 5000 đồng/km, đi 1999, 2000 và 2001 m | Phí lần lượt 0, 0 và 5 đồng | Đạt môi trường thử | boundaries · Ba tuyến giả 1999, 2000 và 2001 m. Phí lần lượt 0, 0 và 5đ. Tổng trang, đơn lưu và kho khớp. |
| 31 | Tab A báo đã chuyển, tab B ở lịch sử đơn | Tab B ẩn lời mời trả lại và hiện chờ sao kê | Đạt môi trường thử | cancel4 · Báo chuyển khi không yêu cầu hủy. Tab lịch sử khác tự bỏ liên kết thanh toán. |
| 32 | Mất mạng khi gửi báo đã chuyển | Tải lại để biết kết quả, không khuyên chuyển lần hai | Đạt môi trường thử | cancel4 · Ngắt phản hồi sau POST đã xử lý. Tải lại thấy chờ đối soát, không yêu cầu chuyển lại, chưa xác nhận đã thu. |
| 33 | Khách báo đã chuyển sau khi quán mở trang duyệt hủy | Quán phải xem lại trạng thái mới trước khi hủy | Đạt môi trường thử | limits · Admin mở danh sách trước khi khách báo chuyển. POST với cờ cũ bị từ chối, cờ mới và xác nhận đối chiếu mới hủy và trả kho. |
| 34 | Chuyển hai đợt cho một đơn | Đối chiếu tổng thực nhận và lưu từng lần | Đạt môi trường thử | payments · Hai giao dịch giả khác mã được giữ riêng. Tổng trên giao diện bằng số tiền đơn và vẫn cần đối soát thủ công. |
| 35 | Một lần chuyển cho hai đơn | Không đánh dấu cả hai đã đủ tiền khi chưa phân bổ | Đạt môi trường thử | payments · Nội dung có hai mã đơn chuyển vào hàng đợi chưa phân bổ, cả hai đơn chưa được đánh dấu đã trả. |
| 36 | Admin đổi tài khoản nhận khi QR cũ đang mở | Đơn cũ giữ dữ liệu đối soát nhất quán | Đạt môi trường thử | payments · Đổi tài khoản nhận. QR cũ vẫn theo tài khoản của đơn, giao dịch sai tài khoản không được xác nhận. |
| 37 | Yêu cầu hủy lúc 4 phút 59 giây, máy chủ nhận lúc 5 phút | Chuyển sang yêu cầu duyệt | Đạt môi trường thử | limits · Giữ POST 1,25 giây khi đơn giả đã 299 giây. Chỉ tạo đề nghị, chưa hoàn kho. |
| 38 | Hai quản trị viên cùng duyệt và từ chối | Chỉ một kết quả có hiệu lực | Một phần | cancel4 kiểm tra bấm nút trên hai cửa sổ cùng tài khoản theo cả hai thứ tự. Cửa sổ cũ nhận cảnh báo, không ghi đè quyết định hoặc hoàn kho thêm. review38 · Hai danh tính thử riêng đã qua 4 lượt, gồm gửi đồng thời và gửi lại. Chỉ bản sao thử bật đăng nhập Admin thứ hai. Mỗi lượt chỉ ghi một quyết định đúng người kể cả khi gửi lại. Bản chính vẫn chỉ có một tên Admin. |
| 39 | Từ chối hủy sau khi QR đã hết hạn | Hướng dẫn đối soát, không hiện QR hết hạn | Đạt môi trường thử | cancel4 · Đẩy mốc tạo đơn về trước 17 phút rồi từ chối hủy. Trang hiện hết hạn, API QR trả 404. |
| 40 | Hủy khi đã pha một phần | Chỉ hoàn kho phần chưa sử dụng | Đạt môi trường thử | delivery · Hủy đơn 3 phần sau khi dùng 1, kho chỉ tăng 2 và nhật ký lưu 1/3. |
| 41 | Bổ sung kho tới mức tối đa rồi hủy | Không mất đơn hoặc cập nhật nửa chừng, có cách xử lý | Đạt môi trường thử | limits · Tồn tối đa chặn hủy và có thông báo, đơn vẫn chờ. Chỉnh kho thử, hủy lại thành công và trả một phần. |
| 42 | Khách đổi ý muốn rút yêu cầu hủy | Có cách liên hệ quán, không tự bỏ yêu cầu đang xử lý | Đạt môi trường thử | cancel4 · Thành viên mở chat từ thẻ vừa tự cập nhật. Mã đơn được điền, yêu cầu hủy vẫn còn. Chưa có số hỗ trợ khách vãng lai được xác minh. |
| 43 | Người nhận không nghe máy | Ghi lại lần giao và thời điểm liên hệ | Đạt môi trường thử | delivery · Ghi sự cố không liên lạc được và xem dấu thời gian trong lịch sử. |
| 44 | Khách đổi địa chỉ sau khi tài xế đã đi | Xác nhận phí và lịch mới trước khi đổi | Đạt môi trường thử | delivery · Phí và giờ giao mới chờ người đặt duyệt. Chặn xác nhận cũ và người ngoài, xác nhận lặp không cộng phí lần hai. |
| 45 | Khách từ chối nhận COD | Không tính doanh thu đã giao, ghi nhận hao hụt | Đạt môi trường thử | delivery · Khách từ chối COD khi đang giao, ghi nhận 2 phần đã dùng, không hoàn kho và không tính doanh thu. |
| 46 | Đã trả tiền nhưng giao thất bại | Tách quyết định giao lại và hoàn tiền | Đạt môi trường thử | delivery · Đơn chuyển khoản thử đã xác nhận có hai ghi chú riêng về giao lại và đề nghị hoàn. Chưa tự ghi nhận đã hoàn. |
| 47 | Đơn năm ly thiếu một ly | Ghi nhận đúng món và số lượng thiếu | Đạt môi trường thử | delivery · Đơn 5 phần ghi thiếu 1, từ chối số lượng 6. |
| 48 | Khách báo đổ món sau giao | Cho gửi bằng chứng và xem kết quả | Đạt môi trường thử | delivery · Bỏ ảnh giả, nhận JPEG thử, chặn người ngoài xem, Admin đọc ảnh và phản hồi. Người đặt thấy kết quả. |
| 49 | Đặt 23h55, giao 00h10 hôm sau | Doanh thu tính theo ngày giao giờ Việt Nam | Đạt môi trường thử | boundaries · Gán giờ thử trên đơn qua web, đặt 23h55 và giao 00h10. Trang doanh thu chỉ tính ngày sau. |
| 50 | Đơn đặt cuối tháng giao đầu tháng sau | Không ghi nhận hai kỳ | Đạt môi trường thử | boundaries · Đối chiếu số đơn và tiền tháng 1, tháng 2 và cả hai tháng. Đơn chỉ tính một lần trong tháng 2. |
| 51 | Đơn miễn phí | Tính số đơn riêng với tiền thực thu | Đạt môi trường thử | roles · Báo cáo có 2 đơn giao, trong đó 1 đơn miễn phí, cơ sở dữ liệu ghi 0 đồng cho đơn đó. |
| 52 | Đơn đã thu rồi hủy | Theo dõi khoản cần hoàn ngoài doanh số giao thành công | Đạt môi trường thử | payments · Đơn đã nhận tiền bị hủy xuất hiện trong danh sách chờ hoàn. Kiểm tra thành phần xác nhận loại khỏi doanh số. statement kiểm tra đúng mã đơn, số tiền và nội dung xác nhận khi ghi nhận hoàn tiền thủ công. |
| 53 | Hai lần ghi nhận cùng khoản hoàn | Không tạo bản ghi hoàn trùng | Đạt môi trường thử | payments · Hai lần ghi cùng khoản hoàn chỉ tạo 1 sự kiện. SQLite dùng chỉ mục duy nhất tương đương, chưa thử khóa SQL Server. statement kiểm tra mã trống, khoảng trắng và hai cửa sổ gửi hai mã khác nhau cho cùng một đơn. Chỉ mã đầu tiên được lưu. |
| 54 | Xuất Excel khi không có đơn | Tệp mở được và hiển thị số liệu rỗng đúng | Đạt môi trường thử | boundaries · Tải qua nút Excel của Admin, đọc XML trong XLSX. Tổng 0, trang món và đơn chỉ có tiêu đề. OrderChecks mở riêng bằng ClosedXML. |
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

## Ca bổ sung về cập nhật hóa đơn tự động

Chạy nhóm checkoutreview cùng đợt kiểm thử thường. Nhật ký chi tiết ở đầu [báo cáo](../REPORT.md).

| Đối tượng | Thao tác | Kết quả đã đối chiếu |
|---|---|---|
| Khách, thành viên, Admin | Đổi cấu hình khi đang ghép chữ, sau đó đổi giỏ ở tab khác | Cả ba vai trò đều chờ chốt chữ, giữ thông tin nhận hàng, yêu cầu xem lại từ 1 lên 3 phần. Sau xác nhận đặt, đúng một đơn và trừ đúng 3 phần. |
| Khách | Máy chủ giả lập trả 429 khi tính phí | Chờ và thử lại một lần, giữ địa chỉ, điện thoại, chưa tạo đơn. |
| Thành viên | Sửa địa chỉ khi bản xem trước cũ đang chờ rồi quay về giỏ | Giữ nội dung mới, khóa đặt đến khi kiểm tra, không trừ kho hoặc tạo đơn khi quay về. |

## Trò chuyện và kiểm thử lại sau sửa

Vòng gần nhất đạt 219 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 127 tích hợp trên bản thử thường và 1 lượt dùng người duyệt giả lập. Tổng mới đã bao gồm các ca trước. Không cộng dồn giữa các vòng. Các giới hạn của ca 38, ca 55 và SQL Server vẫn còn.

Nhóm conversations dùng các phiên Chrome riêng. Khách chưa đăng nhập không có khung chat riêng. Hai thành viên gửi tin, Admin chuyển người nhận mà vẫn giữ đúng nháp và phản hồi tới đúng khách. Sau khi ngắt mạng, khách vẫn có nháp, nhận được tin mới trong lịch sử và không thấy tin đã xóa. Phím Delete hiện nút xóa cho Admin, Escape trả tiêu điểm về tin nhắn. Thao tác xóa vẫn cần xác nhận.

Đã tái hiện bộ đếm chưa đọc bị sót khi tab khác xóa tin cuối cùng trong lúc mất kết nối. Sau khi tải lại danh sách khách, trang loại số chưa đọc của cuộc trò chuyện không còn trong danh sách. Chưa kiểm tra số chưa đọc khi xóa một phần trong cuộc trò chuyện vẫn còn tin khác. ChatGuard chỉ xử lý ngoại lệ hủy ở hai thao tác đọc khi kết nối đã ngắt.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\chat-review-4efbe06fd53f4ad9bf48996a0e64372e. Vòng đầy đủ ở D:\coffee-qa\live\suite-bed2b94c5b504940b1309776783bad17 và D:\coffee-qa\live\suite-6e9e4ad6be5c4a00b6b79bb29c749265. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Kiểm tra lại khi xóa một phần lịch sử

Vòng gần nhất đạt 220 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 128 tích hợp trên bản thử thường và 1 lượt dùng người duyệt giả lập. Tổng mới đã bao gồm các ca trước. Không cộng dồn giữa các vòng. Các giới hạn của ca 38, ca 55 và SQL Server vẫn còn.

Nhóm conversations dùng các phiên Chrome riêng. Khách chưa đăng nhập không có khung chat riêng. Hai thành viên gửi tin, Admin chuyển người nhận mà vẫn giữ đúng nháp và phản hồi tới đúng khách. Sau khi ngắt mạng, khách vẫn có nháp, nhận được tin mới trong lịch sử và không thấy tin đã xóa. Phím Delete hiện nút xóa cho Admin, Escape trả tiêu điểm về tin nhắn. Thao tác xóa vẫn cần xác nhận.

Đã tái hiện bộ đếm chưa đọc bị sót khi tab khác xóa tin cuối cùng trong lúc mất kết nối. Sau khi tải lại danh sách khách, trang loại số chưa đọc của cuộc trò chuyện không còn trong danh sách. Đã tái hiện bộ đếm vẫn báo hai tin khi một tin trong số đó đã bị xóa lúc mất kết nối. Sau khi sửa, bộ đếm còn một và trở về không khi mở đúng hội thoại. Chỉ đối chiếu ID của tin đến đã đánh dấu trên thiết bị, tối đa 100 mỗi lần, giới hạn theo quyền của người dùng. Chưa tính tin chưa đọc mới phát sinh hoàn toàn trong khoảng mất kết nối. ChatGuard chỉ xử lý ngoại lệ hủy ở các thao tác đọc khi kết nối đã ngắt.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\chat-review-fc389ccd3c1a4af6bce606394d131c19. Vòng đầy đủ ở D:\coffee-qa\live\suite-9763359968724cd981090104049cde2e và D:\coffee-qa\live\suite-bddc01b3a047401eb38a6ee996c178a9. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Đồng bộ tin chưa đọc sau khi kết nối lại

Vòng mới nhất đạt 222 lượt gồm 50 kiểm tra C#, 12 kiểm tra mô hình, 29 kiểm tra JavaScript, 130 lượt tích hợp thường và 1 lượt người duyệt giả lập. Không cộng dồn các vòng. Ca 38 và 55 vẫn cần kiểm tra thực tế, SQL Server chưa xác minh.

Thử ngắt kết nối SignalR trong cùng trang. Khi quán gửi hai phản hồi lúc thành viên bị mất kết nối, số chưa đọc sau kết nối lại là hai, vẫn là hai sau lần nối tiếp theo và về không khi mở. Kiểm tra Admin nhận hai tin từ hai khách trong thời gian ngắt kết nối, mở đúng tin mới nhất rồi chuyển qua khách còn lại. Hệ thống chỉ lấy mã tin và mã hội thoại theo quyền người nhận, mỗi lần tối đa 100 dòng. Bộ đếm theo phiên trang. Tải lại trang tạo mốc mới, không lưu trạng thái đã đọc giữa nhiều thiết bị.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\chat-review-1ca3f74ec5ec4168a656f7c506f58ebb. Vòng đầy đủ ở D:\coffee-qa\live\suite-8daedec0583e46c09e73682010b20756 và D:\coffee-qa\live\suite-aaf22d64f9414c3eb1dbfa75a872aafb. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Kiểm tra thay đổi ưu đãi khi sắp đặt đơn

Vòng này đạt 224 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 132 tích hợp trên bản thử thường và 1 lượt người duyệt giả lập. Mỗi vòng có thể lặp lại cùng nghiệp vụ. Cơ sở dữ liệu thử SQLite, dịch vụ giao hàng và thanh toán mô phỏng. Chưa xác minh SQL Server, hai Admin độc lập trên bản chính hoặc bàn phím điện thoại vật lý.

Trước khi sửa, với cùng mã giỏ, việc quán đổi SALE từ 10% xuống 5% tự cập nhật tổng tiền nhưng không yêu cầu khách kiểm tra lại. Đã thử khách vãng lai ở 320 px và thành viên ở 1280 px. Cả hai đều thấy tổng cũ và mới, không thể đặt cho đến khi kiểm tra. Sau khi đồng ý, một lượt đổi phiên bản cài đặt không đổi giá không bắt khách xác nhận lần nữa. Đối chiếu một đơn đúng tổng mới, tồn kho giảm đúng một. Các ca nằm trong checkoutreview. Cơ chế này dành cho việc tự cập nhật theo trạng thái quán. Thao tác nhập lại địa chỉ của khách vẫn tự tính phí như trước.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\checkout-review-9ccc05d628f542b2a8a942892eab306f. Vòng đầy đủ ở D:\coffee-qa\live\suite-fa87543a870d4cb597160bb06df21408 và D:\coffee-qa\live\suite-78ea3e93638a4e08b037a61f94edc2d0. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Tải lại khi đang chờ kiểm tra giỏ hàng

Vòng mới nhất đạt 227 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 135 tích hợp thông thường và 1 lượt người duyệt giả lập. Không cộng dồn giữa các vòng. Dùng SQLite và dịch vụ mô phỏng. SQL Server, hai Admin độc lập trên bản chính và bàn phím điện thoại vật lý chưa được xác minh.

Nhóm reloadreview thử khách, thành viên và Admin đặt hộ. Sau khi tab thứ hai tăng số lượng từ một lên ba, tải lại từng làm mất yêu cầu kiểm tra dù trang vẫn khôi phục ghi chú và địa chỉ. Đã lưu số lượng và tổng cũ cùng bản nháp trong phiên trang. Chỉ khôi phục khi đường dẫn, phiên bản giỏ, thời hạn 60 giây và dữ liệu bản nháp hợp lệ. Kiểm tra thông báo trước và sau F5, chưa phát sinh đơn hoặc giảm kho khi xác nhận đã xem. Sau khi đồng ý, tải lại không yêu cầu kiểm tra lần nữa. Xác nhận đặt tạo đúng một đơn, khớp tiền và trừ ba phần. Đây là nhắc nhở trong giao diện. Khi chặn lưu trữ phiên hoặc bản nháp hết hạn, tải lại sẽ bắt đầu một trang thanh toán mới.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\checkout-review-f9c502f74dc0416cb3568bb28011b439. Vòng đầy đủ ở D:\coffee-qa\live\suite-3863cd5fbf9e40f0a3da00e7eed80823 và D:\coffee-qa\live\suite-0752a167d5a54b698f819486579c49ba. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Kiểm tra giỏ trong lúc chờ phí giao

Vòng gần nhất đạt 228 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 136 tích hợp thường và 1 người duyệt giả lập. Không cộng dồn các vòng. Chưa xác minh SQL Server, hai Admin độc lập trên ứng dụng chính hoặc bàn phím điện thoại vật lý.

Nhóm reloadreview tái hiện tình huống tab thứ hai tăng từ một lên hai phần, khách nhập lại địa chỉ trong lúc đang kiểm tra hóa đơn. Trước khi sửa, khách có thể xác nhận đã kiểm tra khi phí và tổng mới còn đang tính. Sau sửa, khi cố tình giữ phản hồi tính phí ở màn hình 360 px, nút xác nhận đã kiểm tra bị khóa, thông báo vẫn còn, số đơn và tồn kho giữ nguyên. Khi nhận phí mới, khách có thể kiểm tra và xác nhận. Chỉ thao tác đặt cuối cùng tạo một đơn khớp tổng hiển thị và trừ hai phần tồn kho. Ca này kiểm tra thao tác khi đổi địa chỉ, không bao quát việc đồng thời đổi mã giảm giá.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\checkout-review-e691e490b3b14c858e153a62f79497b8. Vòng đầy đủ ở D:\coffee-qa\live\suite-b56aa64a8cb64ea3b5960677b328fc3b và D:\coffee-qa\live\suite-629c019fac354c1fb12869e2b501ee3f. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Đổi mã giảm giá khi kiểm tra giỏ và nhập lại địa chỉ

Vòng này đạt 231 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 139 tích hợp trên bản thử thông thường và 1 lượt với người duyệt giả lập. Các vòng có lặp lại nghiệp vụ. Dùng SQLite và dịch vụ mô phỏng, chưa xác minh SQL Server, hai Admin độc lập trên bản chính hay bàn phím điện thoại vật lý.

Nhóm voucherreview thử khách vãng lai, thành viên và Admin đặt hộ. Tab khác tăng một lên hai phần. Khách nhập lại địa chỉ, sửa mã khi phản hồi phí giao còn bị giữ. Trước sửa, nút xác nhận đã kiểm tra mở khi chưa áp dụng mã. Sau sửa, mã sai hiện lỗi, mã SALE hợp lệ cập nhật đúng tiền giảm, cảnh báo số lượng vẫn còn đến khi người dùng xác nhận. Trong lúc tính lại, tên người nhận, điện thoại và ghi chú không được gửi trong yêu cầu cập nhật giá. Trang giữ địa chỉ, điện thoại và ghi chú. Đối chiếu số đơn và tồn kho trước khi đặt, sau đó chỉ tạo một đơn, khớp tổng sau giảm và trừ hai phần.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\checkout-review-0d7dba1efe7e43388caed3d06a3ea195. Vòng đầy đủ ở D:\coffee-qa\live\suite-e06f00dfcbdf4a5d9cb51fcad3a3458f và D:\coffee-qa\live\suite-0f3a9fba48bf4a26bf80f1cc244648f3. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.
