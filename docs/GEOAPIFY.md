# Geoapify cho Dưa Hấu Coffee

Chạy scripts/Setup-Geoapify.ps1 bằng PowerShell 7 trên máy phát triển. Nhập khóa vào lời nhắc ẩn. Script kiểm tra Bưu điện Trung tâm Sài Gòn và một tuyến công cộng tại TP.HCM trước khi lưu Geoapify:ApiKey và Delivery:Provider vào .NET User Secrets của dự án web. Khởi động lại ứng dụng sau khi cấu hình. User Secrets nằm ngoài Git và không mã hóa dữ liệu trên đĩa.

Trên máy chủ, dùng kho bí mật của môi trường triển khai để cấp Geoapify__ApiKey và đặt Delivery__Provider=Geoapify. Không ghi URL truy vấn ra log hoặc APM. Geoapify là mặc định. Không tự chuyển sang nhà cung cấp khác khi lỗi.

Khi dùng Geoapify, địa chỉ nhập để tính phí hoặc lưu trong sổ địa chỉ được gửi đến Geoapify. Yêu cầu tính đường dùng tọa độ quán và người nhận. Kiểm tra thông báo quyền riêng tư, ghi nguồn và hạn mức trước khi triển khai thật. Tránh gửi số điện thoại hoặc ghi chú trong ô địa chỉ. Khoảng cách tính theo mét với mode=drive. Không thay đổi giá giao của quán.

## Kiểm tra

- dotnet run --project tests/GrabMapsTests -c Release chạy kiểm thử giả lập GrabMaps và Geoapify.
- dotnet run --project tests/GrabMapsTests -c Release -- --geoapify-live gọi API thật bằng khóa đã cấu hình, tối đa hai yêu cầu. Không mở cơ sở dữ liệu.
- tests/run-isolated.ps1 -Browser dùng LocalDB riêng và giả lập Geoapify theo mặc định. Phần Chrome kiểm tra nhập nhanh, lỗi 429, mất mạng và phản hồi cũ.

- tests/run-isolated.ps1 -Cases GeoapifyLive chạy Chrome với LocalDB riêng và Geoapify thật, kiểm tra phí đến Bưu điện Trung tâm Sài Gòn và địa chỉ nhà, hẻm, chung cư và tình huống trùng tên Chợ Bến Thành. Kết quả phụ thuộc dữ liệu hiện hành. Cần playwright-core và Chrome.
## Mẫu kiểm tra TP.HCM

Chrome sử dụng vị trí quán thử 106.705600,10.787800 và đơn giá thử 5.000 đồng/km, không miễn km đầu. Đây là dữ liệu LocalDB riêng. Các mốc tọa độ trong bài thử được lấy từ kết quả ban đầu của Geoapify để phát hiện thay đổi về sau, chưa được đo độc lập tại cổng giao.

| Địa chỉ | Kết quả lần thử |
| --- | --- |
| 5 Châu Văn Liêm, phường Chợ Lớn | 8.263 m |
| 47C Phạm Ngọc Thạch, phường Xuân Hòa | 1.771 m |
| Chung cư 42 Nguyễn Huệ | 2.297 m |
| Chung cư 14 Tôn Thất Đạm | 2.453 m |
| 287/68 và 287/70 Nguyễn Đình Chiểu | Chưa xác minh được số nhà trong hẻm |

Không coi số nhà ngoài đường lớn là điểm giao cho nhà trong hẻm. Với số nhà có dấu gạch chéo, yêu cầu khớp nguyên số và mức tin cậy từ 0,7. Đây là ngưỡng phòng ngừa của ứng dụng, chưa được hiệu chuẩn bằng khảo sát thực địa. Tên chung cư cần khớp điểm trả về. Địa chỉ thiếu block hoặc tên tòa không bảo đảm xác định đúng sảnh. Không dùng kết quả của mẫu nhỏ này làm tỷ lệ chính xác toàn thành phố.

Tài liệu [tra địa chỉ](https://apidocs.geoapify.com/docs/geocoding/forward-geocoding/) và [tính đường](https://apidocs.geoapify.com/docs/routing/).
