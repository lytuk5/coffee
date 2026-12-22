# Dưa Hấu Coffee · Bàn giao kiểm thử mua hàng

Thư mục D:\học tập\lập trình web\do_an\Coffe. Kho lytuk5/coffee. Lúc bàn giao đang ở nhánh tu, nền 2b637bb. Chủ dự án đã yêu cầu đồng bộ tu rồi main. Đối chiếu hai nhánh trên GitHub để xác định phiên bản hiện tại. Kiểm tra git status -sb và git diff trước khi làm tiếp. Không ghi đè thay đổi của người dùng. Chỉ mở các file liên quan.

## Ràng buộc
- Chỉ dùng ổ D kể cả thư mục làm việc, tệp tạm, cache và dữ liệu thử. Không mở ứng dụng ghi hồ sơ ổ C. Không chạy website mặc định vì Program.cs tự migrate SQL lúc khởi động.
- Dùng dữ liệu giả và SQL Server thử riêng. Không chuyển tiền, SMS, lộ khóa, lưu mật khẩu hoặc thay đổi dữ liệu thật. Tạm dừng bản đồ, giữ Docker. Chỉ push khi được yêu cầu mới, tu trước rồi xác minh mới lên main.
- Hủy cả đơn. Khi còn chờ xử lý, chưa trả tiền và không phải chuyển khoản thủ công, khách tự hủy trước 5 phút. Từ 5 phút, đang làm, đang giao hoặc cần đối chiếu tiền phải qua admin. Đọc thêm ORDER-CANCELLATION.md nếu sửa nghiệp vụ này.

## Trạng thái hiện tại sau vòng đối soát hoàn tiền

Ưu tiên mục này khi các mốc cũ bên dưới mô tả tình trạng khác. Bản cục bộ nhánh tu trên nền 015ac0e đã qua 241 lượt, gồm 91 kiểm tra thành phần và 150 lượt tích hợp. Năm kiểm tra bộ đọc nhật ký tính riêng. [Bảng kết quả](TEST-RESULTS.md) có 61 ca đạt trong phạm vi thử và hai ca một phần. [Nhật ký](QA-EVIDENCE.md) liệt kê số lượt từng nhóm. Chạy mặc định theo [kế hoạch](TEST-PLAN.md) để bao gồm cả nhóm statement và bản thử review38 riêng.

- Với ca 38, chỉ xác nhận đầy đủ khi hai tài khoản Admin độc lập đăng nhập được theo cơ chế chính thức. Kiểm tra lịch sử đúng người, chỉ một quyết định có hiệu lực và tồn kho chỉ hoàn một lần khi duyệt.
- Với ca 55, trên điện thoại thật mở bàn phím ở ô địa chỉ, đổi địa chỉ, đợi cập nhật phí rồi kiểm tra tổng tiền và chạm xác nhận. Ghi thiết bị, hệ điều hành, trình duyệt và kết quả với dữ liệu giả.
- Trước khi kiểm tra SQL Server, xác minh dữ liệu, nhật ký, tempdb và hồ sơ thử đều nằm trên D. Không chạy nguyên trạng tests/run-isolated.ps1 vì đang trỏ LocalDB mặc định. Ưu tiên giao dịch đồng thời khi mua phần cuối, duyệt hủy và ghi nhận hoàn tiền.

## Lịch sử bàn giao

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

## Cập nhật thay thế mốc 40/21/2

Trên nhánh tu nền 015ac0e kèm thay đổi cục bộ, 61 ca đạt phạm vi thử, 2 ca một phần (38 và 55). Xem REPORT.md và TEST-RESULTS.md. Chạy tests/live/run.ps1 không lọc nhóm có cả boundaries và limits. Còn thiếu SQL Server cô lập, thiết bị thật và hai danh tính quản trị được hỗ trợ chính thức. Chưa push.

Đã kiểm tra thêm QR hai tab cho khách và thành viên, gửi lặp quyết định với hai phiên cùng Admin và chạy lại thao tác chạm. Xem cuối QA-EVIDENCE.md. Giữ 61 ca đạt trong phạm vi thử và 2 ca một phần. Chưa chạy LocalDB vì chưa xác minh được toàn bộ đường dẫn dữ liệu hệ thống và hồ sơ trên D. Giữ nguyên Docker và tài khoản chính.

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
