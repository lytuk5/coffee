# Dưa Hấu Coffee · Kết quả mới nhất ngày 21/12/2026

## Kết quả Release sau khi kiểm tra đối soát và hoàn tiền

Đã chạy lại toàn bộ các nhóm mặc định của tests/live/run.ps1 cùng bộ kiểm tra thành phần. Vòng này đạt 241 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 149 lượt tích hợp thuộc 22 nhóm trên bản thử thường và một lượt ở bản riêng có Admin giả lập. Năm bài kiểm tra bộ đọc nhật ký đạt riêng. Các số liệu ở những mục dưới thuộc từng vòng trước, không cộng dồn.

Trong giao diện hoàn tiền, đã kiểm tra mã trống và mã chỉ có khoảng trắng đều giữ tiêu điểm ở ô nhập, không bật hộp xác nhận và không gửi biểu mẫu. Với mã hợp lệ, Chrome hỏi xác nhận đúng một lần. Nội dung khớp số tiền và mã đơn trong dữ liệu thử, nêu rõ hệ thống chỉ ghi nhận giao dịch. Cửa sổ mở từ trước không thay thế được mã đã ghi nhận. Không có giao dịch thật.

Bảng nghiệp vụ vẫn có 61 trên 63 tình huống đạt trong phạm vi thử. Ca 38 chưa có hai tài khoản quản trị được hỗ trợ chính thức. Ca 55 chưa xác minh bàn phím điện thoại vật lý. SQLite chưa kiểm chứng khóa và giao dịch đồng thời trên SQL Server. Chưa kiểm tra với trình đọc màn hình.

Nhật ký ở D:\coffee-qa\live\refund-release-68ca8a6c8a6a480882ea813fb9cdfdcd. Bản thử thường ở D:\coffee-qa\live\suite-16b80eabf2a6452594e8656ca186051b. Bản thử có Admin giả lập ở D:\coffee-qa\live\suite-54623a0b4aec41eaba023b3c17a73589.

## Ghi nhận hoàn tiền từ hai cửa sổ

Trước sửa, mã giao dịch chỉ có khoảng trắng vẫn làm trang gửi biểu mẫu. Máy chủ từ chối ghi nhận. Trang hiện kiểm tra mã trước khi hỏi xác nhận và giữ tiêu điểm ở ô nhập khi mã trống. Hộp xác nhận nêu số tiền, mã đơn và việc hệ thống chỉ ghi nhận giao dịch.

Hai phiên Admin thử mở cùng đơn đã thanh toán và được duyệt hủy. Mã toàn khoảng trắng không tạo sự kiện khi gửi trực tiếp và không gửi từ giao diện. Khi nhập mã hợp lệ, hệ thống bỏ khoảng trắng ở hai đầu, giữ khoảng trắng ở giữa và đưa đơn ra khỏi danh sách cần hoàn. Cửa sổ cũ gửi mã khác nhận cảnh báo. Nhật ký vẫn giữ duy nhất mã đầu tiên, đơn và kho không đổi.

Năm nhóm statement, payments, cancel4, limits và delivery đạt 35 lượt trên SQLite cô lập. Dùng mã giả, không chuyển tiền thật. Trước sửa D:\coffee-qa\live\suite-4909ea828e2c465daf8be6f672594149. Sau sửa D:\coffee-qa\live\suite-12e6993219aa441ca7861dcb4ad0e040.

## Xác nhận tiền khi yêu cầu hủy còn chờ duyệt

Trước sửa, Admin có thể gửi lệnh Đã nhận tiền khi vẫn đánh dấu chưa nhận tiền. Nay giao diện giữ hộp thoại mở, đưa tiêu điểm về ô xác nhận và hướng dẫn kiểm tra lại sao kê. Máy chủ cũng từ chối yêu cầu xác nhận tiền có đánh dấu chưa nhận tiền. Bài thử đối chiếu bản ghi đơn, nhật ký quyết định và tồn kho.

Sau khi bỏ chọn và xác nhận đã nhận đủ, yêu cầu hủy vẫn còn. Duyệt hủy hiển thị nhắc hoàn tiền, giữ mốc xác nhận thanh toán và hoàn một phần vào kho. Gửi lại quyết định không thay đổi đơn, tồn kho hoặc số sự kiện Admin. Không thực hiện chuyển tiền thật.

Năm nhóm statement, cancel4, payments, delivery và limits đạt 34 lượt trên SQLite cô lập. Trước sửa D:\coffee-qa\live\suite-6ea1ca9a456445098cddc7c84b6d8cde. Sau sửa D:\coffee-qa\live\suite-1e472939acaf4974bb4bebe15d5595f4.

## Duyệt hủy đơn chuyển khoản thủ công chưa xác nhận tiền

Trước sửa, bấm Duyệt hủy khi chưa xác nhận kiểm tra sao kê gửi yêu cầu rồi đóng hộp thoại. Máy chủ chặn đúng nhưng người duyệt phải tìm lại đơn. Giờ trang giữ hộp thoại mở, chuyển tiêu điểm đến ô xác nhận và hướng dẫn xử lý cả khi chưa nhận tiền lẫn khi đã nhận đủ.

Trong Chrome, khi ô chưa được đánh dấu, bấm Duyệt hủy không gửi yêu cầu. Bài thử cũng gửi trực tiếp yêu cầu thiếu xác nhận và kiểm tra máy chủ giữ nguyên đơn, kho và nhật ký quyết định. Đánh dấu sau khi kiểm tra rồi duyệt sẽ hoàn một phần. Với đơn khác, từ chối hủy vẫn thực hiện được khi chưa đánh dấu và giữ nguyên kho. Mỗi đơn ghi đúng một quyết định. Không có chuyển tiền thật.

Năm nhóm statement, cancel4, payments, delivery và limits đạt 33 lượt trên SQLite cô lập. Bài thử statement chạy trên máy chủ riêng sau một lần chờ báo phí quá hạn khi ghép với cancel4. Trước sửa D:\coffee-qa\live\suite-62e4c35beac449a7969a4187d0fca2c7. Sau sửa D:\coffee-qa\live\suite-e1d0aa8ad7a74792b712dd12f38d86ed.

## Cảnh báo khi duyệt hủy trên màn hình cũ

Khi quyết định thứ hai không được áp dụng, trang từng yêu cầu kiểm tra sao kê ngay cả với đơn trả tiền mặt. Thông báo mới cho biết quyết định vừa gửi không có hiệu lực và nhắc kiểm tra lại đơn cùng trạng thái thanh toán. Giữ nguyên quy trình đối chiếu sao kê cho đơn chuyển khoản thủ công và quy tắc hoàn kho.

Trong hai phiên Chrome cùng tài khoản Admin, đã kiểm tra nội dung cảnh báo hiển thị ở cả hai thứ tự duyệt và từ chối. Mỗi đơn vẫn chỉ ghi một quyết định. Bốn nhóm cancel4, payments, delivery và limits đạt 32 lượt trên SQLite cô lập. Ca 38 vẫn cần hai danh tính quản trị chính thức để xác minh đầy đủ.

Nhật ký trước sửa D:\coffee-qa\live\suite-a35ffce11111492d871bc473e129c650. Sau sửa D:\coffee-qa\live\suite-3bf77c0edba84cd7bb814ece81dad042.

## Ca 38 khi hai cửa sổ cùng mở yêu cầu hủy

Hai phiên Chrome đăng nhập cùng tài khoản Admin thử, mở chi tiết cùng một đơn COD và đối chiếu mã yêu cầu hủy. Phiên đầu bấm Duyệt hủy, phiên sau bấm Từ chối hủy trên màn hình cũ. Lặp lại với một đơn khác theo thứ tự ngược lại. Cả hai lần, phiên đầu thấy thông báo thành công, phiên sau thấy cảnh báo thay đổi. Sau chuyển trang, đơn không còn nút duyệt yêu cầu cũ.

SQLite ghi đúng một quyết định mỗi đơn. Duyệt hủy hoàn một phần vào kho, từ chối giữ nguyên kho. Thao tác ở cửa sổ cũ không thay đổi bản ghi đơn, lịch sử quyết định hoặc số lượng tồn. Tám lượt cancel4 đạt trên bản thử thông thường. Nhật ký D:\coffee-qa\live\suite-8c611982eee24770a26fed16ae843428. Ca 38 vẫn ở mức một phần vì hai phiên dùng cùng danh tính. Bài thử hai danh tính ở review38 dùng bản sao riêng.

## Tải lại trang sau khi sửa số người nhận

Khách nhập số điện thoại quá ngắn, gửi đơn, sửa số rồi nhấn F5. Chrome khôi phục số mới nhưng vẫn hiện lỗi của số cũ. Trang đã kiểm tra lỗi trước khi khôi phục bản nháp. Đã chuyển bước đồng bộ thông báo và chọn ô cần sửa sang sau khi các tập lệnh khôi phục biểu mẫu chạy xong.

Trên Chrome rộng 360 px, sau khi tải lại, số mới và ghi chú vẫn còn, cảnh báo cũ biến mất. Nhập lại đúng số từng bị từ chối sẽ hiện lại cảnh báo. Tổng tiền không đổi, kho và số đơn giữ nguyên đến lúc xác nhận. Gửi số mới tạo đúng một đơn và trừ một phần.

