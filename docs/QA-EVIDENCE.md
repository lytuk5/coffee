# Nhật ký kiểm thử website ngày 21/12/2026

## Vòng Release sau đối soát hoàn tiền · 150 lượt tích hợp

Kết quả lấy từ từng tệp nhật ký cùng tên nhóm, đuôi .log. Nhóm review38 chạy riêng với hai danh tính thử. Các nhóm khác dùng cơ chế đăng nhập của ứng dụng. Xem [kết quả theo nghiệp vụ](TEST-RESULTS.md) và [cách chạy](TEST-PLAN.md). Một lượt có thể kiểm tra nhiều điều kiện. Không cộng lại số liệu các vòng cũ.

| Nhóm | Lượt đạt |
|---|---:|
| accountflows | 5 |
| boundaries | 11 |
| cancel4 | 8 |
| cart3 | 9 |
| checkoutreview | 7 |
| continuity | 3 |
| conversations | 8 |
| delivery | 8 |
| extra | 9 |
| limits | 9 |
| native | 1 |
| payments | 7 |
| preview | 7 |
| reloadreview | 4 |
| resilience | 3 |
| review38 | 1 |
| roles | 9 |
| shop | 4 |
| statement | 3 |
| survey | 21 |
| ux3 | 6 |
| voucherrace | 3 |
| voucherreview | 4 |

- Nhật ký tổng hợp nằm tại D:\coffee-qa\live\refund-release-68ca8a6c8a6a480882ea813fb9cdfdcd.
- 22 nhóm thường nằm tại D:\coffee-qa\live\suite-16b80eabf2a6452594e8656ca186051b.
- review38 nằm tại D:\coffee-qa\live\suite-54623a0b4aec41eaba023b3c17a73589.
- Nhật ký tổng ghi một cảnh báo mã chống giả mạo sau khi khởi động lại, một lần trùng tên khi đăng ký đồng thời và bốn lần từ chối đọc chat của người duyệt giả lập. Kết quả review38 chỉ xác minh quyết định hủy trong bản thử. Chưa có bằng chứng hai tài khoản Admin dùng đầy đủ chức năng trong bản chính.

## Vòng trước gồm 47 lượt

Trích 47 kết quả đạt của 9 nhóm thử trong tests/live. Mã gốc của từng kịch bản đi kèm trong kho. Đây là các phép thử có thể kiểm tra nhiều tiêu chí cùng lúc. Xem [bảng 63 ca](TEST-RESULTS.md) để biết giới hạn của từng kết quả. Không lưu cookie, khóa, tệp cơ sở dữ liệu hoặc thông tin đăng nhập vào kho.

Bản sao thử trên máy nằm tại D:/coffee-qa/live/suite-66827c66877c474981be0e76c2ac7d78. Nhóm cart3 ghi cảnh báo antiforgery khi khởi động lại bằng khóa tạm mới. Phiên đăng nhập mới gửi lại mã đơn thành công, không trừ kho thêm. Các nhóm khác trong lượt này có nhật ký lỗi máy chủ trống.

## cart3 (7)

- PASS 08 simultaneous first cart
- PASS 09 stale absolute quantity conflict
- PASS extra simultaneous increment
- PASS 07 stale checkout
- PASS 59 restart after commit before client follows redirect
- PASS 60 back and replay same checkout
- PASS 10 old tab after logout and different login

## roles (8)

- PASS 14 invalid points account
- PASS 63 F5 assisted account, preview and server price
- PASS 22 coupon changed after preview
- PASS 13 17 assisted ownership and full delivery address
- PASS 21 free checkout
- PASS 51 delivered count and zero receipt
- PASS 57 delayed review repeat
- PASS 23 two sessions use same loyalty offer

## cancel4 (5)

- PASS 38 two separate admin sessions
- PASS 42 contact from refreshed card
- PASS 32 drop acknowledgement after bank report POST
- PASS 31 report without cancellation updates second tab
- PASS 39 rejection after expiry

## delivery (7)

- PASS 43 failed contact timestamp
- PASS 44 consent, stale and repeated approval
- PASS 47 report one missing of five
- PASS 48 private photo, reject invalid content, reply
- PASS 40 partial restoration
- PASS 45 COD refusal with waste and no delivered revenue
- PASS 46 paid delivery failure separates retry from refund

## native (1)

- PASS 11 restore previous Chrome tabs natively

