# Dưa Hấu Coffee · Kết quả mới nhất ngày 21/12/2026

## Kiểm tra bổ sung sau 69820c4 · áp mã khi giỏ hoặc giá thay đổi

**Đã sửa và xác minh 3 tình huống.** Khách mở thanh toán món cỡ M rồi áp mã SALE sau khi số lượng, đơn giá hoặc cả hai thay đổi. Trước khi sửa, trang chỉ nhắc kiểm tra địa chỉ dù khách không sửa địa chỉ. Sau bản sửa đầu, nếu cả hai cùng đổi thì cảnh báo giá vẫn bị bỏ qua. Chưa thấy bằng chứng khách bị trừ tiền sai.

- **Góc nhìn khách hàng** — Khi thêm món từ tab khác hoặc khi quán tăng giá 5.000đ, khách cần biết lý do tổng thay đổi trước khi đặt. Trang hiện báo đúng từng nguyên nhân, kể cả khi cả hai xảy ra cùng lúc.
- **Góc nhìn kỹ thuật** — Trong CartController.Checkout, xóa lỗi nhập liệu chưa hoàn tất trước khi thêm cảnh báo nghiệp vụ cho thao tác xem trước. Đọc lại phiên bản giỏ sau khi cập nhật giá để tính phí theo giỏ mới. Xử lý riêng trường hợp đổi cả số lượng và giá. Giữ kiểm tra phiên bản cũ khi xác nhận đặt thật.
- **Kiểm tra độc lập** — tests/live/preview.cjs mở hai tab ở cùng phiên, dùng dữ liệu thử. Thao tác áp mã không tạo đơn hoặc trừ kho. Tổng hiển thị bằng đơn giá cỡ M từ SQLite nhân số lượng, trừ 10% rồi cộng phí báo trên biểu mẫu. Sau xác nhận chỉ có thêm một đơn, tổng lưu khớp màn hình, kho giảm đúng một hoặc hai phần. Bài này không kiểm chứng tuyến đường ngoài thực tế.
- **Kết quả** — Release 0 cảnh báo và 0 lỗi. 88 kiểm tra thành phần đạt. 22 lượt tích hợp đạt trong một lần chạy gồm preview 3, cart3 7, shop 4 và roles 8. Chỉ chạy lại các nhóm liên quan, không cộng vào số ca duy nhất của vòng trước.
- **Bằng chứng trên D** — D:\coffee-qa\live\suite-879a48fbc23d4b65bad44f220f06a31d\before-preview.log, D:\coffee-qa\live\suite-296f5f6e3c1440ddb1688799bd341a92\both-before.log và các tệp log cuối trong D:\coffee-qa\live\suite-db31a9cc288f4726a3f1a055cc894e97. Nhật ký thành phần ở D:\coffee-qa\live\preview-*.log. Dùng Chrome, Kestrel, SQLite và dịch vụ báo phí cục bộ. Chưa xác minh trên SQL Server thực hay điện thoại vật lý.

## Vòng rà soát trước · khách hàng và giảng viên lập trình web

**Kết luận** — Các lỗi đã tái hiện trong vòng này đều có kiểm tra lại đạt trên máy thử. Có thể trình diễn luồng mua hàng bằng dữ liệu giả. Chưa đủ bằng chứng xác nhận vận hành thật trên SQL Server, điện thoại vật lý hoặc thanh toán ngân hàng. Các mục cũ bên dưới là lịch sử, gồm cả lần phát hiện lỗi trước khi sửa.

### Lỗi, quyết định và bằng chứng sau sửa