Bảy nhóm kiểm tra đạt 41 lượt trên SQLite cô lập. Trước sửa D:\coffee-qa\live\suite-d4cdf92e6ce747e1a5243967fb927fcc. Sau sửa D:\coffee-qa\live\suite-e1001b4694674c1fa502115bd486738d. Vòng đầy đủ dưới đây chạy trước lần sửa này.

## Kết quả chạy toàn bộ bài kiểm thử sau khi sửa thông tin người nhận

Vòng Release đạt 237 lượt, gồm 50 kiểm tra C#, 12 kiểm tra mô hình, 29 kiểm tra JavaScript, 145 lượt tích hợp trên bản thử thường và một lượt duyệt hủy trên bản thử có thêm Admin giả lập. Năm bài kiểm tra bộ đọc nhật ký đạt riêng. Các số này tính theo lượt chạy trong vòng mới nhất. Bảng 63 tình huống ở docs/TEST-RESULTS.md ghi nhận 61 tình huống đạt trong môi trường thử và hai tình huống mới xác minh một phần.

Các nhóm kiểm thử bao gồm giỏ hàng, tài khoản, địa chỉ, báo phí, áp dụng ưu đãi, tính điểm, hủy đơn, thanh toán, hỗ trợ giao hàng và nhắn tin. Riêng lỗi số người nhận, đã kiểm tra cả việc nhập lại số đã bị từ chối, sửa số và gửi đơn. Khi kiểm tra đăng ký trùng, bộ chạy ghi nhận lỗi trùng tên dự kiến trong nhật ký máy chủ.

Chưa xác minh hoạt động trên SQL Server cô lập. Ca 38 dùng Admin thứ hai trong bản thử riêng. Ca 55 mô phỏng thu nhỏ vùng hiển thị và chạm. Cần thiết bị vật lý để đối chiếu bàn phím hệ điều hành. Chưa có kết quả thử với trình đọc màn hình. Dữ liệu và dịch vụ thử được cô lập, không phát sinh giao dịch thật.

Nhật ký tổng hợp ở D:\coffee-qa\live\release-audit-c5934cd1a0b94f58b70759ffc7a13727. Bản thường ở D:\coffee-qa\live\suite-d4552f7c2a9e4ca9ad5ce456522599cd. Bản có thêm Admin thử ở D:\coffee-qa\live\suite-b042dbd4953c424cafe5d7a802e0c884.

## Thông báo lỗi khi sửa số điện thoại

Sau khi máy chủ từ chối số bốn chữ số, ô điện thoại từng giữ trạng thái lỗi dù khách đã thay bằng số mới. Trang giờ ẩn thông báo cũ, bỏ viền lỗi và bỏ aria-invalid khi nội dung khác với số máy chủ đã từ chối. Nhập lại số cũ sẽ hiện đúng thông báo trước đó. Máy chủ vẫn kiểm tra số mới khi đặt hàng.

Trong Chrome rộng 360 px, khách nhập số khác, quay lại số sai rồi sửa lần nữa. Tổng tiền giữ nguyên, chưa có đơn hoặc thay đổi kho trước khi gửi. Khi gửi số hợp lệ, hệ thống tạo một đơn đúng số điện thoại, ghi chú và tổng tiền, giảm một phần tồn kho.

Vòng tập trung đạt 41 lượt trong bảy nhóm. Trước sửa D:\coffee-qa\live\suite-233c8294174f431583019d95c14e7f59. Sau sửa D:\coffee-qa\live\suite-f137ed7427fb4ba9a4f15870b08f74f5. Dùng SQLite cô lập, dữ liệu giả và trình duyệt máy tính. Chưa thử trình đọc màn hình hoặc bàn phím điện thoại vật lý.

## Sửa số người nhận sau khi đặt hàng bị từ chối

Nhập số điện thoại bốn chữ số trong phiên khách trên Chrome rộng 360 px. Trước sửa, trang đặt tiêu điểm vào ô điện thoại nhưng thiếu aria-invalid. Mã xử lý tiêu điểm cũng gán tabindex âm cho ô nhập lỗi. Đã bổ sung trạng thái lỗi từ kết quả kiểm tra của máy chủ và chỉ gán tabindex âm cho phần tổng hợp lỗi.

Sau sửa, ô điện thoại có aria-invalid và liên kết với thông báo. Bấm Tab rồi Shift+Tab quay lại đúng ô. Trang giữ tên, địa chỉ, số đã nhập, ghi chú và tổng tiền. Khi số sai, không có đơn mới và kho không đổi. Sau khi sửa số, một đơn được lưu đúng số mới, ghi chú và tổng tiền, kho giảm một phần.

Vòng tập trung đạt 36 lượt thuộc accountflows, ux3, extra, roles và checkoutreview. Trước sửa D:\coffee-qa\live\suite-752cad96c9384ae59fc30ce8a398201f. Sau sửa D:\coffee-qa\live\suite-c7a7cc69bdf54d50b8b9cfccb7aa4747. Dùng SQLite cô lập và dữ liệu giả. Đã kiểm tra thuộc tính HTML và thao tác bàn phím trong trình duyệt, chưa thử trình đọc màn hình hoặc điện thoại vật lý.

## Số điện thoại khi đặt hộ

Ở bước giao hàng, thành viên thấy lời nhắc ngay dưới ô điện thoại rằng có thể nhập số của người nhận mà vẫn giữ nguyên số đăng ký. Ô điện thoại liên kết với lời nhắc và vùng báo lỗi qua aria-describedby. Tên và số điện thoại dùng autocomplete dành cho địa chỉ giao hàng. Trình duyệt vẫn quyết định có tự điền hay không.

Trên Chrome ở chiều rộng 360 px, ca đặt lại đơn cho người thứ ba kiểm tra lời nhắc hiện trong hộp thoại, nằm trong chiều ngang màn hình và các liên kết mô tả trỏ đúng từng phần tử. Sau khi đặt, số đăng ký vẫn giữ nguyên và đơn mới lưu đúng số vừa nhập.

Vòng kiểm tra tập trung đạt 29 lượt gồm accountflows, ux3, extra, roles và native. Nhật ký D:\coffee-qa\live\suite-c32a5637e5464192bd032ccae1763a07. Môi trường SQLite cô lập, dữ liệu giả. Chưa thử tự điền từ danh bạ, trình đọc màn hình hoặc bàn phím trên điện thoại vật lý.

## Đặt lại món đã hủy cho người nhận thứ ba

Trong Chrome ở chiều rộng 360 px, thành viên đặt hai đơn cho hai người có ghi chú giao hàng riêng. Sau khi hủy đơn đầu và gửi lại yêu cầu hủy, lịch sử chỉ hiện bốn chữ số cuối của người nhận đơn hủy. Bấm Đặt lại đơn này đưa một phần vào giỏ và chưa trừ kho. Bấm Tiếp tục đặt hàng mở biểu mẫu với số đăng ký mặc định. Tên, địa chỉ và ghi chú đơn đều trống. Nút đặt bị khóa trước khi có địa chỉ.

Sau khi nhập thông tin người thứ ba, hệ thống tạo một đơn mới đúng tài khoản, tên, số điện thoại và tổng tiền hiển thị. Kho giảm một phần, hai đơn trước giữ trạng thái và số liên hệ riêng. Bài thử kiểm tra ghi chú giao hàng cấp đơn. Ghi chú từng món được kiểm tra riêng trong limits.

Vòng này chạy lại 4 ca accountflows và 9 ca limits trên SQLite cô lập. Không cộng thêm ca vào tổng của vòng đầy đủ trước. Nhật ký ở D:\coffee-qa\live\suite-6d2a9f53474e4ea9aa4c39d176f76056.

## Hủy một trong hai đơn đặt hộ

Trên cùng tài khoản, sau khi đặt hai đơn cho hai người khác nhau, bài thử gửi yêu cầu hủy đơn đầu qua phiên trình duyệt. Khi mở lại lịch sử, số điện thoại của đơn hủy được che và vẫn khớp hai số cuối. Số đầy đủ của người nhận đơn hủy không xuất hiện trong HTML của hai thẻ đơn. Đơn đang chờ vẫn hiện đúng số liên hệ của người thứ hai. Bài thử kiểm tra lại sau khi tải lại trang và gửi lại yêu cầu hủy. Cả hai đơn vẫn lưu số gốc trong SQLite và số đăng ký không đổi. Chỉ hoàn kho một phần.

Bổ sung bước kiểm tra trong ca hai người nhận của accountflows. Vòng đầy đủ đạt 236 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 144 tích hợp thường và một lượt duyệt giả lập. Năm bài đọc nhật ký đạt riêng. Kết quả D:\coffee-qa\live\privacy-verified-c4121d2db0dc478fb17719a23fca5579. Bản thường D:\coffee-qa\live\suite-a5d481fecb974caa8da991c98ff3fa18. Bản giả lập D:\coffee-qa\live\suite-3ef4094df7474bcda4ac2e8b206ef526. Dùng SQLite và dịch vụ mô phỏng. Chưa xác minh SQL Server, hai Admin độc lập trên bản chính hay bàn phím điện thoại vật lý.

## Đối chiếu người nhận trên từng thẻ đơn