## payments (6)

- PASS 34 two installments retained, no automatic settlement
- PASS extra duplicate callback
- PASS 35 ambiguous allocation
- PASS 36 stored recipient account and wrong account review
- PASS 52 paid cancellation pending refund
- PASS 53 duplicate refund

## resilience (3)

- PASS 59 cut response after commit, restart, retry
- PASS 57 slow acknowledgement and another tab sending same review
- PASS 58 reconnect and check each id after reload

## ux3 (6)

- PASS 12 storage blocked
- PASS 04 size cap
- PASS 15 guest lookup hint
- PASS 56 keyboard checkout
- PASS 55 reduced viewport 360x350
- PASS 05 discontinued size on reorder

## extra (4)

- PASS X01 two guest sessions compete for the last item
- PASS X02 unconfigured admin record cannot break primary login or notifications
- PASS X03 unrelated guest cannot cancel or view private support
- PASS X04 touch checkout while visual viewport shrinks

## Kiểm tra chéo hai phiên Admin và hai tab QR

Chạy tests/live/run.ps1 -Cases cancel4,extra. Nhật ký tại D:\coffee-qa\live\suite-acf7d82dac684046a70af7cf3b28b85b. Đạt 7 lượt cancel4 và 8 lượt extra. Hai bài QR mới, các lượt còn lại có nội dung trùng hoặc mở rộng vòng 206 lượt. Giữ nguyên tổng lịch sử của vòng đó.

- Bản sao dùng SQLite và dữ liệu giả. Hàm băm AccountController.cs khớp bản gốc. Hai phiên cùng Admin duyệt và từ chối theo bốn thứ tự, gồm hai lần gửi đồng thời. Sau gửi lại, mỗi đơn vẫn có đúng một quyết định. Kho tăng một phần khi duyệt hủy và giữ nguyên khi từ chối.
- Khách 360 px và thành viên 1440 px mở QR ở tab thứ hai. Khi tab đầu xin hủy, ảnh trả 404, trang thanh toán trả 302, tab QR tự về danh sách và không còn liên kết thanh toán của đơn. Quán từ chối trong hạn thì mở lại được QR. Kho giữ nguyên, chưa xác nhận tiền. Từ chối quá hạn vẫn chặn mã. Không quét mã, không chuyển tiền.
- Giữ kết quả một phần cho ca 38 và 55. Chưa chứng minh hai danh tính Admin độc lập trên bản chính hoặc bàn phím hệ điều hành trên điện thoại thật. Năm khung nhìn cảm ứng mô phỏng đều thấy tổng tiền và chạm được nút xác nhận.
- Vòng 206 lượt trước có lỗi trùng tên khi đăng ký đồng thời, lỗi giải mã token ở nhóm khởi động lại dùng khóa tạm và bốn lỗi SignalR hết phiên ở nhóm review38. Không dùng kết quả xử lý đơn để kết luận chat của danh tính giả hoạt động. Hai nhóm trong lượt bổ sung không ghi lỗi máy chủ mức fail hoặc crit.

## Nhập địa chỉ bằng bộ gõ · bổ sung ca 55

Trong Chrome ở chiều rộng 360 px, dùng Input.imeSetComposition giữ chuỗi “Đường Nguyễn” chưa chốt trong 1,2 giây sau khi đã có báo phí. Trước sửa có yêu cầu gửi khi đang ghép chữ. Sau sửa online.js xóa báo phí ngay khi địa chỉ thay đổi và giữ nút đặt ở trạng thái khóa. Khi kết thúc ghép chữ và chốt địa chỉ giả hợp lệ, chỉ một yêu cầu tính phí được gửi, có báo phí mới, ô địa chỉ vẫn giữ tiêu điểm và nút đặt hoạt động. Bộ gõ được mô phỏng, chưa kiểm chứng bàn phím điện thoại vật lý.

Nhật ký D:\coffee-qa\live\ime-0c474d347c704050b087153d651debc4 gồm before.log, after.log và client.log. Đã chạy lại 29 kiểm tra JS và 28 lượt thuộc extra, preview, boundaries, review38. Không cộng chồng các lượt vào bảng 63 ca. Ca 38 vẫn dùng danh tính thứ hai riêng ở bản thử.

## Kiểm tra sơ đồ cơ sở dữ liệu