| Thao tác | Nguyên nhân và cách xử lý | Kiểm tra lại |
|---|---|---|
| Đổi địa chỉ khi mất mạng rồi kết nối lại | Trang chỉ hỗ trợ thử thủ công. Thêm hướng dẫn, dùng sự kiện online để tính lại khi yêu cầu mạng thất bại, giữ nút tính lại và không vượt thời gian chờ HTTP 429. | shop ở 320 và 1440 px tự nhận báo giá mới. Kiểm tra JS xác nhận không lặp yêu cầu khi đã có giá. |
| Gõ mã rồi xóa, hoặc áp dụng mã sai rồi xóa | Trước đây chỉ cần chỉnh mã là khóa nút. So sánh với mã đã báo giá, tách lỗi mã sai khỏi thông báo chung, sửa CSS để cảnh báo biến mất khi xóa. | Cả hai kích thước đều chặn mã sai, cho đặt khi xóa mã chưa giảm tiền. Gỡ mã SALE đã áp dụng phải tính lại để tránh thu sai. |
| Xem lại tổng sau khi áp mã và F5 khi Admin đặt hộ | Bản nháp có thể ghi đè báo giá máy chủ. Bản sửa đầu bỏ qua bản nháp sau mọi POST làm F5 lấy tên khách cũ. Bản cuối chỉ khôi phục khi tải lại POST, giữ báo giá khi nhận phản hồi POST bình thường. | Ca 63 và toàn bộ 8 lượt roles đạt lại. Bổ sung kiểm tra JS riêng cho navigate và reload. |
| Dán số có khoảng trắng khi đặt và tra đơn | Chuẩn hóa khoảng trắng trước kiểm tra, vẫn yêu cầu 10 chữ số bắt đầu bằng 0. Ô tra cứu cũ cắt chuỗi ở ký tự thứ 10. Tăng giới hạn nhập và ghi rõ số của người nhận. | Chặn ký tự chữ, lưu số viết liền, tra bằng phiên mới thành công với số đúng và từ chối số sai. |
| Tìm Bạc xỉu trả HTTP 500 trong bản thử | SQLite thiếu quy tắc so sánh của SQL Server. Chỉ sửa bản sao trong prepare.cjs, dùng so sánh tiếng Việt trên danh mục giả nhỏ rồi lọc theo ID. Giữ nguyên truy vấn sản phẩm. | Đạt tìm có dấu, không dấu, chữ hoa, khoảng trắng, không có kết quả. Chưa chứng minh hai hệ quản trị trả kết quả giống hệt. |

### Đánh giá theo vai trò

- **Khách hàng** — Đã chọn món, mua ngay, nhập thông tin, đổi mã, mất mạng và tra đơn trên phiên mới. Khách không cần gõ lại địa chỉ sau khi mạng phục hồi trong bài thử. Điểm còn bất tiện là khách phải lưu mã đơn khi đóng tab cuối. Cần thử thêm cảm giác thao tác và bàn phím thật trước khi kết luận về điện thoại.
- **Giảng viên** — Điểm tốt là máy chủ kiểm tra lại giá khi ưu đãi thay đổi, chống tạo đơn lặp, đối chiếu tồn kho và ghi người quyết định hủy. Điểm chưa đủ để đánh giá vận hành thật là bộ chạy có chuyển đổi truy vấn SQL và chỉ cấp danh tính quản trị thứ hai trong bản thử. Không dùng kết quả này để xác nhận khóa SQL Server hoặc quyền của hai Admin thật. Nhật ký thử có cảnh báo token sau khởi động lại và phiên chat của quản trị viên giả thứ hai. Kết quả chống đặt trùng và hủy đơn không chứng minh chat hoạt động với tài khoản phụ.
- **Phạm vi** — survey mở 19 lượt trang theo vai trò khách, thành viên và Admin ở cả 320 và 1440 px, kiểm tra HTTP, đường dẫn và tràn ngang. Có thêm chọn danh mục, đổi sắp xếp, mở chi tiết món và thử khoảng ngày doanh thu hợp lệ, đảo ngược. Kiểm tra mở trang không xác nhận mọi chức năng của từng trang hoặc độ chính xác toàn bộ doanh thu.

### Nhật ký và cách tính