Đã siết bài thử hai đơn đặt hộ trong accountflows. Trước mỗi lần nhập, trang thanh toán phải để trống tên và dùng số mặc định của tài khoản, kể cả sau khi vừa giao cho người khác. Khi tải lại lịch sử, bộ thử tìm từng thẻ bằng mã đơn và kiểm tra đúng nội dung hai trường Người nhận và Số điện thoại trong HTML của đơn đang chờ. Nội dung trống, hoán đổi hoặc lấy số đăng ký thay số nhận hàng đều làm bài thử thất bại. Kiểm tra này không yêu cầu hiển thị số đầy đủ của đơn đã kết thúc.

Vòng đầy đủ đạt 236 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 144 tích hợp thường và một lượt duyệt giả lập. Năm bài đọc nhật ký đạt riêng. Đây là kiểm tra sâu hơn trong một ca đã có. Kết quả D:\coffee-qa\live\recipient-verified-d04e21e6be33499890d89d6edaeaa87e. Bản thường D:\coffee-qa\live\suite-c8e26b629cdb4d939dc3033563f86d1b. Bản giả lập D:\coffee-qa\live\suite-3e594ddd27c14ae1a6ca5c7ba4b60a28. Dữ liệu SQLite và dịch vụ mô phỏng. Chưa xác minh SQL Server, hai Admin độc lập trên bản chính hay bàn phím điện thoại vật lý.

## Hai đơn đặt hộ trên cùng tài khoản

Trên Chrome ở chiều rộng 360 px, một thành viên nhập hai tên và hai số điện thoại nhận hàng khác nhau qua hai lần đặt. Hai đơn có mã riêng, cùng chủ tài khoản và giữ đúng tên, số người nhận trong cơ sở dữ liệu sau khi mở lại lịch sử. Mỗi thẻ đơn không hiển thị tên hoặc số đầy đủ của người nhận còn lại hay số đầy đủ đã đăng ký. Số đăng ký vẫn giữ nguyên. Mỗi lần đặt tạo một đơn và trừ một phần.

Bài accountflows bổ sung cho ca 18. Hồ sơ thành viên hiển thị số đã che. Thay đổi số đăng ký sau khi đặt vẫn được mô phỏng trực tiếp trong SQLite ở nhóm limits.

Vòng đầy đủ đạt 236 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 144 tích hợp thường và một lượt duyệt giả lập. Năm bài đọc nhật ký đạt riêng. Kết quả D:\coffee-qa\live\contacts-checked-fb3d0415b10b4604b5246fdecff05978. Bản thường D:\coffee-qa\live\suite-e30600a5a2dc40b9a6425edf1fc60cdf. Bản giả lập D:\coffee-qa\live\suite-1bd862c489c34d55af077d201bae02d8. Dữ liệu SQLite và dịch vụ mô phỏng. Chưa xác minh SQL Server, hai Admin độc lập trên bản chính hay bàn phím điện thoại vật lý.

## Áp dụng mã lúc hóa đơn tự cập nhật

Khi khách đang kiểm tra giỏ đã thay đổi, một yêu cầu tính lại giá do cấu hình quán thay đổi từng khiến trang bỏ qua nút Áp dụng. Đã tái hiện bằng cách giữ yêu cầu tự động và chặn các lần hỏi trạng thái quán tiếp theo. Trước sửa, mã mới không được gửi. Trang hiện theo dõi cả yêu cầu tự động và yêu cầu do người dùng bấm, chỉ gửi tiếp mã đã xác nhận nếu thông tin tính tiền vẫn khớp.

Ca voucherrace ở chiều rộng 360 px giữ lượt tự cập nhật, nhập SALE và ghi chú rồi bấm hai lần. Sau khi thả phản hồi cũ, tổng cộng có hai yêu cầu tính giá. Cả hai đều bỏ tên, số điện thoại và ghi chú. Giao diện giữ ghi chú, số tiền sau giảm và cảnh báo từ một lên hai phần. Chưa phát sinh đơn hoặc trừ kho khi xác nhận đã kiểm tra. Đặt xong có đúng một đơn khớp tổng và giảm hai phần tồn kho.

Vòng đầy đủ đạt 235 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 143 tích hợp thường và một lượt duyệt giả lập. Năm bài kiểm tra nhật ký đạt riêng. Trước và sau sửa D:\coffee-qa\live\voucher-background-9a80bc658a314082b4703ec5c0b44a4c. Vòng đầy đủ D:\coffee-qa\live\background-checked-3ddc0dd6396e4413b5c213f6896f5c79. Bản thường D:\coffee-qa\live\suite-313881921a5f4b6393a06936e4f6a005. Bản giả lập D:\coffee-qa\live\suite-5c78346190b04ebd99990d50554c34c6. Dùng SQLite và dịch vụ mô phỏng. Chưa kiểm chứng SQL Server, hai Admin độc lập trên ứng dụng chính hay bàn phím điện thoại vật lý.

## Bấm áp dụng mã mới khi phản hồi mã cũ chưa về

Vòng đầy đủ đạt 234 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 142 tích hợp thường và một lượt duyệt giả lập. Năm bài kiểm tra nhật ký đạt riêng. Không cộng dồn các vòng.

Trong lúc xem lại giỏ hàng, nếu khách đổi mã rồi bấm áp dụng khi yêu cầu đầu tiên còn chờ, lần bấm mới từng bị bỏ qua. Khi chặn lượt hỏi trạng thái quán và không phát sự kiện kết nối lại, chỉ có một yêu cầu và khách không thể xác nhận đã kiểm tra hóa đơn. Trang giờ ghi nhận lần bấm mới nhất. Khi nhận phản hồi đã cũ, trang gửi lại một lần nếu địa chỉ, mã và tài khoản tích điểm vẫn khớp với lúc bấm.

Ở chiều rộng 360 px, nhóm voucherrace giữ yêu cầu mã sai rồi đổi sang SALE và bấm hai lần. Trước khi thả yêu cầu chỉ có một lượt gửi. Sau đó có đúng hai lượt tổng cộng, không cần hỏi trạng thái quán hay sự kiện online. Hóa đơn giữ ghi chú, áp dụng đúng tiền giảm và nhắc kiểm tra thay đổi từ một lên hai phần. Thao tác đặt cuối cùng tạo một đơn khớp tổng và trừ hai phần. Ca riêng kiểm tra sửa mã rồi kết nối lại mà chưa bấm lần nữa.

Trước và sau sửa D:\coffee-qa\live\voucher-queue-7b90a66f97f544ef94d55bc3064aa026. Vòng đầy đủ D:\coffee-qa\live\voucher-queued-290558f294344bd681635962c9f0858d. Bản thường D:\coffee-qa\live\suite-e908b2ed126447cd93c8227c36fab86f. Bản giả lập D:\coffee-qa\live\suite-526a594b671448069dfcf705704b15fb. Dùng SQLite và dịch vụ mô phỏng. Chưa kiểm chứng SQL Server, hai Admin độc lập trên ứng dụng chính hay bàn phím điện thoại vật lý.

## Đổi mã khi mạng chậm và xóa mã sau khi nhập sai

Vòng đầy đủ đạt 233 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 141 tích hợp thường và một lượt với người duyệt giả lập. Năm bài riêng cho trình đọc nhật ký đều đạt. Không cộng dồn giữa các vòng.

Nhóm voucherreview có năm ca. Hai ca bổ sung chạy ở chiều rộng 360 px khi tab khác tăng số lượng từ một lên hai. Ca đầu áp dụng SALE, nhập mã sai rồi xóa để kiểm tra tổng trở về giá chưa giảm. Ca sau giữ yêu cầu kiểm tra mã sai, đổi thành SALE và sửa ghi chú trước khi thả yêu cầu. Bấm áp dụng lần nữa trong lúc chờ không gửi trùng. Sau sự kiện online mô phỏng, trang giữ ghi chú và mã mới, bỏ qua lỗi mã cũ, tính lại tổng sau giảm và vẫn yêu cầu kiểm tra số lượng. Mỗi ca chỉ tạo một đơn khi xác nhận đặt, khớp tổng và trừ đúng hai phần. Đây là mô phỏng độ trễ và sự kiện trình duyệt, chưa ngắt kết nối mạng vật lý.

Thư mục kiểm tra D:\coffee-qa\live\voucher-regression-c8d6d2d529c442aca7bff70a48b7f503. Bản thường D:\coffee-qa\live\suite-4a6bc2885c714794b39c72817c142df5. Bản giả lập D:\coffee-qa\live\suite-c83950a54067484d9521e0f4c2116e79. Dùng SQLite và dịch vụ mô phỏng. Chưa kiểm chứng SQL Server, hai Admin độc lập trên ứng dụng chính hay bàn phím điện thoại vật lý.

## Tách bản thử có người duyệt thứ hai

Lệnh mặc định tests/live/run.ps1 trước đây biên dịch chung bản có thay đổi đăng nhập nếu danh sách chứa review38. Cờ cho phép người duyệt phụ chỉ bật trong tiến trình review38. Những vòng đã chủ động tách hai lần chạy vẫn giữ giá trị. Từ vòng này, lệnh mặc định và danh sách chọn lẫn hai nhóm đều tự tạo hai bản Release độc lập. Trước khi chạy, bộ thử so sánh mã băm AccountController.cs với mã gốc và kiểm tra dấu hiệu tài khoản giả lập. Nếu kiểm tra sai, nhóm đó dừng trước khi mở máy chủ.