Đối chiếu 34 migration đến DeliverySupport bằng trình sinh SQL ngoại tuyến của EF Core. Mô hình thiết kế khớp snapshot, gồm 17 bảng, 132 cột và 12 khóa ngoại. Bốn bảng do SQL trực tiếp tạo bổ sung 24 cột và một khóa ngoại. Tổng cộng 21 bảng nghiệp vụ, 156 cột, 13 khóa ngoại. Không tính bảng lịch sử EF. Mỗi đơn có tối đa một dòng DeliveryChanges và một dòng DeliveryClaims do OrderId đồng thời là khóa chính. Hai bảng OrderEvents và TransferReviews lưu mã đơn nhưng không khai báo khóa ngoại tới Orders.

Đã cập nhật coffee/Database/SoDoDatabase.md và SoDoDatabase.svg. Kiểm tra SVG bằng trình phân tích XML và Chrome, kiểm tra vị trí chữ và bốn quan hệ tối đa một bản ghi con. Bằng chứng tại D:\coffee-qa\live\schema-b3da867abdd34c07866b3f19879cac4d gồm tables.json, all.sql và schema.png. Tệp CafeDuaHau.sql cũ được giữ nguyên. Chưa chạy SQL trên máy chủ, chưa áp dụng migration.

## Tính phí khi mã ưu đãi thay đổi trong lúc ghép chữ

Ca X05 mở rộng đã tái hiện một đường gửi địa chỉ dở dang. Sau khi người dùng sửa địa chỉ, trình duyệt chờ chốt chữ. Tuy nhiên khi giá trị mã ưu đãi thay đổi rồi trở lại như cũ, xử lý sự kiện mã ưu đãi gọi thẳng hàm tính phí. Kiểm thử chủ động phát sự kiện nhập mã trong lúc Chrome vẫn đang ghép chữ. Trước sửa, bộ thử ghi nhận yêu cầu gửi bản nháp. Đã chặn tính phí ngay tại hàm calculate trong lúc đang ghép chữ.

Sau sửa, trình duyệt giữ trống RouteToken và khóa nút đặt trong lúc ghép chữ, không gửi bản nháp. Chốt địa chỉ giả xong mới có một yêu cầu và nút đặt được bật lại. Đạt 29 kiểm tra JavaScript và 26 lượt của extra, preview, shop và ux3. Nhật ký trước và sau ở D:\coffee-qa\live\ime-voucher-4895b45e2afc440fa4f5dbc87a02d55c và D:\coffee-qa\live\suite-337332cd3860419bbb0378cddae8700f. Đây là mô phỏng độc lập bằng Chrome, không thay thế trải nghiệm bàn phím vật lý của ca 55.

## Kiểm tra hồi quy sau sửa bộ gõ và đối chiếu sơ đồ

Trên nhánh tu, chạy thành hai bản thử tách biệt để mã đăng nhập phụ không xuất hiện trong 16 nhóm thông thường. Kiểm tra lại hàm băm của 296 tệp nguồn và kiểm thử trước và sau khi chạy. Tệp online.js của cả hai bản thử khớp với mã gốc.

| Phạm vi | Lượt đạt | Bằng chứng |
|---|---:|---|
| Thành phần C# | 50 | checks.log |
| Mô hình đơn | 12 | model.log |
| JavaScript | 29 | unit.log |
| 16 nhóm trình duyệt và HTTP với AccountController.cs nguyên bản | 117 | original.log |
| Nhóm review38 dùng danh tính quản trị bổ sung riêng ở bản thử | 1 | synthetic.log |

**209 lượt kiểm tra đạt**. Có kiểm tra lặp cùng nghiệp vụ ở nhiều lớp. Bảng [63 tình huống](TEST-RESULTS.md) vẫn gồm 61 đạt theo phạm vi ghi ở từng dòng và 2 một phần. Kết quả này thay thế số liệu hồi quy tổng hợp cũ. Bản thử dùng SQLite, địa chỉ và thông báo thanh toán giả. Chưa xác minh khóa giao dịch của SQL Server, hai tài khoản quản trị độc lập trên bản chính hoặc bàn phím điện thoại vật lý.