- Build Release đạt 0 lỗi, 0 cảnh báo. 88 kiểm tra thành phần đạt gồm 47 OrderChecks, 12 mô hình đơn và 29 JavaScript. Nhật ký release.log, orderchecks.log, ordermodel.log, client.log trong D:\coffee-qa\live.
- 77 lượt PASS tổng hợp từ 12 nhóm Chrome, Playwright và Kestrel với SQLite cô lập. Bao gồm thao tác giao diện và POST từ phiên trình duyệt. Có lặp tình huống. Không thay đổi cách đếm bộ 63 ca bàn giao.
- D:\coffee-qa\live\suite-e2b37dfbe44f458a9bbdd9b7fc1f2bb7 có 44 lượt đạt từ cancel4, cart3, delivery, extra, native, payments, resilience, review38 và ux3. Lệnh ban đầu báo lỗi ở roles do ca F5 kéo theo các kiểm tra phụ thuộc. Loại log roles cũ và shop cũ khỏi tổng.
- D:\coffee-qa\live\suite-879a48fbc23d4b65bad44f220f06a31d dùng cổng thử riêng. Sau sửa F5 có roles 8, shop 4 và survey 21 lượt đạt. Đây là kết quả chạy lại theo nhóm, không phải một lần chạy duy nhất. Bộ chạy lưu ở tests/live/run.ps1.
- Codex thực hiện độc lập trên D. Không dùng dữ liệu khách thật, không gửi SMS, không giao dịch thật. Sau kiểm thử, chủ dự án yêu cầu đẩy tu, xác minh mã commit trên GitHub rồi cập nhật main cùng phiên bản để tránh lệch mã giữa hai nhánh.

## Lịch sử kiểm thử trước vòng rà soát

**Đã chạy cả 39 ca còn mở.** Có 37 ca đạt trong môi trường thử, 2 ca đã chạy nhưng còn giới hạn. Tổng hợp [63 ca](docs/TEST-RESULTS.md) có 40 đạt trên máy thử, 21 đạt mức thành phần và 2 kiểm tra một phần. Ca 40 được nâng từ mức thành phần sau khi kiểm tra thao tác hủy đơn đã pha một phần. Không còn ca chưa chạy.

| Phạm vi | Kết quả và bằng chứng |
|---|---|
| Website | [47 phép thử đạt](docs/QA-EVIDENCE.md) qua 9 nhóm trong tests/live. Chrome, Playwright, Kestrel, POST theo phiên, SQLite và webhook thử trên loopback. Nhiều phép thử cùng kiểm tra một ca. |
| Mã ứng dụng | Release 0 lỗi, 0 cảnh báo. 47 kiểm tra OrderChecks, 12 kiểm tra mô hình và 24 kiểm tra JavaScript đều đạt. |
| Cơ sở dữ liệu | Migration 20261221074002_DeliverySupport thêm DeliveryChanges và DeliveryClaims, cùng tham chiếu Orders.Id. EF tạo được SQL và báo không còn thay đổi mô hình. Chưa áp dụng lên dữ liệu thật. |
| Giới hạn | Xem kết quả bổ sung cho ca 38 và 55 bên dưới. |
| Phát hành | Chưa xác nhận môi trường SQL Server thực, gồm khóa giao dịch và áp dụng migration. Chủ dự án đã yêu cầu đưa mã lên GitHub. Đẩy tu trước, xác minh mã commit rồi cập nhật main theo quy trình bàn giao để hai nhánh nhận đúng cùng bản mã. Việc này chưa xác nhận đủ điều kiện triển khai. |

## Trải nghiệm khách vãng lai sau khi sửa ca 55

Codex chạy Chrome qua Playwright ở chiều rộng 320 và 1440 px trên bản thử cô lập D, dữ liệu giả, SQLite và dịch vụ báo phí mô phỏng. Thử mua ngay Bạc xỉu M. Ghi nhận để đánh giá, chưa sửa trong vòng này.

- Mất mạng khi đổi địa chỉ, đợi báo lỗi rồi nối lại. Sau 2,5 giây vẫn chưa có phí, nút xác nhận bị khóa. Nhập lại địa chỉ hợp lệ thì đặt được. Nên thử báo phí lại khi có mạng và có nút thử lại.
- Không có mã giảm giá đã áp dụng. Gõ X rồi xóa hết vẫn bị yêu cầu cập nhật tiền. Bấm cập nhật mới đặt tiếp được. Nên nhận biết khi giá trị quay lại mã đã báo giá.
- Số điện thoại thử có khoảng trắng bị báo lỗi, cùng số viết liền đặt COD thành công trên cả hai kích thước. Nên chuẩn hóa khoảng trắng trước khi kiểm tra.
- Tìm Bạc xỉu trả HTTP 500 trên SQLite do thiếu Latin1_General_100_CI_AI. Chưa xác minh trên SQL Server nên chưa kết luận lỗi môi trường chính.
- F5 giữ thông tin nhập và ghi chú. Hai lượt COD thành công tạo tổng cộng hai đơn thử. Không dùng điện thoại vật lý hoặc thanh toán thật.