Lệnh mặc định chạy đầy đủ 20 nhóm thường trên bản có AccountController.cs giống mã gốc và chỉ review38 trên bản có tài khoản thử phụ. Đã đối chiếu danh sách nhật ký máy chủ với 21 nhóm. Vòng đầy đủ đạt 231 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 139 tích hợp thường và một lượt duyệt giả lập. Năm bài kiểm tra trình đọc nhật ký đạt riêng. Không cộng dồn các vòng.

Thư mục kiểm tra D:\coffee-qa\live\review-isolation-d4445c786bbd479db646d7ba4cd71847. Bản thường D:\coffee-qa\live\suite-6c2afa8418714331833f752db2e076cc. Bản giả lập D:\coffee-qa\live\suite-7b82dc1ed287475385f61a14efc9344a. Dữ liệu SQLite, dịch vụ mô phỏng. Chưa xác minh SQL Server, hai tài khoản quản trị độc lập trên ứng dụng chính hay bàn phím điện thoại vật lý.

## Kiểm tra khóa SQLite và nhật ký máy chủ

Vòng đầy đủ đạt 231 lượt, gồm 50 C#, 12 mô hình, 29 JavaScript, 139 tích hợp thường và một ca duyệt giả lập. Năm bài kiểm tra bộ đọc nhật ký được thống kê riêng. Chưa xác minh SQL Server, hai Admin độc lập trên bản chính hoặc bàn phím điện thoại vật lý.

Lượt trước tại D:\coffee-qa\live\suite-e53352ae456b401997b85b878a610139 ghi nhận SQLite Error 5 khi SaveQuantity lưu giỏ, HTTP 500 và sai số lượng ở ca kế tiếp dùng chung giỏ. Bộ thử giờ kiểm tra chế độ WAL, bật nếu thiếu. Ca xóa từ tab cũ giữ giao dịch đọc trên kết nối thử trong lúc tab còn lại đổi số lượng, kiểm tra phản hồi và kết quả sau khi xóa bằng phiên bản cũ. Bốn lần chạy nhóm cart3 và vòng đầy đủ đều đạt. Chưa xác định kết nối đã giữ khóa trong lần lỗi ban đầu. WAL cho phép đọc trong lúc ghi, vẫn có thể xảy ra tranh chấp giữa các thao tác ghi. Thay đổi này chỉ áp dụng cho bộ thử.

Sau mỗi nhóm, run.ps1 kiểm tra kết quả và nhật ký. QA NOTE ghi nhận các mẫu giới hạn sau khi ca liên quan đạt. QA ERROR đánh trượt nhóm. Giữ nguyên nhật ký gốc. Việc ghép dựa trên nhóm và nội dung sự kiện, chưa truy vết theo mã từng yêu cầu.

- cart3 khởi động lại máy chủ với khóa tạm thời. Ca 59 đối chiếu mã đơn, số đơn và tồn kho sau khi khởi động lại. Nhóm continuity dùng khóa lưu riêng và không được phép có ngoại lệ token chống giả mạo tương tự.
- accountflows đăng ký cùng tên khác chữ hoa và chữ thường. Chỉ mục duy nhất có thể từ chối một lần ghi. Kiểm tra phản hồi, thông báo và đúng một tài khoản. Lỗi ràng buộc khác làm lượt chạy thất bại.
- review38 dùng người duyệt phụ trên bản thử. ChatGuard kiểm tra phiên theo Admin chính nên có thể từ chối đọc chat. Việc duyệt đơn thành công không chứng minh người duyệt phụ sử dụng được chat.

Kết quả D:\coffee-qa\live\cart-lock-e08cce5788bc48be9e2a4a3b7e2b5dc5. Bản thường D:\coffee-qa\live\suite-a22797ff072641198fb7a114f995b460. Bản giả lập D:\coffee-qa\live\suite-11ceb8c7017d4a4598a7c60fd474c346. SQLite và dịch vụ mô phỏng.

## Đổi mã giảm giá khi kiểm tra giỏ và nhập lại địa chỉ

Vòng này đạt 231 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 139 tích hợp trên bản thử thông thường và 1 lượt với người duyệt giả lập. Các vòng có lặp lại nghiệp vụ. Dùng SQLite và dịch vụ mô phỏng, chưa xác minh SQL Server, hai Admin độc lập trên bản chính hay bàn phím điện thoại vật lý.

Nhóm voucherreview thử khách vãng lai, thành viên và Admin đặt hộ. Tab khác tăng một lên hai phần. Khách nhập lại địa chỉ, sửa mã khi phản hồi phí giao còn bị giữ. Trước sửa, nút xác nhận đã kiểm tra mở khi chưa áp dụng mã. Sau sửa, mã sai hiện lỗi, mã SALE hợp lệ cập nhật đúng tiền giảm, cảnh báo số lượng vẫn còn đến khi người dùng xác nhận. Trong lúc tính lại, tên người nhận, điện thoại và ghi chú không được gửi trong yêu cầu cập nhật giá. Trang giữ địa chỉ, điện thoại và ghi chú. Đối chiếu số đơn và tồn kho trước khi đặt, sau đó chỉ tạo một đơn, khớp tổng sau giảm và trừ hai phần.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\checkout-review-0d7dba1efe7e43388caed3d06a3ea195. Vòng đầy đủ ở D:\coffee-qa\live\suite-e06f00dfcbdf4a5d9cb51fcad3a3458f và D:\coffee-qa\live\suite-0f3a9fba48bf4a26bf80f1cc244648f3. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Kiểm tra giỏ trong lúc chờ phí giao

Vòng gần nhất đạt 228 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 136 tích hợp thường và 1 người duyệt giả lập. Không cộng dồn các vòng. Chưa xác minh SQL Server, hai Admin độc lập trên ứng dụng chính hoặc bàn phím điện thoại vật lý.

Nhóm reloadreview tái hiện tình huống tab thứ hai tăng từ một lên hai phần, khách nhập lại địa chỉ trong lúc đang kiểm tra hóa đơn. Trước khi sửa, khách có thể xác nhận đã kiểm tra khi phí và tổng mới còn đang tính. Sau sửa, khi cố tình giữ phản hồi tính phí ở màn hình 360 px, nút xác nhận đã kiểm tra bị khóa, thông báo vẫn còn, số đơn và tồn kho giữ nguyên. Khi nhận phí mới, khách có thể kiểm tra và xác nhận. Chỉ thao tác đặt cuối cùng tạo một đơn khớp tổng hiển thị và trừ hai phần tồn kho. Ca này kiểm tra thao tác khi đổi địa chỉ, không bao quát việc đồng thời đổi mã giảm giá.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\checkout-review-e691e490b3b14c858e153a62f79497b8. Vòng đầy đủ ở D:\coffee-qa\live\suite-b56aa64a8cb64ea3b5960677b328fc3b và D:\coffee-qa\live\suite-629c019fac354c1fb12869e2b501ee3f. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Tải lại khi đang chờ kiểm tra giỏ hàng

Vòng mới nhất đạt 227 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 135 tích hợp thông thường và 1 lượt người duyệt giả lập. Không cộng dồn giữa các vòng. Dùng SQLite và dịch vụ mô phỏng. SQL Server, hai Admin độc lập trên bản chính và bàn phím điện thoại vật lý chưa được xác minh.

Nhóm reloadreview thử khách, thành viên và Admin đặt hộ. Sau khi tab thứ hai tăng số lượng từ một lên ba, tải lại từng làm mất yêu cầu kiểm tra dù trang vẫn khôi phục ghi chú và địa chỉ. Đã lưu số lượng và tổng cũ cùng bản nháp trong phiên trang. Chỉ khôi phục khi đường dẫn, phiên bản giỏ, thời hạn 60 giây và dữ liệu bản nháp hợp lệ. Kiểm tra thông báo trước và sau F5, chưa phát sinh đơn hoặc giảm kho khi xác nhận đã xem. Sau khi đồng ý, tải lại không yêu cầu kiểm tra lần nữa. Xác nhận đặt tạo đúng một đơn, khớp tiền và trừ ba phần. Đây là nhắc nhở trong giao diện. Khi chặn lưu trữ phiên hoặc bản nháp hết hạn, tải lại sẽ bắt đầu một trang thanh toán mới.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\checkout-review-f9c502f74dc0416cb3568bb28011b439. Vòng đầy đủ ở D:\coffee-qa\live\suite-3863cd5fbf9e40f0a3da00e7eed80823 và D:\coffee-qa\live\suite-0752a167d5a54b698f819486579c49ba. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Kiểm tra thay đổi ưu đãi khi sắp đặt đơn

Vòng này đạt 224 lượt gồm 50 kiểm tra C#, 12 mô hình, 29 JavaScript, 132 tích hợp trên bản thử thường và 1 lượt người duyệt giả lập. Mỗi vòng có thể lặp lại cùng nghiệp vụ. Cơ sở dữ liệu thử SQLite, dịch vụ giao hàng và thanh toán mô phỏng. Chưa xác minh SQL Server, hai Admin độc lập trên bản chính hoặc bàn phím điện thoại vật lý.