Nhật ký tổng hợp ở D:\coffee-qa\live\revenue-crosscheck-baf3c8dde62442b1ac4c77cd4fa597e6. Bản 16 nhóm ở D:\coffee-qa\live\suite-545762c854054cd8b4372b77100c02b9. Bản review38 ở D:\coffee-qa\live\suite-a1607aa5cd9a442aa226691523f45a48. Tệp summary.json ghi riêng số dòng lỗi máy chủ theo nhóm để đối chiếu với các tình huống cố ý tạo xung đột và phiên thử hết hạn. Kết quả đạt chỉ áp dụng cho các điều kiện đã kiểm tra.

## Kiểm thử lại thao tác xác nhận đơn và nhập địa chỉ

**214 lượt đạt** trên nhánh tu, nền 015ac0e cùng thay đổi cục bộ. Số liệu của vòng này thay thế các tổng cũ bên dưới. Build Release không có lỗi hay cảnh báo. Đã đối chiếu 297 tệp nguồn và kiểm thử trước và sau vòng chạy. Các lượt gồm 50 kiểm tra C#, 12 kiểm tra mô hình, 29 kiểm tra JavaScript, 122 lượt trong 17 nhóm thông thường và một lượt review38 dùng danh tính phụ chỉ ở bản sao thử. Các lớp kiểm tra có thể cùng kiểm tra một nghiệp vụ.

### Lỗi đã sửa và cách thử lại

1. Đang ghép chữ tiếng Việt ở địa chỉ, cấu hình quán thay đổi. Trước đây luồng làm mới hóa đơn tự gửi địa chỉ tạm tới Cart/Checkout. Bây giờ cả hai luồng tính phí và cập nhật hóa đơn đều đợi chốt chữ. Bản xem trước tự động bỏ tên, điện thoại và ghi chú khỏi dữ liệu gửi. Kiểm tra bằng Chrome ở cả khách, thành viên và Admin đặt hộ.
2. Khi tab khác tăng một phần lên ba phần và trang tự cập nhật, mã giỏ mới từng được chấp nhận âm thầm. Giờ khách thấy mức thay đổi, có thể mở hóa đơn, sửa giỏ hoặc xác nhận đã kiểm tra. Bấm xác nhận đã kiểm tra chưa tạo đơn. Đổi địa chỉ không tự bỏ bước kiểm tra. Sau thao tác đặt, đối chiếu đúng một đơn, giá khớp màn hình và tồn kho giảm ba phần. Khi giá đổi lúc quán tạm nghỉ, tiêu điểm vẫn ở ghi chú cho đến khi người dùng chủ động xem lại.
3. Kiểm tra thêm lỗi 429 giả lập với hướng dẫn chờ một giây và sửa địa chỉ khi phản hồi cũ còn trên đường về. Trình duyệt thử lại đúng một lần trong ca 429. Khi quay về sửa giỏ, số đơn và tồn kho vẫn giữ nguyên. Các ca mới ở tests/live/checkoutreview.cjs được chạy trong tiến trình riêng để tách hạn mức tính phí theo IP. Vòng đầu gộp nhóm bị quá thời gian ở lượt Admin, chưa xác định trực tiếp mã HTTP tại thời điểm đó. Không tăng hạn mức ứng dụng.

### Giới hạn và bằng chứng

Dùng Chrome, Kestrel, SQLite, dữ liệu và dịch vụ giao hàng, thanh toán giả. Có thao tác trực tiếp qua HTTP. Bảng 63 ca vẫn có 61 ca đạt theo phạm vi từng dòng và hai ca một phần. Chưa xác minh SQL Server, hai tài khoản Admin độc lập trên bản chính hay bàn phím điện thoại vật lý. Không dùng tổng lượt đạt để suy ra mọi thiết bị hoặc mọi tổ hợp nghiệp vụ đã được thử.

Nhật ký ở D:\coffee-qa\live\checkout-review-220ba3cbbc20414ba5c1cbf78c8854e8 với tiền tố second-. Bản thông thường ở D:\coffee-qa\live\suite-3566d7e612884ffa95832f0f2aa7d603. Bản có danh tính phụ ở D:\coffee-qa\live\suite-9f3f27283744425dab712360d34bd921. Cần đọc cả nhật ký máy chủ, gồm lỗi mã chống giả mạo sau khởi động lại, xung đột tên khi đăng ký đồng thời và ngoại lệ SignalR. Ca checkoutreview ghi nhận tác vụ SignalR bị hủy. Các kiểm tra đơn hàng không chứng minh mọi kết nối trò chuyện vẫn hoạt động.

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