## Rà soát và sửa lỗi sau vòng kiểm thử bổ sung

- **Ca 55** — Bài cũ chỉ thu nhỏ toàn trang. Trong Chrome, mở thanh toán 360 × 780, nhập địa chỉ, giữ tiêu điểm và mô phỏng visualViewport cao 310 px với offsetTop 90 px. Trước khi sửa, tổng tiền và nút xác nhận nằm ngoài vùng nhìn. Xem before55.log trong thư mục của vòng trước.
- **Sửa trong site.js** — Điều chỉnh vị trí và chiều cao hộp thoại theo vùng nhìn khi trình duyệt cuộn hoặc đổi kích thước. Trả về CSS mặc định khi vùng nhìn phục hồi hoặc người dùng phóng to. Cả 5 cấu hình đều hiện tổng khớp hóa đơn và chạm xác nhận thành công. Chưa thử bàn phím ảo của hệ điều hành trên điện thoại thật.
- **Ca 38** — Bổ sung đối chiếu OrderEvents vì chỉ xem trạng thái cuối và tồn kho có thể bỏ sót ghi trùng. Hai lượt đồng thời có một lượt từ chối và một lượt duyệt. Cả 4 lượt đều chỉ ghi một quyết định đúng tài khoản, gửi lại không thay đổi nhật ký, đơn hay kho. Tài khoản thứ hai chỉ hoạt động ở bản thử. Giữ giới hạn của bản chính và chưa xác nhận khóa SQL Server.
- **Bằng chứng** — D:\coffee-qa\live\suite-5211ce9d35bc424ca6f0f9d8102bdbd3 chứa build.log, review38.log, extra.log, cancel4.log và ux3.log. Bốn nhóm có 20 lượt PASS, gồm kiểm tra hồi quy 360 × 350. Đây là số lượt kiểm tra, có ca lặp. Build Release bản thử đạt, 24/24 kiểm tra JavaScript đạt.

## Vòng kiểm thử trước trên nền d3842e2

- **38 — Đạt xử lý đồng thời trong bản thử.** Hai tài khoản có tên, mã định danh và phiên đăng nhập riêng gửi POST qua hai phiên trình duyệt tới ReviewCancellation. Hai lượt đồng thời đảo thứ tự gửi đều kết thúc từ chối, tồn kho không đổi. Khi duyệt trước, kho tăng đúng một. Khi từ chối trước, kho không đổi. Sau mỗi lượt, gửi lại cả hai quyết định với mã yêu cầu cũ. Bản ghi đơn và tồn kho giữ nguyên cả bốn lần.
- **Quyết định** — Chỉ bật tài khoản thứ hai trong bản sao kiểm thử review38 vì ứng dụng chính chỉ cho phép một tên Admin. Giữ nguyên mã xử lý hủy và quyền bản chính. Chưa xác nhận đăng nhập hai Admin trên bản gốc hay cơ chế khóa của SQL Server. Giữ đánh giá một phần cho môi trường gốc.
- **55 — Đạt 4/4 vùng nhìn mô phỏng** gồm 320 × 300, 360 × 340, 375 × 320 và 412 × 360. Sau khi nhập địa chỉ và thu vùng nhìn, ô địa chỉ vẫn có tiêu điểm, tổng tiền hiện đúng, nút xác nhận nhìn thấy và chạm được để tới trang đơn hàng. Windows không nhận diện điện thoại kết nối và chưa có phiên điều khiển thiết bị. Còn thiếu thao tác bật bàn phím thật trên điện thoại nhỏ và kiểm tra lại khi bàn phím đang mở.
- **Bằng chứng** — Chạy tests/live/run.ps1 -Cases review38,extra trên D với Kestrel, SQLite và dữ liệu giả. Build Release bản thử không lỗi, không cảnh báo. X01–X03 cũng đạt. Nhật ký build.log, review38.log và extra.log ở D:\coffee-qa\live\suite-2c8b10e6f8dd4cc5af86092c053ac015. Không phát hiện lỗi ứng dụng trong phạm vi đã chạy. Chỉ bổ sung kiểm thử và tài liệu.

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