Trước khi sửa, với cùng mã giỏ, việc quán đổi SALE từ 10% xuống 5% tự cập nhật tổng tiền nhưng không yêu cầu khách kiểm tra lại. Đã thử khách vãng lai ở 320 px và thành viên ở 1280 px. Cả hai đều thấy tổng cũ và mới, không thể đặt cho đến khi kiểm tra. Sau khi đồng ý, một lượt đổi phiên bản cài đặt không đổi giá không bắt khách xác nhận lần nữa. Đối chiếu một đơn đúng tổng mới, tồn kho giảm đúng một. Các ca nằm trong checkoutreview. Cơ chế này dành cho việc tự cập nhật theo trạng thái quán. Thao tác nhập lại địa chỉ của khách vẫn tự tính phí như trước.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\checkout-review-9ccc05d628f542b2a8a942892eab306f. Vòng đầy đủ ở D:\coffee-qa\live\suite-fa87543a870d4cb597160bb06df21408 và D:\coffee-qa\live\suite-78ea3e93638a4e08b037a61f94edc2d0. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Đồng bộ tin chưa đọc sau khi kết nối lại

Vòng mới nhất đạt 222 lượt gồm 50 kiểm tra C#, 12 kiểm tra mô hình, 29 kiểm tra JavaScript, 130 lượt tích hợp thường và 1 lượt người duyệt giả lập. Không cộng dồn các vòng. Ca 38 và 55 vẫn cần kiểm tra thực tế, SQL Server chưa xác minh.

Thử ngắt kết nối SignalR trong cùng trang. Khi quán gửi hai phản hồi lúc thành viên bị mất kết nối, số chưa đọc sau kết nối lại là hai, vẫn là hai sau lần nối tiếp theo và về không khi mở. Kiểm tra Admin nhận hai tin từ hai khách trong thời gian ngắt kết nối, mở đúng tin mới nhất rồi chuyển qua khách còn lại. Hệ thống chỉ lấy mã tin và mã hội thoại theo quyền người nhận, mỗi lần tối đa 100 dòng. Bộ đếm theo phiên trang. Tải lại trang tạo mốc mới, không lưu trạng thái đã đọc giữa nhiều thiết bị.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\chat-review-1ca3f74ec5ec4168a656f7c506f58ebb. Vòng đầy đủ ở D:\coffee-qa\live\suite-8daedec0583e46c09e73682010b20756 và D:\coffee-qa\live\suite-aaf22d64f9414c3eb1dbfa75a872aafb. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Kiểm tra lại khi xóa một phần lịch sử

Vòng gần nhất đạt 220 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 128 tích hợp trên bản thử thường và 1 lượt dùng người duyệt giả lập. Tổng mới đã bao gồm các ca trước. Không cộng dồn giữa các vòng. Các giới hạn của ca 38, ca 55 và SQL Server vẫn còn.

Nhóm conversations dùng các phiên Chrome riêng. Khách chưa đăng nhập không có khung chat riêng. Hai thành viên gửi tin, Admin chuyển người nhận mà vẫn giữ đúng nháp và phản hồi tới đúng khách. Sau khi ngắt mạng, khách vẫn có nháp, nhận được tin mới trong lịch sử và không thấy tin đã xóa. Phím Delete hiện nút xóa cho Admin, Escape trả tiêu điểm về tin nhắn. Thao tác xóa vẫn cần xác nhận.

Đã tái hiện bộ đếm chưa đọc bị sót khi tab khác xóa tin cuối cùng trong lúc mất kết nối. Sau khi tải lại danh sách khách, trang loại số chưa đọc của cuộc trò chuyện không còn trong danh sách. Đã tái hiện bộ đếm vẫn báo hai tin khi một tin trong số đó đã bị xóa lúc mất kết nối. Sau khi sửa, bộ đếm còn một và trở về không khi mở đúng hội thoại. Chỉ đối chiếu ID của tin đến đã đánh dấu trên thiết bị, tối đa 100 mỗi lần, giới hạn theo quyền của người dùng. Chưa tính tin chưa đọc mới phát sinh hoàn toàn trong khoảng mất kết nối. ChatGuard chỉ xử lý ngoại lệ hủy ở các thao tác đọc khi kết nối đã ngắt.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\chat-review-fc389ccd3c1a4af6bce606394d131c19. Vòng đầy đủ ở D:\coffee-qa\live\suite-9763359968724cd981090104049cde2e và D:\coffee-qa\live\suite-bddc01b3a047401eb38a6ee996c178a9. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Trò chuyện và kiểm thử lại sau sửa

Vòng gần nhất đạt 219 lượt gồm 50 C#, 12 mô hình, 29 JavaScript, 127 tích hợp trên bản thử thường và 1 lượt dùng người duyệt giả lập. Tổng mới đã bao gồm các ca trước. Không cộng dồn giữa các vòng. Các giới hạn của ca 38, ca 55 và SQL Server vẫn còn.

Nhóm conversations dùng các phiên Chrome riêng. Khách chưa đăng nhập không có khung chat riêng. Hai thành viên gửi tin, Admin chuyển người nhận mà vẫn giữ đúng nháp và phản hồi tới đúng khách. Sau khi ngắt mạng, khách vẫn có nháp, nhận được tin mới trong lịch sử và không thấy tin đã xóa. Phím Delete hiện nút xóa cho Admin, Escape trả tiêu điểm về tin nhắn. Thao tác xóa vẫn cần xác nhận.

Đã tái hiện bộ đếm chưa đọc bị sót khi tab khác xóa tin cuối cùng trong lúc mất kết nối. Sau khi tải lại danh sách khách, trang loại số chưa đọc của cuộc trò chuyện không còn trong danh sách. Chưa kiểm tra số chưa đọc khi xóa một phần trong cuộc trò chuyện vẫn còn tin khác. ChatGuard chỉ xử lý ngoại lệ hủy ở hai thao tác đọc khi kết nối đã ngắt.

Nhật ký trước và sau sửa tại D:\coffee-qa\live\chat-review-4efbe06fd53f4ad9bf48996a0e64372e. Vòng đầy đủ ở D:\coffee-qa\live\suite-bed2b94c5b504940b1309776783bad17 và D:\coffee-qa\live\suite-6e9e4ad6be5c4a00b6b79bb29c749265. Nhóm review38 dùng tài khoản thử phụ, không xác nhận được chat của Admin thứ hai trên ứng dụng chính.

## Kiểm thử lại thao tác xác nhận đơn và nhập địa chỉ

**214 lượt đạt** trên nhánh tu, nền 015ac0e cùng thay đổi cục bộ. Số liệu của vòng này thay thế các tổng cũ bên dưới. Build Release không có lỗi hay cảnh báo. Đã đối chiếu 297 tệp nguồn và kiểm thử trước và sau vòng chạy. Các lượt gồm 50 kiểm tra C#, 12 kiểm tra mô hình, 29 kiểm tra JavaScript, 122 lượt trong 17 nhóm thông thường và một lượt review38 dùng danh tính phụ chỉ ở bản sao thử. Các lớp kiểm tra có thể cùng kiểm tra một nghiệp vụ.

### Lỗi đã sửa và cách thử lại

1. Đang ghép chữ tiếng Việt ở địa chỉ, cấu hình quán thay đổi. Trước đây luồng làm mới hóa đơn tự gửi địa chỉ tạm tới Cart/Checkout. Bây giờ cả hai luồng tính phí và cập nhật hóa đơn đều đợi chốt chữ. Bản xem trước tự động bỏ tên, điện thoại và ghi chú khỏi dữ liệu gửi. Kiểm tra bằng Chrome ở cả khách, thành viên và Admin đặt hộ.
2. Khi tab khác tăng một phần lên ba phần và trang tự cập nhật, mã giỏ mới từng được chấp nhận âm thầm. Giờ khách thấy mức thay đổi, có thể mở hóa đơn, sửa giỏ hoặc xác nhận đã kiểm tra. Bấm xác nhận đã kiểm tra chưa tạo đơn. Đổi địa chỉ không tự bỏ bước kiểm tra. Sau thao tác đặt, đối chiếu đúng một đơn, giá khớp màn hình và tồn kho giảm ba phần. Khi giá đổi lúc quán tạm nghỉ, tiêu điểm vẫn ở ghi chú cho đến khi người dùng chủ động xem lại.
3. Kiểm tra thêm lỗi 429 giả lập với hướng dẫn chờ một giây và sửa địa chỉ khi phản hồi cũ còn trên đường về. Trình duyệt thử lại đúng một lần trong ca 429. Khi quay về sửa giỏ, số đơn và tồn kho vẫn giữ nguyên. Các ca mới ở tests/live/checkoutreview.cjs được chạy trong tiến trình riêng để tách hạn mức tính phí theo IP. Vòng đầu gộp nhóm bị quá thời gian ở lượt Admin, chưa xác định trực tiếp mã HTTP tại thời điểm đó. Không tăng hạn mức ứng dụng.

### Giới hạn và bằng chứng

Dùng Chrome, Kestrel, SQLite, dữ liệu và dịch vụ giao hàng, thanh toán giả. Có thao tác trực tiếp qua HTTP. Bảng 63 ca vẫn có 61 ca đạt theo phạm vi từng dòng và hai ca một phần. Chưa xác minh SQL Server, hai tài khoản Admin độc lập trên bản chính hay bàn phím điện thoại vật lý. Không dùng tổng lượt đạt để suy ra mọi thiết bị hoặc mọi tổ hợp nghiệp vụ đã được thử.

Nhật ký ở D:\coffee-qa\live\checkout-review-220ba3cbbc20414ba5c1cbf78c8854e8 với tiền tố second-. Bản thông thường ở D:\coffee-qa\live\suite-3566d7e612884ffa95832f0f2aa7d603. Bản có danh tính phụ ở D:\coffee-qa\live\suite-9f3f27283744425dab712360d34bd921. Cần đọc cả nhật ký máy chủ, gồm lỗi mã chống giả mạo sau khởi động lại, xung đột tên khi đăng ký đồng thời và ngoại lệ SignalR. Ca checkoutreview ghi nhận tác vụ SignalR bị hủy. Các kiểm tra đơn hàng không chứng minh mọi kết nối trò chuyện vẫn hoạt động.

## Kiểm tra hồi quy sau sửa bộ gõ và đối chiếu sơ đồ

Trên nhánh tu, chạy thành hai bản thử tách biệt để mã đăng nhập phụ không xuất hiện trong 16 nhóm thông thường. Kiểm tra lại hàm băm của 296 tệp nguồn và kiểm thử trước và sau khi chạy. Tệp online.js của cả hai bản thử khớp với mã gốc.

| Phạm vi | Lượt đạt | Bằng chứng |
|---|---:|---|
| Thành phần C# | 50 | checks.log |
| Mô hình đơn | 12 | model.log |
| JavaScript | 29 | unit.log |
| 16 nhóm trình duyệt và HTTP với AccountController.cs nguyên bản | 117 | original.log |
| Nhóm review38 dùng danh tính quản trị bổ sung riêng ở bản thử | 1 | synthetic.log |

**209 lượt kiểm tra đạt**. Có kiểm tra lặp cùng nghiệp vụ ở nhiều lớp. Bảng [63 tình huống](docs/TEST-RESULTS.md) vẫn gồm 61 đạt theo phạm vi ghi ở từng dòng và 2 một phần. Kết quả này thay thế số liệu hồi quy tổng hợp cũ. Bản thử dùng SQLite, địa chỉ và thông báo thanh toán giả. Chưa xác minh khóa giao dịch của SQL Server, hai tài khoản quản trị độc lập trên bản chính hoặc bàn phím điện thoại vật lý.

Nhật ký tổng hợp ở D:\coffee-qa\live\revenue-crosscheck-baf3c8dde62442b1ac4c77cd4fa597e6. Bản 16 nhóm ở D:\coffee-qa\live\suite-545762c854054cd8b4372b77100c02b9. Bản review38 ở D:\coffee-qa\live\suite-a1607aa5cd9a442aa226691523f45a48. Tệp summary.json ghi riêng số dòng lỗi máy chủ theo nhóm để đối chiếu với các tình huống cố ý tạo xung đột và phiên thử hết hạn. Kết quả đạt chỉ áp dụng cho các điều kiện đã kiểm tra.

### Đọc nhật ký máy chủ của vòng 209 lượt

Có bảy dòng ở mức lỗi, thuộc ba nhóm. Trong cart3, máy chủ không giải mã được mã chống giả mạo sau khi khởi động lại với khóa tạm. Trong accountflows, một xung đột tên tài khoản được ghi ở cả lớp câu lệnh và lớp cập nhật EF. Trong review38, SignalR báo phiên hết hiệu lực bốn lần ở bản thử có thêm danh tính phụ. Quyết định hủy và số lần hoàn kho đã được kiểm tra riêng. Không dùng lượt kiểm tra này để kết luận phiên trò chuyện của quản trị viên thứ hai hoạt động.

## Đợt bổ sung 21 tình huống tích hợp · nhánh tu

**206 lượt đạt trên cùng bản làm việc** gồm 50 C#, 12 mô hình, 29 JavaScript và 115 lượt qua 17 nhóm trình duyệt và HTTP. Trong [63 tình huống riêng biệt](docs/TEST-RESULTS.md), 61 đạt trong phạm vi thử và 2 kiểm tra một phần. Đây là số liệu lịch sử của vòng bổ sung 21 tình huống.

- **Người mua** — Khi giỏ có 49 dòng và đặt lại 3 dòng Bạc xỉu khác ghi chú, trang cũ chỉ báo tên món một lần. OrdersController.Reorder nay cộng số phần thiếu theo tên và cỡ món. Trang báo thêm 1 phần cỡ M, thiếu 2 phần cỡ M. Với giỏ 50 dòng, đối chiếu các trường biểu mẫu và ghi chú trước và sau. Giữ giới hạn 50 dòng và 99 phần mỗi dòng.
- **Kiểm tra nghiệp vụ** — limits kiểm tra 9 ca gồm trùng mã ngắn, đổi số hồ sơ trực tiếp trong SQLite, hoãn POST qua mốc 5 phút và hủy khi kho đầy. roles kiểm tra thêm hoàn điểm sau khi gửi lặp. boundaries kiểm tra 11 ca qua API, đơn đặt và giao diện báo cáo. Đồng hồ giả chỉ thay giờ đầu vào của TakingOrders trong bản sao. Kiểm tra giờ nhận đơn qua API và thao tác thêm món. Phí sát biên 2 km dùng tuyến giả. Giờ giao qua tháng được gán trong dữ liệu thử.
- **Khi chấm** — Nên yêu cầu giải thích vì sao phải phân biệt cỡ đã ngừng bán với cỡ bị giới hạn số lượng và đối chiếu đơn chờ duyệt với kho khi POST đến muộn. Ca 38 dùng danh tính thứ hai trong bản thử. Ca 55 chưa thử bàn phím điện thoại thực. Chưa chạy giao dịch SQL Server riêng trên D hoặc dùng dịch vụ thanh toán thật.
- Nhật ký thành phần và tổng hợp ở D:\coffee-qa\live\revenue-sizes-de7160e7aa7b4aeaad6f97eeb6306027. Build và 17 nhóm ở D:\coffee-qa\live\suite-73b6167d53e94475bd3f0f03955dbac0. Lần sửa đầu gộp các cỡ làm ca C# 03 thất bại, đã tách cỡ và chạy lại. Lệnh tổng hợp tìm nhầm chữ fail trong tên bài đạt, đã đối chiếu lại đầu dòng và tổng từng nhóm.

## Vòng 185 lượt trên cùng bản mã · nhánh tu

Mã nền 015ac0e cùng các sửa đổi cục bộ. Đã chạy lại 185 lượt trên cùng bản làm việc. Release của dự án gốc qua OrderChecks và bản thử đều biên dịch thành công. Số lượt gồm 50 C#, 12 mô hình, 29 JavaScript và 94 lượt trong 15 nhóm Chrome và HTTP ở tests/live. Không cộng lần chạy này vào 185 lượt của các vòng trước. Đối chiếu riêng [63 tình huống bàn giao](docs/TEST-RESULTS.md). Số lượt không đại diện cho số yêu cầu độc lập.

### Nhận xét khi dùng thử

Người đặt có thể đổi số lượng từ tab khác, kiểm tra giá mới trước khi xác nhận và giữ nội dung đang nhập nếu dịch vụ báo phí bị ngắt. Trên màn hình nhỏ mô phỏng, tổng tiền và nút đặt vẫn truy cập được khi ô địa chỉ có tiêu điểm. Cần kiểm tra thêm thao tác nhập tiếng Việt với bàn phím hệ điều hành trên điện thoại thật. Không thể dựa vào số đo khung nhìn để xác nhận bàn phím không che nút trên mọi thiết bị.

### Nhận xét khi chấm đồ án

Điểm thuyết phục nhất là có thể đối chiếu đơn, kho và nhật ký sau khi gửi lại cùng yêu cầu. Khi bảo vệ, nên trình diễn việc giỏ trở lại số lượng cũ nhưng có phiên bản mới, rồi đối chiếu khoản chuyển đến sau khi đã xác nhận thủ công. Với báo cáo, cần giải thích cách quy đổi ngày giao theo giờ Việt Nam, lý do tách số đơn khỏi số phần và giới hạn của phép đo bộ nhớ.

Hai giới hạn ảnh hưởng đến kết luận. Ca 38 chỉ chứng minh xử lý quyết định trái ngược trên bản thử có tài khoản bổ sung. Bản chính dùng một Admin. Ca 55 mới kiểm tra bằng khung nhìn mô phỏng. SQLite không thực thi các khóa đặc thù SQL Server. Chưa đủ căn cứ để xác nhận triển khai thật. Không thay quyền tài khoản hoặc cấu hình dịch vụ thật để phục vụ trình diễn.

### Bằng chứng

- D:\coffee-qa\live\revenue-audit-c3e9a93591994dcf821ea52d85b5f3db gồm source.log, checks.log, model.log, unit.log và live.log.
- D:\coffee-qa\live\suite-eb360c9308f145fbbd7dd2d3f303bed4 gồm build.log và các nhật ký riêng của 15 nhóm. Chạy tests/live/run.ps1 không lọc nhóm, với dữ liệu giả và bản sao điều chỉnh cho SQLite. Không dùng SMS hoặc giao dịch ngân hàng thật.
- Các mục tiếp theo lưu diễn biến từng vòng và có thể chứa số liệu cũ.

## Vòng rà soát doanh thu

**185 lượt đạt tích lũy** gồm 94 lượt trình duyệt và HTTP, 50 C#, 12 mô hình và 29 JavaScript. Có 17 ca bổ sung từ đầu đợt sửa lỗi. Các lượt chạy trên nhiều bản, có kiểm tra cùng nghiệp vụ ở nhiều kích thước. Bản Release gốc qua OrderChecks đạt 0 cảnh báo và 0 lỗi. Các mục bên dưới lưu kết quả từng vòng, số liệu cũ không cộng dồn lần nữa.

### Đối chiếu báo cáo và file Excel

- Chọn ngày 01/01/2024 giờ Việt Nam. Lúc 16:59:59 UTC ngày 31/12 thuộc kỳ trước, 17:00:00 UTC bắt đầu kỳ mới. Kiểm tra cả giây cuối cùng của ngày và giây đầu tiên ngày kế tiếp. Đơn hủy bị loại, đơn cũ thiếu DeliveredAtUtc dùng UpdatedAt giờ địa phương, đơn miễn phí được tính vào số đơn.
- Ba đơn giao thành công, bốn phần. Đơn tiền mặt 59.000đ gồm 54.000đ sau giảm và 5.000đ phí giao. Đơn chuyển khoản 30.000đ và đơn miễn phí 0đ. Dữ liệu cấp cho trang và ba trang tính Excel khớp với tổng 89.000đ, trong đó 84.000đ tiền món. Kiểm tra qua controller và đọc lại tệp bằng ClosedXML. Chưa kiểm tra trực quan định dạng Excel trên máy người dùng.
- Trước sửa, hệ thống dựng chi tiết cả hai kỳ. Nay cơ sở dữ liệu cộng số tiền và đếm đơn kỳ trước riêng với số phần để tránh nhân đôi doanh thu khi một đơn có nhiều dòng. Xuất Excel chỉ cần kỳ đang chọn. Đổi tại coffee/Controllers/AdminOrdersController.Revenue.cs và coffee/Models/Reports/RevenueReport.cs. Bổ sung tests/OrderChecks/Program.cs.
- Đo năm lần gọi sau khi làm nóng trên SQLite trong bộ nhớ. Kỳ trước có 2.001 đơn, 4.001 phần và 120.030.000đ. Thời gian cộng dồn từ 276 ms xuống 33 ms, tổng cấp phát .NET của tiến trình từ 22.739.032 xuống 486.664 byte. Đây là một cặp số đo, không đo dung lượng bộ nhớ đỉnh hoặc thời gian tải trang qua mạng. Thêm tối đa hai truy vấn tổng hợp. Khi có cập nhật hồi tố giữa các truy vấn, số tổng hợp có thể khác thời điểm. Kỳ hiện tại vẫn nạp chi tiết. Cần đo riêng SQL Server và tải đồng thời.
- Nhật ký checks.log, source.log ở D:\coffee-qa\live\revenue-before-85d808af0afc4759847391abcef40d79 và D:\coffee-qa\live\revenue-after-bc9e15843115413690b7c933990a1e71. Hai lần chuẩn bị đầu gặp trùng tên biến và thiếu Id dòng đơn trên SQLite. Đã sửa trước khi đo cả hai phiên bản. Dữ liệu doanh thu nằm trong giao dịch thử và được rollback.
- Chạy lại 37 lượt roles, survey, delivery tại D:\coffee-qa\live\suite-765e1fefdb0945c9ab8ca07a5d50b98f. Các lượt này nằm trong số 94 ở trên. Giữ giới hạn đã nêu về SQL Server, điện thoại vật lý, OTP và ngân hàng thật. Chưa push.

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

## Kiểm tra bổ sung ngày 21/12/2026 trên nhánh tu

### Sửa ba lỗi ưu tiên

1. High — Xóa từ phiên cũ làm mất cả ba phần. POST chỉ gửi khóa dòng. Trước sửa, cart3 ghi nhận 0 thay vì 3 và hai ca tiếp theo thiếu giỏ để thanh toán (suite-192b95d1877f4369aa8e9d8a689fee65). Biểu mẫu gửi Revision và máy chủ so với phiên bản đã đọc trước khi xóa, giảm, đặt số lượng tuyệt đối hoặc giảm theo kho. Dùng lại phiên bản sẵn có để nhận biết cả khi số lượng trở về số cũ. Vẫn cộng dồn thao tác tăng độc lập và kiểm tra kho. Sau sửa giữ đủ 3 phần, cả 8 ca cart3 đạt. Phiên khách dùng session, chưa chứng minh khóa liên tiến trình.
2. High — Nút xác nhận từng chỉ phụ thuộc báo giá và voucher. Trang đã mở có thể cho bấm khi quán đóng. CheckoutPricing và OrderRepository đã có chặn phía máy chủ. Chưa có bằng chứng tạo được đơn trái phép. Thêm kiểm tra trạng thái không lưu cache mỗi 5 giây khi trang hiện, khi có mạng và khi quay lại. Khóa nút, hủy báo giá cũ và giữ biểu mẫu. Thử gửi trực tiếp khi đóng thấy số đơn và tồn kho không đổi.
3. Medium — Trang cũ thiếu cách nhận biết mở lại. Dùng POST preview để máy chủ tính lại giá, phí, ưu đãi và dựng lại thông báo, tránh lặp công thức ở JS. Kiểm tra tại 390 px thấy nút hoạt động lại, đúng tên và địa chỉ, không tạo đơn. Hai lỗi trạng thái có bằng chứng trước sửa từ mã nguồn và mô tả người dùng, chưa đo trình duyệt bản cũ. Độ trễ phụ thuộc mạng và chu kỳ kiểm tra. Cần đánh giá tải khi nhiều tab, mất mạng trong lúc xem trước và việc giữ tiêu điểm nhập liệu.
4. Low — Bộ JS giả lập thiếu setInterval và trả nút giả cho mọi selector. Chỉ bật kiểm tra định kỳ khi có URL trạng thái. Chạy lại 29/29, giữ nguyên bài kiểm tra JS.

### Bằng chứng và phạm vi

Thư mục D:\coffee-qa\live\suite-cff627f8df3d4a4891c2eec23b8cf910. Có 170 lượt kiểm tra đạt theo các nhóm dưới đây, có giao nhau về nghiệp vụ. Hai ca mới là xóa từ giỏ cũ và đóng rồi mở quán trong cùng phiên.

- 82 dòng PASS ở 13 nhóm Playwright, gồm thao tác trình duyệt, POST trong phiên, đo nhiều kích thước và đọc SQLite. Xem cart3.log, preview.log và các log cùng tên nhóm. Đây là bản sao có điều chỉnh SQL, dịch vụ địa chỉ giả và tài khoản thử. Lượt này trước thay đổi kiểm tra URL ở JS.
- 47 kiểm tra C# trong checks.log, 12 kiểm tra mô hình trong model.log và 29 kiểm tra JS trong unit2.log. Build Release dự án gốc qua OrderChecks và bản thử đều 0 lỗi, 0 cảnh báo (source.log, build.log). Build gốc dùng gói cục bộ, không đánh giá lỗ hổng gói.
- Tệp sửa gồm coffee/Controllers/CartController.cs, coffee/Views/Cart/_CartContents.cshtml, coffee/Views/Cart/Checkout.cshtml, coffee/wwwroot/js/online.js, tests/live/cart3.cjs, tests/live/preview.cjs và REPORT.md.

### Chấm tạm thời theo bằng chứng đã có

| Tiêu chí | Điểm / 10 | Nhận xét khi bảo vệ |
|---|---|---|
| MVC và bảo trì | 7 | Controller thanh toán xử lý nhiều trách nhiệm. Cần giải thích ranh giới định giá và ghi đơn. |
| EF và toàn vẹn | 7 | Có phiên bản giỏ. Cần chứng minh khóa và rollback trên SQL Server. |
| Nghiệp vụ | 8 | Có thử tranh món cuối, thay đổi giá, ưu đãi và hủy. Cần đối chiếu các lần hoàn trên sổ thật trước triển khai. |
| Phân quyền | 7 | Có kiểm tra chéo khách. Người duyệt thứ hai dùng cấu hình thử riêng. |
| Trải nghiệm khách | 8 | Giữ thông tin người nhận và tránh mất món. Chưa đo bàn phím vật lý hoặc tiêu điểm sau tự cập nhật. |
| Kiểm thử và phục hồi | 8 | Đã thử mất phản hồi sau khi ghi và khởi động lại. Chưa chứng minh mất kết nối giữa giao dịch SQL Server. |
| Hiệu năng | 6 | Chưa đo tải đồng thời, kế hoạch truy vấn và N+1 trên dữ liệu lớn. |

Có thể trình diễn các luồng đã chạy trên môi trường thử. Chưa đủ căn cứ triển khai thật. Chưa kiểm thử điện thoại vật lý, SQL Server cô lập, dịch vụ thanh toán hoặc liên lạc thật. Không dùng kết quả mở trang để kết luận mọi thao tác trên trang đã đạt. Chưa push.
Sau thay đổi kiểm tra URL, chạy lại preview và cart3 tại D:\coffee-qa\live\suite-68737281b7684df993c0fe288a114faa. Cả 12 kiểm tra đạt, không cộng trùng vào tổng trên.

## Kiểm tra mở rộng sau sửa lỗi và đánh giá lại · 21/12/2026

Kết quả mới thay thế tổng 170 lượt và mô tả chuyển trang của vòng trước. Nhánh tu. Thư mục bằng chứng D:\coffee-qa\live\suite-9615478be7a145588f9925e9d9e14f5f. Bản Release từ dự án gốc qua OrderChecks và bản sao thử đều 0 cảnh báo, 0 lỗi. Xem source.log và build.log. Bộ gốc dùng gói có sẵn trên ổ D, không kiểm tra cảnh báo phụ thuộc qua mạng.

### Phạm vi đã chạy

179 lượt đạt gồm 91 lượt trong 14 nhóm Chromium, 47 lượt C# (checks.log), 12 lượt mô hình (model.log), 29 lượt JavaScript (units-final.log). Các lượt có lặp nghiệp vụ và kích thước màn hình, không quy đổi thành 179 yêu cầu riêng. Chín ca mới so với vòng 170, tổng cộng 11 ca mới so với trước đợt sửa ba lỗi. Mỗi tệp log mang tên nhóm.

| Nhóm | Lượt | Phạm vi thực tế |
|---|---:|---|
| preview | 7 | Đóng mở, lỗi mạng, sửa giá, voucher, tiêu điểm và cập nhật nền |
| cart3 | 9 | Hai phiên, sửa và xóa, dữ liệu cũ, phát lại và khởi động lại |
| accountflows | 3 | Dọn dữ liệu nhạy cảm, đăng ký trùng, đăng xuất mọi nơi, cookie mới |
| delivery | 8 | Khiếu nại, ảnh, giao thất bại, xóa món và kho |
| payments | 7 | Giao dịch giả, chuyển nhiều lần, xác nhận thủ công và hoàn |
| shop + roles | 12 | Tìm kiếm, COD, điểm, đặt hộ, ưu đãi, quyền sở hữu |
| cancel4 + native | 6 | Hủy, đồng bộ, khôi phục tab |
| resilience + ux3 | 9 | Mất phản hồi, phục hồi, bàn phím, lưu trữ |
| extra + review38 | 9 | Món cuối, quyền, vùng hiển thị, quyết định trái ngược |
| survey | 21 | Truy cập trang, sắp xếp và khoảng doanh thu. Chỉ mở trang quên mật khẩu |

### Phát hiện bổ sung và quyết định

- High. Cách gửi biểu mẫu xem trước khi quán mở lại có thể đưa khách ra khỏi trang khi đứt mạng. Tái hiện trong suite-754b09fc9c124afeb99c9e81fe7d6317, quá 22 giây. Chuyển sang lấy báo giá nền, giữ nguyên ô nhập, kiểm tra phiên, chờ tính lại khi địa chỉ hoặc mã thay đổi. Máy chủ ép yêu cầu nền về xem trước dù thiếu trường preview. Lần trung gian suite-c005eb3f166544c4bbedc0b6fd40474e có lỗi cú pháp JS đã sửa. Kết quả cuối giữ địa chỉ, ghi chú emoji và tiêu điểm, tính đúng giá tăng 2.000 đồng, không tự tạo đơn.
- High. Admin có thể xóa món còn phải hoàn kho. Khóa dòng món và kiểm tra phần đã trừ trong đơn đang xử lý trước khi xóa trong cùng giao dịch. Vẫn cho tạm dừng bán. Ghi sự kiện cho dữ liệu cũ bị thiếu món. Đã thử chặn xóa khi chờ, pha, giao và hoàn một phần. Chưa đo khóa UPDLOCK trên SQL Server.
- High. Khoản chuyển đến sau xác nhận tay trước đây có thể gắn nhầm vào đơn đã hoàn. Đưa vào đối soát vì chưa phân biệt được báo trễ hay chuyển thêm. Kiểm tra gửi lặp và sau hoàn đạt trên webhook giả.
- High. Quy tắc gia hạn Admin trước đây có thể kéo dài phiên do gọi nền. Dùng ngưỡng mặc định của framework và loại các truy vấn nền, kể cả xem trước tự động. Đã kiểm tra không phát lại cookie ngay sau đăng nhập. Chưa thử đủ thời gian hết hạn.
- Medium. Hộp đăng nhập giữ mật khẩu đang hiện sau khi đóng. Xóa bí mật, khôi phục trạng thái ẩn khi đóng hoặc rời trang. Escape và HTTP 429 mô phỏng đều đạt.
- Medium ở môi trường SQLite. Tranh chấp tên trùng chỉ bắt mã SQL Server. Duy trì chỉ mục duy nhất và xác minh lại bản ghi trước khi trả thông báo. Hai yêu cầu khác hoa thường chỉ tạo một tài khoản. Hai phiên bị thu hồi khi đăng xuất toàn bộ. Ngoại trừ lỗi mạng, các vấn đề bổ sung trên được nhận diện từ mã nguồn trước sửa và kiểm tra hành vi sau sửa, chưa có số đo tái hiện bản cũ.

### Nhật ký và giới hạn

accountflows-server.log ghi lỗi unique đúng lúc tạo trùng. cart3-server.log báo không giải mã được mã chống giả mạo trong nhóm khởi động lại. Đã kiểm tra gửi lại với phiên và mã xác thực mới. Chưa chứng minh khả năng duy trì khóa qua khởi động lại. review38-server.log có bốn lần GetConversations bị ChatGuard từ chối. Tài khoản duyệt thứ hai chỉ có trong bản thử. Tranh chấp duyệt đơn đạt, chat của tài khoản này chưa đạt. Không nới quyền. Không có kết luận về SQL Server, OTP thật, ngân hàng thật hay bàn phím vật lý. Cần kiểm tra tải vì báo cáo doanh thu đọc dòng món cả kỳ trước và kỳ hiện tại, đồng thời trang thanh toán gọi trạng thái định kỳ.

### Danh mục thay đổi tích lũy

- coffee/Controllers/AccountController.cs, AdminController.cs, CartController.cs
- coffee/Program.cs, coffee/Services/OrderOperations.cs, coffee/Services/OrderRepository.cs
- coffee/Views/Cart/Checkout.cshtml, coffee/Views/Cart/_CartContents.cshtml
- coffee/wwwroot/js/online.js và coffee/wwwroot/js/site.js
- tests/live/accountflows.cjs, cart3.cjs, delivery.cjs, payments.cjs, preview.cjs, run.ps1, runner.cjs
- REPORT.md

Khách hàng có thể tiếp tục nhập khi quán thay đổi giá và kiểm tra tổng mới trước khi đặt. Đánh giá giảng viên giữ thang điểm tạm thời ở trên. Khi bảo vệ cần giải thích vì sao số lượng bằng nhau chưa chứng minh giỏ chưa đổi, tại sao cần đối soát sau xác nhận tay, cách chống đặt trùng và khác biệt về khóa giữa SQLite và SQL Server. Có thể trình diễn trong môi trường thử. Chưa khuyến nghị triển khai thật.

## Kiểm tra bổ sung về phiên, phát lại đơn và đổi mật khẩu

Bằng chứng trong D:\coffee-qa\live\suite-1285316ae0b147dca23eb4b490b2ef4e gồm continuity.log, cart3.log, build.log và nhật ký máy chủ tương ứng. Tệp mới tests/live/continuity.cjs. Đã cập nhật tests/live/run.ps1, tests/live/runner.cjs, tests/live/prepare.cjs và REPORT.md. Không thay cấu hình bảo mật của website đang triển khai.

- Phát hiện nguyên nhân thông báo chống giả mạo trước đó. prepare.cjs dùng UseEphemeralDataProtectionProvider trong bản thử, nên máy chủ sau khi khởi động lại không đọc được dữ liệu đã bảo vệ bằng khóa trước. Giữ chế độ mất khóa cho cart3 để kiểm tra phục hồi bằng phiên mới. Cả 9 ca chạy lại đều đạt.
- Thêm nhóm continuity dùng thư mục khóa ngẫu nhiên riêng trên D, chỉ cho một cơ sở dữ liệu giả. Sau khi tạo đơn thành viên rồi khởi động lại Kestrel, gửi lại nguyên biểu mẫu và mã chống giả mạo ban đầu. Máy chủ trả về đúng mã đơn cũ, không tạo bản sao, tổng tồn giảm đúng một phần và trang hồ sơ vẫn truy cập được. Không suy rộng sang hệ thống thật, khóa thật, dữ liệu session giỏ khách hoặc trường hợp mất kết nối giữa giao dịch.
- Gửi yêu cầu quên mật khẩu với tài khoản giả khi chưa cấu hình SMS. Website thông báo dịch vụ gián đoạn và tài khoản đăng nhập được bằng mật khẩu ban đầu. Không gửi SMS, chưa xác minh luồng nhận OTP thật.
- Đổi mật khẩu Admin thử. Nhập sai mật khẩu hiện tại bị từ chối, phiên thứ hai vẫn truy cập được. Đổi đúng buộc cả hai phiên đăng nhập lại và đăng nhập thành công bằng mật khẩu mới. Các bước POST dùng phiên Playwright.
- Tổng tích lũy 182 lượt đạt gồm 94 kiểm tra qua 15 nhóm trình duyệt và HTTP, 47 C#, 12 mô hình, 29 JS. Có 14 ca mới từ đầu đợt sửa lỗi. Không cộng lặp 9 ca cart3. Đây là số liệu từ các lần chạy khác nhau. Nhóm thử thứ hai ở review38 vẫn dùng tài khoản bổ sung riêng của bản thử. ChatGuard chỉ chấp nhận phiên Admin chính theo cấu hình ứng dụng. Không cấp thêm quyền cho tài khoản thử để bỏ qua kiểm tra.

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
